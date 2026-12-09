#if UNITY_EDITOR
using UnityEngine;

namespace TwoTails.Blockout
{
    public enum MarkerType
    {
        Geometry, RouteCheckpoint, Spawn, Respawn, PuzzleZone, PuzzlePlaceholder,
        VegetationZone, VegetationExclusion, Boundary, WaterZone, LightZone, DarkZone,
        VfxZone, CameraClearance, ClimbableSurface, DeathZone, EventTrigger, Collectible,
        [InspectorName("X-Ray")] XRay
    }

    public enum MarkerShape { Box, Sphere, Cylinder, Plane, Arrow, Flag, Capsule, CustomMesh }
    public enum GeometryKind { Terrain, Platform, Slope, Cliff, Cave, Wall, Background, Structure, Custom }
    public enum GeometrySurface { Walkable, NonWalkable, Decorative, Climbable, Hazard }
    public enum ShapeConstraint { PreserveSurface, Locked, Flexible }
    public enum ConversionPreference { AutoHybrid, UnityTerrain, CustomMesh, ModularMeshReplacement, PreserveOriginal }

    [DisallowMultipleComponent]
    public sealed class BlockoutMarker : MonoBehaviour
    {
        public string markerId = System.Guid.NewGuid().ToString("N");
        public string sceneId;
        public int sequenceNumber;
        public MarkerType numberedType;
        public string DisplayName => $"{(markerType == MarkerType.XRay ? "X-Ray" : markerType.ToString())} {sequenceNumber}";
        public string QualifiedId => $"{sceneId}/{markerType}/{sequenceNumber}";
        public GeometryKind geometryType = GeometryKind.Custom;
        public GeometrySurface surfaceType;
        public ShapeConstraint shapeConstraint;
        public ConversionPreference conversionPreference;
        public BlockoutMarker[] relatedGameplayMarkers = System.Array.Empty<BlockoutMarker>();
        public MarkerType markerType;
        [TextArea] public string designNotes;
        public bool lockedGeometry;
        public string playerRole;
        public int routeOrder;
        public string[] nextMarkerIds = System.Array.Empty<string>();
        public string assetCategory;
        public Object replacementReference;
        public Transform xrayTarget;
        [Range(0, 1)] public float vegetationDensity = .5f;
        public string boundaryType;
        public string puzzleId;
        public BlockoutMarker puzzleStart, puzzleTarget, puzzleReset;
        public string localEnvironmentOverride;
        public bool customVisual;
        public Color color = Color.white;
        [Range(0, 1)] public float opacity = 1;
        public MarkerShape shape;
        public Vector3 size = Vector3.one;
        public LevelBlockoutProfile profile;

        public static bool IsSolid(MarkerType type) =>
            type == MarkerType.Geometry || type == MarkerType.PuzzlePlaceholder;
        public static bool IsRoute(MarkerType type) =>
            type == MarkerType.RouteCheckpoint || type == MarkerType.Spawn || type == MarkerType.Respawn;
        public static bool IsPuzzle(MarkerType type) =>
            type == MarkerType.PuzzleZone || type == MarkerType.PuzzlePlaceholder;
        public static bool IsEnvironment(MarkerType type) =>
            type == MarkerType.VegetationZone || type == MarkerType.VegetationExclusion ||
            type == MarkerType.Boundary || type == MarkerType.WaterZone || type == MarkerType.LightZone ||
            type == MarkerType.DarkZone || type == MarkerType.VfxZone;
    }
}
#endif
