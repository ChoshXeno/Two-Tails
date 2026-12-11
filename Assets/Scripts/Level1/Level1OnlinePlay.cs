using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using TwoTails.Prototype;
using TwoTails.Adventure;

namespace TwoTails.Level1
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class Level1OnlinePlay : NetworkBehaviour
    {
        [SerializeField] private PrototypeNetworkSession session;
        [SerializeField] private PrototypeOnlineRoom room;
        [SerializeField] private PrototypeMotor[] actors;
        [SerializeField] private PrototypeFollowCamera follow;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Transform[] sharedTransforms;
        [SerializeField] private Behaviour[] serverSimulation;
        private Level1CrateLoop cargoLoop;
        private int remoteBridgePlateMask;
        private int remoteSymbolPlateMask;
        private int remoteCrateDragMask;
        private Level1GameplayAudio gameplayAudio;
        internal bool AudioConnected => IsSpawned && localSeat >= 0;

        internal bool AudioCrateDragging(Rigidbody body)
        {
            if (cargoLoop == null) return false;
            int index = Array.IndexOf(cargoLoop.AudioCrates, body);
            return index >= 0 && (remoteCrateDragMask & (1 << index)) != 0;
        }

        internal void SendGameplayAudio(Level1GameplayAudio.EventCue cue, Vector3 position)
        {
            if (IsSpawned && IsServer) GameplayAudioRpc(cue, position);
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void GameplayAudioRpc(Level1GameplayAudio.EventCue cue, Vector3 position) =>
            gameplayAudio?.PlayReplicated(cue, position);

        internal void SendDialogueAdvanceSound()
        {
            if (IsSpawned && IsServer) DialogueAdvanceSoundRpc();
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void DialogueAdvanceSoundRpc() => story?.PlayDialogueAdvanceSound();
        private Level1Traversal traversalSimulation;
        private UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset testPipeline;
        private float previousTestRenderScale;
        private const string SamePcTestKey = "TwoTails.Online.SamePcTest";
        private Level1Story story;
        private AdventureFlow adventure;
        private int acknowledgedCameraRevision = -1;
        private int sentStoryRevision = -1, sentStoryReady = -1, sentStoryPlayerCount = -1;
        [SerializeField] private Rigidbody[] serverBodies;
        private readonly Transform[] headings = new Transform[2];
        private readonly double[] inputReceived = new double[2];
        private readonly PrototypeLocalInput[] inputDrivers = new PrototypeLocalInput[2];
        private readonly Vector3[] positions = new Vector3[24];
        private readonly Quaternion[] rotations = new Quaternion[24];
        private readonly byte[] states = new byte[24];
        private InputActionAsset input;
        private InputAction move, jump, interact, auxiliary;
        private GameObject page, dragSurface;
        private GameObject touchControls;
        private Button create, join, copy, leave;
        private InputField code;
        private Text status, count, invite, leaveText, hint;
        private GameplayHudTheme hudTheme;
        private GameplayActionVisual touchInteract, touchJump, touchDown;
        private PrototypeScreenButton interactTouchInput, jumpTouchInput, downTouchInput;
        private bool remoteInteraction, touchDialoguePress;
        private int localSeat = -1;
        private double nextSubmit, nextState;
        private const double InputInterval = 1.0 / 30.0;
        private const double WorldInterval = 1.0 / 15.0;

        // Preserve the send cadence when a frame arrives late, without sending a burst.
        private static double NextSendTime(double deadline, double now, double interval) =>
            deadline + (System.Math.Floor((now - deadline) / interval) + 1) * interval;
        private double nextStoryRefresh;
        private bool wasConnected;
        private bool pressedJump, pressedInteract;
        private FoxSignal signal;
        private int signalPlayerCount;
        private bool wasRope;
        private struct ActorPose
        {
            public double Time;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        private const int PoseCapacity = 6;
        private readonly ActorPose[,] actorPoses = new ActorPose[2, PoseCapacity];
        private readonly int[] actorPoseCount = new int[2];
        private readonly double[] actorPlaybackTime = new double[2];
        private readonly bool[] actorPoseReady = new bool[2];
        private readonly double[] actorSnapshotTime = { double.NegativeInfinity, double.NegativeInfinity };
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool showNetworkStats;
        private double nextNetworkStats;
        private string networkStats = "";
        private readonly double[] lastActorReceive = new double[2];
        private readonly double[] actorReceiveGapMs = new double[2];
        private int actorSnapCount;
        private float lastActorSnapDistance;

        private void OnGUI()
        {
            if (showNetworkStats && IsSpawned)
                GUI.Box(new Rect(12, 90, 460, 76), networkStats);
        }

        private void UpdateNetworkStats()
        {
            if (Keyboard.current?.f8Key.wasPressedThisFrame == true)
                showNetworkStats = !showNetworkStats;
            double now = Time.unscaledTimeAsDouble;
            if (!showNetworkStats || !IsSpawned || now < nextNetworkStats) return;
            nextNetworkStats = now + .5;
            var transport = NetworkManager.NetworkConfig.NetworkTransport;
            ulong rtt = 0;
            if (!IsServer) rtt = transport.GetCurrentRtt(Unity.Netcode.NetworkManager.ServerClientId);
            else
                foreach (ulong id in NetworkManager.ConnectedClientsIds)
                    if (id != NetworkManager.LocalClientId) { rtt = transport.GetCurrentRtt(id); break; }
            string animal = localSeat >= 0 ? actors[localSeat].name : "None";
            double gap = localSeat >= 0 ? actorReceiveGapMs[localSeat] : 0;
            networkStats = $"{(IsServer ? "Host" : "Client")} | Controls: {animal} | Tick: {NetworkManager.NetworkConfig.TickRate} Hz\n" +
                $"Frame: {Time.smoothDeltaTime * 1000f:F1} ms | FPS: {1f / Mathf.Max(.001f, Time.smoothDeltaTime):F1} | RTT: {rtt} ms\n" +
                $"Local pose gap: {gap:F1} ms | Position snaps: {actorSnapCount} | Last: {lastActorSnapDistance:F2} m";
        }
#endif

        private struct SignalState : INetworkSerializable, IEquatable<SignalState>
        {
            public FixedString64Bytes Target;
            public double End;
            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
            {
                serializer.SerializeValue(ref Target);
                serializer.SerializeValue(ref End);
            }
            public bool Equals(SignalState other) => Target.Equals(other.Target) && End == other.End;
        }

        private readonly NetworkVariable<SignalState> signalState = new();

        private void Awake()
        {
            if (AdventureFlow.Instance is { HasOnlineSession: true } flow)
            {
                adventure = flow;
                session = flow.Session;
                room = flow.Room;
            }
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (story == null) story = root.GetComponentInChildren<Level1Story>(true);
                if (gameplayAudio == null) gameplayAudio = root.GetComponentInChildren<Level1GameplayAudio>(true);
            }
            input = Instantiate(inputActions);
            var map = input.FindActionMap("Gameplay", true);
            move = map.FindAction("Move", true);
            jump = map.FindAction("Jump", true);
            interact = map.FindAction("Interact", true);
            auxiliary = map.FindAction("Surface");
            for (int i = 0; i < actors.Length; i++)
            {
                inputDrivers[i] = actors[i].GetComponent<PrototypeLocalInput>();
                inputDrivers[i].enabled = false;
                headings[i] = new GameObject($"Seat {i + 1} movement reference").transform;
                headings[i].SetParent(transform, false);
                actors[i].SetLocalContext(headings[i]);
            }
        }

        private void Start()
        {
            signal = FoxSignal.For(gameObject.scene);
            if (signal != null)
            {
                signal.ConfigureOnline(() => NetworkManager.ServerTime.Time,
                    id => RequestSignalRpc(new FixedString64Bytes(id)));
                if (!IsServer) ApplySignal(default, signalState.Value);
            }
            if (!IsSpawned)
                SetAvailableActors(0);
            if (EventSystem.current != null)
                EventSystem.current.sendNavigationEvents = false;
            BuildRoomView();
            session.Changed += Refresh;
            room.Changed += Refresh;
            Refresh();
        }

        public override void OnNetworkSpawn()
        {
            ApplySamePcTestRenderScale();
            signalState.OnValueChanged += ApplySignal;
            if (!IsServer) story?.ResetRun();
            adventure?.EnterGameplay(scenePlayers: true);
            cargoLoop = Array.Find(serverSimulation, item => item is Level1CrateLoop) as Level1CrateLoop;
            traversalSimulation = Array.Find(serverSimulation, item => item is Level1Traversal) as Level1Traversal;
            foreach (var behaviour in serverSimulation) behaviour.enabled = IsServer;
            if (!IsServer)
                foreach (var body in serverBodies) body.isKinematic = true;
            for (int i = 0; i < actors.Length; i++)
            {
                actors[i].enabled = IsServer;
                actors[i].GetComponent<CharacterController>().enabled = IsServer;
            }
            if (IsServer)
                SetAvailableActors(session.PlayerCount);
        }

        public override void OnNetworkDespawn()
        {
            RestoreSamePcTestRenderScale();
            signalState.OnValueChanged -= ApplySignal;
            Array.Clear(actorPoseReady, 0, actorPoseReady.Length);
            Array.Fill(actorSnapshotTime, double.NegativeInfinity);
            Array.Clear(actorPoseCount, 0, actorPoseCount.Length);
            signal?.ResetSignal();
            if (IsServer) signalState.Value = default;
            story?.ResetRun();
            acknowledgedCameraRevision = -1;
            sentStoryRevision = sentStoryReady = sentStoryPlayerCount = -1;
            nextStoryRefresh = 0;
            if (cargoLoop != null) cargoLoop.HideCargoRopes();
            remoteBridgePlateMask = 0;
            remoteSymbolPlateMask = 0;
            remoteCrateDragMask = 0;
            if (traversalSimulation != null) traversalSimulation.UpdateSymbolPlateVisuals(0, 1f);
            if (cargoLoop != null) cargoLoop.UpdateBridgePlateVisuals(0, 1f);
            AssignSeat(-1);
            for (int i = 0; i < actors.Length; i++)
            {
                if (inputDrivers[i] == null || actors[i] == null) continue;
                inputDrivers[i].ApplySceneInput(Vector2.zero, false, false, false, false);
                actors[i].ShowcaseCheckpoint = null;
                if (actors[i].GetComponent<CharacterController>().enabled) actors[i].ResetToSpawn();
            }
            SetAvailableActors(0);
        }

        private void SetAvailableActors(int playerCount)
        {
            for (int i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];
                bool available = playerCount > 1 || (playerCount == 1 && i == ActorForSeat(0));
                if (actor == null || actor.gameObject.activeSelf == available)
                    continue;
                if (!available && inputDrivers[i] != null)
                {
                    inputDrivers[i].ApplySceneInput(Vector2.zero, false, false, false, false);
                    actor.ShowcaseCheckpoint = null;
                    if (actor.GetComponent<CharacterController>().enabled)
                        actor.ResetToSpawn();
                }
                actor.gameObject.SetActive(available);
            }
        }

        private int ActorForSeat(int seat)
        {
            int animal = adventure != null ? adventure.SelectedAnimal(seat) : -1;
            return animal >= 0 ? animal : seat;
        }

        public override void OnDestroy()
        {
            RestoreSamePcTestRenderScale();
            if (session != null) session.Changed -= Refresh;
            if (room != null) room.Changed -= Refresh;
            if (input != null) Destroy(input);
            if (page != null) Destroy(page);
            base.OnDestroy();
        }

        private void ApplySamePcTestRenderScale()
        {
            if (Application.isMobilePlatform || testPipeline != null) return;
            bool enabled = Array.Exists(Environment.GetCommandLineArgs(), arg =>
                string.Equals(arg, "-twoTailsSamePcTest", StringComparison.OrdinalIgnoreCase));
#if UNITY_EDITOR
            enabled |= UnityEditor.EditorPrefs.GetBool(SamePcTestKey);
#endif
            if (!enabled || UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is not
                UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset pipeline) return;
            testPipeline = pipeline;
            previousTestRenderScale = pipeline.renderScale;
            pipeline.renderScale = Mathf.Min(previousTestRenderScale, .65f);
        }

        private void RestoreSamePcTestRenderScale()
        {
            if (testPipeline == null) return;
            testPipeline.renderScale = previousTestRenderScale;
            testPipeline = null;
        }

#if UNITY_EDITOR
        private const string SamePcTestMenu = "Tools/Two Tails/Online/Low Load Same-PC Test";

        [UnityEditor.MenuItem(SamePcTestMenu)]
        private static void ToggleSamePcTest() =>
            UnityEditor.EditorPrefs.SetBool(SamePcTestKey, !UnityEditor.EditorPrefs.GetBool(SamePcTestKey));

        [UnityEditor.MenuItem(SamePcTestMenu, true)]
        private static bool ValidateSamePcTest()
        {
            UnityEditor.Menu.SetChecked(SamePcTestMenu, UnityEditor.EditorPrefs.GetBool(SamePcTestKey));
            return !UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode;
        }
#endif

        private void AssignSeat(int seat)
        {
            if (seat == localSeat) return;
            if (localSeat >= 0)
            {
                signal?.ResetSignal();
                if (IsServer && IsSpawned) signalState.Value = default;
            }
            localSeat = seat;
            pressedJump = pressedInteract = false;
            if (seat < 0)
            {
                input.Disable();
                follow.Bind(null, null);
            }
            else
            {
                input.Enable();
                follow.Bind(actors[seat].transform, actors[seat].Facing);
            }
            if (dragSurface != null) dragSurface.SetActive(seat >= 0);
            if (touchControls != null) touchControls.SetActive(seat >= 0);
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UpdateNetworkStats();
#endif
            if (IsSpawned && !IsServer)
            {
                for (int i = 0; i < actors.Length; i++)
                {
                    if (!actorPoseReady[i] || !actors[i].gameObject.activeSelf) continue;
                    PresentActorPose(i);
                }
            }
            if (IsSpawned && !IsServer && cargoLoop != null)
                cargoLoop.UpdateBridgePlateVisuals(remoteBridgePlateMask, Time.deltaTime);
            if (IsSpawned && !IsServer && traversalSimulation != null)
                traversalSimulation.UpdateSymbolPlateVisuals(remoteSymbolPlateMask, Time.deltaTime);
            bool connected = IsSpawned && (room.IsConnected || session.LocalConnected);
            AssignSeat(connected ? ActorForSeat(NetworkManager.IsHost ? 0 : 1) : -1);
            if (connected != wasConnected)
            {
                wasConnected = connected;
                Refresh();
            }
            if (Time.timeScale == 0)
            {
                pressedInteract = pressedJump = touchDialoguePress = false;
                return;
            }
            if (localSeat >= 0)
            {
                var actor = actors[localSeat];
                var motion = actor.GetComponent<PrototypeAnimal>().Motion;
                bool rope = motion is PrototypeMotion.Rope or PrototypeMotion.Vine_Climb;
                bool wall = actor.IsClimbing || motion is PrototypeMotion.Climb or PrototypeMotion.Wall_Hang_Idle;
                bool climbing = rope || wall;
                bool fox = signal != null && FoxSignal.CanUse(actor) && !climbing;
                if (hint != null && IsServer) hint.text = OnlineHint(actors[localSeat].ContextHint);
                if (touchControls.activeSelf)
                {
                    bool swimming = actor.GetComponent<PrototypeSwimmer>()?.IsSwimming == true ||
                        motion is PrototypeMotion.Swim_Start or PrototypeMotion.Swim_Loop or PrototypeMotion.Swim_Stop_Idle
                            or PrototypeMotion.Dive_Loop or PrototypeMotion.Dive_Stop_Idle;
                    var mechanics = actor.GetComponent<AnimalMechanicsActor>();
                    bool dialogue = story != null && story.HasActiveDialogue;
                    bool playable = !actor.IsRecovering && !actor.StoryLocked;
                    bool beaver = mechanics != null && mechanics.IsBeaver;
                    string jumpPath = climbing ? "<Gamepad>/buttonSouth" : swimming ? "<Gamepad>/buttonNorth" : "<Gamepad>/buttonWest";
                    jumpTouchInput.RebindWhenReleased(jumpPath);
                    string interactPath = climbing && !dialogue ? "<Gamepad>/buttonWest" : "<Gamepad>/buttonSouth";
                    interactTouchInput.RebindWhenReleased(interactPath);
                    var interactor = actor.GetComponent<PrototypeInteractor>();
                    var feedback = interactor != null ? interactor.GetFeedback() : PrototypeInteractor.Feedback.Hidden;
                    bool target = actor.ContextHint != null || actor.IsGripping ||
                        feedback is PrototypeInteractor.Feedback.OpenDoor or PrototypeInteractor.Feedback.CloseDoor ||
                        mechanics != null && !string.IsNullOrEmpty(mechanics.Prompt);
                    target |= traversalSimulation != null && traversalSimulation.WantsGameplayInteract(actor) || !IsServer && remoteInteraction;
                    bool interaction = dialogue || playable && (target || climbing);
                    var icon = dialogue ? hudTheme.paw : climbing ? hudTheme.vine :
                        GameplayActionVisual.ContextIcon(hudTheme, actor, mechanics);
                    touchInteract.Present(icon, interaction, false, interactTouchInput.Held);
                    touchJump.Present(climbing || swimming ? hudTheme.up : hudTheme.jump, playable, false, jumpTouchInput.Held);
                    var down = climbing || swimming ? hudTheme.down : fox ? hudTheme.signal : beaver ? hudTheme.build : hudTheme.down;
                    touchDown.Present(down, playable && (climbing || swimming || fox || beaver), fox && signal.HudActive, downTouchInput.Held);
                    string downPath = swimming ? "<Gamepad>/buttonWest" : "<Gamepad>/buttonNorth";
                    downTouchInput.RebindWhenReleased(downPath);
                }
                if (fox && !wasRope && Application.isFocused && (code == null || !code.isFocused) &&
                    auxiliary?.WasPressedThisFrame() == true) signal.Toggle(actor);
                wasRope = rope;
                ReadLocalInput(wall);
            }
            if (IsSpawned && IsServer)
            {
                if (signal != null && signalState.Value.End > 0 &&
                    (signal.InvalidAuthority || signalPlayerCount != session.PlayerCount))
                {
                    signal.ResetSignal();
                    signalState.Value = default;
                }
                SetAvailableActors(session.PlayerCount);
                int guestActor = ActorForSeat(1);
                if (Time.unscaledTimeAsDouble - inputReceived[1] > .30)
                    inputDrivers[guestActor].ApplySceneInput(Vector2.zero, false, false, false, false);
                double now = Time.unscaledTimeAsDouble;
                if (now >= nextState)
                {
                    nextState = NextSendTime(nextState, now, WorldInterval);
                    SendState();
                }
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void RequestSignalRpc(FixedString64Bytes id, RpcParams rpc = default)
        {
            int seat = session.SlotFor(rpc.Receive.SenderClientId);
            if (Time.timeScale == 0 || signal == null || seat < 0 || seat >= session.PlayerCount || seat >= actors.Length) return;
            if (!signal.TryConfirm(actors[ActorForSeat(seat)], id.ToString())) return;
            signalPlayerCount = session.PlayerCount;
            signalState.Value = new SignalState { Target = id, End = signal.EndsAt };
        }

        private void ApplySignal(SignalState previous, SignalState current)
        {
            if (!IsServer) signal?.Apply(current.Target.ToString(), current.End);
        }

        private void ReadLocalInput(bool wall)
        {
            bool ready = Application.isFocused && (code == null || !code.isFocused);
            bool wallUp = wall && jumpTouchInput.Held, wallDown = wall && downTouchInput.Held;
            bool interactStarted = ready && !wallUp && interact.WasPressedThisFrame();
            pressedInteract |= interactStarted;
            touchDialoguePress |= interactStarted && touchControls.activeSelf && story != null && story.HasActiveDialogue
                && interactTouchInput.Held;
            pressedJump |= ready && jump.WasPressedThisFrame();
            double now = Time.unscaledTimeAsDouble;
            if (!IsServer && now < nextSubmit && !pressedInteract && !pressedJump) return;
            if (now >= nextSubmit) nextSubmit = NextSendTime(nextSubmit, now, InputInterval);
            var axes = ready ? move.ReadValue<Vector2>() : Vector2.zero;
            if (ready && (wallUp || wallDown)) axes.y = (wallUp ? 1 : 0) - (wallDown ? 1 : 0);
            byte buttons = (byte)((ready && !wallUp && interact.IsPressed() ? 1 : 0) |
                (ready && pressedInteract ? 2 : 0) | (ready && pressedJump ? 4 : 0) |
                (ready && auxiliary != null && auxiliary.IsPressed() ? 8 : 0) | (ready && touchDialoguePress ? 16 : 0));
            float yaw = follow.transform.eulerAngles.y;
            int rev = story != null ? story.Revision : -1;
            if (IsServer) GiveInput(0, axes, buttons, yaw, rev);
            else if (IsSpawned)
            {
                InputRpc(axes, buttons, yaw, rev);
                if (story != null && story.CameraAcknowledgementNeeded && story.LocalCameraReady &&
                    acknowledgedCameraRevision != rev)
                {
                    acknowledgedCameraRevision = rev;
                    CameraReadyRpc(rev);
                }
            }
            pressedInteract = pressedJump = touchDialoguePress = false;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void InputRpc(Vector2 axes, byte buttons, float yaw, int storyRevision, RpcParams rpc = default)
        {
            if (Time.timeScale == 0 || session.SlotFor(rpc.Receive.SenderClientId) != 1 ||
                !float.IsFinite(axes.x) || !float.IsFinite(axes.y) || !float.IsFinite(yaw)) return;
            GiveInput(1, axes, buttons, yaw, storyRevision);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void CameraReadyRpc(int revision, RpcParams rpc = default)
        {
            if (session.SlotFor(rpc.Receive.SenderClientId) == 1) story?.ConfirmCamera(ActorForSeat(1), revision);
        }

        private void GiveInput(int seat, Vector2 axes, byte buttons, float yaw, int storyRevision)
        {
            int actor = ActorForSeat(seat);
            headings[actor].rotation = Quaternion.Euler(0f, yaw, 0f);
            inputReceived[seat] = Time.unscaledTimeAsDouble;
            inputDrivers[actor].ApplySceneInput(Vector2.ClampMagnitude(axes, 1f),
                (buttons & 1) != 0, (buttons & 2) != 0, (buttons & 4) != 0, (buttons & 8) != 0, storyRevision, (buttons & 16) != 0);
        }

        private void SendState()
        {
            if (story != null)
            {
                story.WriteSnapshot(out int revision, out int active, out int line, out int first,
                    out bool full, out byte ending, out int ready);
                int playerCount = session.PlayerCount;
                if (revision != sentStoryRevision || ready != sentStoryReady || playerCount != sentStoryPlayerCount ||
                    Time.unscaledTimeAsDouble >= nextStoryRefresh)
                {
                    nextStoryRefresh = Time.unscaledTimeAsDouble + 1;
                    sentStoryRevision = revision;
                    sentStoryReady = ready;
                    sentStoryPlayerCount = playerCount;
                    StoryRpc(revision, active, line, first, full, ending, ready);
                }
            }
            double snapshotTime = NetworkManager.ServerTime.Time;
            for (int start = 0; start < sharedTransforms.Length; start += positions.Length)
            {
                int length = Mathf.Min(positions.Length, sharedTransforms.Length - start);
                for (int i = 0; i < length; i++)
                {
                    var t = sharedTransforms[start + i];
                    positions[i] = t.localPosition;
                    rotations[i] = t.localRotation;
                    states[i] = (byte)((t.gameObject.activeSelf ? 1 : 0) |
                        (t.TryGetComponent<Collider>(out var collider) && collider.enabled ? 2 : 0));
                }
                WorldRpc(start, length, snapshotTime, positions, rotations, states);
            }
            ActorHudRpc((byte)actors[0].Motion, (byte)actors[1].Motion,
                new FixedString128Bytes(actors[ActorForSeat(1)].ContextHint ?? ""), new FixedString512Bytes(TraversalMessage()),
                cargoLoop != null ? cargoLoop.CargoCrateForSeat(0) : -1,
                cargoLoop != null ? cargoLoop.CargoCrateForSeat(1) : -1,
                cargoLoop != null ? cargoLoop.BridgePlateMask : 0,
                traversalSimulation != null ? traversalSimulation.SymbolPlateMask : 0,
                cargoLoop != null ? cargoLoop.AudioDragMask() : 0);
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void StoryRpc(int revision, int active, int line, int first, bool full, byte ending, int ready)
        {
            story?.ReadSnapshot(revision, active, line, first, full, ending, ready);
        }

        private string TraversalMessage()
        {
            var traversal = Array.Find(serverSimulation, item => item is Level1Traversal) as Level1Traversal;
            return traversal != null ? traversal.OnlineDialogue : "";
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server, Delivery = RpcDelivery.Unreliable)]
        private void WorldRpc(int start, int length, double snapshotTime, Vector3[] p, Quaternion[] r, byte[] flags)
        {
            for (int i = 0; i < length; i++)
            {
                var t = sharedTransforms[start + i];
                int actor = actors[0].transform == t ? 0 : actors[1].transform == t ? 1 : -1;
                if (actor < 0)
                {
                    if (!t.localPosition.Equals(p[i]) || !t.localRotation.Equals(r[i]))
                        t.SetLocalPositionAndRotation(p[i], r[i]);
                }
                else
                {
                    double previousTime = actorSnapshotTime[actor];
                    if (snapshotTime <= previousTime) continue;
                    actorSnapshotTime[actor] = snapshotTime;
                    bool active = (flags[i] & 1) != 0;
                    int count = actorPoseCount[actor];
                    bool snap = !actorPoseReady[actor] || count == 0 ||
                        (actorPoses[actor, count - 1].Position - p[i]).sqrMagnitude > 4f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    double arrival = Time.unscaledTimeAsDouble;
                    if (lastActorReceive[actor] > 0) actorReceiveGapMs[actor] = (arrival - lastActorReceive[actor]) * 1000;
                    lastActorReceive[actor] = arrival;
                    if (snap && actorPoseReady[actor])
                    {
                        actorSnapCount++;
                        lastActorSnapDistance = Vector3.Distance(t.localPosition, p[i]);
                    }
#endif
                    if (!active || snap)
                    {
                        count = 0;
                        actorPlaybackTime[actor] = snapshotTime - WorldInterval;
                        t.SetLocalPositionAndRotation(p[i], r[i]);
                    }
                    if (active)
                    {
                        if (count == PoseCapacity)
                        {
                            for (int j = 1; j < count; j++) actorPoses[actor, j - 1] = actorPoses[actor, j];
                            count--;
                            actorPlaybackTime[actor] = System.Math.Max(actorPlaybackTime[actor], actorPoses[actor, 0].Time);
                        }
                        actorPoses[actor, count++] = new ActorPose { Time = snapshotTime, Position = p[i], Rotation = r[i] };
                    }
                    actorPoseCount[actor] = count;
                    actorPoseReady[actor] = active;
                }
                if (t.gameObject.activeSelf != ((flags[i] & 1) != 0)) t.gameObject.SetActive((flags[i] & 1) != 0);
                if (t.TryGetComponent<Collider>(out var c) && c is not CharacterController &&
                    c.enabled != ((flags[i] & 2) != 0) && t.GetComponent<CharacterController>() == null)
                    c.enabled = (flags[i] & 2) != 0;
            }
            cargoLoop?.KeepCargoDecksLevel();
        }

        private void PresentActorPose(int actor)
        {
            int count = actorPoseCount[actor];
            if (count < 2) return;
            // Advance one continuous presentation clock. Packet arrival only
            // adds samples and never restarts the current interpolation.
            var oldest = actorPoses[actor, 0];
            var latest = actorPoses[actor, count - 1];
            double playback = actorPlaybackTime[actor];
            double error = latest.Time - playback - WorldInterval;
            float rate = Mathf.Clamp(1f + (float)(error * 2.5), .85f, 1.15f);
            playback = System.Math.Min(latest.Time, playback + Time.unscaledDeltaTime * rate);
            actorPlaybackTime[actor] = playback;
            if (playback < oldest.Time) return;
            int right = 1;
            while (right < count - 1 && actorPoses[actor, right].Time < playback) right++;
            var from = actorPoses[actor, right - 1];
            var to = actorPoses[actor, right];
            float alpha = Mathf.Clamp01((float)((playback - from.Time) / (to.Time - from.Time)));
            var position = Vector3.Lerp(from.Position, to.Position, alpha);
            var rotation = Quaternion.Slerp(from.Rotation, to.Rotation, alpha);
            var target = actors[actor].transform;
            if (!target.localPosition.Equals(position) || !target.localRotation.Equals(rotation))
                target.SetLocalPositionAndRotation(position, rotation);
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server, Delivery = RpcDelivery.Unreliable)]
        private void ActorHudRpc(byte fox, byte monkey, FixedString128Bytes prompt, FixedString512Bytes message,
            int foxCargo, int monkeyCargo, int bridgePlateMask, int symbolPlateMask, int crateDragMask)
        {
            actors[0].GetComponent<PrototypeAnimal>().ApplyMotion((PrototypeMotion)fox);
            actors[1].GetComponent<PrototypeAnimal>().ApplyMotion((PrototypeMotion)monkey);
            if (hint != null) hint.text = message.Length == 0 ? OnlineHint(prompt.ToString()) : message.ToString();
            remoteInteraction = prompt.Length != 0;
            remoteBridgePlateMask = bridgePlateMask;
            remoteSymbolPlateMask = symbolPlateMask;
            remoteCrateDragMask = crateDragMask;
            if (cargoLoop != null)
            {
                cargoLoop.ShowCargoRope(0, foxCargo);
                cargoLoop.ShowCargoRope(1, monkeyCargo);
            }
        }

        private static string OnlineHint(string text)
        {
            string action = Application.isMobilePlatform ? "Interact" : "E";
            return (text ?? "").Replace("(0)", $"({action})").Replace("(E)", $"({action})")
                .Replace("Hold 0", $"Hold {action}").Replace("Hold E", $"Hold {action}");
        }

        private void BuildRoomView()
        {
            page = PrototypeTestMenu.CanvasRoot("Night Forest Online Room");
            var safe = PrototypeTestMenu.Rect("Safe Area", page.transform, Vector2.zero, Vector2.zero);
            safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            safe.gameObject.AddComponent<PrototypeSafeArea>();
            var orbit = PrototypeTestMenu.Rect("Camera Drag", safe, Vector2.zero, Vector2.zero);
            orbit.anchorMax = Vector2.one;
            orbit.gameObject.AddComponent<Image>().color = Color.clear;
            orbit.gameObject.AddComponent<PrototypeOrbitDrag>().Configure(follow, point =>
            {
                if (localSeat >= 0 && FoxSignal.CanUse(actors[localSeat])) signal?.Pick(follow, point);
            });
            dragSurface = orbit.gameObject;
            dragSurface.SetActive(false);
            var panel = PrototypeTestMenu.Rect("Room panel", safe, new Vector2(.5f,.92f), new Vector2(1120,153));
            panel.gameObject.SetActive(gameObject.scene.name != "Level1_Final_Online" || adventure == null);
            panel.gameObject.AddComponent<Image>().color = new Color(.025f,.054f,.091f,.93f);
            CreateInput(panel);
            create = AddButton(panel,"Create Room",new Vector2(.19f,.64f),() => _ = room.CreateAsync());
            join = AddButton(panel,"Join Room",new Vector2(.83f,.64f),() => _ = room.JoinAsync(code.text));
            copy = AddButton(panel,"Copy Code",new Vector2(.56f,.64f),() =>
            {
                if (string.IsNullOrEmpty(room.JoinCode)) return;
                GUIUtility.systemCopyBuffer = room.JoinCode;
                invite.text = $"Room Code: {room.JoinCode} (Copied)";
            });
            leave = AddButton(panel,"Leave Room",new Vector2(.83f,.64f),() =>
            {
                if (room.CanCancel) room.Cancel();
                else if (adventure != null) adventure.ExitGameplay();
                else _ = room.LeaveAsync();
            });
            leaveText = leave.GetComponentInChildren<Text>();
            invite = PrototypeTestMenu.TextAt(panel,"",new Vector2(.245f,.65f),new Vector2(435,54),29);
            status = PrototypeTestMenu.TextAt(panel,"",new Vector2(.40f,.16f),new Vector2(740,39),23);
            count = PrototypeTestMenu.TextAt(panel,"",new Vector2(.85f,.16f),new Vector2(250,39),23);
            hint = PrototypeTestMenu.TextAt(safe,"",new Vector2(.5f,.18f),new Vector2(950,100),26);
            BuildTouchControls(safe);
        }

        private void BuildTouchControls(Transform safe)
        {
            var root = PrototypeTestMenu.Rect("Touch gameplay",safe,Vector2.zero,Vector2.zero);
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            touchControls = root.gameObject;
            var baseRect = PrototypeTestMenu.Rect("Stick base",root,Vector2.zero,new Vector2(196,196));
            baseRect.anchoredPosition = new Vector2(140, 135);
            hudTheme = GameplayHudTheme.Current;
            var backdrop = GameplayHudTheme.Art(baseRect, "Outer ring", new Vector2(.5f, .5f), baseRect.sizeDelta, hudTheme.stickRing);
            backdrop.color = new Color(1f, 1f, 1f, .72f);
            var handle = PrototypeTestMenu.Rect("Stick",baseRect,new Vector2(.5f,.5f),baseRect.sizeDelta);
            handle.gameObject.AddComponent<Image>().color = Color.clear;
            var thumb = GameplayHudTheme.Art(baseRect, "Thumb", new Vector2(.5f, .5f), new Vector2(88, 88), hudTheme.stickHandle);
            baseRect.gameObject.AddComponent<GameplayStickThumb>().Bind(handle, thumb.rectTransform);
            var stick = handle.gameObject.AddComponent<PrototypeScreenStick>();
            stick.controlPath = "<Gamepad>/leftStick";
            stick.useIsolatedInputActions = true;
            stick.movementRange = 73f;
            touchInteract = TouchAction(root, "Interact", new Vector2(-245, 106), "<Gamepad>/buttonSouth");
            interactTouchInput = touchInteract.GetComponent<PrototypeScreenButton>();
            touchJump = TouchAction(root, "Jump", new Vector2(-92, 258), "<Gamepad>/buttonWest");
            jumpTouchInput = touchJump.GetComponent<PrototypeScreenButton>();
            touchDown = TouchAction(root, "Ability", new Vector2(-92, 106), "<Gamepad>/buttonNorth");
            downTouchInput = touchDown.GetComponent<PrototypeScreenButton>();
            touchControls.SetActive(false);
        }

        private static GameplayActionVisual TouchAction(Transform root, string name, Vector2 offset, string path)
        {
            var visual = GameplayActionVisual.Create(root, name, new Vector2(1, 0), offset);
            visual.gameObject.AddComponent<PrototypeScreenButton>().controlPath = path;
            return visual;
        }

        private void CreateInput(Transform panel)
        {
            var inputRect = PrototypeTestMenu.Rect("Join Code",panel,new Vector2(.51f,.65f),new Vector2(320,64));
            inputRect.gameObject.AddComponent<Image>().color = new Color(.11f,.18f,.26f,1f);
            code = inputRect.gameObject.AddComponent<InputField>();
            code.textComponent = PrototypeTestMenu.TextAt(inputRect,"",new Vector2(.5f,.5f),new Vector2(296,60),28);
            code.placeholder = PrototypeTestMenu.TextAt(inputRect,"Join Code",new Vector2(.5f,.5f),new Vector2(296,60),26);
            code.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            code.lineType = InputField.LineType.SingleLine;
        }

        private static Button AddButton(Transform panel, string label, Vector2 anchor, UnityEngine.Events.UnityAction action)
        {
            PrototypeTestMenu.ButtonAt(panel,label,anchor,() =>
            {
                EventSystem.current?.SetSelectedGameObject(null);
                action();
            },new Vector2(229,65));
            return panel.GetChild(panel.childCount - 1).GetComponent<Button>();
        }

        private void Refresh()
        {
            if (page == null) return;
            bool connected = room.IsConnected;
            create.gameObject.SetActive(!connected && !room.CanCancel);
            join.gameObject.SetActive(!connected && !room.CanCancel);
            code.gameObject.SetActive(!connected && !room.CanCancel);
            copy.gameObject.SetActive(connected && !string.IsNullOrEmpty(room.JoinCode));
            leave.gameObject.SetActive(connected || room.CanCancel);
            leaveText.text = room.CanCancel ? "Cancel" : "Leave Room";
            create.interactable = join.interactable = room.CanOpen;
            invite.text = connected && !string.IsNullOrEmpty(room.JoinCode) ? $"Room Code: {room.JoinCode}" : "";
            status.text = $"Status: {room.Status}";
            count.text = $"Players: {session.PlayerCount}/2";
        }
    }
}
