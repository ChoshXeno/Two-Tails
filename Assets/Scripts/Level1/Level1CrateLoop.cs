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
        [SerializeField, Min(0f)] private float bridgePlatePressDepth = .045f;
        private Transform[] bridgePlateVisuals;
        private Vector3[] bridgePlateRest;
        private Vector3[] bridgePlatePressed;
        internal int BridgePlateMask { get; private set; }
        internal Rigidbody[] AudioCrates => crates;
        internal bool SecondCrateTouches(BoxCollider area)
        {
            if (area == null || !area.enabled || !area.gameObject.activeInHierarchy ||
                crateShapes == null || crateShapes.Length < 2 || crateShapes[1] == null) return false;
            var shape = crateShapes[1];
            return Physics.ComputePenetration(area, area.transform.position, area.transform.rotation,
                shape, shape.transform.position, shape.transform.rotation, out _, out _);
        }
        internal BoxCollider[] AudioBridgePlates => bridgePlates;
        internal Transform AudioWheel => wheelRotor;
        internal Transform AudioSeesaw => controlledSeesaw != null ? controlledSeesaw.transform : seesawPivot;
        private Level1GameplayAudio gameplayAudio;
        private float[] lastAudioPush;

        internal bool IsAudioDragging(Rigidbody body)
        {
            int index = Array.IndexOf(crates, body);
            return index >= 0 && (cargoPullers?[index] != null || (heldCrates != null && Array.IndexOf(heldCrates, body) >= 0) ||
                lastAudioPush != null && Time.time < lastAudioPush[index]);
        }

        internal int AudioDragMask()
        {
            int mask = 0;
            for (int i = 0; i < crates.Length; i++)
                if (IsAudioDragging(crates[i])) mask |= 1 << i;
            return mask;
        }
        [SerializeField] private Transform bridgeHinge, seesawPivot;
        [SerializeField] private SeesawWeightController controlledSeesaw;
        [SerializeField] private BoxCollider counterweight, wheelIntake;
        [SerializeField] private Transform wheelExit, wheelRotor;
        [SerializeField] private PrototypeMotor[] players;
        [SerializeField] private float bridgeOpenSpeed = 65f;
        [SerializeField] private float bridgeCloseSpeed = 5f;
        [SerializeField] private float wheelTripSeconds = 4f;
        [SerializeField] private float bridgeAngularAcceleration = 48f;
        [SerializeField] private float cratePushSpeed = 5.75f;
        [SerializeField, Min(0f)] private float cratePullSpeed = 6.25f;
        [SerializeField, Min(1f)] private float crateSizeMultiplier = 1.1f;
        [SerializeField, Min(.1f)] private float ropeDropLimit = 1.25f;
        [SerializeField] private float cratePushResponse = .95f;
        [SerializeField, Range(0, 1)] private float crateDynamicFriction = .04f;
        [SerializeField, Range(0, 1)] private float crateStaticFriction = .08f;
        [SerializeField] private float wheelDegreesPerSecond = -45f;
        [SerializeField] private Transform wheelCarrier;
        [SerializeField] private Collider cargoDeck;
        [SerializeField] private Transform[] rotatingCargoRafts;
        [SerializeField] private bool showDebugReset = true;
        private Vector3[] start;
        private Quaternion[] rotations;
        private Transform[] riderSupports;
        private Vector3[] riderOffsets;
        private Quaternion bridgeRest;
        private float bridgeAngle = 70f;
        private float bridgeVelocity;
        internal bool BridgeLoweredOnce { get; private set; }
        private float wheelTime;
        private Vector3 wheelStart;
        private Vector3 carrierHome, carrierStart;
        private bool transferring;
        private PhysicsMaterial crateContactMaterial;
        private Level1Seesaw seesaw;
        private Rigidbody[] heldCrates;
        private PrototypeLocalInput[] playerInputs;
        private Collider[] crateShapes;
        private Transform[] crateRafts;
        private Vector3[] raftCrateOffsets;
        private Quaternion[] raftCrateRotations;
        private float[] cargoReleaseUntil;
        private PrototypeMotor[] cargoPullers;
        private Vector3[] cargoGripOffsets;
        private LineRenderer[] cargoRopes;
        private Material cargoRopeMaterial;
        private Quaternion[] cargoRaftDeckRotations;
        public int ActivePlates { get; private set; }
        public int CratesOnTail { get; private set; }

        private void Awake()
        {
            gameplayAudio = GetComponentInParent<Level1GameplayAudio>();
            bridgePlateVisuals = new Transform[bridgePlates.Length];
            bridgePlateRest = new Vector3[bridgePlates.Length];
            bridgePlatePressed = new Vector3[bridgePlates.Length];
            for (int i = 0; i < bridgePlates.Length; i++)
            {
                var zone = bridgePlates[i];
                if (zone == null || !zone.name.StartsWith("Occupancy ", StringComparison.Ordinal)) continue;
                string plateName = "Bridge Plate " + zone.name.Substring("Occupancy ".Length);
                var plate = zone.transform.parent?.Find(plateName);
                var visual = plate?.Find("Surface • " + plateName);
                if (visual == null) continue;
                bridgePlateVisuals[i] = visual;
                bridgePlateRest[i] = visual.localPosition;
                bridgePlatePressed[i] = visual.localPosition +
                    visual.parent.InverseTransformVector(Vector3.down * bridgePlatePressDepth);
            }
            if (wheelCarrier != null) carrierHome = wheelCarrier.position;
            start = new Vector3[crates.Length];
            rotations = new Quaternion[crates.Length];
            riderSupports = new Transform[players.Length];
            riderOffsets = new Vector3[players.Length];
            heldCrates = new Rigidbody[players.Length];
            playerInputs = new PrototypeLocalInput[players.Length];
            for (int i = 0; i < players.Length; i++)
                playerInputs[i] = players[i].GetComponent<PrototypeLocalInput>();
            crateShapes = new Collider[crates.Length];
            crateRafts = new Transform[crates.Length];
            raftCrateOffsets = new Vector3[crates.Length];
            raftCrateRotations = new Quaternion[crates.Length];
            cargoReleaseUntil = new float[crates.Length];
            cargoPullers = new PrototypeMotor[crates.Length];
            cargoGripOffsets = new Vector3[crates.Length];
            if (rotatingCargoRafts != null)
            {
                cargoRaftDeckRotations = new Quaternion[rotatingCargoRafts.Length];
                for (int i = 0; i < rotatingCargoRafts.Length; i++)
                    if (rotatingCargoRafts[i] != null)
                        cargoRaftDeckRotations[i] = rotatingCargoRafts[i].rotation;
            }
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
                crates[i].transform.localScale *= crateSizeMultiplier;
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
            foreach (var player in players)
            {
                player.CollisionContact -= PushCrate;
                player.CargoPullHint = null;
            }
            HideCargoRopes();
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
            if (cargoRopeMaterial != null) Destroy(cargoRopeMaterial);
        }
        private void PushCrate(ControllerColliderHit hit)
        {
            if (!HasAuthority()) return;
            var body = hit.collider.attachedRigidbody;
            if (body == null || body.isKinematic || Array.IndexOf(crates, body) < 0) return;
            if (cargoPullers[Array.IndexOf(crates, body)] != null) return;
            if (controlledSeesaw != null && Array.IndexOf(heldCrates, body) >= 0) return;
            Vector3 direction = Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up);
            if (direction.sqrMagnitude < .25f) return;
            lastAudioPush ??= new float[crates.Length];
            lastAudioPush[Array.IndexOf(crates, body)] = Time.time + .15f;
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
            BridgePlateMask = 0;
            for (int i = 0; i < bridgePlates.Length; i++)
            {
                if (bridgePlates[i] == null || !Occupied(bridgePlates[i])) continue;
                ActivePlates++;
                BridgePlateMask |= 1 << i;
            }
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

            if (rotatingCargoRafts != null && rotatingCargoRafts.Length > 0)
                StepRotatingCargo(dt);
            else StepLegacyCargo(dt);

            for (int i = 0; i < crates.Length; i++)
                if (cargoPullers[i] == null && !crates[i].isKinematic && (crates[i].position.y < 5f ||
                    Vector3.Distance(crates[i].position, start[i]) > 140f))
                    ResetCrate(i);
        }

        private void StepLegacyCargo(float dt)
        {
            if (!transferring && cargoDeck != null && wheelCarrier != null)
                wheelCarrier.position = Vector3.MoveTowards(wheelCarrier.position, carrierHome, 3f * dt);

            if (!transferring && !crates[0].isKinematic && CanLoadCargo())
            {
                transferring = true;
                wheelTime = 0f;
                wheelStart = crates[0].position;
                if (wheelCarrier != null) carrierStart = wheelCarrier.position;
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
                if (wheelCarrier != null)
                    wheelCarrier.position = cargoDeck != null
                        ? carrierStart + Vector3.up * (Mathf.Lerp(wheelStart.y, high.y,
                            Mathf.SmoothStep(0f, 1f, t / .7f)) - wheelStart.y)
                        : p - Vector3.up * .56f;
                if (t >= 1f)
                {
                    crates[0].position = wheelExit.position;
                    crates[0].detectCollisions = true;
                    crates[0].isKinematic = false;
                    transferring = false;
                }
            }

        }

        internal void KeepCargoDecksLevel()
        {
            if (cargoRaftDeckRotations == null) return;
            for (int i = 0; i < rotatingCargoRafts.Length; i++)
                if (rotatingCargoRafts[i] != null)
                    rotatingCargoRafts[i].rotation = cargoRaftDeckRotations[i];
        }

        private void StepRotatingCargo(float dt)
        {
            // The mounting points orbit the axle. Keep the cargo decks level like gondolas.
            KeepCargoDecksLevel();

            for (int i = 0; i < crates.Length; i++)
            {
                var crate = crates[i];
                var raft = crateRafts[i];
                if (raft != null)
                {
                    if (TryPullCargo(i, dt))
                    {
                        crateRafts[i] = null;
                        crate.isKinematic = false;
                        crate.detectCollisions = true;
                        cargoReleaseUntil[i] = Time.time + 1f;
                    }
                    else
                    {
                        crate.MovePosition(raft.TransformPoint(raftCrateOffsets[i]));
                        crate.MoveRotation(raft.rotation * raftCrateRotations[i]);
                        continue;
                    }
                }
                if (crate.isKinematic || crateShapes[i] == null) continue;
                if (cargoPullers[i] != null || controlledSeesaw == null || !controlledSeesaw.IsNearDeck(crate))
                    TryPullCargo(i, dt);
                if (Time.time < cargoReleaseUntil[i]) continue;

                var bounds = crateShapes[i].bounds;
                var bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                foreach (var candidate in rotatingCargoRafts)
                {
                    if (candidate == null || Array.IndexOf(crateRafts, candidate) >= 0 ||
                        Vector3.Dot(candidate.up, Vector3.up) < .7f ||
                        Vector3.Distance(bottom, candidate.position) > .58f) continue;
                    crateRafts[i] = candidate;
                    raftCrateOffsets[i] = candidate.InverseTransformVector(crate.position - bottom);
                    raftCrateRotations[i] = Quaternion.Inverse(candidate.rotation) * crate.rotation;
                    crate.isKinematic = true;
                    crate.detectCollisions = false;
                    break;
                }
            }
            for (int seat = 0; seat < players.Length; seat++)
            {
                var player = players[seat];
                player.CargoPullHint = null;
                if (CargoCrateForSeat(seat) >= 0 || heldCrates[seat] != null) continue;
                for (int i = 0; i < crates.Length; i++)
                {
                    if (cargoPullers[i] != null || crateShapes[i] == null ||
                        (crates[i].isKinematic && crateRafts[i] == null) ||
                        (controlledSeesaw != null && controlledSeesaw.IsNearDeck(crates[i])) ||
                        !CanGrabCargo(player, crates[i])) continue;
                    player.CargoPullHint = seat == 0 ? "Hold Interact (E) to pull the crate."
                        : "Hold Interact (0) to pull the crate.";
                    break;
                }
            }
        }

        internal int CargoCrateForSeat(int seat) =>
            cargoPullers == null || seat >= players.Length ? -1 : Array.IndexOf(cargoPullers, players[seat]);

        private void LateUpdate()
        {
            UpdateBridgePlateVisuals(BridgePlateMask, Time.deltaTime);
            if (rotatingCargoRafts == null || rotatingCargoRafts.Length == 0) return;
            for (int seat = 0; seat < players.Length; seat++)
                ShowCargoRope(seat, CargoCrateForSeat(seat));
        }

        internal void UpdateBridgePlateVisuals(int mask, float deltaTime)
        {
            gameplayAudio?.PlateMask(bridgePlates, mask, false);
            if (bridgePlateVisuals == null) return;
            float blend = 1f - Mathf.Exp(-24f * deltaTime);
            for (int i = 0; i < bridgePlateVisuals.Length; i++)
            {
                var visual = bridgePlateVisuals[i];
                if (visual == null) continue;
                var target = (mask & (1 << i)) != 0 ? bridgePlatePressed[i] : bridgePlateRest[i];
                visual.localPosition = Vector3.Lerp(visual.localPosition, target, blend);
            }
        }

        internal void ShowCargoRope(int seat, int crateIndex)
        {
            if (seat < 0 || seat >= players.Length) return;
            if (cargoRopes != null && cargoRopes.Length != players.Length)
            {
                HideCargoRopes();
                Array.Resize(ref cargoRopes, players.Length);
            }
            if (crateIndex < 0 || crateIndex >= crates.Length ||
                players[seat] == null || !players[seat].gameObject.activeInHierarchy || crates[crateIndex] == null)
            {
                if (cargoRopes != null && cargoRopes[seat] != null) cargoRopes[seat].enabled = false;
                return;
            }
            cargoRopes ??= new LineRenderer[players.Length];
            if (cargoRopes[seat] == null)
            {
                if (cargoRopeMaterial == null)
                {
                    var shader = Shader.Find("Two Tails/Prototype Visible Transparent");
                    if (shader == null) return;
                    cargoRopeMaterial = new Material(shader);
                    cargoRopeMaterial.SetColor("_BaseColor", new Color(.82f, .61f, .35f, 1f));
                }
                var visual = new GameObject("Temporary Cargo Pull Rope");
                visual.transform.SetParent(transform, false);
                var line = visual.AddComponent<LineRenderer>();
                line.sharedMaterial = cargoRopeMaterial;
                line.positionCount = 2;
                line.startWidth = line.endWidth = .04f;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cargoRopes[seat] = line;
            }

            var rope = cargoRopes[seat];
            var animal = players[seat];
            Vector3 hand = animal.transform.position + Vector3.up * .75f + animal.Facing.forward * .25f;
            var body = crates[crateIndex];
            var shape = body.GetComponent<Collider>();
            rope.SetPosition(0, hand);
            rope.SetPosition(1, shape != null && shape.enabled ? shape.ClosestPoint(hand) : body.transform.position);
            rope.enabled = true;
        }

        internal void HideCargoRopes()
        {
            if (cargoRopes == null) return;
            foreach (var rope in cargoRopes)
                if (rope != null) rope.enabled = false;
        }

        private static bool CanGrabCargo(PrototypeMotor player, Rigidbody crate)
        {
            if (!player.CanLoadMovingSupport) return false;
            Vector3 hand = player.transform.position + Vector3.up * .75f;
            Vector3 toCrate = crate.position - hand;
            if (toCrate.sqrMagnitude > 2.25f) return false;
            return !Physics.Linecast(hand, crate.position, out var hit, ~0, QueryTriggerInteraction.Ignore) ||
                hit.rigidbody == crate || hit.transform.IsChildOf(player.transform);
        }

        private bool TryPullCargo(int index, float dt)
        {
            var crate = crates[index];
            var puller = cargoPullers[index];
            if (puller != null)
            {
                int playerIndex = Array.IndexOf(players, puller);
                if (playerIndex < 0 || !puller.isActiveAndEnabled || puller.IsRecovering ||
                    puller.IsClimbing || puller.IsOnRope || playerInputs[playerIndex]?.IsInteractHeld != true)
                {
                    cargoPullers[index] = null;
                    return false;
                }
            }
            else
            {
                for (int i = 0; i < players.Length; i++)
                {
                    var player = players[i];
                    if (playerInputs[i]?.IsInteractHeld != true ||
                        Array.IndexOf(cargoPullers, player) >= 0 || heldCrates[i] != null) continue;
                    if (!CanGrabCargo(player, crate)) continue;
                    puller = cargoPullers[index] = player;
                    cargoGripOffsets[index] = Vector3.ProjectOnPlane(crate.position - player.transform.position, Vector3.up);
                    break;
                }
            }

            if (puller == null) return false;
            if (!crate.isKinematic)
            {
                Vector3 error = Vector3.ProjectOnPlane(
                    puller.transform.position + cargoGripOffsets[index] - crate.position, Vector3.up);
                // Keep the grab distance when collision stops the crate.
                if (error.magnitude > .16f)
                    puller.Ride(-Vector3.ClampMagnitude(error - error.normalized * .16f, cratePullSpeed * dt));
                error = Vector3.ProjectOnPlane(
                    puller.transform.position + cargoGripOffsets[index] - crate.position, Vector3.up);
                Vector3 velocity = crate.linearVelocity;
                float drop = puller.transform.position.y - crate.position.y;
                float gravityStep = crate.useGravity ? Physics.gravity.y * dt : 0f;
                float minimumVerticalSpeed = (drop - ropeDropLimit) / Mathf.Max(.001f, dt) - gravityStep;
                if (velocity.y < minimumVerticalSpeed)
                {
                    velocity.y = Mathf.Min(minimumVerticalSpeed, cratePullSpeed);
                    crate.linearVelocity = velocity;
                }
                Vector3 target = Vector3.ClampMagnitude(error * 22f, cratePullSpeed);
                if (controlledSeesaw == null || !controlledSeesaw.QueueCratePush(crate, target, cratePushResponse))
                {
                    Vector3 horizontal = Vector3.MoveTowards(Vector3.ProjectOnPlane(velocity, Vector3.up),
                        target, cratePushResponse * dt * 50f);
                    crate.linearVelocity = horizontal + Vector3.up * velocity.y;
                }
            }
            cargoReleaseUntil[index] = Time.time + .35f;
            return true;
        }

        private bool CanLoadCargo()
        {
            if (cargoDeck == null) return wheelIntake != null && Inside(wheelIntake, crates[0].position);
            if (wheelCarrier == null || (wheelCarrier.position - carrierHome).sqrMagnitude > .001f ||
                crateShapes[0] == null || crates[0].linearVelocity.y > .15f) return false;

            Bounds crateBounds = crateShapes[0].bounds;
            Vector3 feet = new Vector3(crateBounds.center.x, crateBounds.min.y, crateBounds.center.z);
            return cargoDeck.Raycast(new Ray(feet + Vector3.up * .08f, Vector3.down), out var hit, .16f) &&
                hit.normal.y > .7f;
        }

        private void DriveHeldCrates()
        {
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                if (!player.CanLoadMovingSupport || playerInputs[i]?.IsInteractHeld != true ||
                    Array.IndexOf(cargoPullers, player) >= 0)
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
                        if (crates[j].isKinematic || crateShapes[j] == null || cargoPullers[j] != null ||
                            !controlledSeesaw.IsNearDeck(crates[j])) continue;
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
            if (goal == 0f && next == 0f) BridgeLoweredOnce = true;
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
        internal bool TryRespawnCrate(Rigidbody body)
        {
            if (!HasAuthority() || start == null) return false;
            int index = Array.IndexOf(crates, body);
            if (index < 0) return false;
            ResetCrate(index);
            return true;
        }

        private void ResetCrate(int i)
        {
            if (i == 0) transferring = false;
            for (int seat = 0; seat < heldCrates.Length; seat++)
                if (heldCrates[seat] == crates[i]) heldCrates[seat] = null;
            crateRafts[i] = null;
            cargoPullers[i] = null;
            cargoReleaseUntil[i] = 0f;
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
            if (cargoDeck != null && wheelCarrier != null) wheelCarrier.position = carrierHome;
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
