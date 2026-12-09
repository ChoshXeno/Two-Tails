using System;
using System.Collections.Generic;
using System.Linq;
using TwoTails.Blockout;
using TwoTails.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwoTails.Level1
{
    internal static class BindLevel1Story
    {
        private static readonly string[] Dialogues =
        {
            "E02_01_JourneyStart", "E02_02_RavineApproach", "E03_01_RavineCleared",
            "E03_02_RiverApproach", "E03_03_RiverBank", "E03_04_FirstStoneSwap",
            "E03_05_MonkeyCrossedRiver", "E04_01_SeesawIntroduction", "E04_02_FirstAnimalReachedPlatform",
            "E04_04_GiantPineTree", "E04_05_PressurePlateDiscovery", "E04_07_CrateHint",
            "E05_01_PondNoise", "E06_01_OtterRescued", "E06_02_OtterTransportCompleted",
            "E08_01_LoggingDiscovery", "E09_01_VineCrossing", "E09_02_LeverDiscovery", "E10_01_BeaverFound"
        };

        private static readonly Dictionary<int, (string id, int index, int eligible)> Checkpoints = new()
        {
            [10] = ("CP01", 1, 0), [12] = ("CP02_Fox", 2, 1), [13] = ("CP02_Monkey", 2, 2),
            [19] = ("CP03", 3, 0), [21] = ("CP04", 4, 0), [23] = ("CP05", 5, 0),
            [24] = ("CP06", 6, 0), [25] = ("CP07", 7, 0)
        };

        [MenuItem("Tools/Two Tails/Level 1/Bind Dialogue and Checkpoints")]
        private static void RunMenu() => Debug.Log(Install());

        public static string Install()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "Level1_Final" || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open Level1_Final in Edit Mode.");
            var roots = scene.GetRootGameObjects();
            T[] Find<T>() where T : Component =>
                roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            var markers = Find<BlockoutMarker>().Where(m => m.markerType == MarkerType.EventTrigger &&
                m.sequenceNumber >= 9 && m.sequenceNumber <= 27 && m.shape == MarkerShape.Box)
                .OrderBy(m => m.sequenceNumber).ToArray();
            if (!markers.Select(m => m.sequenceNumber).SequenceEqual(Enumerable.Range(9, 19)))
                throw new InvalidOperationException("Expected exactly one box marker for each event 9–27.");
            var players = new[] { Find<PrototypeMotor>().Single(p => p.name == "P1 Fox"),
                Find<PrototypeMotor>().Single(p => p.name == "P2 Monkey") };
            var traversal = Find<Level1Traversal>().Single();
            var crates = Find<Level1CrateLoop>().Single();
            var traversalData = new SerializedObject(traversal);
            var beaver = (Transform)traversalData.FindProperty("beaver").objectReferenceValue;
            var summit = (BoxCollider)traversalData.FindProperty("summit").objectReferenceValue;
            if (beaver == null) throw new InvalidOperationException("Beaver reference is missing.");
            Physics.SyncTransforms();

            bool wasDirty = scene.isDirty;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Bind Level 1 dialogue and checkpoints");
            var rootObject = roots.SingleOrDefault(g => g.name == "Level 1 Story");
            if (rootObject == null)
            {
                rootObject = new GameObject("Level 1 Story", typeof(Level1Story));
                Undo.RegisterCreatedObjectUndo(rootObject, "Create Level 1 Story");
            }
            var root = rootObject.transform;
            var volumeRoot = Child(root, "Runtime Event Areas");
            var spawnRoot = Child(root, "Checkpoints");
            var endingRoot = Child(root, "Beaver Ending");
            var story = new SerializedObject(rootObject.GetComponent<Level1Story>());
            var slots = story.FindProperty("players");
            slots.arraySize = players.Length;
            for (int i = 0; i < players.Length; i++) slots.GetArrayElementAtIndex(i).objectReferenceValue = players[i];
            story.FindProperty("traversal").objectReferenceValue = traversal;
            story.FindProperty("crates").objectReferenceValue = crates;
            story.FindProperty("beaver").objectReferenceValue = beaver;
            story.FindProperty("endingArea").objectReferenceValue = summit;
            story.FindProperty("lookAt").objectReferenceValue = Child(endingRoot, "Beaver Look-at",
                beaver.position + Vector3.up * .38f + beaver.right * .5f);
            Vector3 towardApproach = Vector3.ProjectOnPlane(markers[^1].transform.position - beaver.position, Vector3.up);
            if (towardApproach.sqrMagnitude < 1f) towardApproach = Vector3.forward;
            story.FindProperty("shotAnchor").objectReferenceValue = Child(endingRoot, "Cinematic Shot Anchor",
                beaver.position + towardApproach.normalized * 3.6f - beaver.right * 2.7f + Vector3.up * 2.4f);
            story.FindProperty("foxSanctuary").objectReferenceValue = Child(endingRoot, "Fox Sanctuary Return",
                players[0].transform.position, players[0].Facing.rotation);
            story.FindProperty("monkeySanctuary").objectReferenceValue = Child(endingRoot, "Monkey Sanctuary Return",
                players[1].transform.position, players[1].Facing.rotation);

            var rows = story.FindProperty("arrivals");
            rows.arraySize = markers.Length;
            var report = new List<string>();
            var blocked = Find<Level1DeathZone>().Select(z => z.GetComponent<BoxCollider>()).ToArray();
            for (int i = 0; i < markers.Length; i++)
            {
                var marker = markers[i];
                int id = marker.sequenceNumber;
                var area = Child(volumeRoot, marker.name, marker.transform.position, marker.transform.rotation);
                if (!area.TryGetComponent<BoxCollider>(out var box)) box = Undo.AddComponent<BoxCollider>(area.gameObject);
                Undo.RecordObjects(new UnityEngine.Object[] { area, box }, "Match runtime event bounds");
                area.SetPositionAndRotation(marker.transform.position, marker.transform.rotation);
                area.localScale = Vector3.one;
                box.isTrigger = true;
                Vector3 scale = marker.transform.lossyScale;
                box.size = Vector3.Scale(marker.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
                var row = rows.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("marker").intValue = id;
                row.FindPropertyRelative("area").objectReferenceValue = box;
                row.FindPropertyRelative("dialogue").stringValue = Dialogues[i];
                row.FindPropertyRelative("dialogueEligibility").enumValueIndex =
                    id == 11 || id == 27 ? 3 : id is 15 or 18 or 26 ? 2 : id == 20 ? 1 : 0;
                row.FindPropertyRelative("requiresFerry").boolValue = id == 23;
                if (!Checkpoints.TryGetValue(id, out var checkpoint)) continue;
                row.FindPropertyRelative("checkpoint").stringValue = checkpoint.id;
                row.FindPropertyRelative("checkpointIndex").intValue = checkpoint.index;
                row.FindPropertyRelative("checkpointEligibility").enumValueIndex = checkpoint.eligible;
                var groupRoot = Child(spawnRoot, checkpoint.id, area.position, area.rotation);
                var placed = new List<Vector3>();
                for (int seat = 0; seat < players.Length; seat++)
                {
                    if (checkpoint.eligible != 0 && checkpoint.eligible != seat + 1) continue;
                    string animal = seat == 0 ? "Fox" : "Monkey";
                    string field = seat == 0 ? "foxRespawn" : "monkeyRespawn";
                    var anchor = groupRoot.Find(animal + " Respawn");
                    if (anchor == null)
                    {
                        var controller = players[seat].GetComponent<CharacterController>();
                        if (!FindGround(scene, marker, controller, blocked, placed, seat, out var point))
                        {
                            report.Add($"{checkpoint.id} {animal}: manual placement required");
                            continue;
                        }
                        var facing = Vector3.ProjectOnPlane(markers[Mathf.Min(i + 1, markers.Length - 1)].transform.position -
                            marker.transform.position, Vector3.up);
                        anchor = Child(groupRoot, animal + " Respawn", point,
                            facing.sqrMagnitude > .01f ? Quaternion.LookRotation(facing) : players[seat].Facing.rotation);
                    }
                    placed.Add(anchor.position);
                    row.FindPropertyRelative(field).objectReferenceValue = anchor;
                    report.Add($"{checkpoint.id} {animal}: {anchor.position:F2}");
                }
            }
            story.ApplyModifiedProperties();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = !wasDirty && EditorSceneManager.SaveScene(scene);
            return $"Bound 19 event areas. Scene saved: {saved}.\n" + string.Join("\n", report);
        }

        private static Transform Child(Transform parent, string name, Vector3? position = null, Quaternion? rotation = null)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing;
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.SetPositionAndRotation(position ?? parent.position, rotation ?? parent.rotation);
            Undo.RegisterCreatedObjectUndo(child, "Create " + name);
            return child.transform;
        }

        private static bool FindGround(Scene scene, BlockoutMarker marker, CharacterController controller,
            BoxCollider[] hazards, List<Vector3> placed, int seat, out Vector3 point)
        {
            Vector3 origin = marker.transform.position + marker.transform.right * (seat == 0 ? -.9f : .9f);
            var offsets = Enumerable.Range(-6, 13).SelectMany(x => Enumerable.Range(-6, 13)
                .Select(z => new Vector3(x * .45f, 0, z * .45f))).OrderBy(v => v.sqrMagnitude);
            foreach (var offset in offsets)
            {
                if (!Surface(scene, origin + offset, out var hit)) continue;
                var feet = hit.point;
                var local = marker.transform.InverseTransformPoint(feet);
                if (Mathf.Abs(local.x) > marker.size.x * .5f || Mathf.Abs(local.z) > marker.size.z * .5f) continue;
                if (placed.Any(p => Vector3.Distance(p, feet) < 1.3f)) continue;
                if (hazards.Any(h => h != null && h.enabled &&
                    (h.ClosestPoint(feet + Vector3.up * .7f) - feet - Vector3.up * .7f).sqrMagnitude < .75f))
                    continue;
                if (new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back }.Any(side =>
                    !Surface(scene, feet + side * (controller.radius + .12f), out var support) ||
                    Mathf.Abs(support.point.y - feet.y) > .24f)) continue;
                float radius = controller.radius + .04f;
                var bottom = feet + Vector3.up * (radius + .13f);
                var top = feet + Vector3.up * (controller.height - radius + .13f);
                if (Physics.OverlapCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore)
                    .Any(c => c.gameObject.scene == scene && c is not CharacterController)) continue;
                point = feet + Vector3.up * (.13f + controller.height * .5f - controller.center.y);
                return true;
            }
            point = default;
            return false;
        }

        private static bool Surface(Scene scene, Vector3 probe, out RaycastHit ground)
        {
            foreach (var hit in Physics.RaycastAll(probe + Vector3.up * 1.5f, Vector3.down, 4f, ~0,
                        QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            {
                if (hit.collider.gameObject.scene != scene || hit.collider is CharacterController) continue;
                if (hit.normal.y < .85f || hit.rigidbody != null || IsMovingOrWater(hit.transform)) break;
                ground = hit;
                return true;
            }
            ground = default;
            return false;
        }

        private static bool IsMovingOrWater(Transform target)
        {
            for (var current = target; current != null; current = current.parent)
            {
                string label = current.name;
                if (label is "Elevator" or "Rescue Float" or "CableCar" or "Canopy Trolley" or "Far Bank Bridge Hinge" ||
                    label.StartsWith("SeeSaw", StringComparison.OrdinalIgnoreCase) ||
                    label.Contains("Loading Apron") || label.Contains("Spline Main River") || label.Contains("OtterPond"))
                    return true;
            }
            return false;
        }
    }
}
