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
                    if (river.autoRebuild && river.GetComponent<SplineContainer>().Spline == spline) Queue(river);
            };
            EditorApplication.update += UpdatePreviews;
            AssemblyReloadEvents.beforeAssemblyReload += ReleasePreviews;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode) ReleasePreviews();
                if (state == PlayModeStateChange.EnteredEditMode) QueueLoaded();
            };
            EditorSceneManager.sceneOpened += (_, _) => QueueLoaded();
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
            if (Previews.Remove(river, out var mesh)) DestroyImmediate(mesh);
        }

        private static void ReleasePreviews()
        {
            foreach (var river in Previews.Keys.ToArray()) Release(river);
            Pending.Clear();
        }

        // Draw a transient preview independently of the serialized MeshFilter asset.
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawPreview(SplineRiver river, GizmoType flags)
        {
            if (Application.isPlaying || !Previews.TryGetValue(river, out var mesh) || !mesh) return;
            if (river.GetComponent<MeshFilter>().sharedMesh) return;
            if (river.waterMaterial && river.waterMaterial.SetPass(0))
                Graphics.DrawMeshNow(mesh, river.transform.localToWorldMatrix);
        }

        private static void Preview(SplineRiver river)
        {
            Release(river);
            var mesh = Generate(river);
            if (mesh)
            {
                mesh.hideFlags = HideFlags.HideAndDontSave;
                Previews.Add(river, mesh);
            }
            river.ApplyAppearance();
            SceneView.RepaintAll();
        }

        public static Mesh Generate(SplineRiver river)
        {
            var spline = river.GetComponent<SplineContainer>().Spline;
            if (spline.Count < 2 || spline.Closed) return null;
            var centers = new List<Vector3>();
            var widths = new List<float>();
            var frame = river.transform;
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
                    widths.Add(Mathf.SmoothStep(river.Width(curve), river.Width(curve + 1), t));
                    if (centers.Count > 8192) return null;
                }
            }
            int count = centers.Count;
            if (count < 2) return null;
            var vertices = new Vector3[count * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(count - 1) * 6];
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
                vertices[2*i] = frame.InverseTransformPoint(center - side * half);
                vertices[2*i+1] = frame.InverseTransformPoint(center + side * half);
                uv[2*i] = new Vector2(0, distance);
                uv[2*i+1] = new Vector2(1, distance);
                if (i == count - 1) continue;
                int v = 2*i, j = 6*i;
                triangles[j] = v; triangles[j+1] = v+2; triangles[j+2] = v+1;
                triangles[j+3] = v+1; triangles[j+4] = v+2; triangles[j+5] = v+3;
            }
            var mesh = new Mesh { name = river.name + " Surface", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public override void OnInspectorGUI()
        {
            var river = (SplineRiver)target;
            if (DrawDefaultInspector())
            {
                river.ApplyAppearance();
                if (river.autoRebuild) Queue(river);
            }
            using var disabled = new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode);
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
            var existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing && existing != filter.sharedMesh)
                throw new System.InvalidOperationException("Choose an unused path or this river's assigned mesh.");
            var generated = Generate(river);
            if (!generated) throw new System.InvalidOperationException("Use an open spline with at least two distinct knots and fewer than 8193 samples.");
            Undo.RecordObject(filter, "Bake River Mesh");
            if (existing is Mesh mesh)
            {
                Undo.RecordObject(mesh, "Update River Mesh");
                EditorUtility.CopySerialized(generated, mesh);
                DestroyImmediate(generated);
                EditorUtility.SetDirty(mesh);
                filter.sharedMesh = mesh;
            }
            else
            {
                AssetDatabase.CreateAsset(generated, path);
                filter.sharedMesh = generated;
            }
            EditorSceneManager.MarkSceneDirty(river.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("GameObject/Two Tails/Environment/Spline River")]
        private static void CreateMenu(MenuCommand command)
        {
            var river = Create();
            GameObjectUtility.SetParentAndAlign(river.gameObject, command.context as GameObject);
            Selection.activeGameObject = river.gameObject;
            Queue(river);
        }

        private static SplineRiver Create()
        {
            var go = new GameObject("Spline River");
            Undo.RegisterCreatedObjectUndo(go, "Create Spline River");
            var river = Undo.AddComponent<SplineRiver>(go);
            var spline = go.GetComponent<SplineContainer>().Spline;
            spline.Clear();
            foreach (var point in new[] { new float3(0,0,0), new float3(0,0,8), new float3(5,0,16),
                new float3(7,-2,25), new float3(7,-3,33), new float3(7,-3,41) })
                spline.Add(new BezierKnot(point), TangentMode.AutoSmooth);
            river.widthOverrides = new[] { 4f, 5f, 3f, 3f, 5f, 6f };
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

        [MenuItem("Tools/Two Tails/Create Spline River Demo")]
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
