using System;
using System.Linq;
using TwoTails.Prototype;
using UnityEngine;

namespace TwoTails.Adventure
{
    public sealed class SanctuaryDam : MonoBehaviour
    {
        internal static SanctuaryDam Active { get; private set; }
        private PrototypeMotor[] players;
        private PrototypeWaterVolume water;
        private Transform stream, raft, shore;
        private Renderer[] fence;
        private Collider[] fenceColliders;
        private BoxCollider deck;
        private Vector3 dryRaft, dryStream;
        private bool built;
        private float initial, target;
        private Vector3 push;
        private readonly RaycastHit[] obstacles = new RaycastHit[16];

        internal static void Install(GameObject rig)
        {
            var players = rig.GetComponentsInChildren<PrototypeMotor>(true);
            if (players.Length != 2) return;
            foreach (var player in players)
            {
                if (!player.TryGetComponent<PrototypeSwimmer>(out _)) player.gameObject.AddComponent<PrototypeSwimmer>();
                if (!player.TryGetComponent<AnimalMechanicsActor>(out _)) player.gameObject.AddComponent<AnimalMechanicsActor>();
            }
            players[0].GetComponent<PrototypeAnimal>().Apply(PrototypeSpecies.Otter);
            players[1].GetComponent<PrototypeAnimal>().Apply(PrototypeSpecies.Beaver);
            var objects = rig.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Find(string name) => Array.Find(objects, t => string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase));
            var fence = Find("Rustic_Log_Fence");
            var stream = Find("Dried Out Steam");
            var raft = Find("WoodenRaft");
            var logs = new[] { Find("SM_WoodLogs_v3"), Find("SM_WoodLogs_v4") };
            var alternative = stream == null ? null : stream.Find("Alternative");
            if (fence == null || raft == null || alternative == null || logs.Any(log => log == null))
            {
                Debug.LogWarning("Sanctuary dam needs Rustic_Log_Fence, WoodenRaft, Dried Out Steam/Alternative and both wood logs in the scene.", rig);
                return;
            }

            var root = new GameObject("Sanctuary Dam Gameplay");
            root.transform.SetParent(rig.transform, false);
            var puzzle = root.AddComponent<SanctuaryDam>();
            puzzle.players = players;
            puzzle.stream = stream;
            puzzle.raft = raft;
            puzzle.dryRaft = raft.position;
            puzzle.dryStream = stream.position;
            puzzle.initial = stream.position.y;
            puzzle.target = alternative.position.y;
            puzzle.shore = objects.Where(t => t.name.StartsWith("Respawn", StringComparison.OrdinalIgnoreCase))
                .OrderBy(t => (t.position - stream.position).sqrMagnitude).FirstOrDefault();
            puzzle.fence = fence.GetComponentsInChildren<Renderer>();
            puzzle.fenceColliders = fence.GetComponentsInChildren<Collider>();
            var bounds = stream.GetComponent<Renderer>().bounds;
#if UNITY_EDITOR
            var markers = objects.Select(t => t.GetComponent<TwoTails.Blockout.BlockoutMarker>()).Where(m => m != null).ToArray();
            var zone = markers.Where(m => m.markerType == TwoTails.Blockout.MarkerType.PuzzleZone)
                .OrderBy(m => (m.transform.position - stream.position).sqrMagnitude).FirstOrDefault();
            if (zone != null)
            {
                if (zone.puzzleReset != null) puzzle.shore = zone.puzzleReset.transform;
                else if (puzzle.shore == null)
                    puzzle.shore = markers.Where(m => m.markerType == TwoTails.Blockout.MarkerType.Respawn)
                        .OrderBy(m => (m.transform.position - zone.transform.position).sqrMagnitude).FirstOrDefault()?.transform;
            }
#endif
            Vector3 floor = bounds.center;
            floor.y = puzzle.initial - 6;
            var volume = root.AddComponent<BoxCollider>();
            volume.isTrigger = true;
            volume.center = root.transform.InverseTransformPoint(bounds.center);
            volume.size = new Vector3(bounds.size.x, 12, bounds.size.z);
            puzzle.water = root.AddComponent<PrototypeWaterVolume>();
            puzzle.water.ConfigureLevels(floor.y, puzzle.initial, puzzle.target);
            foreach (var collider in stream.GetComponentsInChildren<Collider>()) collider.enabled = false;
            puzzle.deck = raft.GetComponent<BoxCollider>();
            if (puzzle.deck == null)
            {
                puzzle.deck = raft.gameObject.AddComponent<BoxCollider>();
                if (raft.TryGetComponent<MeshFilter>(out var mesh))
                {
                    puzzle.deck.center = mesh.sharedMesh.bounds.center;
                    puzzle.deck.size = mesh.sharedMesh.bounds.size;
                }
            }
            puzzle.deck.isTrigger = false;
            puzzle.SetBuilt(false);
            AnimalMechanicsWorld.InstallSanctuary(root.transform, logs, fence, puzzle);
            Active = puzzle;
        }

