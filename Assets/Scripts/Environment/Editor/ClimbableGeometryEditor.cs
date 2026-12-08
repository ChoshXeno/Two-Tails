using UnityEditor;
using UnityEngine;

namespace TwoTails.Prototype
{
    [CustomEditor(typeof(ClimbableGeometry))]
    internal sealed class ClimbableGeometryEditor : UnityEditor.Editor
    {
        [MenuItem("Tools/Two Tails/Climbable Geometry/Create Climbable Wall")]
        private static void CreateWall() => Create(false);

        [MenuItem("Tools/Two Tails/Climbable Geometry/Create Climbable Cylinder")]
        private static void CreateCylinder() => Create(true);

        private static void Create(bool cylinder)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            string label = cylinder ? "Climbable Cylinder" : "Climbable Wall";
            Undo.SetCurrentGroupName("Create " + label);
            var root = new GameObject(label);
            var view = SceneView.lastActiveSceneView;
            if (view != null) root.transform.position = view.pivot;
            var visual = GameObject.CreatePrimitive(cylinder ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            visual.name = "Solid and Landing Surface";
            visual.transform.SetParent(root.transform, false);
            Collider solid = visual.GetComponent<Collider>();
            if (cylinder)
            {
                DestroyImmediate(solid);
                var meshCollider = visual.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = visual.GetComponent<MeshFilter>().sharedMesh;
                solid = meshCollider;
            }
            root.AddComponent<ClimbableGeometry>().Configure(solid, cylinder);
            Undo.RegisterCreatedObjectUndo(root, "Create " + label);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = root;
        }

        public override void OnInspectorGUI()
        {
            var geometry = (ClimbableGeometry)target;
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("solid"));
            Draw("height");
            if (geometry.IsCylinder) Draw("radius");
            else
            {
                Draw("width");
                Draw("thickness");
                Draw("climbableFaces");
            }
            Draw("surfaceOffset");
            if (!serializedObject.ApplyModifiedProperties() || geometry.Solid == null) return;
            Undo.RecordObject(geometry.Solid.transform, "Resize Climbable Geometry");
            geometry.ApplyDimensions();
            PrefabUtility.RecordPrefabInstancePropertyModifications(geometry.Solid.transform);
        }

        private void Draw(string field) => EditorGUILayout.PropertyField(serializedObject.FindProperty(field));
    }
}
