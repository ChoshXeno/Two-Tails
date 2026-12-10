using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TwoTails.Blockout;
using TwoTails.Prototype;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TwoTails.Level1
{
    public static class ConfigureNightForestOnline
    {
        private const string Prototype = "Assets/Scenes/Final Scenes/level1_prototype.unity";
        private const string Final = "Assets/Scenes/Final Scenes/Level1_Final.unity";
        public const string FinalOnline = "Assets/Scenes/Final Scenes/Level1_Final_Online.unity";
        private const string Donor = "Assets/prototype/Scenes/Prototype_OnlineTest.unity";
        private const string GuideBulbMaterial = "Assets/Art/Level1NightForest/Guide light bulb.mat";

        public static string Install()
        {
            var scene = SceneManager.GetActiveScene();
            if ((scene.path != Prototype && scene.path != FinalOnline) || scene.isDirty || Application.isPlaying)
                throw new InvalidOperationException("Open the saved Level 1 prototype in Edit Mode.");
            var roots = scene.GetRootGameObjects();
            if (roots.Any(r => r.name == "Night Forest Online State"))
                throw new InvalidOperationException("Level 1 already has an online entry.");
            var objects = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Named(string name) => objects.Single(t => t.name == name);
            var actors = new[] {Named("P1 Fox").GetComponent<PrototypeMotor>(), Named("P2 Monkey").GetComponent<PrototypeMotor>()};
            var follow = objects.Select(t => t.GetComponent<PrototypeFollowCamera>())
                .FirstOrDefault(c => c != null && c.Target == actors[0].transform);
            if (follow == null)
                follow = objects.Select(t => t.GetComponent<PrototypeFollowCamera>()).First(c => c != null && c.name == "Main Camera");
            var cameras = objects.Select(t => t.GetComponent<Camera>()).Where(c => c != null).ToArray();
            var traversal = objects.Select(t => t.GetComponent<Level1Traversal>()).Single(c => c != null);
            var crateLoop = objects.Select(t => t.GetComponent<Level1CrateLoop>()).Single(c => c != null);
            var actorInput = new SerializedObject(actors[0].GetComponent<PrototypeLocalInput>())
                .FindProperty("actions").objectReferenceValue;
            var donor = EditorSceneManager.OpenPreviewScene(Donor);
            GameObject sessionObject;
            try
            {
                var source = donor.GetRootGameObjects().First(o => o.GetComponent<PrototypeNetworkSession>() != null);
                sessionObject = Object.Instantiate(source);
                sessionObject.name = "Night Forest Sessions and Relay";
                if (sessionObject.scene != scene) SceneManager.MoveGameObjectToScene(sessionObject, scene);
            }
            finally { EditorSceneManager.ClosePreviewScene(donor); }
            var session = sessionObject.GetComponent<PrototypeNetworkSession>();
            var room = sessionObject.GetComponent<PrototypeOnlineRoom>();
            var manager = sessionObject.GetComponent<NetworkManager>();
            if (manager.NetworkConfig.PlayerPrefab == null || room == null)
                throw new InvalidOperationException("The donor's online session is missing prefab or Relay configuration.");
            var slots = new List<Transform>();
            for (int i = 0; i < actors.Length; i++)
            {
                var t = new GameObject($"Online spawn descriptor {i + 1}").transform;
                t.SetParent(sessionObject.transform);
                t.SetPositionAndRotation(actors[i].transform.position, actors[i].Facing.rotation);
                slots.Add(t);
            }
            var sessionData = new SerializedObject(session);
            sessionData.FindProperty("useScenePlayers").boolValue = true;
            sessionData.FindProperty("swapAnimals").boolValue = false;
            SetRefs(sessionData, "spawnPoints", slots);
            sessionData.ApplyModifiedPropertiesWithoutUndo();

            foreach (var screen in objects.Select(t => t.GetComponent<PrototypeSplitScreen>()).Where(c => c != null))
                screen.enabled = false;
            foreach (var menu in objects.Select(t => t.GetComponent<PrototypeTestMenu>()).Where(c => c != null))
                menu.enabled = false;
            foreach (var c in cameras)
            {
                bool selected = c.transform == follow.transform;
                c.enabled = selected;
                c.gameObject.tag = selected ? "MainCamera" : "Untagged";
                if (c.TryGetComponent<AudioListener>(out var listener)) listener.enabled = selected;
                if (!selected && c.TryGetComponent<PrototypeFollowCamera>(out var other)) other.enabled = false;
            }
            var camera = follow.GetComponent<Camera>();
            camera.rect = new Rect(0, 0, 1, 1);
            camera.ResetAspect();
            camera.transform.SetPositionAndRotation(new Vector3(8.4f, 27.9f, 8.2f),
                Quaternion.LookRotation(new Vector3(-8.4f, -4.55f, -12f)));
            var followData = new SerializedObject(follow);
            followData.FindProperty("target").objectReferenceValue = null;
            followData.FindProperty("spawnFacing").objectReferenceValue = null;
            followData.ApplyModifiedPropertiesWithoutUndo();

            foreach (var rope in objects.Select(t => t.GetComponent<PrototypeSwingRope>()).Where(r => r != null))
            {
                var data = new SerializedObject(rope);
                data.FindProperty("online").boolValue = true;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            var moving = new HashSet<Transform>();
            foreach (var actor in actors)
            {
                moving.Add(actor.transform);
                moving.Add(actor.Facing);
            }
            var traversalData = new SerializedObject(traversal);
            foreach (string field in new[] { "riverLift", "canopyCar", "ferry" })
                moving.Add((Transform)traversalData.FindProperty(field + ".mover").objectReferenceValue);
            foreach (string field in new[] { "stones", "symbolLogs" })
            {
                var list = traversalData.FindProperty(field);
                for (int i = 0; i < list.arraySize; i++)
                    moving.Add((Transform)list.GetArrayElementAtIndex(i).FindPropertyRelative("mover").objectReferenceValue);
            }
            moving.Add(((GameObject)traversalData.FindProperty("trappedOtter").objectReferenceValue).transform);
            var crateData = new SerializedObject(crateLoop);
            crateData.FindProperty("showDebugReset").boolValue = false;
            crateData.ApplyModifiedPropertiesWithoutUndo();
            foreach (string field in new[] { "bridgeHinge", "seesawPivot", "wheelRotor", "wheelCarrier" })
                moving.Add((Transform)crateData.FindProperty(field).objectReferenceValue);
            var bodies = objects.Select(t => t.GetComponent<Rigidbody>())
                .Where(r => r != null && (!r.isKinematic || r.GetComponent<SeesawWeightController>() != null)).ToArray();
            foreach (var body in bodies) moving.Add(body.transform);
            var simulation = objects.SelectMany(t => t.GetComponents<Behaviour>()).Where(b =>
                b is Level1Traversal or Level1CrateLoop or Level1Seesaw or SeesawWeightController or Level1FallRule).ToArray();

            var root = new GameObject("Night Forest Online State", typeof(NetworkObject), typeof(Level1OnlinePlay));
            var bridge = new SerializedObject(root.GetComponent<Level1OnlinePlay>());
            bridge.FindProperty("session").objectReferenceValue = session;
            bridge.FindProperty("room").objectReferenceValue = room;
            bridge.FindProperty("follow").objectReferenceValue = follow;
            bridge.FindProperty("inputActions").objectReferenceValue = actorInput;
            SetRefs(bridge, "actors", actors);
            SetRefs(bridge, "sharedTransforms", moving.Where(t => t != null));
            SetRefs(bridge, "serverSimulation", simulation);
            SetRefs(bridge, "serverBodies", bodies);
            bridge.ApplyModifiedPropertiesWithoutUndo();
            AssignGuideBulbMaterial(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save the online scene");
            if (scene.path == Prototype && !EditorBuildSettings.scenes.Any(s => s.path == Prototype))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Prototype, true)).ToArray();
            return $"Saved online-only entry with {moving.Count} shared transforms and {bodies.Length} authoritative bodies.";
        }

        [MenuItem("Tools/Two Tails/Level 1/Create Final Online Scene")]
        private static void CreateFinalOnlineMenu() => Debug.Log(CreateFinalOnline());

        [MenuItem("Tools/Two Tails/Level 1/Replace Final Online From Final")]
        public static void ReplaceFinalOnline()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save all open scenes and exit Play Mode first.");

            var previous = File.ReadAllBytes(FinalOnline);
            var source = EditorSceneManager.OpenScene(Final);
            try
            {
                if (!EditorSceneManager.SaveScene(source, FinalOnline, true))
                    throw new IOException("Unable to copy Level1_Final.");
                EditorSceneManager.OpenScene(FinalOnline);
                Debug.Log(Install());
            }
            catch
            {
                EditorSceneManager.OpenScene(Final);
                File.WriteAllBytes(FinalOnline, previous);
                AssetDatabase.ImportAsset(FinalOnline);
                throw;
            }
        }

        public static string CreateFinalOnline()
        {
            var source = SceneManager.GetActiveScene();
            if (source.name != "Level1_Final" || source.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved Level1_Final scene in Edit Mode.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(FinalOnline) != null)
                throw new InvalidOperationException("The final online scene already exists.");
            if (!EditorSceneManager.SaveScene(source, FinalOnline, true))
                throw new IOException("Unable to copy the final scene.");
            var online = EditorSceneManager.OpenScene(FinalOnline, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(online);
            try { return Install(); }
            finally
            {
                SceneManager.SetActiveScene(source);
                if (!online.isDirty) EditorSceneManager.CloseScene(online, true);
            }
        }

        public static int AssignGuideBulbMaterial(Scene scene)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GuideBulbMaterial);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) throw new InvalidOperationException("URP Unlit shader is unavailable.");
                material = new Material(shader) { name = "Guide light bulb" };
                AssetDatabase.CreateAsset(material, GuideBulbMaterial);
            }

            var environments = scene.GetRootGameObjects()
                .SelectMany(o => o.GetComponentsInChildren<PrototypeNightEnvironment>(true)).ToArray();
            foreach (var environment in environments)
            {
                var data = new SerializedObject(environment);
                data.FindProperty("guideBulbMaterial").objectReferenceValue = material;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            return environments.Length;
        }

        private static void SetRefs(SerializedObject parent, string property, IEnumerable<Object> references)
        {
            var array = references.ToArray();
            var field = parent.FindProperty(property);
            field.arraySize = array.Length;
            for (int i = 0; i < array.Length; i++) field.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
        }
    }
}
