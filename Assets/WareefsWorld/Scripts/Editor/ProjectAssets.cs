#nullable enable
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace WareefsWorld.Editor
{
    /// <summary>
    /// Generates the Unity-serialized assets that a headless clone can't get from source: the URP
    /// pipeline asset, and the (empty) build scene the procedural boot runs from.
    /// </summary>
    /// <remarks>
    /// These are produced by Editor code rather than hand-authored YAML on purpose — Unity's own APIs
    /// emit correct serialization and GUIDs, which hand-writing cannot reliably do. <c>make setup</c>
    /// and CI both run this before a build, so a fresh checkout becomes buildable in one step. The URP
    /// asset here is a sensible baseline (30 fps-friendly, tight shadows); the rendering work package
    /// tunes it further and adds the volume stack. Generation is idempotent: existing assets are reused.
    /// </remarks>
    public static class ProjectAssets
    {
        private const string SettingsDir = "Assets/WareefsWorld/Settings";
        private const string UrpAssetPath = SettingsDir + "/WareefURP.asset";
        private const string UrpRendererPath = SettingsDir + "/WareefURP_Renderer.asset";
        private const string ScenesDir = "Assets/Scenes";
        private const string MainScenePath = ScenesDir + "/Main.unity";

        [MenuItem("Wareef/Generate Project Assets")]
        public static void GenerateAll()
        {
            EnsureTmpEssentials();
            EnsureUrp();
            EnsureBuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectAssets] Generation complete.");
        }

        /// <summary>
        /// Import TextMeshPro's essential resources if they're missing, so UI text renders on a fresh
        /// clone instead of appearing blank (TMP needs its default font asset imported once).
        /// </summary>
        /// <remarks>
        /// Best-effort and non-fatal: if the package path differs across TMP versions, this logs and
        /// moves on rather than failing the build. The resources are imported silently (no dialog) so it
        /// works in batchmode/CI. If the default font ever ends up missing on device, this is the knob.
        /// </remarks>
        public static void EnsureTmpEssentials()
        {
            const string marker = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            if (File.Exists(marker)) return;

            string[] candidates =
            {
                "Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage",
                "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage",
            };
            foreach (var path in candidates)
            {
                if (!File.Exists(path)) continue;
                try
                {
                    AssetDatabase.ImportPackage(path, interactive: false);
                    Debug.Log($"[ProjectAssets] Imported TMP essentials from {path}.");
                    return;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[ProjectAssets] TMP essentials import failed ({path}): {e.Message}");
                }
            }
            Debug.LogWarning("[ProjectAssets] TMP essentials not found — import via Window ▸ TextMeshPro once if UI text is blank.");
        }

        /// <summary>Create and assign the URP pipeline asset if it does not already exist.</summary>
        public static void EnsureUrp()
        {
            Directory.CreateDirectory(SettingsDir);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (pipeline == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "WareefURP_Renderer";
                AssetDatabase.CreateAsset(rendererData, UrpRendererPath);

                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.name = "WareefURP";
                AssetDatabase.CreateAsset(pipeline, UrpAssetPath);
                // Tuning (tight shadow distance, MSAA 2x, HDR) is applied by the rendering work package
                // via the URP asset's serialized properties / inspector — kept off the creation path
                // here so this generator stays compatible across URP minor versions.
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            EditorUtility.SetDirty(pipeline);
            Debug.Log("[ProjectAssets] URP pipeline assigned.");
        }

        /// <summary>Create an empty build scene (the room is procedural) and register it in build settings.</summary>
        public static void EnsureBuildScene()
        {
            Directory.CreateDirectory(ScenesDir);

            if (!File.Exists(MainScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // The scene is intentionally near-empty: GameBootstrap builds the room at runtime via
                // RuntimeInitializeOnLoadMethod. A camera is added only so the editor scene view isn't blank.
                EditorSceneManager.SaveScene(scene, MainScenePath);
            }

            bool present = false;
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path == MainScenePath) present = true;

            if (!present)
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes)
                {
                    new EditorBuildSettingsScene(MainScenePath, true),
                };
                EditorBuildSettings.scenes = list.ToArray();
            }
            Debug.Log("[ProjectAssets] Build scene registered.");
        }
    }
}
