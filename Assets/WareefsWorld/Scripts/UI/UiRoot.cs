#nullable enable
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WareefsWorld.Gameplay;

namespace WareefsWorld.UI
{
    /// <summary>
    /// Constructs the UI layer: the canvas, the event system, and one panel per station, then
    /// registers each panel with the <see cref="PanelService"/> so stations can open them by id.
    /// </summary>
    /// <remarks>
    /// The foundation uses a screen-space-overlay canvas so the game is playable and testable without
    /// an Editor session. The UI work package's documented decision is to move station panels to
    /// <em>world-space</em> canvases physically on the furniture (the room is the navigation layer), and
    /// this is the single place that change happens: swap the render mode and parent each panel to its
    /// station's camera anchor. Building panels in code keeps that migration mechanical.
    /// </remarks>
    public sealed class UiRoot
    {
        public Canvas Canvas { get; private set; } = null!;

        public void Build(UiContext ctx, PanelService panels)
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("UICanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas = canvasGo.GetComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1170, 2532); // iPhone 11-class portrait
            scaler.matchWidthOrHeight = 0.5f;
            Object.DontDestroyOnLoad(canvasGo);

            // Study desk — the task list.
            var task = NewPanel<TaskPanel>("TaskPanel");
            task.Configure(ctx);
            panels.Register(StationIds.StudyDesk, task);

            // Diary — Face ID gated.
            var diary = NewPanel<DiaryPanel>("DiaryPanel");
            diary.Configure(ctx);
            panels.Register(StationIds.Diary, diary);
            panels.Register(StationIds.Bookshelf, diary);

            // Placeholder stations, honest about their pending content.
            Register(panels, StationIds.Window, "Window",
                "Rain traces the glass and the light shifts with the hour.\n\n(The live weather view and time-of-day art arrive with the rendering work.)", ctx);
            Register(panels, StationIds.Wardrobe, "Wardrobe",
                "Wareef's outfits will hang here.\n\n(Needs the character wardrobe art — see docs/ART_TODO.md.)", ctx);
            Register(panels, StationIds.Bed, "Bed",
                "Rest, and gently close out the day.\n\n(The end-of-day reflection flow is planned for a later pass.)", ctx);
        }

        private void Register(PanelService panels, string id, string title, string body, UiContext ctx)
        {
            var info = NewPanel<InfoPanel>($"{title}Panel");
            info.Configure(ctx.Theme, title, body);
            panels.Register(id, info);
        }

        private T NewPanel<T>(string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(Canvas.transform, false);
            var rt = (RectTransform)go.transform;
            UiKit.Fill(rt);
            return go.AddComponent<T>();
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Object.DontDestroyOnLoad(es);
        }
    }
}
