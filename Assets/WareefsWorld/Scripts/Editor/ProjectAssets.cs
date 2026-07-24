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
            EnsureUrp();
            EnsureBuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectAssets] Generation complete.");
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
                // A 5 m room: keep shadows tight so the cascade budget isn't wasted on empty distance.
                pipeline.shadowDistance = 12f;
                pipeline.supportsHDR = true;
                pipeline.msaaSampleCount = 2;
                AssetDatabase.CreateAsset(pipeline, UrpAssetPath);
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
