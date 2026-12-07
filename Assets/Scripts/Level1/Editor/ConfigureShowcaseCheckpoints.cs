using System;
using System.Collections.Generic;
using System.Linq;
using TwoTails.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwoTails.Level1
{
    public static class ConfigureShowcaseCheckpoints
    {
        private static readonly (string label, Vector3 approach, Vector3 facing)[] Regions =
        {
            ("E01 Sanctuary", new Vector3(0, 21.45f, 1.67f), Vector3.back),
            ("E02 Jump the Gap", new Vector3(-3, 21.45f, -10), Vector3.back),
            ("E03 Switch the Platform", new Vector3(-23.6f, 4.91f, -51), Vector3.back),
            ("E04 Seesaw Basin", new Vector3(-7, 8.4f, -144), Vector3.right),
            ("E05 Bridge for Two", new Vector3(-5.63f, 12.03f, -194.21f), Vector3.back),
            ("E06 Otter Pond", new Vector3(16, 15.86f, -157.5f), Vector3.right),
            ("E07 Pattern Match", new Vector3(30.53f, 19.29f, -182.99f), Vector3.left),
            ("E08 Logging Overlook", new Vector3(38.75f, 25.54f, -136.75f), Vector3.back),
            ("E09 Lead the Way", new Vector3(47.49f, 40.54f, -152.58f), Vector3.back),
            ("E10 Beaver Summit", new Vector3(44.55f, 41.7f, -206.85f), Vector3.left)
        };

        public static string Configure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before authoring checkpoints.");
            var saved = SceneManager.GetActiveScene();
            if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save the open scenes before authoring checkpoints.");
            var report = new List<string>();
            foreach (var path in new[] { BuildLevel1Showcase.OnlineScene, BuildLevel1Showcase.SplitScene })
            {
                var scene = SceneManager.GetSceneByPath(path);
                bool loaded = scene.isLoaded;
                if (!loaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    SceneManager.SetActiveScene(scene);
                    report.AddRange(Configure(scene, path == BuildLevel1Showcase.SplitScene));
                }
                finally
                {
                    if (!loaded) EditorSceneManager.CloseScene(scene, true);
                    if (saved.IsValid() && saved.isLoaded) SceneManager.SetActiveScene(saved);
                }
            }
            System.IO.Directory.CreateDirectory("Builds/Level1Showcase");
            System.IO.File.WriteAllLines("Builds/Level1Showcase/checkpoints.txt", report);
            return string.Join(Environment.NewLine, report);
        }

        private static IEnumerable<string> Configure(Scene scene, bool offline)
        {
            Physics.SyncTransforms();
            var feet = Regions.Select(r => FindPair(scene, r.approach, r.label)).ToArray();
            var roots = scene.GetRootGameObjects();
            var motors = roots.SelectMany(r => r.GetComponentsInChildren<PrototypeMotor>(true)).ToArray();
            var players = new[] { motors.Single(p => p.name == "P1 Fox"), motors.Single(p => p.name == "P2 Monkey") };
            var controls = roots.SingleOrDefault(r => r.GetComponent<Level1ShowcaseGravity>() != null);
            if (controls == null) controls = new GameObject("Showcase Controls", typeof(Level1ShowcaseGravity));
            controls.name = "Showcase Controls";
            var gravity = new SerializedObject(controls.GetComponent<Level1ShowcaseGravity>());
            Bind(gravity, players, offline);
            gravity.ApplyModifiedPropertiesWithoutUndo();

            var manager = controls.GetComponent<Level1ShowcaseCheckpoints>();
            if (manager == null) manager = controls.AddComponent<Level1ShowcaseCheckpoints>();
            var data = new SerializedObject(manager);
            Bind(data, players, offline);
            var points = data.FindProperty("points");
            points.arraySize = Regions.Length;
            var result = new List<string> { scene.path };
            for (int i = 0; i < Regions.Length; i++)
            {
                var row = points.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("label").stringValue = Regions[i].label;
                row.FindPropertyRelative("fox").vector3Value = feet[i].fox;
                row.FindPropertyRelative("monkey").vector3Value = feet[i].monkey;
                row.FindPropertyRelative("facing").vector3Value = Regions[i].facing;
                result.Add($"{Regions[i].label}: Fox {feet[i].fox:F2}, Monkey {feet[i].monkey:F2}");
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Unable to save the checkpoints.");
            return result;
        }

        private static void Bind(SerializedObject data, PrototypeMotor[] players, bool showStatus)
        {
            var slots = data.FindProperty("players");
            slots.arraySize = players.Length;
            for (int i = 0; i < slots.arraySize; i++)
                slots.GetArrayElementAtIndex(i).objectReferenceValue = players[i];
            data.FindProperty("showStatus").boolValue = showStatus;
        }

        private static (Vector3 fox, Vector3 monkey) FindPair(Scene scene, Vector3 hint, string label)
        {
            var offsets = Enumerable.Range(-5, 11)
                .SelectMany(x => Enumerable.Range(-5, 11).Select(z => new Vector3(x, 0, z) * .7f))
                .OrderBy(v => v.sqrMagnitude);
            foreach (var shift in offsets)
            foreach (var axis in new[] { Vector3.right, Vector3.forward })
            {
                if (!TryGround(scene, hint + shift - axis * .85f, out var first) ||
                    !TryGround(scene, hint + shift + axis * .85f, out var second) ||
                    Mathf.Abs(first.y - second.y) > .45f)
                    continue;
                return (first, second);
            }
            throw new InvalidOperationException($"No two clear spawn points next to {label} around {hint}.");
        }

        private static bool TryGround(Scene scene, Vector3 probe, out Vector3 feet)
        {
            feet = default;
            if (!Surface(scene, probe, out var center)) return false;
            foreach (var side in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                var edge = center.point + side * .45f;
                if (!Surface(scene, edge, out var support) || Mathf.Abs(support.point.y - center.point.y) > .25f)
                    return false;
            }
            var basePoint = center.point;
            var crowd = Physics.OverlapCapsule(basePoint + Vector3.up * .53f,
                basePoint + Vector3.up * 1.63f, .43f, ~0, QueryTriggerInteraction.Ignore);
            if (crowd.Any(c => c.gameObject.scene == scene && c is not CharacterController)) return false;
            feet = basePoint + Vector3.up * .10f;
            return true;
        }

        private static bool Surface(Scene scene, Vector3 probe, out RaycastHit ground)
        {
            foreach (var hit in Physics.RaycastAll(probe + Vector3.up * 2f, Vector3.down,
                         4.5f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance))
            {
                var floor = hit.collider;
                if (floor.gameObject.scene != scene || floor is CharacterController ||
                    floor.attachedRigidbody != null || hit.normal.y < .84f ||
                    floor.GetComponentInParent<PrototypeSwingRope>() != null) continue;
                ground = hit;
                return true;
            }
            ground = default;
            return false;
        }
    }
}