        internal void SetBuilt(bool value)
        {
            built = value;
            foreach (var renderer in fence) renderer.enabled = value;
            foreach (var collider in fenceColliders) collider.enabled = value;
        }

        internal bool Collect(Camera camera, System.Collections.Generic.List<(Renderer renderer, Color color, bool through)> draws)
        {
            if (built || camera.gameObject.scene != gameObject.scene ||
                !camera.TryGetComponent<PrototypeFollowCamera>(out var follow) || follow.Target == null ||
                !follow.Target.TryGetComponent<PrototypeAnimal>(out var animal) || animal.Species != PrototypeSpecies.Beaver) return false;
            foreach (var renderer in fence) draws.Add((renderer, Color.white, false));
            return true;
        }

        internal void RequestPush(PrototypeMotor motor, Vector3 direction)
        {
            if (!built || water.Level < target || motor.GetComponent<PrototypeAnimal>().Species != PrototypeSpecies.Otter ||
                direction.sqrMagnitude < .1f) return;
            var p = motor.transform.position;
            var closest = deck.bounds.ClosestPoint(new Vector3(p.x, deck.bounds.center.y, p.z));
            var offset = Vector3.ProjectOnPlane(closest - p, Vector3.up);
            if (offset.sqrMagnitude < .64f && Mathf.Abs(p.y - water.Level) < 1.5f &&
                Vector3.Dot(direction, offset.normalized) > .35f) push = direction;
        }

        private void FixedUpdate()
        {
            float level = Mathf.MoveTowards(water.Level, built ? target : initial, .3f * Time.fixedDeltaTime);
            water.SetLevel(level);
            stream.position = dryStream + Vector3.up * (level - initial);
            var delta = Vector3.up * (Mathf.Max(dryRaft.y, level) - raft.position.y);
            if (built && level >= target && push.sqrMagnitude > .01f)
            {
                var next = raft.position + push * (1.5f * Time.fixedDeltaTime);
                if (water.ContainsXZ(next, .25f) &&
                    !Blocked(next - raft.position))
                    delta += next - raft.position;
            }
            else if (level <= initial) delta = dryRaft - raft.position;
            push = Vector3.zero;
            var oldDeck = deck.bounds;
            raft.position += delta;
            foreach (var player in players)
            {
                var p = player.transform.position;
                var controller = player.GetComponent<CharacterController>();
                if (delta != Vector3.zero && Mathf.Abs(controller.bounds.min.y - oldDeck.max.y) < .2f &&
                    p.x >= oldDeck.min.x && p.x <= oldDeck.max.x && p.z >= oldDeck.min.z && p.z <= oldDeck.max.z)
                    controller.Move(delta);
                if (player.GetComponent<PrototypeAnimal>().Species != PrototypeSpecies.Otter &&
                    level > initial && water.ContainsXZ(p) && controller.bounds.max.y <= level)
                    player.GetComponent<AnimalMechanicsActor>().Transition(shore != null ? shore.position : spawnPositions[Array.IndexOf(players, player)]);
            }
        }

        private bool Blocked(Vector3 step)
        {
            int count = Physics.BoxCastNonAlloc(deck.bounds.center, deck.bounds.extents * .9f, step.normalized,
                obstacles, Quaternion.identity, step.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = obstacles[i].collider;
                if (!hit.transform.IsChildOf(raft) && hit.GetComponentInParent<PrototypeMotor>() == null)
                    return true;
            }
            return count == obstacles.Length;
        }

        private Vector3[] spawnPositions;
        private void Start() => spawnPositions = players.Select(player => player.transform.position).ToArray();
        private void OnDestroy() { if (Active == this) Active = null; }
    }
}
