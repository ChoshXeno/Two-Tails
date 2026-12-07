using TwoTails.Prototype;
using UnityEngine;

namespace TwoTails.Level1
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class SeesawWeightController : MonoBehaviour
    {
        private enum WeightEvaluationMode { DistanceWeightedTorque, SideWeight }
        [SerializeField, Tooltip("Actors simulated locally or by the Level 1 host.")]
        private PrototypeMotor[] players = System.Array.Empty<PrototypeMotor>();
        [SerializeField] private Rigidbody[] crates = System.Array.Empty<Rigidbody>();
        [SerializeField] private Vector3 rotationAxis = Vector3.right;
        [SerializeField] private Vector3 leftAxis = Vector3.down;
        [SerializeField] private float initialTilt = -27f;
        [SerializeField] private float leftGroundedTilt = 27.2f;
        [SerializeField] private float rightGroundedTilt = -27f;
        [SerializeField] private bool retainLastTiltWhenEmpty = true;
        [SerializeField, Tooltip("Hold a reached end stop until a load crosses the pivot or both sides are loaded.")]
        private bool enableGroundedSideRetention = true;
        [SerializeField, Min(0f), Tooltip("Additional metres past the center dead zone required for a lone crossing load.")]
        private float pivotCrossingThreshold = .08f;
        [SerializeField] private WeightEvaluationMode weightEvaluation = WeightEvaluationMode.DistanceWeightedTorque;
        [SerializeField, Min(.01f)] private float effectiveLeverArmLength = 9.492f;
        [SerializeField, Min(0f)] private float torqueSensitivity = 1f;
        [SerializeField, Min(.01f)] private float angularInertia = 1f;
        [SerializeField, Min(.01f)] private float torqueMultiplier = 120f;
        [SerializeField, Min(.01f)] private float mediumCrateWeight = 2f;
        [SerializeField, Min(0)] private float balanceThreshold = .01f;
        [SerializeField, Min(0f), Tooltip("Maximum normalized torque difference for opposing loads to begin leveling.")]
        private float balanceTolerance = .18f;
        [SerializeField, Min(0f), Tooltip("Extra torque difference allowed before a balanced board resumes tipping.")]
        private float balanceHysteresis = .10f;
        [SerializeField, Range(0f, 15f), Tooltip("Maximum target tilt when both sides have equal total gameplay weight.")]
        private float equalLoadMaximumTilt = 4f;
        [SerializeField, Min(0), Tooltip("Neutral half-width from the pivot in world metres.")]
        private float centerDeadZone = .38f;
        [SerializeField, Min(1)] private float maximumAngularSpeed = 30f;
        [SerializeField, Min(0)] private float springStrength = 40f;
        [SerializeField, Min(0)] private float angularDamping = 12f;
        [SerializeField, Min(1)] private float maximumAngularAcceleration = 160f;
        [SerializeField, Min(.001f)] private float angleTolerance = .03f;
        [SerializeField, Min(.01f)] private float crateGroundContactTolerance = .16f;
        [SerializeField, Range(0,1)] private float deckFriction = .8f;
        [SerializeField] private bool enableSurfaceAlignment = true;
        [SerializeField, Min(0)] private float surfaceAlignmentSpeed = 5f;
        [SerializeField, Min(0)] private float supportNormalSmoothing = 14f;
        [SerializeField, Range(0,80)] private float maximumAlignmentAngle = 40f;
        [SerializeField, Min(0f), Tooltip("Maximum tangent acceleration in m/s² while driving a supported crate on the deck.")]
        private float slopeDriveAcceleration = 28f;
        public int LastNonNeutralTiltDirection { get; private set; }
        public float CurrentTilt { get; private set; }
        public float TargetTilt { get; private set; }
        public float LeftWeight { get; private set; }
        public float RightWeight { get; private set; }
        public int LeftLoadCount { get; private set; }
        public int RightLoadCount { get; private set; }
        public bool GroundedSideRetentionActive => retainedGroundedSide != 0;
        public float BalanceTolerance => balanceTolerance;
        public enum LoadState { Empty, SingleSided, Balanced, UnbalancedDualSided, Initial, Counterweighted }
        public LoadState CurrentState { get; private set; }
        public float AllowedMinimumTilt { get; private set; }
        public float AllowedMaximumTilt { get; private set; }
        public float LeftTorque { get; private set; }
        public float RightTorque { get; private set; }
        public float NetTorque => LeftTorque - RightTorque;
        public float AngularVelocity { get; private set; }
        public int ActiveLoadCount { get; private set; }
        public struct LoadSample
        {
            public Object Source;
            public Collider Surface;
            public Vector3 Point, Normal;
            public float Weight, Distance, NormalizedDistance, Torque;
        }
        public LoadSample GetActiveLoad(int index) => activeLoads[index];
        public int CurrentGroundedSide => Mathf.Abs(CurrentTilt - leftGroundedTilt) <= angleTolerance ? 1 :
            Mathf.Abs(CurrentTilt - rightGroundedTilt) <= angleTolerance ? -1 : 0;
        [SerializeField, Tooltip("Draw the current animal load points and force directions.")]
        private bool showLoadGizmos = true;

        private Rigidbody board;
        private Vector3 previousPosition;
        private Quaternion previousRotation;
        private bool[] riding;
        private Quaternion horizontal;
        private Collider[] crateColliders;
        private PhysicsMaterial deckMaterial;
        private Mesh entryBevelMesh;
        [SerializeField, Min(0f), Tooltip("Length in metres of the invisible crate ramp at each deck tip. Zero disables it.")]
        private float entryBevelLength = 1.35f;
        private CrateMotion[] crateMotion;
        private LoadSample[] activeLoads;
        private int retainedGroundedSide;
        private bool hasBeenLoaded;

        private sealed class CrateMotion
        {
            public RigidbodyConstraints OriginalConstraints;
            public Vector3 Normal = Vector3.up;
            public Vector3 DesiredVelocity;
            public float PushResponse;
            public bool Pending;
            public bool Aligning;
            public Vector3 Heading;
            public Vector3 SupportVelocity;
            public Vector3 AlignmentNormal = Vector3.up;
            public float FullDeckSupportTime;
            public float OffDeckTime;
            public bool DeckTiltActive;
            public float DriveBlend;
        }

        private void Awake()
        {
            board = GetComponent<Rigidbody>();
            horizontal = board.rotation;
            board.isKinematic = true;
            if (TryGetComponent<ConfigurableJoint>(out var joint)) Destroy(joint);
            crateColliders = new Collider[crates.Length];
            crateMotion = new CrateMotion[crates.Length];
            for (int i = 0; i < crates.Length; i++)
                if (crates[i] != null)
                {
                    crateColliders[i] = crates[i].GetComponent<Collider>();
                    crateMotion[i] = new CrateMotion { OriginalConstraints = crates[i].constraints };
                }
            deckMaterial = new PhysicsMaterial("Seesaw Deck") { staticFriction = deckFriction,
                dynamicFriction = deckFriction, frictionCombine = PhysicsMaterialCombine.Maximum };
            foreach (var surface in GetComponentsInChildren<Collider>())
                if (surface.attachedRigidbody == board && !surface.isTrigger) surface.sharedMaterial = deckMaterial;
            if (entryBevelLength > 0f && TryGetComponent<BoxCollider>(out var deck))
                AddEntryBevels(deck);
            ResetBoard();
        }

        private void AddEntryBevels(BoxCollider deck)
        {
            // E04's imported plank uses local Y along the deck and local +Z for its top.
            // Fit in box-local coordinates so the non-uniform import scale and board rotation
            // affect the art, deck and both solid entry surfaces identically.
            float length = entryBevelLength / transform.TransformVector(Vector3.up).magnitude;
            float overlap = .04f / transform.TransformVector(Vector3.up).magnitude;
            float toeThickness = .025f / transform.TransformVector(Vector3.forward).magnitude;
            Vector3 half = deck.size * .5f;
            entryBevelMesh = new Mesh { name = "E04 Entry Bevel Collision" };
            entryBevelMesh.vertices = new[]
            {
                new Vector3(-half.x,-overlap,-half.z), new Vector3(half.x,-overlap,-half.z),
                new Vector3(half.x,length,half.z-toeThickness), new Vector3(-half.x,length,half.z-toeThickness),
                new Vector3(-half.x,-overlap,half.z), new Vector3(half.x,-overlap,half.z),
                new Vector3(half.x,length,half.z), new Vector3(-half.x,length,half.z)
            };
            entryBevelMesh.triangles = new[] { 0,2,1,0,3,2, 4,5,6,4,6,7, 0,1,5,0,5,4,
                3,7,6,3,6,2, 0,4,7,0,7,3, 1,2,6,1,6,5 };
            entryBevelMesh.RecalculateBounds();
            foreach (int side in new[] { -1, 1 })
            {
                var entry = new GameObject(side > 0 ? "E04 Invisible Crate Ramp +Y" : "E04 Invisible Crate Ramp -Y");
                entry.layer = gameObject.layer;
                entry.transform.SetParent(transform, false);
                entry.transform.localPosition = deck.center + Vector3.up * (side * half.y);
                if (side < 0) entry.transform.localRotation = Quaternion.AngleAxis(180f, Vector3.forward);
                var collider = entry.AddComponent<MeshCollider>();
                collider.convex = true;
                collider.sharedMesh = entryBevelMesh;
                collider.sharedMaterial = deckMaterial;
            }
        }

        private void OnDestroy()
        {
            if (deckMaterial != null) Destroy(deckMaterial);
            if (entryBevelMesh != null) Destroy(entryBevelMesh);
        }

        public void ResetBoard()
        {
            if (!Level1CrateLoop.HasAuthority()) return;
            CurrentTilt = TargetTilt = initialTilt;
            AngularVelocity = 0f;
            retainedGroundedSide = 0;
            CurrentState = LoadState.Initial;
            hasBeenLoaded = false;
            AllowedMinimumTilt = rightGroundedTilt;
            AllowedMaximumTilt = leftGroundedTilt;
            LastNonNeutralTiltDirection = initialTilt > 0 ? 1 : -1;
            board.rotation = RotationAt(initialTilt);
            previousRotation = board.rotation;
            previousPosition = board.position;
            if (riding != null) System.Array.Clear(riding, 0, riding.Length);
            for (int i = 0; i < crates.Length; i++)
            {
                if (crates[i] == null || crateMotion[i] == null) continue;
                var motion = crateMotion[i];
                crates[i].constraints = motion.OriginalConstraints;
                motion.Normal = Vector3.up;
                motion.AlignmentNormal = Vector3.up;
                motion.FullDeckSupportTime = motion.OffDeckTime = 0f;
                motion.DeckTiltActive = false;
                motion.DriveBlend = 0f;
                motion.SupportVelocity = Vector3.zero;
                motion.Pending = motion.Aligning = false;
                motion.Heading = Vector3.zero;
            }
        }

        private Quaternion RotationAt(float tilt) => horizontal * Quaternion.AngleAxis(tilt, rotationAxis);

        internal bool QueueCratePush(Rigidbody crate, Vector3 target, float response)
        {
            int index = System.Array.IndexOf(crates, crate);
            if (index < 0 || crateColliders[index] == null) return false;
            var motion = crateMotion[index];
            var bounds = crateColliders[index].bounds;
            if (!motion.Aligning && !FindCrateSupport(bounds, out _, false) &&
                !FindApproachingDeck(bounds, target, out _)) return false;
            motion.Pending = true;
            motion.DesiredVelocity = target;
            motion.PushResponse = response;
            return true;
        }

        internal bool IsNearDeck(Rigidbody crate)
        {
            var offset = crate.position - board.position;
            var local = Quaternion.Inverse(horizontal) * offset;
            return Mathf.Abs(Vector3.Dot(local, leftAxis.normalized)) <= effectiveLeverArmLength + entryBevelLength + .85f &&
                Mathf.Abs(Vector3.Dot(local, rotationAxis.normalized)) <= 2.5f &&
                Mathf.Abs(offset.y) <= effectiveLeverArmLength * .6f;
        }

        private bool FindApproachingDeck(Bounds bounds, Vector3 target, out RaycastHit hit)
        {
            var heading = target.normalized;
            float reach = Mathf.Abs(heading.x) * bounds.extents.x + Mathf.Abs(heading.z) * bounds.extents.z;
            var front = bounds.center + heading * (reach + .05f);
            front.y = bounds.min.y + .65f;
            return Physics.Raycast(front, Vector3.down, out hit, .85f, ~0, QueryTriggerInteraction.Ignore) &&
                hit.rigidbody == board && hit.normal.y >= .65f;
        }

        private bool FindCrateSupport(Bounds bounds, out RaycastHit hit, bool allowOtherSurface)
        {
            return Physics.Raycast(bounds.center, Vector3.down, out hit,
                bounds.extents.y + crateGroundContactTolerance, ~0, QueryTriggerInteraction.Ignore) &&
                hit.normal.y > .45f && (allowOtherSurface || hit.rigidbody == board);
        }

        private void UpdateCrate(int index, bool supported, RaycastHit support)
        {
            var motion = crateMotion[index];
            var crate = crates[index];
            bool pending = motion.Pending;
            motion.Pending = false;
            RaycastHit lead = default;
            bool approaching = pending && FindApproachingDeck(crateColliders[index].bounds, motion.DesiredVelocity, out lead);
            bool onDeck = supported && support.rigidbody == board;
            if ((onDeck || approaching) && !motion.Aligning)
            {
                motion.Aligning = true;
                motion.Heading = crate.rotation * Vector3.forward;
            }
            if (!motion.Aligning) return;

            float dt = Time.fixedDeltaTime;
            var bounds = crateColliders[index].bounds;
            var alongDeck = Vector3.ProjectOnPlane(board.rotation * leftAxis, Vector3.up).normalized;
            float reach = .65f * (Mathf.Abs(alongDeck.x) * bounds.extents.x +
                                   Mathf.Abs(alongDeck.z) * bounds.extents.z);
            bool ProbeDeck(Vector3 origin) => Physics.Raycast(origin, Vector3.down, out var hit,
                bounds.extents.y + crateGroundContactTolerance + .08f, ~0, QueryTriggerInteraction.Ignore) &&
                hit.rigidbody == board && hit.normal.y > .45f;
            bool fullDeckSupport = onDeck && ProbeDeck(bounds.center + alongDeck * reach) &&
                ProbeDeck(bounds.center - alongDeck * reach);
            motion.FullDeckSupportTime = fullDeckSupport ? motion.FullDeckSupportTime + dt : 0f;
            motion.OffDeckTime = onDeck ? 0f : motion.OffDeckTime + dt;
            motion.DriveBlend = Mathf.MoveTowards(motion.DriveBlend,
                supported && (onDeck || approaching) ? 1f : 0f, dt * 8f);
            if (motion.FullDeckSupportTime >= .12f) motion.DeckTiltActive = true;
            if (motion.OffDeckTime >= .12f) motion.DeckTiltActive = false;
            if (supported)
            {
                var normal = support.normal;
                if (!onDeck && approaching)
                    normal = Vector3.Slerp(normal, lead.normal, .7f);
                float normalBlend = supportNormalSmoothing > 0f ? 1f - Mathf.Exp(-supportNormalSmoothing * dt) : 1f;
                motion.Normal = Vector3.Slerp(motion.Normal, normal, normalBlend);
                // While straddling the seam, drive uphill but don't rotate the box into either
                // contact surface. Once aboard, ignore brief terrain hits at the trailing edge.
                if (onDeck == motion.DeckTiltActive)
                    motion.AlignmentNormal = Vector3.Slerp(motion.AlignmentNormal, support.normal, normalBlend);
                var alignmentNormal = motion.AlignmentNormal;
                if (enableSurfaceAlignment && Vector3.Angle(Vector3.up, alignmentNormal) <= maximumAlignmentAngle)
                {
                    crate.constraints = motion.OriginalConstraints & ~RigidbodyConstraints.FreezeRotation;
                    var heading = Vector3.ProjectOnPlane(motion.Heading, alignmentNormal);
                    if (heading.sqrMagnitude < .001f)
                        heading = Vector3.Cross(crate.rotation * Vector3.right, alignmentNormal);
                    var targetRotation = Quaternion.LookRotation(heading, alignmentNormal);
                    var correction = targetRotation * Quaternion.Inverse(crate.rotation);
                    correction.ToAngleAxis(out float angle, out var axis);
                    if (angle > 180f) angle -= 360f;
                    var desiredSpin = axis * (angle * Mathf.Deg2Rad * surfaceAlignmentSpeed);
                    // Ease into the new pitch instead of replacing the box's spin when support changes.
                    var targetSpin = Vector3.ClampMagnitude(desiredSpin, 2.5f);
                    var spinCorrection = (targetSpin - crate.angularVelocity) * 14f;
                    crate.AddTorque(Vector3.ClampMagnitude(spinCorrection, 28f), ForceMode.Acceleration);
                }
                if (!onDeck && !approaching && !motion.DeckTiltActive && !pending &&
                    Vector3.Angle(crate.rotation * Vector3.up, alignmentNormal) < 2f)
                {
                    crate.constraints = motion.OriginalConstraints;
                    motion.Aligning = false;
                }
            }
            var supportVelocity = onDeck ? board.GetPointVelocity(support.point) : Vector3.zero;
            motion.SupportVelocity = Vector3.Lerp(motion.SupportVelocity, supportVelocity, 1f - Mathf.Exp(-12f * dt));
            if (!pending)
            {
                if (fullDeckSupport && motion.DeckTiltActive)
                {
                    var slip = Vector3.ProjectOnPlane(crate.linearVelocity - supportVelocity, support.normal);
                    var brake = -slip * 10f;
                    if (crate.useGravity) brake -= Vector3.ProjectOnPlane(Physics.gravity, support.normal);
                    crate.AddForce(Vector3.ClampMagnitude(brake, 12f), ForceMode.Acceleration);
                }
                return;
            }
            var planeNormal = supported ? motion.Normal : Vector3.up;
            var relative = crate.linearVelocity - motion.SupportVelocity;
            var desired = Vector3.ProjectOnPlane(motion.DesiredVelocity, planeNormal);
            if (!supported) return;
            float flatBudget = motion.PushResponse / Mathf.Max(.001f, dt);
            if (motion.DriveBlend > 0f)
            {
                // Use the same blended plane on both sides of the seam. Reject only the component
                // that would push into actual deck contact, leaving height to the rigidbody solver.
                desired = desired.normalized * motion.DesiredVelocity.magnitude;
                var tangentGravity = Vector3.ProjectOnPlane(Physics.gravity, planeNormal);
                var tangentVelocity = Vector3.ProjectOnPlane(relative, planeNormal);
                var acceleration = (desired - tangentVelocity) / Mathf.Max(.10f, dt)
                    + tangentVelocity * crate.linearDamping;
                if (crate.useGravity) acceleration -= tangentGravity;
                if (onDeck)
                {
                    float intoDeck = Vector3.Dot(acceleration, support.normal);
                    if (intoDeck < 0f) acceleration -= support.normal * intoDeck;
                }
                var flatVelocity = Vector3.ProjectOnPlane(crate.linearVelocity, Vector3.up);
                var flatDrive = Vector3.ClampMagnitude((motion.DesiredVelocity - flatVelocity) / dt, flatBudget);
                var slopeDrive = Vector3.ClampMagnitude(acceleration, slopeDriveAcceleration);
                var drive = Vector3.Lerp(flatDrive, slopeDrive, motion.DriveBlend);
                if (onDeck)
                {
                    float intoDeck = Vector3.Dot(drive, support.normal);
                    if (intoDeck < 0f) drive -= support.normal * intoDeck;
                }
                crate.AddForce(drive, ForceMode.Acceleration);
                return;
            }
            var delta = desired - Vector3.ProjectOnPlane(relative, planeNormal);
            crate.AddForce(Vector3.ClampMagnitude(delta, motion.PushResponse), ForceMode.VelocityChange);
        }

        private bool TryRetainGroundedSide(out float tilt)
        {
            tilt = 0f;
            if (!enableGroundedSideRetention)
            {
                retainedGroundedSide = 0;
                return false;
            }

            int grounded = CurrentGroundedSide;
            int side = retainedGroundedSide != 0 ? retainedGroundedSide : grounded;
            if (side == 0) return false;
            bool sameSide = false;
            bool oppositeSide = false;
            bool crossed = false;
            for (int i = 0; i < ActiveLoadCount; i++)
            {
                float distance = activeLoads[i].Distance * side;
                sameSide |= distance > centerDeadZone;
                oppositeSide |= distance < -centerDeadZone;
                crossed |= distance < -centerDeadZone - pivotCrossingThreshold;
            }

            if (crossed || (sameSide && oppositeSide))
            {
                retainedGroundedSide = 0;
                return false;
            }
            if (retainedGroundedSide == 0 &&
                (!sameSide || oppositeSide || Mathf.Abs(AngularVelocity) > .2f)) return false;

            retainedGroundedSide = side;
            LastNonNeutralTiltDirection = side;
            tilt = side > 0 ? leftGroundedTilt : rightGroundedTilt;
            return true;
        }

        private void CountLoad(Object source, RaycastHit contact, float weight)
        {
            float side = Vector3.Dot(contact.point - board.position, board.rotation * leftAxis.normalized);
            if (side > centerDeadZone) { LeftWeight += weight; LeftLoadCount++; }
            else if (side < -centerDeadZone) { RightWeight += weight; RightLoadCount++; }
            float fraction = weightEvaluation == WeightEvaluationMode.SideWeight
                ? Mathf.Abs(side) > centerDeadZone ? Mathf.Sign(side) : 0f
                : Mathf.Clamp(Vector3.Dot(Vector3.Cross(contact.point - board.position, Vector3.down),
                    board.rotation * rotationAxis.normalized) / effectiveLeverArmLength, -1f, 1f);
            float torque = weight * fraction;
            activeLoads[ActiveLoadCount++] = new LoadSample
            {
                Source = source, Surface = contact.collider, Point = contact.point, Normal = contact.normal,
                Weight = weight, Distance = side, NormalizedDistance = fraction, Torque = torque
            };
            if (torque > 0f) LeftTorque += torque;
            else RightTorque -= torque;
        }

        private void OnEnable()
        {
            board = GetComponent<Rigidbody>();
            previousPosition = board.position;
            previousRotation = board.rotation;
            riding = new bool[players.Length];
            activeLoads = new LoadSample[players.Length + crates.Length];
            ActiveLoadCount = 0;
        }

        private void FixedUpdate()
        {
            if (!Level1CrateLoop.HasAuthority()) return;
            LeftWeight = RightWeight = 0;
            LeftLoadCount = RightLoadCount = 0;
            LeftTorque = RightTorque = 0;
            ActiveLoadCount = 0;
            var position = board.position;
            var rotation = board.rotation;
            var rotationDelta = rotation * Quaternion.Inverse(previousRotation);
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                bool wasRiding = riding[i];
                riding[i] = false;
                if (player == null || !player.CanFollowSeesaw ||
                    System.Array.IndexOf(players, player) != i ||
                    !player.TryGetComponent<PrototypeAnimal>(out var animal)) continue;

                var feet = player.transform.position;
                // Validate current support before carrying, so a warp or a step off cannot drag the actor back.
                if (!FindSupport(player, feet, out var hit)) continue;
                if (wasRiding)
                {
                    var expected = position + rotationDelta * (feet - previousPosition);
                    if (FindSupport(player, expected, out var predicted))
                    {
                        var lift = Mathf.Clamp(predicted.point.y + .035f - expected.y, 0f, .20f);
                        var delta = expected + Vector3.up * lift - feet;
                        if (delta.sqrMagnitude > .0000001f) player.Ride(delta);
                    }
                    feet = player.transform.position;
                    if (!FindSupport(player, feet, out hit)) continue;
                }

                if (!player.CanLoadMovingSupport && (!wasRiding || Mathf.Abs(feet.y - hit.point.y) > .085f))
                    continue;
                riding[i] = true;
                CountLoad(player, hit, animal.Weight);
            }
            for (int i = 0; i < crates.Length; i++)
            {
                var crate = crates[i];
                var shape = crateColliders[i];
                if (crate == null || crate.isKinematic || shape == null || !shape.enabled ||
                    !crate.gameObject.activeInHierarchy || System.Array.IndexOf(crates, crate) != i) continue;
                bool supported = FindCrateSupport(shape.bounds, out var hit, true);
                if (supported && hit.rigidbody == board)
                    CountLoad(crate, hit, mediumCrateWeight);
                UpdateCrate(i, supported, hit);
            }

            float drive = SelectAngularDrive();
            float dt = Time.fixedDeltaTime;
            float error = TargetTilt - CurrentTilt;
            float acceleration = Mathf.Clamp(drive - angularDamping * AngularVelocity,
                -maximumAngularAcceleration, maximumAngularAcceleration);
            AngularVelocity = Mathf.Clamp(AngularVelocity + acceleration * dt, -maximumAngularSpeed, maximumAngularSpeed);
            float next = CurrentTilt + AngularVelocity * dt;
            // An already tilted board returns smoothly. A board inside the equal-load envelope
            // cannot gain extra height by coasting through its cap.
            if (next > AllowedMaximumTilt && next > CurrentTilt)
                next = Mathf.Max(CurrentTilt, AllowedMaximumTilt);
            else if (next < AllowedMinimumTilt && next < CurrentTilt)
                next = Mathf.Min(CurrentTilt, AllowedMinimumTilt);
            if (next == CurrentTilt && ((AngularVelocity > 0f && next >= AllowedMaximumTilt) ||
                                        (AngularVelocity < 0f && next <= AllowedMinimumTilt)))
                AngularVelocity = 0f;
            CurrentTilt = Mathf.Clamp(next, rightGroundedTilt, leftGroundedTilt);
            if (next != CurrentTilt) AngularVelocity = 0f;
            if ((usesAngleTarget || GroundedSideRetentionActive) &&
                Mathf.Abs(error) <= angleTolerance && Mathf.Abs(AngularVelocity) < .2f)
            {
                CurrentTilt = TargetTilt;
                AngularVelocity = 0f;
            }
            board.MoveRotation(RotationAt(CurrentTilt));
            previousPosition = position;
            previousRotation = rotation;
        }

        private bool usesAngleTarget;

        private float SelectAngularDrive()
        {
            float netTorque = NetTorque;
            float difference = netTorque * torqueSensitivity;
            bool dual = LeftLoadCount > 0 && RightLoadCount > 0;
            bool balance = dual && Mathf.Abs(netTorque) <= balanceTolerance +
                (CurrentState == LoadState.Balanced ? balanceHysteresis : 0f);
            bool equalWeight = dual && Mathf.Approximately(LeftWeight, RightWeight);
            AllowedMinimumTilt = equalWeight ? Mathf.Max(rightGroundedTilt, -equalLoadMaximumTilt) : rightGroundedTilt;
            AllowedMaximumTilt = equalWeight ? Mathf.Min(leftGroundedTilt, equalLoadMaximumTilt) : leftGroundedTilt;
            float torqueDrive = 0f;
            bool usePositionDrive = true;
            if (ActiveLoadCount == 0)
            {
                CurrentState = hasBeenLoaded ? LoadState.Empty : LoadState.Initial;
                retainedGroundedSide = 0;
                TargetTilt = retainLastTiltWhenEmpty
                    ? LastNonNeutralTiltDirection > 0 ? leftGroundedTilt : rightGroundedTilt
                    : initialTilt;
            }
            else if (balance)
            {
                CurrentState = LoadState.Balanced;
                retainedGroundedSide = 0;
                TargetTilt = 0f;
            }
            else if (equalWeight)
            {
                CurrentState = LoadState.UnbalancedDualSided;
                retainedGroundedSide = 0;
                // Equal weight can rock the board, but only within the E04 gameplay envelope.
                // Recover from an existing end stop with the spring rather than clamping pose mid-frame.
                float excess = Mathf.Max(0f, Mathf.Abs(netTorque) - balanceTolerance);
                float requested = Mathf.Sign(netTorque) * equalLoadMaximumTilt * Mathf.Clamp01(excess);
                TargetTilt = Mathf.Clamp(requested, AllowedMinimumTilt, AllowedMaximumTilt);
            }
            else if (!dual && TryRetainGroundedSide(out float retainedTilt))
            {
                CurrentState = LoadState.SingleSided;
                TargetTilt = retainedTilt;
            }
            else
            {
                CurrentState = dual ? LoadState.UnbalancedDualSided : LoadState.SingleSided;
                retainedGroundedSide = 0;
                usePositionDrive = false;
                TargetTilt = CurrentTilt;
                if (Mathf.Abs(difference) > balanceThreshold)
                {
                    LastNonNeutralTiltDirection = difference > 0f ? 1 : -1;
                    TargetTilt = difference > 0f ? leftGroundedTilt : rightGroundedTilt;
                    if (dual && ((difference > 0f && LeftWeight > RightWeight) ||
                                 (difference < 0f && RightWeight > LeftWeight)))
                        CurrentState = LoadState.Counterweighted;
                    torqueDrive = difference * torqueMultiplier / angularInertia;
                }
            }
            hasBeenLoaded |= ActiveLoadCount > 0;
            usesAngleTarget = usePositionDrive;
            return usePositionDrive ? springStrength * (TargetTilt - CurrentTilt) : torqueDrive;
        }

        private bool FindSupport(PrototypeMotor player, Vector3 feet, out RaycastHit hit)
        {
            int mask = ~(1 << player.gameObject.layer);
            if (Physics.Raycast(feet + Vector3.up * .38f, Vector3.down, out hit, .55f,
                    mask, QueryTriggerInteraction.Ignore))
                return hit.rigidbody == board && hit.normal.y > .45f;

            float radius = player.GetComponent<CharacterController>().radius * .85f;
            return Physics.SphereCast(feet + Vector3.up * (.38f + radius), radius, Vector3.down,
                out hit, .55f, mask, QueryTriggerInteraction.Ignore) &&
                hit.rigidbody == board && hit.normal.y > .45f;
        }

        private void OnDrawGizmosSelected()
        {
            if (!showLoadGizmos) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(transform.position, .12f);
            var arm = transform.rotation * leftAxis.normalized * effectiveLeverArmLength;
            Gizmos.DrawLine(transform.position - arm, transform.position + arm);
            if (activeLoads == null) return;
            Gizmos.color = Color.yellow;
            for (int i = 0; i < ActiveLoadCount; i++)
            {
                var load = activeLoads[i];
                Gizmos.DrawSphere(load.Point, .065f);
                Gizmos.DrawRay(load.Point, load.Normal * .35f);
                Gizmos.DrawRay(load.Point, Vector3.down * (.15f + Mathf.Abs(load.Torque) * .2f));
            }
        }
    }
}
