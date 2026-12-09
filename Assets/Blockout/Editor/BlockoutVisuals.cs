using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TwoTails.Blockout.MarkerType;

namespace TwoTails.Blockout
{
    [InitializeOnLoad]
    internal static class BlockoutVisuals
    {
        private const string ShowLabelsPreference = "TwoTails.Blockout.ShowMarkerLabels";
        internal static readonly string[] Categories =
            { "Geometry", "Routes", "Puzzles", "Vegetation", "Environment", "Clearance and Hazards", "Events" };

        static BlockoutVisuals() => SceneView.duringSceneGui += Draw;

        internal static string Category(MarkerType type) => type switch
        {
            Geometry => "Geometry",
            RouteCheckpoint or Spawn or Respawn => "Routes",
            PuzzleZone or PuzzlePlaceholder => "Puzzles",
            VegetationZone or VegetationExclusion => "Vegetation",
            CameraClearance or ClimbableSurface or DeathZone => "Clearance and Hazards",
            EventTrigger or Collectible or XRay => "Events",
            _ => "Environment"
        };

        internal static bool Visible(string category) => SessionState.GetBool("TwoTails.Blockout." + category, true);
        internal static void SetVisible(string category, bool value)
        {
            SessionState.SetBool("TwoTails.Blockout." + category, value);
            SceneView.RepaintAll();
        }

        /// <summary>
        /// Controls only the editor label pass. Marker geometry, handles and metadata remain unchanged.
        /// EditorPrefs is used intentionally so the choice survives Unity restarts.
        /// </summary>
        internal static bool ShowMarkerLabels
        {
            get => EditorPrefs.GetBool(ShowLabelsPreference, true);
            set
            {
                EditorPrefs.SetBool(ShowLabelsPreference, value);
                SceneView.RepaintAll();
            }
        }

        internal static void Defaults(MarkerType type, out Color color, out float opacity, out MarkerShape shape, out Vector3 size)
        {
            (color, opacity, shape) = type switch
            {
                Geometry => (Color.gray, 1f, MarkerShape.Box),
                RouteCheckpoint => (Color.red, 1f, MarkerShape.Box),
                Spawn => (Color.red, 1f, MarkerShape.Arrow),
                Respawn => (Color.red, 1f, MarkerShape.Flag),
                PuzzleZone => (Color.yellow, .25f, MarkerShape.Box),
                PuzzlePlaceholder => (Color.yellow, 1f, MarkerShape.Box),
                VegetationZone => (Color.green, .25f, MarkerShape.Box),
                VegetationExclusion => (Color.green, 0f, MarkerShape.Box),
                Boundary => (new Color(1,.5f,0), .30f, MarkerShape.Box),
                WaterZone => (new Color(.1f,.45f,1), .35f, MarkerShape.Box),
                VfxZone => (new Color(.65f,.2f,1), .25f, MarkerShape.Box),
                LightZone => (Color.cyan, .25f, MarkerShape.Sphere),
                DarkZone => (new Color(.25f,.07f,.4f), .40f, MarkerShape.Box),
                DeathZone => (Color.red, .30f, MarkerShape.Box),
                CameraClearance => (Color.white, 0f, MarkerShape.Box),
                ClimbableSurface => (new Color(.65f,1,0), .65f, MarkerShape.Plane),
                EventTrigger => (new Color(1,.35f,.7f), .25f, MarkerShape.Box),
                XRay => (new Color(1,.76f,.27f), 0f, MarkerShape.Sphere),
                _ => (new Color(1,.72f,.1f), 1f, MarkerShape.Sphere)
            };
            size = type == RouteCheckpoint || type == Collectible || type == XRay ? Vector3.one * .4f :
                BlockoutMarker.IsSolid(type) ? Vector3.one : shape == MarkerShape.Plane ?
                new Vector3(3, 2, .05f) : BlockoutMarker.IsRoute(type) ? Vector3.one : new Vector3(4, 2, 4);
        }

        internal static void Appearance(BlockoutMarker marker, out Color color, out float opacity, out MarkerShape shape)
        {
            Defaults(marker.markerType, out color, out opacity, out shape, out _);
            if (!marker.customVisual) return;
            color = marker.color;
            opacity = marker.opacity;
            shape = marker.shape;
        }

