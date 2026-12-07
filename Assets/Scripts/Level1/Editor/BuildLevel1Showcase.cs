using System;
using System.IO;
using System.Linq;
using TwoTails.Prototype;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TwoTails.Level1
{
    public static class BuildLevel1Showcase
    {
        public const string OnlineScene = "Assets/Scenes/Final Scenes/level1_prototype.unity";
        public const string SplitScene = "Assets/Scenes/Final Scenes/Level1_Showcase_SplitScreen.unity";
        public const string OutputRoot = "Builds/Level1Showcase/Final";

        public static void BuildFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-showcaseVariant");
            if (index < 0 || index + 1 == args.Length)
                throw new ArgumentException("Pass -showcaseVariant followed by the showcase build name.");
            foreach (var variant in args[index + 1].Split(','))
            {
                string result = Build(variant);
                Debug.Log(result);
                if (!result.StartsWith("Succeeded,", StringComparison.Ordinal))
                    throw new BuildFailedException(result);
            }
        }

        public static string PrepareSplitScreen()
        {
            var source = SceneManager.GetActiveScene();
            if (source.path != OnlineScene || source.isDirty || Application.isPlaying)
                throw new InvalidOperationException("Open the saved online Night Forest scene in Edit Mode.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SplitScene) != null)
                throw new InvalidOperationException("The offline showcase scene already exists.");
            if (!EditorSceneManager.SaveScene(source, SplitScene, true))
                throw new IOException("Unable to copy the online Night Forest scene.");

            var scene = EditorSceneManager.OpenScene(SplitScene, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var roots = scene.GetRootGameObjects();
                T[] Find<T>() where T : Component => roots.Where(r => r != null)
                    .SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
                var split = Find<PrototypeSplitScreen>().Single();
                var config = new SerializedObject(split);
                T[] References<T>(string field) where T : Object
                {
                    var array = config.FindProperty(field);
                    return Enumerable.Range(0, array.arraySize)
                        .Select(i => (T)array.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                }

                var players = References<PrototypeMotor>("players");
                var cameras = References<PrototypeFollowCamera>("cameras");
                if (players.Length != 2 || cameras.Length != 2 ||
                    players.Any(p => p == null) || cameras.Any(c => c == null))
                    throw new InvalidOperationException("The copied split-screen seats are incomplete.");

                split.enabled = true;
                for (int i = 0; i < players.Length; i++)
                {
                    players[i].gameObject.SetActive(true);
                    players[i].GetComponent<PrototypeLocalInput>().enabled = true;
                    cameras[i].enabled = true;
                }

                foreach (var camera in Find<Camera>())
                {
                    int seat = Array.FindIndex(cameras, c => c.transform == camera.transform);
                    camera.enabled = seat >= 0;
                    camera.gameObject.tag = seat == 0 ? "MainCamera" : "Untagged";
                    if (camera.TryGetComponent<AudioListener>(out var listener)) listener.enabled = seat == 0;
                }
                if (!cameras[0].TryGetComponent<AudioListener>(out _))
                    cameras[0].gameObject.AddComponent<AudioListener>();

                foreach (var rope in Find<PrototypeSwingRope>())
                {
                    var settings = new SerializedObject(rope);
                    settings.FindProperty("online").boolValue = false;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach (var room in Find<PrototypeNetworkSession>())
                    Object.DestroyImmediate(room.gameObject);
                foreach (var online in Find<Level1OnlinePlay>())
                    Object.DestroyImmediate(online.gameObject);

                var showcase = new GameObject("Showcase Gravity", typeof(Level1ShowcaseGravity));
                var gravity = new SerializedObject(showcase.GetComponent<Level1ShowcaseGravity>());
                var slots = gravity.FindProperty("players");
                slots.arraySize = players.Length;
                for (int i = 0; i < players.Length; i++)
                    slots.GetArrayElementAtIndex(i).objectReferenceValue = players[i];
                gravity.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save the offline showcase.");
                return scene.path;
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                SceneManager.SetActiveScene(source);
            }
        }

        public static string Build(string variant)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before building.");
            var (scene, target, file) = variant switch
            {
                "WindowsOnline" => (OnlineScene, BuildTarget.StandaloneWindows64, "WindowsOnline/TwoTails.exe"),
                "WindowsSplit" => (SplitScene, BuildTarget.StandaloneWindows64, "WindowsSplitScreen/TwoTails.exe"),
                "Android" => (OnlineScene, BuildTarget.Android, "Android/TwoTails.apk"),
                _ => throw new ArgumentException("Unknown showcase build.", nameof(variant))
            };
            var group = BuildPipeline.GetBuildTargetGroup(target);
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                throw new InvalidOperationException($"Build Support is unavailable for {target}.");

            var orientation = PlayerSettings.defaultInterfaceOrientation;
            var portrait = PlayerSettings.allowedAutorotateToPortrait;
            var upsideDown = PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            var left = PlayerSettings.allowedAutorotateToLandscapeLeft;
            var right = PlayerSettings.allowedAutorotateToLandscapeRight;
            var preloaded = PlayerSettings.GetPreloadedAssets();
            var previousTarget = EditorUserBuildSettings.activeBuildTarget;
            var appBundle = EditorUserBuildSettings.buildAppBundle;
            var output = Path.GetFullPath($"{OutputRoot}/{file}");
            var resultPath = Path.GetFullPath($"{OutputRoot}/{variant}.result.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            try
            {
                if (target == BuildTarget.Android)
                {
                    PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                    PlayerSettings.allowedAutorotateToPortrait = false;
                    PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                    PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                    PlayerSettings.allowedAutorotateToLandscapeRight = true;
                }
                if (target == BuildTarget.Android) EditorUserBuildSettings.buildAppBundle = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = target,
                    scenes = new[] { scene },
                    locationPathName = output,
                    options = BuildOptions.Development
                });
                var summary = report.summary;
                var message = $"{summary.result}, {summary.totalErrors} errors, {summary.totalSize} bytes, {output}";
                File.WriteAllText(resultPath, message + Environment.NewLine + string.Join(Environment.NewLine,
                    report.steps.SelectMany(step => step.messages)
                        .Where(log => log.type is LogType.Error or LogType.Exception)
                        .Select(log => log.content).Distinct()));
                return message;
            }
            catch (Exception exception)
            {
                File.WriteAllText(resultPath, exception.ToString());
                throw;
            }
            finally
            {
                if (target == BuildTarget.Android)
                {
                    PlayerSettings.defaultInterfaceOrientation = orientation;
                    PlayerSettings.allowedAutorotateToPortrait = portrait;
                    PlayerSettings.allowedAutorotateToPortraitUpsideDown = upsideDown;
                    PlayerSettings.allowedAutorotateToLandscapeLeft = left;
                    PlayerSettings.allowedAutorotateToLandscapeRight = right;
                }
                if (target == BuildTarget.Android) EditorUserBuildSettings.buildAppBundle = appBundle;
                PlayerSettings.SetPreloadedAssets(preloaded);
                if (EditorUserBuildSettings.activeBuildTarget != previousTarget)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(previousTarget), previousTarget);
            }
        }
    }
}
