using UnityEngine;

namespace TwoTails.Prototype
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PrototypeMotor : MonoBehaviour
    {
        [SerializeField, Tooltip("Child that turns to face movement. The controller root stays upright and unrotated.")] private Transform visual;
        [SerializeField, Tooltip("Camera used for screen-relative movement. Defaults to Main Camera.")] private Transform movementCamera;
        [SerializeField, Min(0f), Tooltip("Full-input movement speed in metres per second.")] private float speed = 4f;
        [SerializeField, Min(0f), Tooltip("Visual turning speed in degrees per second.")] private float turnSpeed = 720f;
        [SerializeField, Min(0f), Tooltip("Downward acceleration in metres per second squared.")] private float gravity = 24f;
        [SerializeField, Min(0.1f), Tooltip("Downhill speed in metres per second on surfaces steeper than the Character Controller Slope Limit.")]
        private float steepSlopeSlideSpeed = 3f;
        internal float FallingGravityScale { get; set; } = 1f;
        internal bool UsesLowGravity => FallingGravityScale < 1f;
        internal Vector3? ShowcaseCheckpoint { get; set; }
        internal Transform StoryCheckpoint { get; set; }
        internal bool StoryLocked { get; private set; }

        internal void SetStoryLocked(bool locked)
        {
            StoryLocked = locked;
            if (!locked) return;
            ReleaseGrip();
            ClearRope();
            ClearPendingInput();
            climbing = null;
            climbingGeometry = null;
            mantling = false;
            verticalSpeed = 0;
            ropeMomentum = Vector3.zero;
            HoldingPuzzleLever = false;
        }
        [SerializeField, Tooltip("World Y below which the controller returns to its spawn.")] private float resetHeight = -5f;

        [SerializeField, Min(0), Tooltip("Jump apex height in metres.")] private float jumpHeight=1.2f;
        [SerializeField, Min(0), Tooltip("Climb probe distance beyond controller front edge.")] private float climbDistance=0.4f;
        [SerializeField, Range(0,89), Tooltip("Maximum facing and input angle toward a vine front.")] private float climbAngle=45;
        [SerializeField, Min(0), Tooltip("Vertical climbing speed in metres per second.")] private float climbSpeed=2;
        [SerializeField, Min(1f), Tooltip("Rabbit apex height relative to the ordinary jump.")]
        private float rabbitJumpMultiplier = 2f;
        [SerializeField, Tooltip("Scale the temporary capsule visual for Rabbit. Disable for a correctly sized model.")]
        private bool scaleRabbitPlaceholder = true;
        private int jumpsUsed;
        private float rabbitTakeoffUntil;
        private bool rabbit;
        private float standingHeight, standingRadius, standingStep, standingSkin;
        private Vector3 standingCenter, visualScale, visualPosition;
        private bool jumpPending;

        public Vector3 PlaceholderScale => visualScale * (rabbit && scaleRabbitPlaceholder ? .5f : 1f);

        public void ApplySpecies(PrototypeSpecies species)
        {
            if (species != PrototypeSpecies.Monkey) { ClearRope(); climbing = null; climbingGeometry = null; mantling = false; }
            bool next = species == PrototypeSpecies.Rabbit;
            if (next == rabbit) return;
            rabbit = next;
            ClearPendingInput();
            jumpsUsed = 0;
            verticalSpeed = 0;
            climbing = null;
            controller.radius = standingRadius * (rabbit ? .5f : 1f);
            controller.height = standingHeight * (rabbit ? .5f : 1f);
            controller.skinWidth = standingSkin * (rabbit ? .5f : 1f);
            controller.stepOffset = standingStep * (rabbit ? .5f : 1f);
            controller.center = standingCenter - Vector3.up * ((standingHeight - controller.height) * .5f);
            if (visual != null)
            {
                visual.localScale = PlaceholderScale;
                visual.localPosition = visualPosition - Vector3.up *
                    (rabbit && scaleRabbitPlaceholder ? standingHeight * .25f : 0f);
            }
            GetComponent<NetworkPlayerPrototype>()?.ResizeCollisionProxy(controller);
        }
        private PrototypeClimbSurface climbing;
        private float climbReattachAt;
        private ClimbableGeometry climbingGeometry;
        private Vector3 geometryFace, geometryNormal;
        private float cylinderDirection = 1f, cylinderAngle;
        public bool IsClimbing => climbing != null || climbingGeometry != null;
        internal PrototypeClimbSurface ClimbSurface => climbing;
        internal const float MantleSeconds = .84f;
        private float mantleElapsed;
        private bool mantling;
        private Vector3 mantleStart, mantleLanding;
        internal bool IsMantling => mantling;
        internal Vector3 MantleEdge { get; private set; }
        internal float MantleProgress => mantleElapsed / MantleSeconds;
        private float deathUntil;
        public bool IsRecovering => Time.time < deathUntil;
        public int RecoveryRevision { get; private set; }
        internal bool HoldingPuzzleLever { get; set; }
        private string contextHint;
        internal string CargoPullHint { get; set; }
        internal string ContextHint { get => contextHint ?? CargoPullHint; set => contextHint = value; }
        private PrototypeMotion MonkeyMotion
        {
            get
            {
                if (Time.time < deathUntil) return PrototypeMotion.Death;
                if (HoldingPuzzleLever) return PrototypeMotion.Pull;
                if (IsGripping)
                    return gripDirection < -.1f ? PrototypeMotion.Pull : PrototypeMotion.Push;
                if (IsOnRope) return Mathf.Abs(ropeClimb) > .01f ? PrototypeMotion.Vine_Climb : PrototypeMotion.Rope;
                if (mantling) return PrototypeMotion.Climb_End;
                if (IsClimbing) return moveInput.sqrMagnitude > .01f ? PrototypeMotion.Climb : PrototypeMotion.Wall_Hang_Idle;
                if (Time.time < interactUntil && controller.isGrounded) return PrototypeMotion.Interact;
                return GroundMotion;
            }
        }
        private float gripDirection;
        private float interactUntil;
        private float woodUntil;
        private PrototypeMotion woodMotion;
        internal void ShowWoodAction(PrototypeMotion motion)
        {
            woodMotion = motion;
            woodUntil = Time.time + .62f;
        }
        internal PrototypeLever InteractionLever { get; private set; }
        internal float InteractionProgress => Mathf.Clamp01(1f - (interactUntil - Time.time) / .667f);
        internal void ShowInteraction(PrototypeLever lever, bool open)
        {
            InteractionLever = lever;
            interactUntil = Time.time + .667f;
            if (GetComponent<PrototypeAnimal>()?.Species == PrototypeSpecies.Fox && lever != null)
                lever.ShowPawToggle(open);
        }
        public PrototypeMotion Motion
        {
            get
            {
                var species = GetComponent<PrototypeAnimal>()?.Species;
                if (species == PrototypeSpecies.Monkey) return MonkeyMotion;
                if (species == PrototypeSpecies.Rabbit)
                {
                    if (Time.time < deathUntil) return PrototypeMotion.Death;
                    if (!controller.isGrounded)
                    {
                        // Use the takeoff cue briefly, then hold the Rabbit airborne
                        // pose for the rest of the jump. A second accepted impulse
                        // briefly requests the takeoff cue again.
                        if (jumpsUsed > 1 && Time.time < rabbitTakeoffUntil)
                            return PrototypeMotion.Rejump;
                        if (jumpsUsed > 0 && Time.time < rabbitTakeoffUntil)
                            return PrototypeMotion.Jump_Start;
                        return PrototypeMotion.Jump_Air;
                    }
                    if (Time.time < interactUntil) return PrototypeMotion.Interact;
                }
                if (species == PrototypeSpecies.Elephant)
                {
                    if (Time.time < deathUntil) return PrototypeMotion.Death;
                    if (Time.time < woodUntil) return woodMotion;
                    if (IsGripping) return gripDirection < -.1f ? PrototypeMotion.Pull : PrototypeMotion.Push;
                    if (Time.time < interactUntil && controller.isGrounded) return PrototypeMotion.Interact;
                }
                if (species == PrototypeSpecies.Beaver)
                {
                    if (Time.time < deathUntil) return PrototypeMotion.Death;
                    if (Time.time < woodUntil) return woodMotion;
                    if (IsGripping) return gripDirection < -.1f ? PrototypeMotion.Pull : PrototypeMotion.Push;
                    if (Time.time < interactUntil && controller.isGrounded) return PrototypeMotion.Interact;
                }
                if (species == PrototypeSpecies.Otter)
                {
                    if (Time.time < deathUntil) return PrototypeMotion.Death;
                    if (TryGetComponent<PrototypeSwimmer>(out var swimmer) && swimmer.IsSwimming)
                        return swimmer.Motion(moveInput);
                    if (IsGripping) return gripDirection < -.1f ? PrototypeMotion.Pull : PrototypeMotion.Push;
                    if (Time.time < interactUntil && controller.isGrounded) return PrototypeMotion.Interact;
                }
                if (species == PrototypeSpecies.Fox)
                {
                    if (Time.time < deathUntil) return PrototypeMotion.Death;
                    if (IsGripping) return gripDirection < -.1f ? PrototypeMotion.Pull : PrototypeMotion.Push;
                    if (Time.time < interactUntil && controller.isGrounded) return PrototypeMotion.Interact;
                }
                return IsOnRope ? PrototypeMotion.Rope : IsClimbing ? PrototypeMotion.Climb : GroundMotion;
            }
        }
        private PrototypeMotion GroundMotion => controller!=null && !controller.isGrounded ? (verticalSpeed>0 ? PrototypeMotion.Jump : PrototypeMotion.Fall) : moveInput.sqrMagnitude>0.01f ? PrototypeMotion.Run : PrototypeMotion.Idle;
        private void LateUpdate() { if(TryGetComponent<PrototypeAnimal>(out var animal)) animal.ApplyMotion(Motion); }
        public float VerticalSpeed => verticalSpeed;
        public void RequestJump() { if(IsOnRope || IsClimbing || (controller!=null && (rabbit ? jumpsUsed < 2 : controller.isGrounded) && GetComponent<PrototypeSwimmer>()?.IsSwimming!=true)) jumpPending=true; }
        public void ClearPendingInput() { ReleaseGrip(); jumpPending=false; moveInput=Vector2.zero; ropeClimb=0f; GetComponent<PrototypeSwimmer>()?.ClearInput(); }

        private PrototypeGripBlock grip;
        private Vector3 gripOffset;
        private float nextGripSend;
        internal float GripSpeed => speed;
        public bool IsGripping => grip != null;
        internal Transform GrippedBlock => grip != null ? grip.transform : null;
        public Vector3 GripPoint => grip != null ? grip.GetComponent<BoxCollider>().ClosestPoint(transform.position + Vector3.up) : transform.position;

        internal bool TryGrip()
        {
            if (IsGripping) return true;
            if (IsClimbing || IsOnRope || !controller.isGrounded) return false;
            float nearest = float.PositiveInfinity;
            foreach (var candidate in FindObjectsByType<PrototypeGripBlock>())
            {
                float distance = (candidate.GetComponent<BoxCollider>().ClosestPoint(transform.position + Vector3.up) - transform.position - Vector3.up).sqrMagnitude;
                if (distance >= nearest || !candidate.CanReach(this, true)) continue;
                nearest = distance;
                grip = candidate;
            }
            if (grip == null) return false;
            gripOffset = transform.position - grip.transform.position;
            gripDirection = 0f;
            climbing = null;
            ClearRope();
            jumpPending = false;
            nextGripSend = 0;
            grip.Submit(this, true, Vector3.zero);
            return true;
        }

        internal void ReleaseGrip()
        {
            if (grip != null) grip.Submit(this, false, Vector3.zero);
            grip = null;
        }
        public event System.Action<ControllerColliderHit> CollisionContact;

        private Vector3 teammateSlide;
        private float teammateSlideUntil;

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (verticalSpeed <= 0f && hit.normal.y > .35f &&
                hit.collider.GetComponentInParent<PrototypeMotor>() is { } teammate && teammate != this)
            {
                var away = Vector3.ProjectOnPlane(transform.position - teammate.transform.position, Vector3.up);
                teammateSlide = away.sqrMagnitude > .001f ? away.normalized : transform.right;
                teammateSlideUntil = Time.time + .25f;
            }
            if (hit.collider.TryGetComponent<CooperativeWeightBox>(out var box)) box.Push(this);
            if (hit.collider.TryGetComponent<ElephantFreePushBlock>(out var freeBlock)) freeBlock.TryPush(this, hit.moveDirection);
            CollisionContact?.Invoke(hit);
        }
        public void Warp(Vector3 position){RecoveryRevision++;HoldingPuzzleLever=false;ClearRope();GetComponent<PrototypeSwimmer>()?.ResetState();ClearPendingInput();climbing=null;climbingGeometry=null;mantling=false;climbReattachAt=0;verticalSpeed=0;jumpsUsed=0;controller.enabled=false;transform.position=position;controller.enabled=true;}
        public void Ride(Vector3 delta){if(enabled&&controller.enabled&&!IsClimbing&&verticalSpeed<=0)controller.Move(delta);}
        public void ResetToSpawn()
        {
            RecoveryRevision++;
            HoldingPuzzleLever = false;
            ClearRope(); ClearPendingInput(); GetComponent<PrototypeSwimmer>()?.ResetState(); climbing=null; climbingGeometry=null; mantling=false; climbReattachAt=0; verticalSpeed=0; jumpsUsed=0;
            controller.enabled=false; transform.position=ShowcaseCheckpoint ?? spawnPosition; controller.enabled=true;
        }

        public void FallDeath()
        {
            if (!UsesLowGravity) DieAndRespawn(null);
        }

        public void DieAndRespawn(Transform destination)
        {
            if (StoryLocked || IsRecovering || !isActiveAndEnabled || !controller.enabled) return;
            deathUntil = Time.time + .65f;
            ReturnToCheckpoint(destination);
        }

        private void ReturnToCheckpoint(Transform destination)
        {
            if (StoryCheckpoint != null)
            {
                Warp(StoryCheckpoint.position);
                Facing.rotation = StoryCheckpoint.rotation;
            }
            else if (destination != null && !ShowcaseCheckpoint.HasValue) Warp(destination.position);
            else ResetToSpawn();
        }

        public bool CanLoadMovingSupport => isActiveAndEnabled && controller != null && controller.enabled &&
            controller.isGrounded && !IsRecovering && verticalSpeed <= 0f && !IsOnRope && !IsClimbing && !IsGripping;

        internal bool CanFollowSeesaw => isActiveAndEnabled && controller != null && controller.enabled &&
            !jumpPending && !IsRecovering && verticalSpeed <= 0f && !IsOnRope && !IsClimbing && !IsGripping;
        internal const float RopeGripHeight = 1.25f;
        private PrototypeSwingRope rope, releasedRope;
        private float ropeDepth, ropeClimb, regrabAt;
        private Vector3 ropeMomentum;
        public bool IsOnRope => rope != null && rope.Ready;
        public Vector3 RopeGripPoint => IsOnRope ? rope.Point(ropeDepth) : transform.position + Vector3.up * RopeGripHeight;
        internal Vector3 RopeGripUp => IsOnRope
            ? (rope.Point(Mathf.Max(.1f, ropeDepth - .15f)) - rope.Point(Mathf.Min(rope.Length, ropeDepth + .15f))).normalized
            : Vector3.up;

        public void SetRopeClimb(bool up, bool down) => ropeClimb = (up ? 1f : 0f) - (down ? 1f : 0f);

        private void ClearRope()
        {
            rope = releasedRope = null;
            ropeMomentum = Vector3.zero;
            ropeClimb = 0f;
        }

        private bool MoveOnRope(Vector3 direction, float dt)
        {
            if (GetComponent<PrototypeAnimal>()?.Species != PrototypeSpecies.Monkey) return false;
            if (!IsOnRope) rope = null;
            if (rope == null && !controller.isGrounded && !IsClimbing)
            {
                Vector3 hand = transform.position + Vector3.up * RopeGripHeight;
                float best = .58f * .58f;
                foreach (var candidate in PrototypeSwingRope.Active)
                {
                    if (!candidate.Ready || (candidate == releasedRope && Time.time < regrabAt)) continue;
                    float depth = candidate.DepthAt(hand);
                    Vector3 grip = candidate.Point(depth);
                    float distance = (hand - grip).sqrMagnitude;
                    if (distance >= best || Physics.Linecast(hand, grip, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore))
                        continue;
                    best = distance;
                    rope = candidate;
                    ropeDepth = depth;
                }
                if (rope != null)
                {
                    verticalSpeed = 0f;
                    ropeMomentum = Vector3.zero;
                    jumpPending = false;
                }
            }
            if (rope == null) return false;
            float minimumDepth = Mathf.Min(.6f, rope.Length);
            float nextDepth = Mathf.Clamp(ropeDepth - ropeClimb * rope.ClimbSpeed * dt, minimumDepth, rope.Length);
            Vector3 desiredFeet = rope.Point(nextDepth) - Vector3.up * RopeGripHeight;
            Vector3 correction = desiredFeet - transform.position;
            // A discontinuous grip pose must not become a long CharacterController sweep.
            if (correction.sqrMagnitude > .75f * .75f)
            {
                DetachRope();
                verticalSpeed = 0f;
                ropeMomentum = Vector3.zero;
                jumpPending = false;
                return false;
            }
            if (jumpPending)
            {
                float jumpSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
                // Chain constraint corrections can inflate the sampled release velocity.
                Vector3 release = Vector3.ClampMagnitude(rope.Velocity(ropeDepth), speed);
                ropeMomentum = Vector3.ProjectOnPlane(release, Vector3.up);
                verticalSpeed = jumpSpeed + Mathf.Clamp(release.y, -jumpSpeed * .5f, jumpSpeed * .5f);
                DetachRope();
                jumpPending = false;
                controller.Move((ropeMomentum + direction * speed + Vector3.up * verticalSpeed) * dt);
                return true;
            }

            controller.Move(correction);
            if ((transform.position - desiredFeet).sqrMagnitude < .04f) ropeDepth = nextDepth;
            else if ((transform.position - desiredFeet).sqrMagnitude > .7f)
            {
                DetachRope();
                return false;
            }
            rope.Drive(this, direction);
            return true;
        }

        private void DetachRope()
        {
            releasedRope = rope;
            regrabAt = Time.time + .32f;
            rope = null;
        }

        private bool ClearAt(Vector3 feet)
        {
            foreach(var hit in Physics.OverlapCapsule(feet+Vector3.up*(controller.radius+0.06f),feet+Vector3.up*(controller.height-controller.radius),controller.radius*0.95f,~0,QueryTriggerInteraction.Ignore))
                if(!hit.transform.IsChildOf(transform)) return false;
            return true;
        }
        private bool Climb(Vector3 direction,float dt)
        {
            if (!IsClimbing && Time.time>=climbReattachAt && TryGetComponent<PrototypeAnimal>(out var animal) && animal.Species==PrototypeSpecies.Monkey && direction.sqrMagnitude>0.1f)
            {
                var origin=transform.position+Vector3.up;
                if(Physics.Raycast(origin,direction.normalized,out var hit,controller.radius+climbDistance,~(1<<gameObject.layer),QueryTriggerInteraction.Ignore))
                {
                    var surface=hit.collider.GetComponent<PrototypeClimbSurface>();
                    if(surface!=null && surface.HasLanding && Vector3.Dot(hit.normal,surface.Normal)>0.9f && Vector3.Angle(Facing.forward,-surface.Normal)<=climbAngle && Vector3.Angle(direction,-surface.Normal)<=climbAngle)
                        climbing=surface;
                    var geometry = hit.collider.GetComponentInParent<ClimbableGeometry>();
                    if (climbing == null && geometry != null &&
                        Vector3.Angle(direction, -hit.normal) <= climbAngle &&
                        geometry.TryAttach(hit, out geometryFace))
                    {
                        climbingGeometry = geometry;
                        geometryNormal = hit.normal;
                        Vector3 local = geometry.transform.InverseTransformPoint(hit.point);
                        cylinderAngle = Mathf.Atan2(local.z, local.x);
                        Vector3 entryTangent = geometry.transform.TransformVector(new Vector3(-local.z, 0, local.x));
                        cylinderDirection = Vector3.Dot(entryTangent, ClimbCameraRight) < 0 ? -1f : 1f;
                    }
                }
            }
            if (climbingGeometry != null) return MoveOnGeometry(dt);
            if(climbing==null)return false;
            if(jumpPending)
            {
                Vector3 away=climbing.Normal;
                climbing=null;climbReattachAt=Time.time+.3f;jumpPending=false;
                verticalSpeed=Mathf.Sqrt(2f*gravity*jumpHeight);
                controller.Move((away*speed*.5f+Vector3.up*verticalSpeed)*dt);
                return true;
            }
            verticalSpeed=0;
            // The input axes retain their screen meaning while the monkey is attached.
            Vector3 tangent=Vector3.Cross(Vector3.up,climbing.Normal).normalized;
            Vector3 cameraRight=movementCamera!=null?Vector3.ProjectOnPlane(movementCamera.right,Vector3.up).normalized:Vector3.right;
            if(Vector3.Dot(tangent,cameraRight)<0)tangent=-tangent;
            Vector2 climbAxes=Vector2.ClampMagnitude(moveInput,1f);
            Vector3 lateral=climbing.ConstrainWallDelta(transform.position,tangent*climbAxes.x*climbSpeed*dt,controller.radius);
            controller.Move(lateral);
            if(climbAxes.y<=0f)
            {
                float floor=climbing.GetComponent<BoxCollider>().bounds.min.y;
                if(climbAxes.y<0f)controller.Move(Vector3.down*Mathf.Min(-climbAxes.y*climbSpeed*dt,Mathf.Max(0f,transform.position.y-floor)));
                return true;
            }
            Vector3 target=climbing.Landing+Vector3.Project(transform.position-climbing.Landing,tangent);
            float grabHeight = target.y - .90f;
            if(transform.position.y>=grabHeight-.03f)
            {
                Vector3 lift = new Vector3(transform.position.x, target.y+.10f, transform.position.z);
                if(ClearAt(lift) && ClearAt(target) && Physics.Raycast(target+Vector3.up*.1f,Vector3.down,.2f,
                    ~(1<<gameObject.layer),QueryTriggerInteraction.Ignore))
                {
                    var wall = climbing.GetComponent<BoxCollider>();
                    Vector3 edge = wall.ClosestPoint(lift);
                    MantleEdge = new Vector3(edge.x, target.y, edge.z);
                    mantleStart = transform.position;
                    mantleLanding = target;
                    mantleElapsed = 0f;
                    mantling = true;
                    Facing.rotation = Quaternion.LookRotation(-climbing.Normal);
                }
                return true;
            }
            controller.Move(Vector3.up*Mathf.Min(climbAxes.y*climbSpeed*dt,grabHeight-transform.position.y));
            return true;
        }

        private Vector3 ClimbCameraRight => movementCamera != null ? movementCamera.right : Vector3.right;

        private bool MoveOnGeometry(float dt)
        {
            if (!climbingGeometry.isActiveAndEnabled || !climbingGeometry.Solid.enabled ||
                GetComponent<PrototypeAnimal>()?.Species != PrototypeSpecies.Monkey)
            {
                climbingGeometry = null;
                return false;
            }
            if (jumpPending)
            {
                climbingGeometry = null;
                climbReattachAt = Time.time + .3f;
                jumpPending = false;
                verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
                controller.Move((geometryNormal * speed * .5f + Vector3.up * verticalSpeed) * dt);
                return true;
            }
            verticalSpeed = 0f;
            Vector3 feet = transform.position;
            float nextAngle = cylinderAngle;
            Vector3 goal = climbingGeometry.Step(feet, geometryFace, Vector2.ClampMagnitude(moveInput, 1f),
                climbSpeed * dt, controller.radius + controller.skinWidth, ClimbCameraRight, cylinderDirection,
                ref nextAngle, out Vector3 nextNormal, out Vector3 edge, out bool atTop);
            controller.Move(Vector3.ClampMagnitude(goal - feet, Mathf.Max(.025f, climbSpeed * dt * 2f)));
            if ((transform.position - goal).sqrMagnitude < .01f)
            {
                cylinderAngle = nextAngle;
                geometryNormal = nextNormal;
            }
            Vector3 facing = Vector3.ProjectOnPlane(-geometryNormal, Vector3.up);
            if (facing.sqrMagnitude > .001f) Facing.rotation = Quaternion.LookRotation(facing);
            if ((transform.position - goal).sqrMagnitude > .09f || !atTop) return true;

            // Step onto the cap beside the current grip, preserving the wall lane or cylinder azimuth.
            if (facing.sqrMagnitude < .001f) return true;
            Vector3 inward = facing.normalized;
            float fullInset = controller.radius + controller.skinWidth;
            // A scaled or thin cap may end before the preferred inset.
            for (int attempt = 0; attempt < 5; attempt++)
            {
                float inset = fullInset * (1f - attempt * .2f);
                Vector3 nearEdge = edge + inward * inset;
                // The walkable deck can sit above the climb collider's cap.
                var landingRay = new Ray(nearEdge + Vector3.up * .75f, Vector3.down);
                if (!Physics.Raycast(landingRay, out var hit, .95f, ~(1 << gameObject.layer),
                        QueryTriggerInteraction.Ignore) ||
                    Vector3.Angle(hit.normal, Vector3.up) > controller.slopeLimit) continue;
                Vector3 landing = hit.point + Vector3.up * .015f;
                Vector3 lift = new Vector3(transform.position.x, landing.y + .10f, transform.position.z);
                if (!ClearAt(lift) || !ClearAt(landing)) continue;
                BeginGeometryMantle(edge, landing);
                break;
            }
            return true;
        }

        private void BeginGeometryMantle(Vector3 edge, Vector3 landing)
        {
            MantleEdge = edge;
            mantleStart = transform.position;
            mantleLanding = landing;
            mantleElapsed = 0;
            mantling = true;
        }

        private void MoveMantle(float dt)
        {
            if (!IsClimbing) { mantling = false; return; }
            jumpPending = false;
            mantleElapsed += dt;
            float phase = Mathf.Clamp01(MantleProgress);
            Vector3 high = new Vector3(mantleStart.x, mantleLanding.y+.10f, mantleStart.z);
            Vector3 across = mantleLanding + Vector3.up*.10f;
            Vector3 desired = phase < .50f
                ? Vector3.Lerp(mantleStart, high, Mathf.SmoothStep(0f, 1f, phase/.50f))
                : phase < .87f
                    ? Vector3.Lerp(high, across, Mathf.SmoothStep(0f, 1f, (phase-.50f)/.37f))
                    : Vector3.Lerp(across, mantleLanding, Mathf.SmoothStep(0f, 1f, (phase-.87f)/.13f));
            controller.Move(desired-transform.position);
            if (phase < 1f && (desired-transform.position).sqrMagnitude < .04f) return;
            mantling = false;
            climbing = null;
            climbingGeometry = null;
            climbReattachAt = Time.time+.30f;
        }

        public Transform Facing => visual != null ? visual : transform;

        private CharacterController controller;
        private Vector3 spawnPosition;
        private Vector2 moveInput;
        private float verticalSpeed;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            standingHeight = controller.height;
            standingRadius = controller.radius;
            standingStep = controller.stepOffset;
            standingSkin = controller.skinWidth;
            standingCenter = controller.center;
            visualScale = visual != null ? visual.localScale : Vector3.one;
            visualPosition = visual != null ? visual.localPosition : Vector3.zero;
            spawnPosition = transform.position;
            if (movementCamera == null && Camera.main != null)
                movementCamera = Camera.main.transform;
        }

        // Local or future remote input can drive the same motor.
        public void SetMoveInput(Vector2 input)
        {
            moveInput = Vector2.ClampMagnitude(input, 1f);
        }

        public void SetLocalContext(Transform camera)
        {
            movementCamera = camera;
            spawnPosition = transform.position;
        }

        private void OnDisable()
        {
            ClearRope(); ClearPendingInput(); climbing=null; climbingGeometry=null; mantling=false;
            verticalSpeed = 0f;
        }

        internal Vector3 WorldMoveIntent
        {
            get
            {
                var forward = movementCamera == null ? Vector3.forward :
                    Vector3.ProjectOnPlane(movementCamera.forward, Vector3.up).normalized;
                if (forward.sqrMagnitude < .001f) forward = Vector3.forward;
                return forward * moveInput.y + Vector3.Cross(Vector3.up, forward) * moveInput.x;
            }
        }

        private bool TryGetSteepGround(out Vector3 normal)
        {
            normal = Vector3.up;
            if (verticalSpeed > 0f) return false;

            float radius = controller.radius;
            Vector3 lowerSphere = transform.TransformPoint(controller.center)
                - Vector3.up * Mathf.Max(0f, controller.height * .5f - radius);
            const float lift = .12f;
            int mask = ~(1 << gameObject.layer);
            float reach = lift + (controller.isGrounded ? controller.skinWidth + .14f : .12f);
            if (!Physics.SphereCast(lowerSphere + Vector3.up * lift, radius * .95f, Vector3.down,
                    out var hit, reach, mask, QueryTriggerInteraction.Ignore))
                return false;

            // Sphere casts can return a blended normal at a mesh edge.
            if (hit.collider.Raycast(new Ray(hit.point + hit.normal * .1f, -hit.normal), out var face, .2f))
                hit = face;

            normal = hit.normal;
            return normal.y > .1f && Vector3.Angle(normal, Vector3.up) > controller.slopeLimit;
        }

        private void Update()
        {
            if (StoryLocked || IsRecovering)
            {
                ClearPendingInput();
                return;
            }
            if (mantling && IsClimbing) { MoveMantle(Time.deltaTime); return; }
            mantling = false;
            if(GetComponent<AnimalMechanicsActor>()?.Locked==true){ClearRope();ClearPendingInput();return;}
            if (transform.position.y < resetHeight)
            {
                if (UsesLowGravity) ReturnToCheckpoint(null);
                else FallDeath();
                return;
            }

            Vector3 forward = movementCamera == null
                ? Vector3.forward
                : Vector3.ProjectOnPlane(movementCamera.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f)
                forward = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = forward * moveInput.y + right * moveInput.x;

            if (grip != null)
            {
                if (!grip.CanReach(this, false)) ReleaseGrip();
                else
                {
                    jumpPending = false;
                    float intent = Vector3.Dot(direction, Facing.forward);
                    if (Mathf.Abs(intent) > .1f) gripDirection = intent;
                    if (Time.unscaledTime >= nextGripSend)
                    {
                        grip.Submit(this, true, direction);
                        nextGripSend = Time.unscaledTime + .035f;
                    }
                    controller.Move(Vector3.ProjectOnPlane(grip.transform.position + gripOffset - transform.position, Vector3.up));
                    return;
                }
            }

            float deltaTime = Time.deltaTime;
            TwoTails.Adventure.SanctuaryDam.Active?.RequestPush(this, direction);
            if(GetComponent<PrototypeSwimmer>()?.Move(direction,deltaTime,controller)==true){jumpPending=false;climbing=null;climbingGeometry=null;mantling=false;verticalSpeed=0;if(visual!=null&&direction.sqrMagnitude>.0001f)visual.rotation=Quaternion.RotateTowards(visual.rotation,Quaternion.LookRotation(direction),turnSpeed*deltaTime);return;}
            if (MoveOnRope(direction, deltaTime)) return;
            if(Climb(direction,deltaTime))return;
            if (TryGetSteepGround(out var groundNormal))
            {
                jumpPending = false;
                verticalSpeed = -2f;
                ropeMomentum = Vector3.zero;
                Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, groundNormal).normalized;
                Vector3 alongSlope = Vector3.ProjectOnPlane(direction * speed, groundNormal);
                alongSlope -= downhill * Mathf.Min(0f, Vector3.Dot(alongSlope, downhill));
                float stepOffset = controller.stepOffset;
                controller.stepOffset = 0f;
                controller.Move((alongSlope + downhill * steepSlopeSlideSpeed - Vector3.up) * deltaTime);
                controller.stepOffset = stepOffset;
                return;
            }
            bool slidingOffPlayer = Time.time < teammateSlideUntil;
            bool jump=jumpPending && !slidingOffPlayer && (rabbit ? jumpsUsed < 2 : controller.isGrounded); jumpPending=false;
            verticalSpeed = controller.isGrounded && verticalSpeed <= 0f
                ? -2f
                : verticalSpeed - gravity * FallingGravityScale * deltaTime;
            if (jump)
            {
                jumpsUsed++;
                if (rabbit) rabbitTakeoffUntil = Time.time + .16f;
                verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight * (rabbit ? rabbitJumpMultiplier : 1f));
            }
            AnimalMechanicsWorld.Instance?.RequestHeavyPush(this, direction);
            Vector3 planarVelocity = slidingOffPlayer ? teammateSlide * Mathf.Max(3f, speed) : direction * speed + ropeMomentum;
            CollisionFlags collisions = controller.Move((planarVelocity + Vector3.up * verticalSpeed) * deltaTime);
            if ((collisions & CollisionFlags.Above)!=0 && verticalSpeed>0) verticalSpeed=0;
            if (!jump && Time.time >= teammateSlideUntil && verticalSpeed <= 0f && (collisions & CollisionFlags.Below) != 0)
            {
                verticalSpeed = -2f;
                ropeMomentum = Vector3.zero;
                jumpsUsed = 0;
            }

            if (visual != null && direction.sqrMagnitude > 0.0001f)
                visual.rotation = Quaternion.RotateTowards(visual.rotation,
                    Quaternion.LookRotation(direction), turnSpeed * deltaTime);
        }
    }
}




