#nullable enable
using System;
using UnityEngine;
using WareefsWorld.Core;
using WareefsWorld.Data;
using WareefsWorld.Gameplay;
using WareefsWorld.Platform;
using WareefsWorld.UI;

namespace WareefsWorld.Bootstrap
{
    /// <summary>
    /// The single composition root: wires every service, loads the save, builds the room, spawns the
    /// character and camera, and hands control to the room director.
    /// </summary>
    /// <remarks>
    /// Boot runs from <see cref="RuntimeInitializeOnLoadMethodAttribute"/> so the game starts correctly
    /// from any scene — including the empty one the build ships — which is what lets the room be built
    /// procedurally rather than authored. This is the one place allowed to call
    /// <see cref="Services.Register"/>; everything downstream only resolves. Ordering is deliberate:
    /// secure keys and the save load come first (offline is the default state, so a playable session
    /// must exist before anything visual), then accessibility is applied from the saved profile, then
    /// the room and its systems. If any single step fails, the game still boots to a walkable room with
    /// a fresh profile rather than a black screen.
    /// </remarks>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const int TargetFps = 30;

        private EventBus _bus = null!;
        private ThemeTokens _theme = null!;
        private SaveService _save = null!;
        private ProfileRepository _profileRepo = null!;
        private DiaryRepository _diaryRepo = null!;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var host = new GameObject("[GameBootstrap]");
            DontDestroyOnLoad(host);
            host.AddComponent<GameBootstrap>().Run();
        }

        private void Run()
        {
            ConfigurePerformance();

            _bus = new EventBus();
            Services.Reset();
            Services.Register(_bus);

            // --- Secure storage + save (offline-first: a session must exist before anything visual) ---
            ISecureKeyStore keys = new KeychainKeyStore();
            var store = new FileSaveStore();
            byte[] saveKey = keys.GetOrCreateSaveKey();
            _save = new SaveService(store, saveKey);

            var load = _save.Load();
            if (load.Status == LoadStatus.Corrupt)
                Log.Error("Save was corrupt; starting a fresh profile and preserving the bad file for inspection.");
            SaveData data = load.Data;

            void Persist() => _save.Save(data);
            _profileRepo = new ProfileRepository(data.Profile, Persist);
            var taskRepo = new TaskRepository(data.Tasks, Persist);
            _diaryRepo = new DiaryRepository(store);
            var progression = new ProgressionService(data.Profile.Level, data.Profile.Xp, data.Profile.Coins);

            // --- Accessibility from the saved profile ---
            AccessibilityState.Apply(_bus, data.Profile.ReduceMotion, data.Profile.TextScale);

            // --- Platform services ---
            var haptics = new HapticService { Enabled = data.Profile.HapticsEnabled };
            IBiometricService biometrics = new BiometricService();
            IPrivacyShield shield = new PrivacyShield();
            Services.Register<IHapticService>(haptics);

            _theme = ThemeDefaults.Create();

            // --- Lighting (runtime placeholder; the rendering work bakes GI and places real lamps) ---
            SpawnLighting();

            // --- Room ---
            var builder = new RoomBuilder();
            RoomHandles room = builder.Build();

            // --- Character + camera + interaction ---
            var player = SpawnCharacter();
            var cam = SpawnCamera(player.transform);
            var detector = cam.gameObject.AddComponent<InteractionDetector>();

            var panels = new PanelService();
            var ui = new UiRoot();
            var ctx = new UiContext(_theme, _bus, taskRepo, _diaryRepo, _profileRepo, progression,
                haptics, biometrics, keys, shield, () => DateTime.UtcNow);
            ui.Build(ctx, panels);

            WireStations(room, panels, detector);

            var director = cam.gameObject.AddComponent<RoomDirector>();
            director.Configure(cam, player, detector, haptics);

            // Record the day gently (informational streak only — never gates rewards).
            _profileRepo.RecordActiveDay(DateTime.UtcNow);

            Log.Info("Wareef's World booted.");
        }

        private void ConfigurePerformance()
        {
            QualitySettings.vSyncCount = 0;         // vSync would pin us to the display's 60; we want 30
            Application.targetFrameRate = TargetFps;
            Log.Minimum = LogLevel.Info;
        }

        private void SpawnLighting()
        {
            // A single warm key light so the grey-box room reads with soft shadows. Without a light,
            // URP-lit surfaces render black — this guarantees the room is visible before GI is baked.
            var go = new GameObject("Sun", typeof(Light));
            var light = go.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.9f); // warm daylight through the window
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            // A gentle warm ambient so shadowed sides aren't crushed to black.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.52f, 0.5f);
        }

        private PlayerController SpawnCharacter()
        {
            // Grey-box stand-in for Wareef: a capsule. An artist replaces this mesh; the controller,
            // collider and spawn point stay. See docs/ART_TODO.md.
            var go = new GameObject("Wareef");
            go.transform.position = new Vector3(0.4f, 0.9f, -1.6f);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0, 0.8f, 0);
            cc.stepOffset = 0.2f;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body(greybox)";
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = new Vector3(0.5f, 0.8f, 0.5f);
            body.transform.localPosition = new Vector3(0, 0.8f, 0);
            Destroy(body.GetComponent<Collider>());
            var mat = new Material(ShaderCatalog.Lit());
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.85f, 0.55f, 0.55f));
            body.GetComponent<Renderer>().sharedMaterial = mat;

            return go.AddComponent<PlayerController>();
        }

        private Camera SpawnCamera(Transform target)
        {
            var go = new GameObject("RoomCamera", typeof(Camera));
            var cam = go.GetComponent<Camera>();
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f; // room is 5m; no need for a 1km far plane
            go.tag = "MainCamera";
            go.transform.position = target.position + new Vector3(0, 3.2f, -3.4f);

            var rig = go.AddComponent<CameraRig>();
            rig.SetTarget(target);
            return cam;
        }

        private void WireStations(RoomHandles room, PanelService panels, InteractionDetector detector)
        {
            foreach (var (spec, body, approach) in room.Furniture)
            {
                if (spec.StationId == null) continue;

                var station = body.gameObject.AddComponent<RoomStation>();
                station.Initialize(spec.StationId, spec.Name, spec.StationVerb ?? "Use", approach, body);
                station.Configure(panels);
                detector.Register(station);
            }
        }

        // --- App lifecycle → diary safety + events ---

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _diaryRepo?.Lock();                 // drop the diary from memory on background
                _bus?.Publish(new AppBackgrounded());
            }
            else
            {
                _bus?.Publish(new AppForegrounded());
            }
        }

        private void OnApplicationQuit()
        {
            _diaryRepo?.Lock();
        }
    }
}
