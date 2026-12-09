using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwoTails.Blockout
{
    internal static class BlockoutBlueprint
    {
        [Serializable] private sealed class Blueprint
        {
            public int blueprintSchemaVersion = 2;
            public string sceneId, sceneDisplayName;
            public string scene, sceneGuid, levelProfileId, levelProfileVersion, levelPreset;
            public string designHandoffReference, designHandoffVersion, confirmedGameplayConstraints;
            public string additionalDesignNotes, unresolvedSettings;
            public string precedence = "Explicit local semantic overrides, then profile defaults, then permitted cosmetic inference. Confirmed gameplay constraints always apply.";
            public string environmentInferenceRules = "Keep exclusions, routes, puzzle working areas, landings and camera clearance open. Preserve locked geometry and prevent collision, visibility and traversal changes from decoration. Never infer hazards, checkpoints, climbability, puzzle conditions or gameplay darkness from missing markers. Report assumptions and conflicts.";
            public bool allowCosmeticEnvironmentInference;
            public LevelBlockoutProfile.EnvironmentDefaults defaultEnvironmentSettings;
            public Item[] markers;
            public string[] explicitLocalOverrideMarkerIds, lockedGeometryMarkerIds, validation;
        }

        [Serializable] private sealed class Item
        {
            public string id, type, category, name, hierarchyPath, parentPath, parentMarkerId, designNotes;
            public string sceneId, sceneDisplayName, displayName, persistentGuid, qualifiedMarkerId;
            public int sequenceNumber;
            public string geometryType, surfaceType, shapeConstraint, conversionPreference;
            public string[] relatedGameplayMarkerIds;
            public Vector3 position, size, worldScale;
            public Matrix4x4 localToWorld;
            public Quaternion rotation;
            public string visualShape;
            public Color visualColor;
            public float visualOpacity;
            public bool lockedGeometry, vegetationExclusion;
            public float vegetationDensity;
            public string playerRole, boundaryType, puzzleId, puzzleStartId, puzzleTargetId, puzzleResetId, assetCategory;
            public string replacementReference, replacementAssetPath, replacementAssetGuid, environmentOverride;
            public string xrayTargetPath;
            public int routeOrder;
            public string[] nextMarkerIds;
            public MeshInfo[] meshes;
        }

        [Serializable] private sealed class MeshInfo
        {
            public string objectPath, meshName, assetPath, assetGuid;
            public long localFileId;
            public Bounds localBounds, worldBounds;
            public Matrix4x4 localToWorld;
            public Vector3[] vertices;
            public Vector2[] worldFootprintXZ;
            public float elevationMin, elevationMax;
            public Submesh[] submeshes;
        }

        [Serializable] private sealed class Submesh
        {
            public string topology;
            public int[] indices;
        }

        private static string PathOf(Transform item) => item == null ? "" :
            (item.parent == null ? "" : PathOf(item.parent) + "/") + item.name + "[" + item.GetSiblingIndex() + "]";

        internal static string Export(Scene scene)
        {
            var markers = BlockoutWindow.Markers(scene);
            var profile = BlockoutWindow.Profile(scene);
            return JsonUtility.ToJson(new Blueprint
            {
                scene = scene.path,
                sceneId = BlockoutIdentity.SceneId(scene),
                sceneDisplayName = scene.name,
                sceneGuid = AssetDatabase.AssetPathToGUID(scene.path),
                levelProfileId = profile != null ? profile.profileId : "",
                levelProfileVersion = profile != null ? profile.version : "",
                levelPreset = profile != null ? profile.level.ToString() : "TBD",
                designHandoffReference = profile != null ? profile.handoffSource : "",
                designHandoffVersion = profile != null ? profile.handoffVersion : "",
                confirmedGameplayConstraints = profile != null ? profile.confirmedGameplayConstraints : "",
                additionalDesignNotes = profile != null ? profile.additionalDesignNotes : "",
                unresolvedSettings = profile != null ? profile.unresolvedSettings : "No Level Profile assigned.",
                allowCosmeticEnvironmentInference = profile != null && profile.allowCosmeticEnvironmentInference,
                defaultEnvironmentSettings = profile != null ? profile.defaults : new LevelBlockoutProfile.EnvironmentDefaults(),
                markers = markers.Select(BuildItem).ToArray(),
                explicitLocalOverrideMarkerIds = markers.Where(m => BlockoutMarker.IsEnvironment(m.markerType)).Select(m => m.markerId).ToArray(),
                lockedGeometryMarkerIds = markers.Where(m => BlockoutMarker.IsSolid(m.markerType) &&
                    (m.lockedGeometry || m.shapeConstraint == ShapeConstraint.Locked)).Select(m => m.markerId).ToArray(),
                validation = Validate(scene).ToArray()
            }, true);
        }

        private static Item BuildItem(BlockoutMarker marker)
        {
            var transform = marker.transform;
            var parent = transform.parent;
            var parentMarker = parent != null ? parent.GetComponentInParent<BlockoutMarker>(true) : null;
            BlockoutVisuals.Appearance(marker, out var color, out float opacity, out var shape);
            var replacementPath = AssetDatabase.GetAssetPath(marker.replacementReference);
            return new Item
            {
                id = marker.markerId, type = marker.markerType.ToString(), category = BlockoutVisuals.Category(marker.markerType),
                sceneId = marker.sceneId, sceneDisplayName = marker.gameObject.scene.name,
                displayName = marker.DisplayName, persistentGuid = marker.markerId,
                qualifiedMarkerId = marker.QualifiedId, sequenceNumber = marker.sequenceNumber,
                geometryType = marker.geometryType.ToString(), surfaceType = marker.surfaceType.ToString(),
                shapeConstraint = (marker.lockedGeometry ? ShapeConstraint.Locked : marker.shapeConstraint).ToString(),
                conversionPreference = marker.conversionPreference.ToString(),
                relatedGameplayMarkerIds = marker.relatedGameplayMarkers.Where(item => item != null).Select(item => item.markerId).ToArray(),
                name = marker.name, hierarchyPath = PathOf(transform), parentPath = PathOf(parent),
                parentMarkerId = parentMarker != null ? parentMarker.markerId : "",
                designNotes = marker.designNotes, position = transform.position, rotation = transform.rotation,
                size = Vector3.Scale(marker.size, transform.lossyScale), worldScale = transform.lossyScale,
                localToWorld = transform.localToWorldMatrix, visualShape = shape.ToString(),
                visualColor = color, visualOpacity = opacity, lockedGeometry = marker.lockedGeometry || marker.shapeConstraint == ShapeConstraint.Locked,
                vegetationDensity = marker.vegetationDensity, vegetationExclusion = marker.markerType == MarkerType.VegetationExclusion,
                playerRole = marker.playerRole, routeOrder = marker.routeOrder, nextMarkerIds = marker.nextMarkerIds,
                boundaryType = marker.boundaryType, puzzleId = marker.puzzleId,
                puzzleStartId = marker.puzzleStart != null ? marker.puzzleStart.markerId : "",
                puzzleTargetId = marker.puzzleTarget != null ? marker.puzzleTarget.markerId : "",
                puzzleResetId = marker.puzzleReset != null ? marker.puzzleReset.markerId : "",
                assetCategory = marker.assetCategory, replacementReference = marker.replacementReference != null ? marker.replacementReference.name : "",
                replacementAssetPath = replacementPath, replacementAssetGuid = AssetDatabase.AssetPathToGUID(replacementPath),
                environmentOverride = marker.localEnvironmentOverride,
                xrayTargetPath = marker.markerType == MarkerType.XRay ? PathOf(marker.xrayTarget) : "",
                meshes = marker.GetComponentsInChildren<MeshFilter>(true)
                    .Where(filter => filter.sharedMesh != null && filter.GetComponentInParent<BlockoutMarker>(true) == marker)
                    .Select(CaptureMesh).ToArray()
            };
        }

        private static MeshInfo CaptureMesh(MeshFilter filter)
        {
            Mesh mesh = filter.sharedMesh;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long fileId);
            using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            var snapshot = data[0];
            using var vertices = new NativeArray<Vector3>(snapshot.vertexCount, Allocator.Temp);
            snapshot.GetVertices(vertices);
            var result = new MeshInfo
            {
                objectPath = PathOf(filter.transform), meshName = mesh.name, assetPath = AssetDatabase.GetAssetPath(mesh),
                assetGuid = guid, localFileId = fileId, localBounds = mesh.bounds,
                worldBounds = filter.TryGetComponent<Renderer>(out var renderer) ? renderer.bounds : TransformBounds(mesh.bounds, filter.transform.localToWorldMatrix),
                localToWorld = filter.transform.localToWorldMatrix,
                vertices = vertices.ToArray(), submeshes = new Submesh[snapshot.subMeshCount]
            };
            result.worldFootprintXZ = result.vertices.Select(vertex =>
            {
                var world = result.localToWorld.MultiplyPoint3x4(vertex);
                return new Vector2(world.x, world.z);
            }).ToArray();
            result.elevationMin = result.worldBounds.min.y;
            result.elevationMax = result.worldBounds.max.y;
            for (int i = 0; i < result.submeshes.Length; i++)
            {
                var submesh = snapshot.GetSubMesh(i);
                using var indices = new NativeArray<int>(submesh.indexCount, Allocator.Temp);
                snapshot.GetIndices(indices, i, true);
                result.submeshes[i] = new Submesh { topology = submesh.topology.ToString(), indices = indices.ToArray() };
            }
            return result;
        }

        private static Bounds TransformBounds(Bounds bounds, Matrix4x4 matrix)
        {
            var center = matrix.MultiplyPoint3x4(bounds.center);
            var result = new Bounds(center, Vector3.zero);
            for (int i = 0; i < 8; i++)
                result.Encapsulate(matrix.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
            return result;
        }

        internal static IEnumerable<string> Validate(Scene scene)
        {
            var markers = BlockoutWindow.Markers(scene);
            if (BlockoutWindow.Profile(scene) == null) yield return "Warning: No Level Profile assigned.";
            var ids = markers.GroupBy(marker => marker.markerId ?? "").ToDictionary(group => group.Key, group => group.Count());
            var qualified = markers.GroupBy(marker => marker.QualifiedId).ToDictionary(group => group.Key, group => group.Count());
            foreach (var marker in markers)
            {
                string label = marker.name + " (" + marker.markerId + ")";
                if (marker.sequenceNumber < 1 || marker.sceneId != BlockoutIdentity.SceneId(scene) ||
                    qualified[marker.QualifiedId] > 1)
                    yield return "Error: Missing or duplicate qualified marker ID on " + label;
                if (BlockoutMarker.IsSolid(marker.markerType) &&
                    marker.relatedGameplayMarkers.Any(item => item == null || item.gameObject.scene != scene || item == marker))
                    yield return "Error: Invalid related gameplay marker on " + label;
                if (string.IsNullOrWhiteSpace(marker.markerId) || ids[marker.markerId ?? ""] != 1)
                    yield return "Error: Missing or duplicate ID on " + label;
                if (string.IsNullOrWhiteSpace(marker.name)) yield return "Error: Missing marker name on " + label;
                if (marker.size.x <= 0 || marker.size.y <= 0 || marker.size.z <= 0)
                    yield return "Error: Non-positive dimensions on " + label;
                if (!BlockoutMarker.IsSolid(marker.markerType) &&
                    (!marker.CompareTag("EditorOnly") || marker.GetComponentsInChildren<Collider>(true).Length != 0))
                    yield return "Error: Non-solid marker must be EditorOnly and collider-free: " + label;
                if (marker.markerType == MarkerType.XRay && marker.xrayTarget != null &&
                    marker.xrayTarget.gameObject.scene != scene)
                    yield return "Error: X-Ray target must be in this scene: " + label;
                if (BlockoutMarker.IsPuzzle(marker.markerType))
                {
                    if (string.IsNullOrWhiteSpace(marker.designNotes)) yield return "Warning: Missing puzzle notes on " + label;
                    if (string.IsNullOrWhiteSpace(marker.puzzleId)) yield return "Warning: Missing puzzle ID on " + label;
                    foreach (var field in new[] { "puzzleStart", "puzzleTarget", "puzzleReset" })
                    {
                        var property = new SerializedObject(marker).FindProperty(field);
                        var reference = property.objectReferenceValue as BlockoutMarker;
                        if ((reference == null && !property.objectReferenceEntityIdValue.Equals(default(EntityId))) ||
                            (reference != null && (reference.gameObject.scene != scene || reference == marker)))
                            yield return "Error: Invalid " + field + " on " + label;
                    }
                }
                if (BlockoutMarker.IsRoute(marker.markerType))
                {
                    var next = marker.nextMarkerIds ?? Array.Empty<string>();
                    foreach (var id in next)
                        if (string.IsNullOrWhiteSpace(id) || id == marker.markerId || !ids.TryGetValue(id, out int count) ||
                            count != 1 || !markers.Any(m => m.markerId == id && BlockoutMarker.IsRoute(m.markerType)))
                            yield return "Error: Invalid route link from " + label + " to " + id;
                    if (marker.markerType != MarkerType.Respawn && next.Length == 0 &&
                        markers.Any(other => other != marker && BlockoutMarker.IsRoute(other.markerType) &&
                            other.playerRole == marker.playerRole && other.routeOrder > marker.routeOrder))
                        yield return "Warning: Route ends before a later marker for the same role: " + label;
                }
            }

            for (int i = 0; i < markers.Length; i++)
                for (int j = i + 1; j < markers.Length; j++)
                {
                    var a = markers[i];
                    var b = markers[j];
                    var types = (a.markerType, b.markerType);
                    bool conflict = types is (MarkerType.LightZone, MarkerType.DarkZone) or (MarkerType.DarkZone, MarkerType.LightZone) ||
                        (a.markerType == MarkerType.DeathZone && BlockoutMarker.IsRoute(b.markerType)) ||
                        (b.markerType == MarkerType.DeathZone && BlockoutMarker.IsRoute(a.markerType)) ||
                        types is (MarkerType.VegetationZone, MarkerType.CameraClearance) or (MarkerType.CameraClearance, MarkerType.VegetationZone);
                    if (conflict && TransformBounds(new Bounds(Vector3.zero, a.size), a.transform.localToWorldMatrix)
                        .Intersects(TransformBounds(new Bounds(Vector3.zero, b.size), b.transform.localToWorldMatrix)))
                        yield return "Warning: Possible bounds overlap requiring review: " + a.name + " / " + b.name;
                }
        }
    }
}
