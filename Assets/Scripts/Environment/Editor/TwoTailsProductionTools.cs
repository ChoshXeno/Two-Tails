using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TwoTails.Editor
{
    /// <summary>Small, production-facing wrappers around the existing build and river workflows.</summary>
    internal static class TwoTailsProductionTools
    {
        private const int BuildPriority = 100;

        [MenuItem("Tools/Two Tails/Environment/Create River Material Presets", false, 20)]
        private static void CreateRiverPresets() => TwoTails.Rivers.RiverV3Presets.Create();

        [MenuItem("Tools/Two Tails/Build & Export/Build Android APK", false, BuildPriority)]
        private static void BuildAndroid() => Build(BuildTarget.Android, "Build Android APK", "Builds/Android/TwoTails.apk");

        [MenuItem("Tools/Two Tails/Build & Export/Export iOS Project", false, BuildPriority + 10)]
        private static void ExportIos() => Build(BuildTarget.iOS, "Export iOS Project", "Builds/iOS/TwoTails");

        [MenuItem("Tools/Two Tails/Build & Export/Build Windows", false, BuildPriority + 20)]
        private static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Build Windows", "Builds/Windows/TwoTails.exe");

        private static void Build(BuildTarget target, string title, string suggestedPath)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(title, "Exit Play Mode before building.", "OK");
                return;
            }

            var group = BuildPipeline.GetBuildTargetGroup(target);
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
            {
                EditorUtility.DisplayDialog(title, $"Build Support is not installed for {target}.", "OK");
                return;
            }

            bool development = EditorUtility.DisplayDialog(title, "Choose build configuration.", "Development", "Release");
            string extension = target == BuildTarget.StandaloneWindows64 ? "exe" : target == BuildTarget.Android ? "apk" : "folder";
            string output = extension == "folder"
                ? EditorUtility.SaveFolderPanel(title, Path.GetDirectoryName(suggestedPath), Path.GetFileName(suggestedPath))
                : EditorUtility.SaveFilePanel(title, Path.GetDirectoryName(suggestedPath), Path.GetFileNameWithoutExtension(suggestedPath), extension);
            if (string.IsNullOrEmpty(output)) return;

            var scenes = ProductionScenes();
            if (scenes.Length == 0)
            {
                EditorUtility.DisplayDialog(title, "No enabled production scene was found in Build Settings.", "OK");
                return;
            }

            var previousTarget = EditorUserBuildSettings.activeBuildTarget;
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                if (target == BuildTarget.Android) EditorUserBuildSettings.buildAppBundle = false;
                if (previousTarget != target && !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
                    throw new InvalidOperationException($"Could not switch the active target to {target}.");

                EditorUtility.DisplayProgressBar(title, "Building...", .15f);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = target,
                    options = development ? BuildOptions.Development : BuildOptions.None
                });
                var summary = report.summary;
                string message = $"{summary.result}\nErrors: {summary.totalErrors}\nOutput: {output}";
                if (summary.result == BuildResult.Succeeded)
                {
                    Debug.Log($"{title} succeeded. {message}");
                    if (EditorUtility.DisplayDialog(title, message, "Open Output Folder", "Close"))
                        EditorUtility.RevealInFinder(output);
                }
                else EditorUtility.DisplayDialog(title, message, "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog(title, "Build failed:\n" + exception.Message, "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                EditorUserBuildSettings.buildAppBundle = previousBundle;
                if (EditorUserBuildSettings.activeBuildTarget != previousTarget)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(previousTarget), previousTarget);
            }
        }

        private static string[] ProductionScenes()
        {
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled && !string.IsNullOrEmpty(scene.path))
                .Select(scene => scene.path)
                .Where(path => !path.Contains("/prototype/", StringComparison.OrdinalIgnoreCase))
                .Where(path => !path.Contains("/Archive/", StringComparison.OrdinalIgnoreCase))
                .Where(path => !path.Contains("SampleScene", StringComparison.OrdinalIgnoreCase))
                .Where(path => !path.Contains("SplineRiverDemo", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (scenes.Length > 0) return scenes;

            // The formal Level 1 scene is a safe fallback when an older Build Profile
            // still contains only archived/prototype entries.
            const string formalLevel = "Assets/Scenes/Final Scenes/Level1_Final.unity";
            return AssetDatabase.LoadAssetAtPath<SceneAsset>(formalLevel) ? new[] { formalLevel } : Array.Empty<string>();
        }
    }
}
