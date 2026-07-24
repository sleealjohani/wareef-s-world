#nullable enable
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WareefsWorld.Editor
{
    /// <summary>
    /// The headless build entry points invoked by CI and <c>make build-ios</c>.
    /// </summary>
    /// <remarks>
    /// One method is the single source of truth for how the app is built, so a local build and a CI
    /// build cannot drift. It generates the project assets first (URP, build scene), then produces an
    /// Xcode project; the surrounding shell/CI turns that into an unsigned IPA. The method sets a clean,
    /// non-zero exit code on failure so a broken build fails the pipeline loudly instead of publishing a
    /// black screen. Version/build-number overrides come in through environment variables so tagging a
    /// release does not require editing serialized settings by hand.
    /// </remarks>
    public static class CIBuild
    {
        private const string DefaultOutputDir = "build-output/iOS";

        [MenuItem("Wareef/Build iOS (local)")]
        public static void BuildIOSMenu() => PerformIOSBuild();

        /// <summary>
        /// Output path resolution, in priority order: game-ci's <c>-customBuildPath</c> argument, then
        /// the WAREEF_BUILD_PATH env var, then the local default. This lets the same method serve a
        /// bare <c>make build-ios</c> and a game-ci pipeline without branching.
        /// </summary>
        private static string ResolveOutputPath()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-customBuildPath") return args[i + 1];

            string? env = Environment.GetEnvironmentVariable("WAREEF_BUILD_PATH");
            return string.IsNullOrEmpty(env) ? DefaultOutputDir : env!;
        }

        /// <summary>CI/CLI entry: generate assets, build the Xcode project, exit non-zero on failure.</summary>
        public static void PerformIOSBuild()
        {
            try
            {
                ApplyVersionFromEnv();
                ProjectAssets.EnsureTmpEssentials();
                ProjectAssets.EnsureUrp();
                ProjectAssets.EnsureBuildScene();

                // Validate wiring before building so a broken reference fails the build (and CI)
                // rather than shipping a black screen.
                var issues = SceneValidator.ValidateBuildScenes();
                if (issues.Count > 0)
                {
                    var report0 = string.Join("\n", issues);
                    Fail($"Scene validation found {issues.Count} issue(s):\n{report0}");
                    return;
                }

                var scenes = EditorBuildSettings.scenes
                    .Where(s => s.enabled)
                    .Select(s => s.path)
                    .ToArray();

                if (scenes.Length == 0)
                {
                    Fail("No scenes in build settings after generation.");
                    return;
                }

                string outputDir = ResolveOutputPath();
                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputDir,
                    target = BuildTarget.iOS,
                    targetGroup = BuildTargetGroup.iOS,
                    options = BuildOptions.None,
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                if (summary.result == BuildResult.Succeeded)
                {
                    Debug.Log($"[CIBuild] Xcode project written to {outputDir} " +
                              $"({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime}).");
                    if (Application.isBatchMode) EditorApplication.Exit(0);
                }
                else
                {
                    Fail($"Build result: {summary.result}, {summary.totalErrors} error(s).");
                }
            }
            catch (Exception e)
            {
                Fail($"Exception during build: {e}");
            }
        }

        private static void ApplyVersionFromEnv()
        {
            string? version = Environment.GetEnvironmentVariable("WAREEF_VERSION");
            if (!string.IsNullOrEmpty(version)) PlayerSettings.bundleVersion = version;

            string? build = Environment.GetEnvironmentVariable("WAREEF_BUILD_NUMBER");
            if (!string.IsNullOrEmpty(build)) PlayerSettings.iOS.buildNumber = build;
        }

        private static void Fail(string message)
        {
            Debug.LogError($"[CIBuild] {message}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
