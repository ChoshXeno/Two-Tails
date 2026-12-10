using TwoTails.Prototype;
using UnityEngine;

namespace TwoTails.Level1
{
    public sealed class Level1Traversal : MonoBehaviour
    {
        private const float MotionRestToleranceSquared = .0001f;

        [System.Serializable]
        public sealed class Motion
        {
            public Transform mover, destination;
            public float speed = 2f;
            [Min(.01f)] public float acceleration = 4f;
            [Min(0f)] public float releaseDelay;
            [Min(0f)] public float retractSpeed;
            [Range(0,2)] public int symbol;
            public bool activeAtStart;
            internal Vector3 rest;
            internal bool active;
            [System.NonSerialized] internal float releaseTime;
            [System.NonSerialized] internal Vector3 velocity;
            internal bool IsConfigured => mover != null && destination != null;
            internal bool IsAwayFromRest => IsConfigured &&
                (mover.position - rest).sqrMagnitude >= MotionRestToleranceSquared;
        }

        [SerializeField] private PrototypeMotor[] players;
        [SerializeField] private Transform foxLever, riverReturnLever, canopyLever;
        [SerializeField, Min(.1f)] private float holdLeverRange = 2.4f;
        [SerializeField] private Motion[] stones;
        [SerializeField] private Motion riverLift, canopyCar, ferry;
        [SerializeField] private BoxCollider rescueArea, ferryBoarding, summit;
        [SerializeField] private GameObject trappedOtter;
        [SerializeField] private Transform beaver;
        [SerializeField, Min(.1f)] private float rescueHoldSeconds = 1.4f;
        [SerializeField, Min(0f)] private float rescueReleaseDistance = .6f;
        [SerializeField] private Transform rescueLog, releasedLogPose;
        [SerializeField] private float trappedOtterTilt = 53.9f;
        private Vector3 rescueLogStart;
        private Quaternion rescueLogRotation, otterRestRotation;
        private float rescueReleasedAt;
        private bool rescueSplashPlayed;
        [SerializeField] private BoxCollider[] symbolPlates;
        [SerializeField, Min(0f)] private float symbolPlatePressDepth = .035f;
        private Transform[] symbolPlateVisuals;
        private Vector3[] symbolPlateRest;
        internal int SymbolPlateMask { get; private set; }
        internal PrototypeMotor[] AudioPlayers => players;
        internal Motion[] AudioLogs => symbolLogs;
        internal BoxCollider[] AudioSymbolPlates => symbolPlates;
        internal Motion AudioRescueFloat => ferry;
        internal Motion AudioElevator => riverLift;
        internal Motion AudioCableCar => canopyCar;
        private Level1GameplayAudio gameplayAudio;
        [SerializeField] private Motion[] symbolLogs;
        private bool rescued;
        private bool complete;
        private bool stoneSwapRequested;
        internal bool FirstStoneSwapCompleted { get; private set; }
        internal bool OtterRescued => rescued;
        internal bool FerryCompleted { get; private set; }

        internal bool WantsGameplayInteract(PrototypeMotor actor) =>
            actor == players[0] && Near(actor, foxLever) ||
            actor == players[1] && (InHoldRange(actor, riverReturnLever) || InHoldRange(actor, canopyLever)) ||
            !rescued && rescueArea != null && Inside(rescueArea, actor);
        private float rescueHold, ferryAbsence;
        private bool ferryDeparted;
        private Animator otterAnimator;
        private bool otterPushing;
        private Vector3 otterStart;
        private Renderer ferryDeckVisual;
        [SerializeField, Min(0f)] private float otterPushGap = .65f;
        [SerializeField, Min(0f)] private float otterBelowDeckTop = .7f;
        private UnityEngine.UI.Text dialogue;
        private float dialogueEnd;
        private PrototypeLocalInput foxInput, monkeyInput;
        private Motion heldPlatform;
        private Transform heldLever;
        private bool previouslyHeld;
        private Transform foxLeverHandle, riverLeverHandle, canopyLeverHandle;
        private int holdRecoveryRevision;
        public bool BeaverInteractionComplete => complete;
        internal string OnlineDialogue => dialogue != null && Time.time <= dialogueEnd ? dialogue.text : "";

