using System;
using TwoTails.Prototype;
using Unity.Netcode;
using UnityEngine;

namespace TwoTails.Level1
{
    public sealed class Level1CrateLoop : MonoBehaviour
    {
        [SerializeField] private Rigidbody[] crates;
        [SerializeField] private BoxCollider[] bridgePlates;
        [SerializeField] private Transform bridgeHinge, seesawPivot;
        [SerializeField] private SeesawWeightController controlledSeesaw;
        [SerializeField] private BoxCollider counterweight, wheelIntake;
        [SerializeField] private Transform wheelExit, wheelRotor;
        [SerializeField] private PrototypeMotor[] players;
        [SerializeField] private float bridgeOpenSpeed = 65f;
        [SerializeField] private float bridgeCloseSpeed = 5f;
        [SerializeField] private float wheelTripSeconds = 4f;
        [SerializeField] private float bridgeAngularAcceleration = 48f;
        [SerializeField] private float cratePushSpeed = 3.35f;
        [SerializeField] private float cratePushResponse = .95f;
        [SerializeField, Range(0, 1)] private float crateDynamicFriction = .04f;
        [SerializeField, Range(0, 1)] private float crateStaticFriction = .08f;
        [SerializeField] private float wheelDegreesPerSecond = -45f;
        [SerializeField] private Transform wheelCarrier;
        [SerializeField] private bool showDebugReset = true;
        private Vector3[] start;
        private Quaternion[] rotations;
        private Transform[] riderSupports;
        private Vector3[] riderOffsets;
        private Quaternion bridgeRest;
        private float bridgeAngle = 70f;
        private float bridgeVelocity;
        private float wheelTime;
        private Vector3 wheelStart;
        private bool transferring;
        private PhysicsMaterial crateContactMaterial;
        private Level1Seesaw seesaw;
        private Rigidbody[] heldCrates;
        private PrototypeLocalInput[] playerInputs;
        private Collider[] crateShapes;
        public int ActivePlates { get; private set; }
        public int CratesOnTail { get; private set; }

