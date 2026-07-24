#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WareefsWorld.Core;
using WareefsWorld.Gameplay;

namespace WareefsWorld.Editor
{
    /// <summary>One problem the validator found, with enough context to fix it without hunting.</summary>
    public readonly struct ValidationIssue
    {
        public readonly string ObjectPath;
        public readonly string Message;
        public ValidationIssue(string objectPath, string message)
        {
            ObjectPath = objectPath;
            Message = message;
        }
        public override string ToString() => $"  ✗ {ObjectPath}: {Message}";
    }

    /// <summary>
    /// Walks every open scene and reports the wiring mistakes that ship black screens.
    /// </summary>
    /// <remarks>
    /// This is the highest-value tool in the project. The codebase leans on serialized references, and
    /// the classic failure is one that silently nulls when a prefab is re-saved — invisible until a
    /// tester hits it. The validator catches, at author time and again as a required CI gate: every
    /// unassigned <see cref="RequiredFieldAttribute"/> reference; every station missing an approach
    /// point or camera anchor; every station whose id is empty or duplicated; and every world-space
    /// canvas with no event camera. It returns a non-zero count so <c>make validate</c> and CI can fail
    /// loudly instead of building something that renders nothing.
    /// </remarks>
    public static class SceneValidator
    {
        [MenuItem("Wareef/Validate Open Scenes")]
        public static void ValidateMenu()
        {
            var issues = ValidateOpenScenes();
            if (issues.Count == 0)
                Debug.Log("[Validator] All open scenes passed.");
            else
                Debug.LogError($"[Validator] {issues.Count} issue(s):\n{Format(issues)}");
        }

        /// <summary>CI/CLI entry point. Opens scenes from build settings, validates, exits non-zero on failure.</summary>
        public static void ValidateForCI()
        {
            int failures = 0;
            var sb = new StringBuilder();

            var scenePaths = ScenesInBuild();
            if (scenePaths.Count == 0)
            {
                // A procedural game may ship an empty scene; validate whatever is open instead.
                var open = ValidateOpenScenes();
                failures += open.Count;
                sb.Append(Format(open));
            }
            else
            {
                foreach (var path in scenePaths)
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    var issues = ValidateScene(scene);
                    if (issues.Count > 0)
                    {
                        sb.AppendLine($"[{path}]");
                        sb.Append(Format(issues));
                    }
                    failures += issues.Count;
                }
            }

            if (failures > 0)
            {
                Debug.LogError($"[Validator] {failures} issue(s):\n{sb}");
                EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[Validator] Passed.");
                EditorApplication.Exit(0);
            }
        }

        /// <summary>
        /// Validate every scene in build settings without exiting the editor. Used by the build so a
        /// broken reference fails the build (and CI) rather than shipping. Falls back to open scenes
        /// when the build list is empty (a procedural game may ship a near-empty scene).
        /// </summary>
        public static List<ValidationIssue> ValidateBuildScenes()
        {
            var paths = ScenesInBuild();
            if (paths.Count == 0) return ValidateOpenScenes();

            var all = new List<ValidationIssue>();
            foreach (var path in paths)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                all.AddRange(ValidateScene(scene));
            }
            return all;
        }

        public static List<ValidationIssue> ValidateOpenScenes()
        {
            var all = new List<ValidationIssue>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                all.AddRange(ValidateScene(SceneManager.GetSceneAt(i)));
            return all;
        }

        public static List<ValidationIssue> ValidateScene(Scene scene)
        {
            var issues = new List<ValidationIssue>();
            if (!scene.IsValid()) return issues;

            var stationIds = new Dictionary<string, string>(); // id -> first owner path

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
                {
                    if (mb == null) continue; // a missing script leaves a null component
                    CheckRequiredFields(mb, issues);
                    if (mb is RoomStation station) CheckStation(station, issues, stationIds);
                }

                foreach (var canvas in root.GetComponentsInChildren<Canvas>(includeInactive: true))
                    CheckCanvas(canvas, issues);
            }

            return issues;
        }

        private static void CheckRequiredFields(MonoBehaviour mb, List<ValidationIssue> issues)
        {
            var type = mb.GetType();
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (field.GetCustomAttribute<RequiredFieldAttribute>() == null) continue;

                object? value = field.GetValue(mb);
                bool missing = value switch
                {
                    null => true,
                    UnityEngine.Object o => o == null,
                    string s => string.IsNullOrEmpty(s),
                    _ => false,
                };
                if (missing)
                    issues.Add(new ValidationIssue(Path(mb.gameObject),
                        $"{type.Name}.{field.Name} is required but unassigned."));
            }
        }

        private static void CheckStation(RoomStation station, List<ValidationIssue> issues, Dictionary<string, string> seen)
        {
            string path = Path(station.gameObject);
            string id = station.StationId;

            if (string.IsNullOrEmpty(id))
                issues.Add(new ValidationIssue(path, "RoomStation has an empty stationId."));
            else
            {
                if (Array.IndexOf(StationIds.All, id) < 0)
                    issues.Add(new ValidationIssue(path, $"stationId '{id}' is not one of StationIds.All."));
                if (seen.TryGetValue(id, out var other))
                    issues.Add(new ValidationIssue(path, $"stationId '{id}' duplicates {other}."));
                else
                    seen[id] = path;
            }

            // ApproachPoint/CameraAnchor fall back to transform at runtime, but an authored station that
            // relies on that fallback is usually a mistake — flag when they equal the station itself.
            if (station.ApproachPoint == station.transform)
                issues.Add(new ValidationIssue(path, "Station has no distinct approach point."));
            if (station.CameraAnchor == station.transform)
                issues.Add(new ValidationIssue(path, "Station has no distinct camera anchor."));
        }

        private static void CheckCanvas(Canvas canvas, List<ValidationIssue> issues)
        {
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera == null)
                issues.Add(new ValidationIssue(Path(canvas.gameObject),
                    $"World/Camera-space Canvas has no event camera assigned."));
        }

        private static List<string> ScenesInBuild()
        {
            var list = new List<string>();
            foreach (var s in EditorBuildSettings.scenes)
                if (s.enabled) list.Add(s.path);
            return list;
        }

        private static string Path(GameObject go)
        {
            var sb = new StringBuilder(go.name);
            var t = go.transform.parent;
            while (t != null) { sb.Insert(0, t.name + "/"); t = t.parent; }
            return sb.ToString();
        }

        private static string Format(List<ValidationIssue> issues)
        {
            var sb = new StringBuilder();
            foreach (var i in issues) sb.AppendLine(i.ToString());
            return sb.ToString();
        }
    }
}