        private void Awake()
        {
            gameplayAudio = GetComponent<Level1GameplayAudio>();
            CacheSymbolPlateVisuals();
            for (int i = 0; i < stones.Length; i++) Initialize(stones[i], $"Stones [{i}]");
            for (int i = 0; i < symbolLogs.Length; i++) Initialize(symbolLogs[i], $"Symbol Logs [{i}]");
            Initialize(riverLift, "River Lift");
            Initialize(canopyCar, "Canopy Car");
            Initialize(ferry, "Ferry");
            if (ferry != null && ferry.IsConfigured)
                ferryDeckVisual = ferry.mover.Find("WoodenRaft")?.GetComponentInChildren<Renderer>();
            otterStart = trappedOtter.transform.position;
            otterRestRotation = trappedOtter.transform.rotation;
            otterAnimator = trappedOtter.GetComponentInChildren<Animator>();
            if (rescueLog != null && releasedLogPose != null)
            {
                rescueLogStart = rescueLog.position;
                rescueLogRotation = rescueLog.rotation;
                trappedOtter.transform.rotation = otterRestRotation * Quaternion.Euler(0f, 0f, trappedOtterTilt);
                if (otterAnimator != null) otterAnimator.Play("Otter_Run");
            }
            foxInput = players[0].GetComponent<PrototypeLocalInput>();
            monkeyInput = players[1].GetComponent<PrototypeLocalInput>();
            holdRecoveryRevision = players[1].RecoveryRevision;
            foxLeverHandle = FindHandle(foxLever);
            riverLeverHandle = FindHandle(riverReturnLever);
            canopyLeverHandle = FindHandle(canopyLever);
        }

        private void CacheSymbolPlateVisuals()
        {
            symbolPlateVisuals = new Transform[symbolPlates.Length];
            symbolPlateRest = new Vector3[symbolPlates.Length];
            for (int i = 0; i < symbolPlates.Length; i++)
            {
                var sensor = symbolPlates[i];
                if (sensor == null || sensor.transform.parent == null) continue;
                float nearest = float.PositiveInfinity;
                foreach (Transform plate in sensor.transform.parent)
                {
                    if (!plate.name.StartsWith("Start ") && !plate.name.StartsWith("Finish ")) continue;
                    var visual = plate.Find("Surface • " + plate.name);
                    if (visual == null) continue;
                    float distance = (visual.position - sensor.bounds.center).sqrMagnitude;
                    if (distance >= nearest) continue;
                    nearest = distance;
                    symbolPlateVisuals[i] = visual;
                    symbolPlateRest[i] = visual.localPosition;
                }
            }
        }

        private void LateUpdate() => UpdateSymbolPlateVisuals(SymbolPlateMask, Time.deltaTime);

        internal void UpdateSymbolPlateVisuals(int mask, float deltaTime)
        {
            gameplayAudio?.PlateMask(symbolPlates, mask, true);
            if (symbolPlateVisuals == null) return;
            float blend = 1f - Mathf.Exp(-24f * deltaTime);
            for (int i = 0; i < symbolPlateVisuals.Length; i++)
            {
                var visual = symbolPlateVisuals[i];
                if (visual == null) continue;
                Vector3 target = symbolPlateRest[i];
                if ((mask & (1 << i)) != 0)
                    target += visual.parent.InverseTransformVector(Vector3.down * symbolPlatePressDepth);
                visual.localPosition = Vector3.Lerp(visual.localPosition, target, blend);
            }
        }

        private static Transform FindHandle(Transform lever) =>
            lever != null ? lever.Find("Articulated Lever/Handle Pivot") : null;

