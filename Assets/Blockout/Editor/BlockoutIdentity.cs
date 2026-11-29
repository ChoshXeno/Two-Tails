using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwoTails.Blockout
{
    [InitializeOnLoad]
    internal static class BlockoutIdentity
    {
        private static readonly Dictionary<string, BlockoutMarker> Owners = new();

        static BlockoutIdentity()
        {
            EditorApplication.hierarchyChanged += Reconcile;
            EditorSceneManager.sceneSaving += (scene, _) => Reconcile();
        }

        internal static string SceneId(Scene scene)
        {
            var binding = Binding(scene);
            return binding != null ? binding.sceneId : AssetDatabase.AssetPathToGUID(scene.path);
        }

        private static BlockoutProfileBinding Binding(Scene scene) => scene.GetRootGameObjects()
            .Select(root => root.GetComponent<BlockoutProfileBinding>()).FirstOrDefault(item => item != null);

        internal static void Assign(BlockoutMarker marker, bool duplicate)
        {
            var scene = marker.gameObject.scene;
            var binding = Binding(scene);
            if (binding == null)
            {
                var root = new GameObject("Blockout Profile") { tag = "EditorOnly" };
                SceneManager.MoveGameObjectToScene(root, scene);
                binding = root.AddComponent<BlockoutProfileBinding>();
            }
            if (string.IsNullOrEmpty(binding.sceneId)) binding.sceneId = Guid.NewGuid().ToString("N");
            int type = (int)marker.markerType;
            if (binding.highWater.Length <= type) Array.Resize(ref binding.highWater, type + 1);
            foreach (var existing in BlockoutWindow.Markers(scene))
                if (existing.sceneId == binding.sceneId && existing.numberedType == marker.markerType)
                    binding.highWater[type] = Mathf.Max(binding.highWater[type], existing.sequenceNumber);
            marker.sequenceNumber = ++binding.highWater[type];
            marker.sceneId = binding.sceneId;
            marker.numberedType = marker.markerType;
            if (duplicate || string.IsNullOrWhiteSpace(marker.markerId)) marker.markerId = Guid.NewGuid().ToString("N");
            Owners[marker.markerId] = marker;
            if (!BlockoutMarker.IsSolid(marker.markerType)) marker.gameObject.name = marker.DisplayName;
            EditorUtility.SetDirty(binding);
            EditorUtility.SetDirty(marker);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        internal static void Reconcile()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Where(scene => scene.isLoaded && !EditorSceneManager.IsPreviewScene(scene)).ToArray();
            ReconcileScenes(scenes);
        }

        internal static void ReconcileScenes(Scene[] scenes)
        {
            foreach (var entry in Owners.Where(pair => pair.Value == null).ToArray()) Owners.Remove(entry.Key);
            var usedSceneIds = new HashSet<string>();
            foreach (var scene in scenes)
            {
                var binding = Binding(scene);
                if (binding == null || string.IsNullOrEmpty(binding.sceneId)) continue;
                if (usedSceneIds.Add(binding.sceneId)) continue;
                binding.sceneId = Guid.NewGuid().ToString("N");
                usedSceneIds.Add(binding.sceneId);
                EditorUtility.SetDirty(binding);
                EditorSceneManager.MarkSceneDirty(scene);
            }
            foreach (var scene in scenes)
                foreach (var marker in BlockoutWindow.Markers(scene))
                {
                    bool duplicate = !string.IsNullOrEmpty(marker.markerId) &&
                        Owners.TryGetValue(marker.markerId, out var owner) && owner != marker;
                    if (duplicate || marker.sequenceNumber < 1 || marker.sceneId != SceneId(scene) ||
                        marker.numberedType != marker.markerType)
                        Assign(marker, duplicate);
                    else Owners[marker.markerId] = marker;
                }
        }
    }
}