        private static void Draw(SceneView view)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Event.current.type != EventType.Repaint) return;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;
            var previousDepth = Handles.zTest;
            Handles.zTest = CompareFunction.LessEqual;
            foreach (var marker in BlockoutWindow.Markers(scene))
            {
                if (!Visible(Category(marker.markerType)) || SceneVisibilityManager.instance.IsHidden(marker.gameObject)) continue;
                var t = marker.transform;
                var size = marker.size;
                Appearance(marker, out Color color, out float opacity, out MarkerShape shape);
                using (new Handles.DrawingScope(color, t.localToWorldMatrix * Matrix4x4.Scale(size)))
                {
                    Color fill = color;
                    fill.a = opacity;
                    switch (shape)
                    {
                        case MarkerShape.Sphere:
                            if (fill.a > 0) { Handles.color = fill; Handles.SphereHandleCap(0, Vector3.zero, Quaternion.identity, 1, EventType.Repaint); }
                            Handles.color = marker.color;
                            Handles.DrawWireDisc(Vector3.zero, Vector3.up, .5f);
                            Handles.DrawWireDisc(Vector3.zero, Vector3.right, .5f);
                            Handles.DrawWireDisc(Vector3.zero, Vector3.forward, .5f);
                            break;
                        case MarkerShape.Arrow:
                            Handles.ArrowHandleCap(0, Vector3.zero, Quaternion.identity, 1, EventType.Repaint);
                            break;
                        case MarkerShape.Flag:
                            Handles.DrawLine(Vector3.zero, Vector3.up);
                            Handles.DrawAAConvexPolygon(Vector3.up, new Vector3(.5f,.8f,0), Vector3.up*.6f);
                            break;
                        case MarkerShape.Plane:
                            Handles.DrawSolidRectangleWithOutline(new[] { new Vector3(-.5f,-.5f), new Vector3(.5f,-.5f), new Vector3(.5f,.5f), new Vector3(-.5f,.5f) }, fill, marker.color);
                            break;
                        case MarkerShape.Cylinder:
                        case MarkerShape.Capsule:
                            if (fill.a > 0)
                            {
                                Handles.color = fill;
                                if (marker.shape == MarkerShape.Cylinder)
                                    Handles.CylinderHandleCap(0, Vector3.zero, Quaternion.Euler(90,0,0), 1, EventType.Repaint);
                                else Handles.SphereHandleCap(0, Vector3.zero, Quaternion.identity, 1, EventType.Repaint);
                            }
                            Handles.color = marker.color;
                            Handles.DrawWireDisc(Vector3.up*.5f, Vector3.up, .5f);
                            Handles.DrawWireDisc(Vector3.down*.5f, Vector3.up, .5f);
                            break;
                        default:
                            if (marker.shape != MarkerShape.CustomMesh) FillBox(fill);
                            Handles.DrawWireCube(Vector3.zero, Vector3.one);
                            break;
                    }
                }
                using (new Handles.DrawingScope(marker.color))
                {
                    Handles.ArrowHandleCap(0, t.position, t.rotation, HandleUtility.GetHandleSize(t.position)*.25f, EventType.Repaint);
                    if (ShowMarkerLabels)
                        Handles.Label(t.position + Vector3.up * .25f, marker.DisplayName + "\n" + marker.QualifiedId);
                }
            }
            Handles.zTest = previousDepth;
        }

        private static void FillBox(Color fill)
        {
            if (fill.a <= 0) return;
            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 n = axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;
                Vector3 a = axis == 0 ? Vector3.up : Vector3.right;
                Vector3 b = Vector3.Cross(n, a);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 c = n * side * .5f;
                    Handles.DrawSolidRectangleWithOutline(new[] { c+(-a-b)*.5f, c+(a-b)*.5f, c+(a+b)*.5f, c+(-a+b)*.5f }, fill, Color.clear);
                }
            }
        }
    }

    [CustomEditor(typeof(BlockoutMarker))]
    internal sealed class BlockoutMarkerInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            void Field(string name) => EditorGUILayout.PropertyField(serializedObject.FindProperty(name), true);
            var marker = (BlockoutMarker)target;
            EditorGUILayout.LabelField("Display Name", marker.DisplayName);
            EditorGUILayout.LabelField("Scene", marker.gameObject.scene.name);
            EditorGUILayout.SelectableLabel(marker.QualifiedId, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            EditorGUILayout.SelectableLabel(marker.markerId, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            var typeField = serializedObject.FindProperty("markerType");
            var oldType = (MarkerType)typeField.enumValueIndex;
            var newType = (MarkerType)EditorGUILayout.EnumPopup("Marker Type", oldType);
            if (BlockoutMarker.IsSolid(oldType) == BlockoutMarker.IsSolid(newType))
                typeField.enumValueIndex = (int)newType;
            else EditorGUILayout.HelpBox("Create a separate marker to switch between geometry and non-solid annotations.", MessageType.Warning);
            Field("designNotes");
            var type = (MarkerType)serializedObject.FindProperty("markerType").enumValueIndex;
            if (BlockoutMarker.IsSolid(type))
            {
                if (marker.lockedGeometry) Field("lockedGeometry");
                Field("geometryType");
                Field("surfaceType");
                Field("shapeConstraint");
                Field("conversionPreference");
                Field("relatedGameplayMarkers");
                Field("assetCategory");
                Field("replacementReference");
            }
            if (BlockoutMarker.IsRoute(type))
            {
                Field("playerRole");
                Field("routeOrder");
                Field("nextMarkerIds");
            }
            if (BlockoutMarker.IsPuzzle(type))
            {
                Field("puzzleId");
                Field("puzzleStart");
                Field("puzzleTarget");
                Field("puzzleReset");
            }
            if (type == VegetationZone) Field("vegetationDensity");
            if (type == VegetationExclusion) EditorGUILayout.HelpBox("This volume excludes decorative vegetation.", MessageType.Info);
            if (type == Boundary) Field("boundaryType");
            if (type == XRay) Field("xrayTarget");
            if (BlockoutMarker.IsEnvironment(type)) Field("localEnvironmentOverride");
            Field("size");
            Field("customVisual");
            if (serializedObject.FindProperty("customVisual").boolValue)
            {
                Field("shape");
                Field("color");
                Field("opacity");
            }
            if (serializedObject.ApplyModifiedProperties())
            {
                BlockoutIdentity.Reconcile();
                SceneView.RepaintAll();
            }
        }
    }
}