        private static void AnimateHandle(Transform handle, bool engaged)
        {
            if (handle == null) return;
            var target = Quaternion.Euler(0f, 0f, engaged ? 40f : -40f);
            handle.localRotation = Quaternion.RotateTowards(handle.localRotation, target, 240f * Time.fixedDeltaTime);
        }
        private void Initialize(Motion motion, string label)
        {
            if (motion == null || !motion.IsConfigured)
            {
                Debug.LogWarning($"Level 1 Traversal: {label} needs a Mover and Destination. This motion was skipped.", this);
                return;
            }
            motion.rest = motion.mover.position;
            motion.active = motion.activeAtStart;
        }
        private void OnEnable()
        {
            if (foxInput != null) foxInput.InteractionPressed += FoxInteract;
            if (monkeyInput != null) monkeyInput.InteractionPressed += MonkeyInteract;
        }
        private void OnDisable()
        {
            if (foxInput != null) foxInput.InteractionPressed -= FoxInteract;
            if (monkeyInput != null) monkeyInput.InteractionPressed -= MonkeyInteract;
            CancelHold();
            foreach (var player in players)
                if (player != null) player.ContextHint = null;
        }
        private void FoxInteract()
        {
            if (Near(players[0], foxLever))
            {
                gameplayAudio?.LeverUsed(foxLever.position);
                Vector3 swapCenter = Vector3.zero;
                int movingStones = 0;
                foreach (var stone in stones)
                    if (stone != null && stone.IsConfigured)
                    {
                        stone.active = !stone.active;
                        if ((stone.destination.position - stone.rest).sqrMagnitude > .0025f)
                        {
                            stoneSwapRequested = true;
                            swapCenter += stone.mover.position;
                            movingStones++;
                        }
                    }
                if (movingStones > 0) gameplayAudio?.StonesSwapped(swapCenter / movingStones);
                return;
            }
            InteractWithBeaver(players[0]);
        }
        private void MonkeyInteract()
        {
            InteractWithBeaver(players[1]);
        }
        private void CancelHold()
        {
            if (heldPlatform != null) heldPlatform.active = false;
            heldPlatform = null;
            heldLever = null;
            if (players.Length > 1 && players[1] != null) players[1].HoldingPuzzleLever = false;
        }
        private void SampleHold()
        {
            var monkey = players[1];
            bool pressed = monkeyInput != null && monkeyInput.IsInteractHeld;
            bool reset = holdRecoveryRevision != monkey.RecoveryRevision;
            holdRecoveryRevision = monkey.RecoveryRevision;
            bool valid = pressed && !reset && monkey.isActiveAndEnabled && !monkey.IsRecovering &&
                !monkey.IsClimbing && !monkey.IsOnRope && !monkey.IsGripping;
            if (!valid || (heldPlatform != null && !InHoldRange(monkey, heldLever))) CancelHold();
            else if (!previouslyHeld)
            {
                if (InHoldRange(monkey, riverReturnLever)) { heldLever = riverReturnLever; heldPlatform = riverLift; }
                else if (InHoldRange(monkey, canopyLever)) { heldLever = canopyLever; heldPlatform = canopyCar; }
                if (heldPlatform != null && heldPlatform.IsConfigured)
                {
                    heldPlatform.active = true;
                    gameplayAudio?.LeverUsed(heldLever.position);
                    monkey.HoldingPuzzleLever = true;
                }
                else CancelHold();
            }
            previouslyHeld = pressed;
        }
        private bool InHoldRange(PrototypeMotor actor, Transform lever) =>
            lever != null && lever.gameObject.activeInHierarchy &&
            (actor.transform.position - lever.position).sqrMagnitude <= holdLeverRange * holdLeverRange;
        private void InteractWithBeaver(PrototypeMotor player)
        {
            if (complete || beaver == null || !Near(player, beaver) ||
                player.GetComponent<PrototypeLocalInput>()?.Story != null) return;
            complete = true;
            Say("Otter is safe? Thank goodness!\nLet's go back to the Sanctuary together.", 5f);
        }
        private void Say(string message, float duration)
        {
            if (foxInput != null && foxInput.Story != null) return;
            if (dialogue == null)
            {
                var canvas = PrototypeTestMenu.CanvasRoot("Level 1 Dialogue");
                canvas.transform.SetParent(transform, false);
                dialogue = PrototypeTestMenu.TextAt(canvas.transform, "", new Vector2(.5f,.20f), new Vector2(960,110), 30);
            }
            dialogue.text = message;
            dialogueEnd = Time.time + duration;
        }
        private static bool Near(PrototypeMotor motor, Transform control) =>
            control != null && (motor.transform.position - control.position).sqrMagnitude < 5.76f;
        private static bool Inside(BoxCollider box, PrototypeMotor player)
        {
            Vector3 p = box.transform.InverseTransformPoint(player.transform.position) - box.center;
            Vector3 h = box.size * .5f;
            return Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.y) <= h.y && Mathf.Abs(p.z) <= h.z;
        }
        private void FixedUpdate()
        {
            SampleHold();
            bool stonesEngaged = false;
            foreach (var stone in stones)
                if (stone != null && stone.IsConfigured && stone.active) { stonesEngaged = true; break; }
            AnimateHandle(foxLeverHandle, stonesEngaged);
            AnimateHandle(riverLeverHandle, heldLever != null && heldLever == riverReturnLever);
            AnimateHandle(canopyLeverHandle, heldLever != null && heldLever == canopyLever);
            for (int i = 0; i < players.Length; i++)
                players[i].ContextHint = ferry != null && ferry.IsConfigured && !rescued && Inside(rescueArea, players[i])
                    ? (rescueHold > 0f
                        ? $"Freeing Otter… {Mathf.FloorToInt(100f * rescueHold / rescueHoldSeconds)}%"
                        : i == 0 ? "Both players: hold Interact to free Otter. (E)" : "Both players: hold Interact to free Otter. (0)")
                    : rescued && rescueLog != null && releasedLogPose != null &&
                      Time.time - rescueReleasedAt < .85f && Inside(rescueArea, players[i])
                        ? "Freeing Otter… 100%"
                    : i == 1 && (InHoldRange(players[i], riverReturnLever) || InHoldRange(players[i], canopyLever))
                        ? "Hold 0 to operate the lever." : null;
            foreach (var stone in stones)
            {
                if (stone == null || !stone.IsConfigured) continue;
                Step(stone);
                float low = Mathf.Min(stone.rest.y, stone.destination.position.y);
                if (stone.mover.TryGetComponent<Collider>(out var collider))
                    collider.enabled = stone.mover.position.y > low + .2f;
            }
            if (stoneSwapRequested && !FirstStoneSwapCompleted)
            {
                bool settled = true;
                bool changed = false;
                foreach (var stone in stones)
                {
                    if (stone == null || !stone.IsConfigured) continue;
                    changed |= stone.active != stone.activeAtStart &&
                        (stone.destination.position - stone.rest).sqrMagnitude > .0025f;
                    if ((stone.mover.position - (stone.active ? stone.destination.position : stone.rest)).sqrMagnitude > .0025f)
                        settled = false;
                }
                FirstStoneSwapCompleted = settled && changed;
            }
            Step(riverLift);
            Step(canopyCar);
            if (ferry != null && ferry.IsConfigured) StepRescue();
            if (dialogue != null && Time.time > dialogueEnd) dialogue.text = "";
            SymbolPlateMask = 0;
            for (int i = 0; i < symbolPlates.Length; i++)
                if (symbolPlates[i] != null && Pressed(symbolPlates[i])) SymbolPlateMask |= 1 << i;
            for (int i = 0; i < symbolLogs.Length; i++)
            {
                var log = symbolLogs[i];
                if (log == null || !log.IsConfigured) continue;
                bool pressed = (SymbolPlateMask & ((1 << log.symbol) | (1 << (log.symbol + 3)))) != 0;
                if (pressed) log.releaseTime = Time.time + log.releaseDelay;
                log.active = pressed || Time.time < log.releaseTime;
                Step(log);
            }
        }
        private void StepRescue()
        {
            if (!rescued)
            {
                bool together = Inside(rescueArea, players[0]) && Inside(rescueArea, players[1]) &&
                    players[0].GetComponent<PrototypeLocalInput>().IsInteractHeld &&
                    players[1].GetComponent<PrototypeLocalInput>().IsInteractHeld;
                rescueHold = together ? rescueHold + Time.fixedDeltaTime : 0f;
                if (rescueHold < rescueHoldSeconds) return;
                rescued = true;
                rescueReleasedAt = Time.time;
                trappedOtter.transform.SetPositionAndRotation(otterStart, otterRestRotation);
                if (otterAnimator != null) otterAnimator.CrossFadeInFixedTime("Otter_Idle", .15f);
                var release = Vector3.ProjectOnPlane(ferry.destination.position - ferry.rest, Vector3.up).normalized;
                ferry.rest += release * rescueReleaseDistance;
                Say("Thank you for saving me!\nMy friend Beaver is somewhere up ahead.\nHop onto the raft. I'll take you across.", 6f);
            }
            if (rescueLog != null && releasedLogPose != null)
            {
                float elapsed = Time.time - rescueReleasedAt;
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .85f));
                float bob = Mathf.Sin(Mathf.Max(0f, elapsed - .85f) * 2.4f) * .055f;
                rescueLog.SetPositionAndRotation(
                    Vector3.Lerp(rescueLogStart, releasedLogPose.position, blend) + Vector3.up * bob,
                    Quaternion.Slerp(rescueLogRotation, releasedLogPose.rotation, blend));
                if (elapsed < .85f) return;
                if (!rescueSplashPlayed)
                {
                    rescueSplashPlayed = true;
                    gameplayAudio?.RescueLogSplashed(releasedLogPose.position);
                }
            }
            bool bothAboard = Inside(ferryBoarding, players[0]) && Inside(ferryBoarding, players[1]) &&
                IsOn(players[0], ferry.mover) && IsOn(players[1], ferry.mover);
            if (!ferryDeparted && bothAboard && Vector3.Distance(ferry.mover.position, ferry.rest) < .08f)
            {
                ferry.active = true;
                ferryDeparted = true;
                Say("Here we go!", 2f);
            }
            if (!ferryDeparted)
            {
                SetOtterPushing(false);
                Step(ferry);
                return;
            }
            bool arrived = Vector3.Distance(ferry.mover.position, ferry.destination.position) < .05f;
            if (arrived && bothAboard) FerryCompleted = true;
            if (!arrived)
            {
                ferryAbsence = bothAboard ? 0f : ferryAbsence + Time.fixedDeltaTime;
                if (ferryAbsence > 1.5f)
                {
                    ferry.active = false;
                    ferryDeparted = false;
                    ferryAbsence = 0f;
                }
            }
            Step(ferry);
            SetOtterPushing(ferryDeparted && !arrived);
            Vector3 heading = Vector3.ProjectOnPlane(ferry.destination.position - ferry.rest, Vector3.up).normalized;
            if (heading.sqrMagnitude > .01f)
                trappedOtter.transform.rotation = Quaternion.LookRotation(heading);
            Vector3 position = ferry.mover.position - heading * 1.8f;
            if (ferryDeckVisual != null)
            {
                Bounds deck = ferryDeckVisual.bounds;
                float sternDistance = Vector3.Dot(deck.extents,
                    new Vector3(Mathf.Abs(heading.x), 0f, Mathf.Abs(heading.z)));
                position = deck.center - heading * (sternDistance + otterPushGap);
                position.y = deck.max.y - otterBelowDeckTop;
            }
            trappedOtter.transform.position = ferryDeparted
                ? position
                : Vector3.MoveTowards(trappedOtter.transform.position, otterStart, Time.fixedDeltaTime * 2);
        }
        private void SetOtterPushing(bool pushing)
        {
            if (otterPushing == pushing) return;
            otterPushing = pushing;
            if (otterAnimator == null) return;
            otterAnimator.SetFloat("GripSpeed", pushing ? 1f : 0f);
            otterAnimator.CrossFadeInFixedTime(pushing ? "Otter_Push" : "Otter_Idle", .15f);
        }
        private bool Pressed(BoxCollider plate)
        {
            foreach (var player in players)
                if (Inside(plate, player)) return true;
            return false;
        }
        private static bool IsOn(PrototypeMotor player, Transform platform)
        {
            return Physics.Raycast(player.transform.position + Vector3.up * .15f, Vector3.down,
                out var hit, .4f, ~0, QueryTriggerInteraction.Ignore) && hit.transform.IsChildOf(platform);
        }
        private void Step(Motion motion)
        {
            if (motion == null || !motion.IsConfigured) return;
            Vector3 from = motion.mover.position;
            Vector3 target = motion.active ? motion.destination.position : motion.rest;
            float dt = Time.fixedDeltaTime;
            Vector3 remaining = target - from;
            float speed = !motion.active && motion.retractSpeed > 0 ? motion.retractSpeed : motion.speed;
            float acceleration = Mathf.Max(.01f, motion.acceleration);
            Vector3 desired = remaining.normalized * Mathf.Min(speed, Mathf.Sqrt(2f * acceleration * remaining.magnitude));
            motion.velocity = Vector3.MoveTowards(motion.velocity, desired, acceleration * dt);
            Vector3 delta = motion.velocity * dt;
            Vector3 next = from + delta;
            if (remaining.sqrMagnitude < MotionRestToleranceSquared && delta.sqrMagnitude < .0001f) return;
            if (Vector3.Dot(remaining, delta) > 0f && delta.sqrMagnitude >= remaining.sqrMagnitude &&
                motion.velocity.magnitude <= acceleration * dt * 2f)
            {
                next = target;
                motion.velocity = Vector3.zero;
            }
            if (next == from) return;
            bool p1 = IsOn(players[0], motion.mover);
            bool p2 = IsOn(players[1], motion.mover);
            motion.mover.position = next;
            Physics.SyncTransforms();
            if (p1) players[0].Ride(next - from);
            if (p2) players[1].Ride(next - from);
        }
    }
}
