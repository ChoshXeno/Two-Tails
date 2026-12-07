using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

namespace TwoTails.Rivers
{
    [InitializeOnLoad, CustomEditor(typeof(SplineRiver))]
    public sealed class SplineRiverEditor : UnityEditor.Editor
    {
        private static readonly Dictionary<SplineRiver, double> Pending = new();
        private static readonly Dictionary<SplineRiver, Mesh> Previews = new();
        private const string MaterialPath = "Assets/Shaders/Environment/DefaultSplineRiver.mat";

        static SplineRiverEditor()
        {
            Spline.Changed += (spline, _, _) =>
            {
                foreach (var river in Object.FindObjectsByType<SplineRiver>(FindObjectsSortMode.None))
                    if (river.autoRebuild && river.GetComponent<SplineContainer>().Splines.Any(item => item == spline)) Queue(river);
            };
            EditorApplication.update += UpdatePreviews;
            AssemblyReloadEvents.beforeAssemblyReload += ReleasePreviews;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode) ReleasePreviews();
                if (state == PlayModeStateChange.EnteredEditMode) QueueLoaded();
            };
            EditorSceneManager.sceneOpened += (_, _) => QueueLoaded();
            EditorApplication.hierarchyChanged += QueueLoaded;
            Undo.undoRedoPerformed += QueueLoaded;
            EditorApplication.delayCall += QueueLoaded;
        }

        private static void QueueLoaded()
        {
            foreach (var river in Object.FindObjectsByType<SplineRiver>(FindObjectsSortMode.None))
                if (river.autoRebuild) Queue(river);
        }

        private static void Queue(SplineRiver river)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                Pending[river] = EditorApplication.timeSinceStartup + .18;
        }

        private static void UpdatePreviews()
        {
            foreach (var dead in Previews.Keys.Where(river => !river).ToArray()) Release(dead);
            if (Pending.Count == 0) return;
            foreach (var river in Pending.Keys.Where(r => !r || Pending[r] <= EditorApplication.timeSinceStartup).ToArray())
            {
                Pending.Remove(river);
                if (river) Preview(river);
            }
        }

        private static void Release(SplineRiver river)
        {
            if (!Previews.Remove(river, out var mesh)) return;
            if (river)
            {
                var filter = river.GetComponent<MeshFilter>();
                if (filter && filter.sharedMesh == mesh) filter.sharedMesh = river.bakedMesh;
            }
            if (mesh) DestroyImmediate(mesh);
        }

        private static void ReleasePreviews()
        {
            foreach (var river in Previews.Keys.ToArray()) Release(river);
            Pending.Clear();
        }

        private static void Preview(SplineRiver river)
        {
            var filter = river.GetComponent<MeshFilter>();
            if (!river.bakedMesh && filter.sharedMesh && AssetDatabase.Contains(filter.sharedMesh))
            {
                river.bakedMesh = filter.sharedMesh;
                EditorUtility.SetDirty(river);
            }
            var mesh = Generate(river);
            if (Previews.Remove(river, out var old))
            {
                if (filter.sharedMesh == old) filter.sharedMesh = null;
                if (old) DestroyImmediate(old);
            }
            if (mesh)
            {
                mesh.hideFlags = HideFlags.HideAndDontSave;
                Previews.Add(river, mesh);
                filter.sharedMesh = mesh;
            }
            else filter.sharedMesh = null;
            river.ApplyAppearance();
            SceneView.RepaintAll();
        }

        public static Mesh Generate(SplineRiver river)
        {
            var container = river.GetComponent<SplineContainer>();
            if (!container) return null;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            var frame = river.transform;
            for (int splineIndex = 0; splineIndex < container.Splines.Count; splineIndex++)
            {
                var spline = container.Splines[splineIndex];
                if (spline.Count < 2 || spline.Closed) continue;
                var centers = new List<Vector3>();
                var widths = new List<float>();
                for (int curve = 0; curve < spline.Count - 1; curve++)
                {
                    var bezier = spline.GetCurve(curve);
                    var length = Vector3.Distance(frame.TransformPoint((Vector3)bezier.P0), frame.TransformPoint((Vector3)bezier.P1))
                        + Vector3.Distance(frame.TransformPoint((Vector3)bezier.P1), frame.TransformPoint((Vector3)bezier.P2))
                        + Vector3.Distance(frame.TransformPoint((Vector3)bezier.P2), frame.TransformPoint((Vector3)bezier.P3));
                    int steps = Mathf.Clamp(Mathf.CeilToInt(length / Mathf.Max(.1f, river.samplingDistance)), 2, 512);
                    for (int i = curve == 0 ? 0 : 1; i <= steps; i++)
                    {
                        float t = (float)i / steps;
                        var point = frame.TransformPoint((Vector3)CurveUtility.EvaluatePosition(bezier, t));
                        if (centers.Count > 0 && (centers[^1] - point).sqrMagnitude < .000001f) continue;
                        centers.Add(point);
                        widths.Add(Mathf.SmoothStep(river.Width(splineIndex, curve), river.Width(splineIndex, curve + 1), t));
                        if (centers.Count + vertices.Count / 2 > 8192) return null;
                    }
                }
                int count = centers.Count;
                if (count < 2) continue;
                int firstVertex = vertices.Count;
                Vector3 side = Vector3.right;
                float distance = 0;
                for (int i = 0; i < count; i++)
                {
                    var previous = centers[Mathf.Max(i - 1, 0)];
                    var next = centers[Mathf.Min(i + 1, count - 1)];
                    distance += Vector3.Distance(previous, centers[i]);
                    var tangent = Vector3.ProjectOnPlane(next - previous, Vector3.up);
                    if (tangent.sqrMagnitude > .000001f) side = Vector3.Cross(Vector3.up, tangent.normalized);
                    var center = centers[i] + Vector3.up * river.surfaceOffset;
                    float half = Mathf.Max(.05f, widths[i] * .5f);
                    if (i > 0 && i < count - 1)
                    {
                        var incoming = Vector3.ProjectOnPlane(centers[i] - previous, Vector3.up);
                        var outgoing = Vector3.ProjectOnPlane(next - centers[i], Vector3.up);
                        float cross = Vector3.Cross(incoming, outgoing).magnitude;
                        if (cross > .00001f)
                        {
                            float radius = incoming.magnitude * outgoing.magnitude * (incoming + outgoing).magnitude / (2 * cross);
                            half = Mathf.Min(half, .8f * radius);
                        }
                    }
                    vertices.Add(frame.InverseTransformPoint(center - side * half));
                    vertices.Add(frame.InverseTransformPoint(center + side * half));
                    uv.Add(new Vector2(0, distance));
                    uv.Add(new Vector2(1, distance));
                    if (i == count - 1) continue;
                    int v = firstVertex + 2 * i;
                    triangles.Add(v); triangles.Add(v + 2); triangles.Add(v + 1);
                    triangles.Add(v + 1); triangles.Add(v + 2); triangles.Add(v + 3);
                }
            }
            if (vertices.Count < 4) return null;
            var mesh = new Mesh { name = river.name + " Surface", vertices = vertices.ToArray(), uv = uv.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public override void OnInspectorGUI()
        {
            var river = (SplineRiver)target;
            serializedObject.Update();
            void Field(string name) => EditorGUILayout.PropertyField(serializedObject.FindProperty(name), true);
            EditorGUILayout.LabelField("River Geometry", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            foreach (var name in new[] { "defaultWidth", "samplingDistance", "surfaceOffset", "autoRebuild", "widthOverrides", "additionalSplineWidths" }) Field(name);
            bool geometryChanged = EditorGUI.EndChangeCheck();
            Field("waterMaterial");
            Field("materialControl");
            EditorGUILayout.HelpBox(river.materialControl == RiverMaterialControl.UseMaterialSettings
                ? "Appearance is controlled by the shared Material asset."
                : "Appearance is controlled by this river's overrides.", MessageType.Info);
            if (river.materialControl == RiverMaterialControl.OverridePerRiver)
                foreach (var name in new[] { "waterColor", "deepWaterColor", "waterOpacity", "surfacePatternScale",
                    "surfacePatternIntensity", "waveNormal", "waveFrequency", "waveStrength",
                    "waveAnimationSpeed", "waveStretch", "smoothness", "specularIntensity",
                    "fresnelStrength", "fresnelPower", "environmentReflectionIntensity",
                    "flowSpeed", "reverseFlow", "uvTiling", "foamColor", "foamIntensity", "foamScale",
                    "enableIntersectionFoam", "foamWidth", "foamAnimationSpeed", "foamSoftness",
                    "enableRiverEdgeFoam", "edgeFoamWidth", "edgeFoamIntensity" }) Field(name);
            Field("showFlowDirectionGizmos");
            if (serializedObject.ApplyModifiedProperties())
            {
                river.ApplyAppearance();
                if (geometryChanged && river.autoRebuild) Queue(river);
            }
            if (GUILayout.Button("Copy Settings from Material"))
            {
                Undo.RecordObject(river, "Copy River Material Settings");
                river.CopySettingsFromMaterial();
            }
            if (GUILayout.Button("Reset Overrides"))
            {
                Undo.RecordObject(river, "Reset River Overrides");
                river.materialControl = RiverMaterialControl.UseMaterialSettings;
                river.ApplyAppearance();
            }
            using var disabled = new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode);
            if (!river.GetComponent<SplineContainer>().Splines.Any(s => s.Count >= 2 && !s.Closed))
                EditorGUILayout.HelpBox("Draw at least two distinct knots on an open spline to generate a river surface.", MessageType.Info);
            if (river.bakedMesh && river.GetComponent<MeshFilter>().sharedMesh != river.bakedMesh)
                EditorGUILayout.HelpBox("The editable mesh differs from the baked asset. Bake a new mesh before building a player.", MessageType.Warning);
            if (GUILayout.Button("Rebuild Mesh")) Preview(river);
            if (GUILayout.Button("Bake Mesh")) Bake(river);
            if (GUILayout.Button("Clear Generated Mesh"))
            {
                Pending.Remove(river);
                Release(river);
                var filter = river.GetComponent<MeshFilter>();
                Undo.RecordObject(filter, "Clear River Mesh");
                filter.sharedMesh = null;
                SceneView.RepaintAll();
            }
            if (GUILayout.Button("Reset Settings"))
            {
                Undo.RecordObject(river, "Reset River Settings");
                river.ResetSettings();
                Queue(river);
            }
        }

        private static void Bake(SplineRiver river)
        {
            string path = EditorUtility.SaveFilePanelInProject("Bake River Mesh", river.name + " Surface",
                "asset", "Choose a dedicated asset for this river.");
            if (string.IsNullOrEmpty(path)) return;
            SaveMesh(river, path);
        }

        private static void SaveMesh(SplineRiver river, string path)
        {
            var filter = river.GetComponent<MeshFilter>();
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            var generated = Generate(river);
            if (!generated) throw new System.InvalidOperationException("Use an open spline with at least two distinct knots and fewer than 8193 samples.");
            Undo.RecordObject(filter, "Bake River Mesh");
            Undo.RecordObject(river, "Bake River Mesh");
            AssetDatabase.CreateAsset(generated, path);
            filter.sharedMesh = generated;
            river.bakedMesh = generated;
            Release(river);
            EditorSceneManager.MarkSceneDirty(river.gameObject.scene);
        }

        [MenuItem("GameObject/Two Tails/Environment/Create Spline River")]
        [MenuItem("GameObject/Two Tails/Environment/Spline River")]
        private static void CreateMenu(MenuCommand command)
        {
            var river = Create(false);
            if (command.context is GameObject parent) Undo.SetTransformParent(river.transform, parent.transform, "Parent Spline River");
            Selection.activeGameObject = river.gameObject;
            Queue(river);
        }

        [MenuItem("Tools/Two Tails/Environment/Create Spline River", false, 10)]
        private static void CreateProductionMenu() => CreateMenu(new MenuCommand(null));

        private static SplineRiver Create(bool demo = true)
        {
            var go = new GameObject("Spline River");
            Undo.RegisterCreatedObjectUndo(go, "Create Spline River");
            var river = Undo.AddComponent<SplineRiver>(go);
            var spline = go.GetComponent<SplineContainer>().Spline;
            spline.Clear();
            if (demo)
            {
                foreach (var point in new[] { new float3(0,0,0), new float3(0,0,8), new float3(5,0,16),
                    new float3(7,-2,25), new float3(7,-3,33), new float3(7,-3,41) })
                    spline.Add(new BezierKnot(point), TangentMode.AutoSmooth);
                river.widthOverrides = new[] { 4f, 5f, 3f, 3f, 5f, 6f };
            }
            river.waveNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Imported/Bitgem/StylisedWater/URP/Textures/waves_n.png");
            river.waterMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!river.waterMaterial)
            {
                river.waterMaterial = new Material(Shader.Find("Two Tails/Stylized Spline River"));
                AssetDatabase.CreateAsset(river.waterMaterial, MaterialPath);
            }
            river.ApplyAppearance();
            return river;
        }

        private static void CreateDemoMenu() => Debug.Log(CreateDemo());

        public static string CreateDemo()
        {
            const string scenePath = "Assets/Scenes/SplineRiverDemo.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath)) return scenePath;
            var original = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var river = Create();
                SaveMesh(river, "Assets/Shaders/Environment/SplineRiverDemoMesh.asset");
                var camera = new GameObject("River Overview").AddComponent<Camera>();
                camera.transform.position = new Vector3(34, 33, -7);
                camera.transform.LookAt(new Vector3(4, -1, 19));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.08f, .12f, .15f);
                camera.orthographic = true;
                camera.orthographicSize = 25;
                if (!EditorSceneManager.SaveScene(scene, scenePath))
                    throw new System.InvalidOperationException("Could not save the river demo.");
                return scenePath;
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private void OnSceneGUI()
        {
            var river = (SplineRiver)target;
            if (!river.showFlowDirectionGizmos) return;
            var spline = river.GetComponent<SplineContainer>().Spline;
            for (int i = 0; i < spline.Count; i++)
            {
                var point = river.transform.TransformPoint((Vector3)spline[i].Position);
                if (i == 0 || i == spline.Count - 1)
                    Handles.Label(point, (i == 0) != river.reverseFlow ? "Upstream" : "Downstream");
                if (spline.Count < 2) continue;
                bool last = i == spline.Count - 1;
                var next = river.transform.TransformPoint((Vector3)spline[last ? i-1 : i+1].Position);
                var direction = last ? point - next : next - point;
                if (!last)
                {
                var curve = spline.GetCurve(i);
                var previous = point;
                for (int k = 1; k <= 16; k++)
                {
                    var sample = river.transform.TransformPoint((Vector3)CurveUtility.EvaluatePosition(curve, k / 16f));
                    Handles.DrawLine(previous, sample);
                    previous = sample;
                }
                var middle = river.transform.TransformPoint((Vector3)CurveUtility.EvaluatePosition(curve, .5f));
                if (direction.sqrMagnitude > .0001f)
                    Handles.ArrowHandleCap(0, middle, Quaternion.LookRotation(river.reverseFlow ? -direction : direction),
                        HandleUtility.GetHandleSize(middle) * .4f, EventType.Repaint);
                }
                var side = Vector3.Cross(Vector3.up, direction.normalized).normalized;
                if (side == Vector3.zero) continue;
                var handle = point + side * river.Width(i) * .5f;
                Handles.DrawLine(point - side * river.Width(i) * .5f, handle);
                EditorGUI.BeginChangeCheck();
                var moved = Handles.Slider(handle, side);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(river, "Set River Width");
                    if (river.widthOverrides.Length <= i) System.Array.Resize(ref river.widthOverrides, spline.Count);
                    river.widthOverrides[i] = Mathf.Max(.1f, Vector3.Dot(moved - point, side) * 2);
                    if (river.autoRebuild) Queue(river);
                }
            }
        }
    }
}