        private void Awake()
        {
            start = new Vector3[crates.Length];
            rotations = new Quaternion[crates.Length];
            riderSupports = new Transform[players.Length];
            riderOffsets = new Vector3[players.Length];
            heldCrates = new Rigidbody[players.Length];
            playerInputs = new PrototypeLocalInput[players.Length];
            for (int i = 0; i < players.Length; i++)
                playerInputs[i] = players[i].GetComponent<PrototypeLocalInput>();
            crateShapes = new Collider[crates.Length];
            crateContactMaterial = new PhysicsMaterial("Level 1 Crate Contact")
            {
                dynamicFriction = crateDynamicFriction,
                staticFriction = crateStaticFriction,
                frictionCombine = PhysicsMaterialCombine.Minimum
            };
            for (int i = 0; i < crates.Length; i++)
            {
                start[i] = crates[i].position;
                rotations[i] = crates[i].rotation;
                if (crates[i].TryGetComponent<Collider>(out var contact))
                {
                    crateShapes[i] = contact;
                    contact.sharedMaterial = crateContactMaterial;
                }
            }
            bridgeRest = bridgeHinge.localRotation;
            if (seesawPivot != null) seesaw = seesawPivot.GetComponent<Level1Seesaw>();
            ApplyBridgeAngle();
        }
        private void OnEnable()
        {
            foreach (var player in players) player.CollisionContact += PushCrate;
        }
        private void OnDisable()
        {
            foreach (var player in players) player.CollisionContact -= PushCrate;
        }
        private void Start()
        {
            if (!showDebugReset || !Application.isEditor && !Debug.isDebugBuild) return;
            var canvas = PrototypeTestMenu.CanvasRoot("Level 1 Test Controls");
            canvas.transform.SetParent(transform, false);
            PrototypeTestMenu.ButtonAt(canvas.transform, "Reset Crate Puzzle", new Vector2(.5f,.97f),
                ResetPuzzle, new Vector2(270,48));
        }
        private void OnDestroy()
        {
            if (crateContactMaterial != null) Destroy(crateContactMaterial);
        }
        private void PushCrate(ControllerColliderHit hit)
        {
            if (!HasAuthority()) return;
            var body = hit.collider.attachedRigidbody;
            if (body == null || body.isKinematic || Array.IndexOf(crates, body) < 0) return;
            if (controlledSeesaw != null && Array.IndexOf(heldCrates, body) >= 0) return;
            Vector3 direction = Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up);
            if (direction.sqrMagnitude < .25f) return;
            var velocity = body.linearVelocity;
            var horizontal = Vector3.ProjectOnPlane(velocity, Vector3.up);
            var target = direction.normalized * cratePushSpeed;
            if (controlledSeesaw != null && controlledSeesaw.QueueCratePush(body, target, cratePushResponse)) return;
            if (seesaw != null && seesaw.TryDriveUphill(hit.collider, target, out var uphill))
            {
                body.linearVelocity = uphill;
                return;
            }
            var adjusted = Vector3.MoveTowards(horizontal, target, cratePushResponse);
            body.linearVelocity = adjusted + Vector3.up * velocity.y;
        }
        private static bool Inside(BoxCollider zone, Vector3 point)
        {
            var p = zone.transform.InverseTransformPoint(point) - zone.center;
            var h = zone.size * .5f;
            return Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.y) <= h.y && Mathf.Abs(p.z) <= h.z;
        }
        private bool Occupied(BoxCollider zone)
        {
            foreach (var player in players)
                if (player.isActiveAndEnabled && Inside(zone, player.transform.position)) return true;
            foreach (var crate in crates)
                if (!crate.isKinematic && Inside(zone, crate.position)) return true;
            return false;
        }
        private void FixedUpdate()
        {
            if (!HasAuthority()) return;
            if (controlledSeesaw != null) DriveHeldCrates();
            ActivePlates = 0;
            foreach (var plate in bridgePlates)
                if (Occupied(plate)) ActivePlates++;
            CratesOnTail = 0;
            foreach (var crate in crates)
                if (!crate.isKinematic && Inside(counterweight, crate.position)) CratesOnTail++;
            float dt = Time.fixedDeltaTime;
            for (int i = 0; i < players.Length; i++)
            {
                riderSupports[i] = null;
                var feet = players[i].transform.position;
                if (!Physics.Raycast(feet + Vector3.up * .15f, Vector3.down, out var hit, .34f,
                        ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!hit.transform.IsChildOf(bridgeHinge)) continue;
                riderSupports[i] = bridgeHinge;
                riderOffsets[i] = bridgeHinge.InverseTransformPoint(feet);
            }
            StepBridge(dt);
            ApplyBridgeAngle();
            Physics.SyncTransforms();
            for (int i = 0; i < players.Length; i++)
                if (riderSupports[i] != null)
                    players[i].Ride(riderSupports[i].TransformPoint(riderOffsets[i]) - players[i].transform.position);
            if (wheelRotor != null) wheelRotor.Rotate(Vector3.right, wheelDegreesPerSecond * dt, Space.Self);

            if (!transferring && Inside(wheelIntake, crates[0].position))
            {
                transferring = true;
                wheelTime = 0f;
                wheelStart = crates[0].position;
                crates[0].isKinematic = true;
                crates[0].detectCollisions = false;
            }
            if (transferring)
            {
                wheelTime += dt;
                float t = Mathf.Clamp01(wheelTime / wheelTripSeconds);
                // Captive pallet on a guided conveyor. Rise at the intake before sliding onto the exit apron.
                Vector3 high = new Vector3(wheelStart.x, wheelExit.position.y, wheelStart.z);
                Vector3 p = t < .7f
                    ? Vector3.Lerp(wheelStart, high, Mathf.SmoothStep(0f, 1f, t / .7f))
                    : Vector3.Lerp(high, wheelExit.position, Mathf.SmoothStep(0f, 1f, (t - .7f) / .3f));
                crates[0].MovePosition(p);
                if (wheelCarrier != null) wheelCarrier.position = p - Vector3.up * .56f;
                if (t >= 1f)
                {
                    crates[0].position = wheelExit.position;
                    crates[0].detectCollisions = true;
                    crates[0].isKinematic = false;
                    transferring = false;
                }
            }

            for (int i = 0; i < crates.Length; i++)
                if (!crates[i].isKinematic && (crates[i].position.y < 5f ||
                    Vector3.Distance(crates[i].position, start[i]) > 140f))
                    ResetCrate(i);
        }

        private void DriveHeldCrates()
        {
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                if (!player.CanLoadMovingSupport || playerInputs[i]?.IsInteractHeld != true)
                {
                    heldCrates[i] = null;
                    continue;
                }
                var hand = player.transform.position + Vector3.up * .75f;
                var held = heldCrates[i];
                if (held != null)
                {
                    var shape = crateShapes[Array.IndexOf(crates, held)];
                    if (held.isKinematic || !controlledSeesaw.IsNearDeck(held) ||
                        (shape.ClosestPoint(hand) - hand).sqrMagnitude > 1.35f * 1.35f)
                        heldCrates[i] = held = null;
                }
                if (held == null)
                {
                    float nearest = .85f * .85f;
                    for (int j = 0; j < crates.Length; j++)
                    {
                        if (crates[j].isKinematic || crateShapes[j] == null || !controlledSeesaw.IsNearDeck(crates[j])) continue;
                        var delta = crateShapes[j].ClosestPoint(hand) - hand;
                        if (delta.sqrMagnitude >= nearest || Vector3.Dot(player.Facing.forward, delta.normalized) < .5f ||
                            Physics.Linecast(hand, hand + delta * .95f, ~(1 << player.gameObject.layer),
                                QueryTriggerInteraction.Ignore)) continue;
                        nearest = delta.sqrMagnitude;
                        held = crates[j];
                    }
                    heldCrates[i] = held;
                }
                if (held == null || Array.IndexOf(heldCrates, held) != i) continue;
                var desired = player.WorldMoveIntent * cratePushSpeed;
                if (desired.sqrMagnitude < .01f) continue;
                if (!controlledSeesaw.QueueCratePush(held, desired, cratePushResponse))
                {
                    var velocity = held.linearVelocity;
                    var planar = Vector3.ProjectOnPlane(velocity, Vector3.up);
                    held.AddForce(Vector3.ClampMagnitude(desired - planar, cratePushResponse), ForceMode.VelocityChange);
                }
            }
        }
        private void StepBridge(float dt)
        {
            var goal = ActivePlates >= 2 ? 0f : 70f;
            var distance = goal - bridgeAngle;
            float limit = goal == 0f ? bridgeOpenSpeed : bridgeCloseSpeed;
            float braking = Mathf.Sqrt(2f * bridgeAngularAcceleration * Mathf.Abs(distance));
            float desired = Mathf.Sign(distance) * Mathf.Min(limit, braking);
            bridgeVelocity = Mathf.MoveTowards(bridgeVelocity, desired, bridgeAngularAcceleration * dt);
            float next = Mathf.Clamp(bridgeAngle + bridgeVelocity * dt, 0f, 70f);
            if ((next == 0f && bridgeVelocity < 0f) || (next == 70f && bridgeVelocity > 0f)) bridgeVelocity = 0f;
            bridgeAngle = next;
        }
        internal static bool HasAuthority()
        {
            var session = NetworkManager.Singleton;
            return session == null || !session.IsListening || session.IsServer;
        }

        private void ApplyBridgeAngle()
        {
            bridgeHinge.localRotation = bridgeRest * Quaternion.Euler(-bridgeAngle, 0f, 0f);
        }
        private void ResetCrate(int i)
        {
            var crate = crates[i];
            crate.isKinematic = false;
            crate.detectCollisions = true;
            crate.position = start[i];
            crate.rotation = rotations[i];
            crate.linearVelocity = Vector3.zero;
            crate.angularVelocity = Vector3.zero;
        }
        public void ResetPuzzle()
        {
            if (!HasAuthority()) return;
            transferring = false;
            for (int i = 0; i < crates.Length; i++) ResetCrate(i);
            foreach (var player in players) player.ResetToSpawn();
            bridgeAngle = 70f;
            bridgeVelocity = 0f;
            ApplyBridgeAngle();
            if (controlledSeesaw != null) controlledSeesaw.ResetBoard();
            else if (seesaw != null && seesaw.isActiveAndEnabled) seesaw.ResetBoard();
        }
    }
}
