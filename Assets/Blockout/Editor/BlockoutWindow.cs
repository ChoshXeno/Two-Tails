using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TwoTails.Blockout
{
    internal sealed class BlockoutWindow : EditorWindow
    {
        private MarkerType type;
        private LevelBlockoutProfile.Level preset;
        private Vector2 scroll;
        private string report = "";
        private static readonly string[] Presets =
            { "Tutorial", "Sanctuary", "Level 1 – Forest", "Level 2 – Riverside", "Level 3 – Human Habitat", "Custom" };

        [MenuItem("Tools/Two Tails/Blockout Toolkit")]
        internal static void Open() => GetWindow<BlockoutWindow>("Blockout Toolkit");

        internal static BlockoutMarker[] Markers(Scene scene) => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<BlockoutMarker>(true)).ToArray();

        internal static LevelBlockoutProfile Profile(Scene scene) => scene.GetRootGameObjects()
            .Select(root => root.GetComponent<BlockoutProfileBinding>()).Where(binding => binding != null)
            .Select(binding => binding.profile).FirstOrDefault(profile => profile != null);

        internal static BlockoutMarker Create(Scene scene, MarkerType type, Vector3 position, GameObject existing = null,
            Transform xrayTarget = null)
        {
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Create blockout marker");
            var root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Blockout Markers" && go.CompareTag("EditorOnly"));
            if (existing == null && root == null)
            {
                root = new GameObject("Blockout Markers") { tag = "EditorOnly" };
                SceneManager.MoveGameObjectToScene(root, scene);
                Undo.RegisterCreatedObjectUndo(root, "Create blockout group");
            }

            GameObject go = existing;
            if (go == null)
            {
                go = BlockoutMarker.IsSolid(type) ? GameObject.CreatePrimitive(PrimitiveType.Cube) : new GameObject();
                SceneManager.MoveGameObjectToScene(go, scene);
                go.name = ObjectNames.NicifyVariableName(type.ToString());
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Undo.RegisterCreatedObjectUndo(go, "Create blockout object");
                if (!BlockoutMarker.IsSolid(type))
                {
                    go.tag = "EditorOnly";
                    string category = BlockoutVisuals.Category(type);
                    var parent = root.transform.Find(category);
                    if (parent == null)
                    {
                        var categoryObject = new GameObject(category) { tag = "EditorOnly" };
                        SceneManager.MoveGameObjectToScene(categoryObject, scene);
                        Undo.RegisterCreatedObjectUndo(categoryObject, "Create marker category");
                        Undo.SetTransformParent(categoryObject.transform, root.transform, "Group marker category");
                        parent = categoryObject.transform;
                    }
                    Undo.SetTransformParent(go.transform, parent, "Group marker");
                }
                else
                {
                    var solids = scene.GetRootGameObjects().FirstOrDefault(item => item.name == "Blockout Geometry" && !item.CompareTag("EditorOnly"));
                    if (solids == null)
                    {
                        solids = new GameObject("Blockout Geometry");
                        SceneManager.MoveGameObjectToScene(solids, scene);
                        Undo.RegisterCreatedObjectUndo(solids, "Create geometry group");
                    }
                    Undo.SetTransformParent(go.transform, solids.transform, "Group geometry");
                }
                go.transform.SetPositionAndRotation(xrayTarget != null ? xrayTarget.position : position, Quaternion.identity);
            }

            var profile = Profile(scene);
            var marker = Undo.AddComponent<BlockoutMarker>(go);
            Undo.RecordObject(marker, "Set blockout defaults");
            marker.markerType = type;
            marker.xrayTarget = xrayTarget;
            marker.profile = profile;
            BlockoutVisuals.Defaults(type, out marker.color, out marker.opacity, out marker.shape, out marker.size);
            if (existing != null) marker.shape = MarkerShape.CustomMesh;
            BlockoutIdentity.Assign(marker, false);
            EditorUtility.SetDirty(marker);
            Undo.CollapseUndoOperations(group);
            return marker;
        }

        private void OnGUI()
        {
            using var disabled = new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode);
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Active scene", scene.name);
            var profile = Profile(scene);
            EditorGUI.BeginChangeCheck();
            var selectedProfile = (LevelBlockoutProfile)EditorGUILayout.ObjectField("Level Profile", profile, typeof(LevelBlockoutProfile), false);
            if (EditorGUI.EndChangeCheck() && selectedProfile != null) AssignProfile(scene, selectedProfile);
            preset = (LevelBlockoutProfile.Level)EditorGUILayout.Popup("Profile preset", (int)preset, Presets);
            var shipped = AssetDatabase.LoadAssetAtPath<LevelBlockoutProfile>($"Assets/Blockout/Profiles/{preset}.asset");
            using (new EditorGUI.DisabledScope(shipped == null || shipped == profile))
                if (GUILayout.Button("Assign checked-in profile")) AssignProfile(scene, shipped);
            if (GUILayout.Button("Create profile asset"))
            {
                string path = EditorUtility.SaveFilePanelInProject("Create Level Profile", Presets[(int)preset], "asset", "Choose an Editor profile asset path.");
                if (!string.IsNullOrEmpty(path) && AssetDatabase.LoadMainAssetAtPath(path) == null)
                {
                    var asset = CreateInstance<LevelBlockoutProfile>();
                    asset.Initialize(preset);
                    AssetDatabase.CreateAsset(asset, path);
                    AssetDatabase.SaveAssets();
                    AssignProfile(scene, asset);
                    Selection.activeObject = asset;
                }
            }
            if (profile != null && GUILayout.Button("Edit profile in Inspector")) Selection.activeObject = profile;
            EditorGUILayout.Space();
            type = (MarkerType)EditorGUILayout.EnumPopup("Marker type", type);
            if (GUILayout.Button("Create Marker"))
            {
                Undo.IncrementCurrentGroup();
                var selected = Selection.activeTransform;
                var xrayTarget = type == MarkerType.XRay && selected != null &&
                    selected.gameObject.scene == scene &&
                    selected.GetComponentsInChildren<MeshFilter>(true).Any(mesh => mesh.sharedMesh != null)
                    ? selected : null;
                Selection.activeGameObject = Create(scene, type, Vector3.zero, xrayTarget: xrayTarget).gameObject;
                SceneView.RepaintAll();
            }
            if (GUILayout.Button("Register Selected Geometry"))
            {
                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                int count = 0;
                foreach (var selected in Selection.gameObjects)
                {
                    if (selected.scene != scene || selected.GetComponent<BlockoutMarker>() != null ||
                        !selected.GetComponentsInChildren<MeshFilter>(true).Any(mesh => mesh.sharedMesh != null)) continue;
                    // Register using the marker type chosen above. Previously this was
                    // hard-coded to Geometry, so selecting X-Ray still created a
                    // Geometry marker and the Inspector appeared to be stuck.
                    Create(scene, type, Vector3.zero, selected,
                        type == MarkerType.XRay ? selected.transform : null);
                    count++;
                }
                Undo.CollapseUndoOperations(group);
                report = $"Registered {count} {type} object(s) in the active scene.";
                SceneView.RepaintAll();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Scene View visibility", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var showMarkerLabels = EditorGUILayout.Toggle(
                new GUIContent("Show Marker Labels", "Show marker names, sequence numbers and scene-qualified IDs in the Scene View."),
                BlockoutVisuals.ShowMarkerLabels);
            if (EditorGUI.EndChangeCheck()) BlockoutVisuals.ShowMarkerLabels = showMarkerLabels;
            foreach (string category in BlockoutVisuals.Categories)
            {
                bool wasVisible = BlockoutVisuals.Visible(category);
                bool visible = EditorGUILayout.Toggle(category, wasVisible);
                if (visible != wasVisible) BlockoutVisuals.SetVisible(category, visible);
            }
            if (GUILayout.Button("Validate")) report = string.Join("\n", BlockoutBlueprint.Validate(scene));
            if (GUILayout.Button("Export Level Blueprint"))
            {
                string path = EditorUtility.SaveFilePanel("Export Level Blueprint", "", scene.name + ".blueprint", "json");
                if (!string.IsNullOrEmpty(path))
                {
                    try
                    {
                        System.IO.File.WriteAllText(path, BlockoutBlueprint.Export(scene));
                        report = "Exported " + path + "\n" + string.Join("\n", BlockoutBlueprint.Validate(scene));
                    }
                    catch (Exception error) { report = "Error: " + error.Message; }
                }
            }
            if (!string.IsNullOrEmpty(report)) EditorGUILayout.HelpBox(report, MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        internal static void AssignProfile(Scene scene, LevelBlockoutProfile profile)
        {
            var binding = scene.GetRootGameObjects().Select(root => root.GetComponent<BlockoutProfileBinding>()).FirstOrDefault(item => item != null);
            if (binding == null)
            {
                // Keep a scene-local profile assignment even before the first annotation.
                var holder = new GameObject("Blockout Profile") { tag = "EditorOnly" };
                SceneManager.MoveGameObjectToScene(holder, scene);
                Undo.RegisterCreatedObjectUndo(holder, "Assign blockout profile");
                binding = Undo.AddComponent<BlockoutProfileBinding>(holder);
            }
            Undo.RecordObject(binding, "Assign blockout profile");
            binding.profile = profile;
            EditorUtility.SetDirty(binding);
            foreach (var marker in Markers(scene))
            {
                Undo.RecordObject(marker, "Assign blockout profile");
                marker.profile = profile;
                EditorUtility.SetDirty(marker);
            }
        }
    }

    internal sealed class BlockoutBuildCleanup : IProcessSceneWithReport
    {
        public int callbackOrder => -100;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return;
            if (scene.name == "Level1_Final")
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent<TwoTails.Level1.FoxSignal>(out var signal))
                        signal.LoadAuthoredMarkers();
            foreach (var marker in BlockoutWindow.Markers(scene))
                UnityEngine.Object.DestroyImmediate(marker);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var binding in root.GetComponentsInChildren<BlockoutProfileBinding>(true))
                    UnityEngine.Object.DestroyImmediate(binding);
        }
    }
}
