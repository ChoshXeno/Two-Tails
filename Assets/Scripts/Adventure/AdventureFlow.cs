using System;
using TwoTails.Prototype;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwoTails.Adventure
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkManager), typeof(PrototypeOnlineRoom))]
    public sealed class AdventureFlow : MonoBehaviour
    {
        public enum Stage : byte { Lobby, Intro, Chapter, Loading, Gameplay }
        private const string InputMessage = "TwoTails.Adventure.Input";
        private const string StateMessage = "TwoTails.Adventure.State";

        [SerializeField] private StorybookIntro intro;
        [SerializeField, Min(.1f)] private float countdownSeconds = 1.5f;
        [SerializeField] private bool demoMode;
        [SerializeField] private string menuScene = "MainMenu";
        private NetworkManager network;
        private PrototypeNetworkSession session;
        private CustomMessagingManager messaging;
        private readonly int[] selectedAnimals = { -1, -1 };
        private int revision, connectedMask;
        private double countdownAt, panelAt, nextInputAt;
        private bool loadIssued;
        private bool returnToMenu;
        private bool intentionalExit;
        private bool peerDisconnected;
        private bool usingScenePlayers;
        private AdventureAudio audioSettings;
        private AudioSource sceneMusic;
        internal bool GameplayPaused { get; private set; }

        internal void ConfigureAudio(AdventureAudio settings) => audioSettings = settings;

        internal void RequestPause(bool paused)
        {
            if (CurrentStage != Stage.Gameplay) return;
            if (Authority)
            {
                GameplayPaused = paused;
                Publish();
            }
            else if (network.IsConnectedClient) SendInput(4, paused ? 1 : 0);
        }

        internal void ExitGameplay()
        {
            Progress = null;
            if (HasOnlineSession)
            {
                intentionalExit = true;
                returnToMenu = true;
                if (Room.CanLeave) _ = Room.LeaveAsync();
                else network.Shutdown();
                return;
            }
            Destroy(gameObject);
            SceneManager.LoadSceneAsync(menuScene);
        }
        internal static bool ResumeOnlineMenu { get; set; }

        public static AdventureFlow Instance { get; private set; }
        public AdventureProgress Progress { get; private set; }
        public AdventureMode Mode { get; private set; }
        public Stage CurrentStage { get; private set; }
        public int ReadyMask { get; private set; }
        public int ConnectedMask => Mode == AdventureMode.SplitScreen ? 3 : connectedMask;
        public int PanelIndex { get; private set; } = -1;
        public int DialogueIndex { get; private set; }
        public StorybookIntro Intro => intro;
        public PrototypeOnlineRoom Room { get; private set; }
        public int LocalSeat => network.IsConnectedClient ? (network.IsHost ? 0 : 1) : -1;
        public double Now => Mode == AdventureMode.Online && network.IsListening
            ? network.ServerTime.Time : Time.unscaledTimeAsDouble;
        public double CountdownRemaining => countdownAt > 0 ? Math.Max(0, countdownAt - Now) : -1;
        public double PanelAge => Math.Max(0, Now - panelAt);
        public bool CanAdvance => CurrentStage == Stage.Intro && Now >= nextInputAt;
        public bool HoldNetworkPlayers => Mode == AdventureMode.Online && (CurrentStage != Stage.Gameplay || usingScenePlayers);
        internal bool HasOnlineSession => Mode == AdventureMode.Online && network.IsListening;
        internal PrototypeNetworkSession Session => session;
        private string DestinationScene => Mode == AdventureMode.Online && !string.IsNullOrWhiteSpace(intro.onlineDestinationScene)
            ? intro.onlineDestinationScene : intro.destinationScene;
        private bool Authority => Mode == AdventureMode.SplitScreen || network.IsServer;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            network = GetComponent<NetworkManager>();
            session = GetComponent<PrototypeNetworkSession>();
            Room = GetComponent<PrototypeOnlineRoom>();
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Update()
        {
            if (network.IsListening && messaging != network.CustomMessagingManager)
            {
                revision = 0;
                messaging = network.CustomMessagingManager;
                messaging.RegisterNamedMessageHandler(InputMessage, ReceiveInput);
                messaging.RegisterNamedMessageHandler(StateMessage, ReceiveState);
                if (!network.IsServer) SendInput(2);
            }
            else if (!network.IsListening && messaging != null)
            {
                messaging = null;
                revision = 0;
                ResetLobby();
                if (SceneManager.GetActiveScene().name != menuScene) returnToMenu = true;
            }

            if (returnToMenu && !network.IsListening && !network.ShutdownInProgress)
            {
                returnToMenu = false;
                ResumeOnlineMenu = peerDisconnected || !intentionalExit;
                Destroy(gameObject);
                SceneManager.LoadSceneAsync(menuScene);
                return;
            }

            if (!Authority) return;
            if (Mode == AdventureMode.Online)
            {
                int live = 0;
                foreach (ulong id in network.ConnectedClientsIds)
                {
                    if (session.PlayerCount == 0) break;
                    int seat = session.SlotFor(id);
                    if (seat is 0 or 1) live |= 1 << seat;
                }
                if (live != connectedMask)
                {
                    bool lostPeer = CurrentStage == Stage.Gameplay && connectedMask == 3 && live != 3;
                    if (CurrentStage == Stage.Lobby)
                        for (int seat = 0; seat < selectedAnimals.Length; seat++)
                            if ((live & (1 << seat)) == 0) selectedAnimals[seat] = -1;
                    connectedMask = live;
                    if (lostPeer)
                    {
                        peerDisconnected = true;
                        ExitGameplay();
                        return;
                    }
                    ReadyMask &= live;
                    if (live != 3 && CurrentStage != Stage.Gameplay && !loadIssued)
                    {
                        if (CurrentStage is Stage.Intro or Stage.Chapter or Stage.Loading) ResetLobby();
                        else countdownAt = 0;
                    }
                    Publish();
                }
            }
            if (CurrentStage == Stage.Lobby && countdownAt > 0 && Now >= countdownAt && ReadyMask == 3 && ConnectedMask == 3)
                BeginIntro();
            if (CurrentStage == Stage.Chapter && Now >= nextInputAt)
            {
                CurrentStage = Stage.Loading;
                Progress.IntroCompleted = true;
                Publish();
                LoadDestination();
            }
        }

        public void OpenLobby(AdventureMode mode)
        {
            if (network.IsListening) return;
            Mode = mode;
            connectedMask = 0;
            ResetLobby();
        }

        private void ResetLobby()
        {
            GameplayPaused = false;
            CurrentStage = Stage.Lobby;
            ReadyMask = 0;
            Array.Fill(selectedAnimals, -1);
            PanelIndex = -1;
            DialogueIndex = 0;
            countdownAt = 0;
            loadIssued = false;
            usingScenePlayers = false;
        }

        public void ToggleReady(int localSeat = -1)
        {
            if (Mode == AdventureMode.SplitScreen) ToggleSeat(localSeat);
            else if (network.IsHost) ToggleSeat(0);
            else if (network.IsConnectedClient) SendInput(0);
        }

        public int SelectedAnimal(int seat) => seat is 0 or 1 ? selectedAnimals[seat] : -1;

        public void SelectAnimal(int animal)
        {
            if (Mode != AdventureMode.Online || LocalSeat < 0) return;
            if (network.IsHost) SelectAnimalForSeat(0, animal);
            else SendInput(3, animal);
        }

        private void SelectAnimalForSeat(int seat, int animal)
        {
            if (CurrentStage != Stage.Lobby || animal is < 0 or > 1 ||
                (connectedMask & (1 << seat)) == 0 || (ReadyMask & (1 << seat)) != 0 ||
                selectedAnimals[1 - seat] == animal) return;
            selectedAnimals[seat] = selectedAnimals[seat] == animal ? -1 : animal;
            Publish();
        }

        private void ToggleSeat(int seat)
        {
            if (CurrentStage != Stage.Lobby || seat is < 0 or > 1 || (ConnectedMask & (1 << seat)) == 0) return;
            if (Mode == AdventureMode.Online && SelectedAnimal(seat) < 0) return;
            ReadyMask ^= 1 << seat;
            countdownAt = ReadyMask == 3 && ConnectedMask == 3 ? Now + countdownSeconds : 0;
            Publish();
        }

        private void BeginIntro()
        {
            if (intro == null || intro.panels == null || intro.panels.Length == 0 ||
                !Application.CanStreamedLevelBeLoaded(DestinationScene))
            {
                ResetLobby();
                Debug.LogError("Assign story panels and a destination scene included in the build.", this);
                Publish();
                return;
            }
            Progress = new AdventureProgress(demoMode);
            CurrentStage = Stage.Intro;
            PanelIndex = 0;
            DialogueIndex = 0;
            panelAt = Now;
            nextInputAt = panelAt + Math.Max(intro.minimumInputInterval, intro.FadeFor(0));
            countdownAt = 0;
            Publish();
        }

        public void Advance()
        {
            if (!CanAdvance) return;
            if (Authority) AdvancePanel(revision);
            else if (network.IsConnectedClient) SendInput(1, revision);
        }

        public void SkipIntro()
        {
            if (CurrentStage != Stage.Intro) return;
            if (!Authority)
            {
                if (network.IsConnectedClient) SendInput(5);
                return;
            }
            panelAt = Now;
            CurrentStage = Stage.Chapter;
            nextInputAt = panelAt + intro.finalFadeDuration + intro.chapterDuration;
            Publish();
        }

        private void AdvancePanel(int observedRevision)
        {
            if (!CanAdvance || observedRevision != revision) return;
            panelAt = Now;
            if (DialogueIndex + 1 < intro.panels[PanelIndex].EntryCount)
            {
                DialogueIndex++;
                nextInputAt = panelAt + Math.Max(intro.minimumInputInterval, intro.textFadeDuration);
            }
            else if (PanelIndex == intro.panels.Length - 1)
            {
                CurrentStage = Stage.Chapter;
                nextInputAt = panelAt + intro.finalFadeDuration + intro.chapterDuration;
            }
            else
            {
                PanelIndex++;
                DialogueIndex = 0;
                nextInputAt = panelAt + Math.Max(intro.minimumInputInterval, intro.FadeFor(PanelIndex));
            }
            Publish();
        }

        private void LoadDestination()
        {
            loadIssued = true;
            if (Mode == AdventureMode.SplitScreen) SceneManager.LoadSceneAsync(DestinationScene);
            else if (network.SceneManager.LoadScene(DestinationScene, LoadSceneMode.Single) != SceneEventProgressStatus.Started)
            {
                Debug.LogError($"Unable to open {DestinationScene} for the online session.", this);
                ResetLobby();
                Publish();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            GameplayPaused = false;
            if (sceneMusic != null) sceneMusic.Stop();
            var track = scene.name switch
            {
                "Sanctuary" => audioSettings?.sanctuaryMusic,
                "Level2_Final" or "Level2_Final_Online" => audioSettings?.levelTwoMusic,
                _ => null
            };
            if (track != null)
            {
                if (sceneMusic == null) sceneMusic = gameObject.AddComponent<AudioSource>();
                sceneMusic.outputAudioMixerGroup = audioSettings.Music;
                sceneMusic.loop = true;
                sceneMusic.clip = track;
                sceneMusic.Play();
            }
            if (Mode == AdventureMode.SplitScreen && CurrentStage == Stage.Loading && scene.name == DestinationScene)
                EnterGameplay();
        }

        internal void EnterGameplay(bool scenePlayers = false)
        {
            if (Progress != null) Progress.IntroCompleted = true;
            usingScenePlayers = scenePlayers;
            CurrentStage = Stage.Gameplay;
        }

        private void SendInput(byte kind, int value = 0)
        {
            if (messaging == null) return;
            using var writer = new FastBufferWriter(8, Allocator.Temp);
            writer.WriteValueSafe(kind);
            writer.WriteValueSafe(value);
            messaging.SendNamedMessage(InputMessage, NetworkManager.ServerClientId, writer);
        }

        private void ReceiveInput(ulong sender, FastBufferReader reader)
        {
            if (!network.IsServer || !network.ConnectedClients.ContainsKey(sender) || !reader.TryBeginRead(5)) return;
            int seat = session.SlotFor(sender);
            if (seat is < 0 or > 1) return;
            reader.ReadValueSafe(out byte kind);
            reader.ReadValueSafe(out int value);
            if (kind == 0) ToggleSeat(seat);
            else if (kind == 1) AdvancePanel(value);
            else if (kind == 2) Publish();
            else if (kind == 3) SelectAnimalForSeat(seat, value);
            else if (kind == 4 && value is 0 or 1) RequestPause(value == 1);
            else if (kind == 5) SkipIntro();
        }

        private void Publish()
        {
            revision++;
            if (Mode != AdventureMode.Online || !network.IsServer || messaging == null) return;
            using var writer = new FastBufferWriter(54, Allocator.Temp);
            writer.WriteValueSafe(revision);
            writer.WriteValueSafe((byte)CurrentStage);
            writer.WriteValueSafe(ReadyMask);
            writer.WriteValueSafe(connectedMask);
            writer.WriteValueSafe(PanelIndex);
            writer.WriteValueSafe(DialogueIndex);
            writer.WriteValueSafe(panelAt);
            writer.WriteValueSafe(nextInputAt);
            writer.WriteValueSafe(countdownAt);
            writer.WriteValueSafe(selectedAnimals[0]);
            writer.WriteValueSafe(selectedAnimals[1]);
            writer.WriteValueSafe(GameplayPaused);
            foreach (ulong id in network.ConnectedClientsIds)
                if (id != NetworkManager.ServerClientId) messaging.SendNamedMessage(StateMessage, id, writer);
        }

        private void ReceiveState(ulong sender, FastBufferReader reader)
        {
            if (network.IsServer || sender != NetworkManager.ServerClientId || !reader.TryBeginRead(54)) return;
            reader.ReadValueSafe(out int incoming);
            if (incoming <= revision) return;
            reader.ReadValueSafe(out byte stage);
            reader.ReadValueSafe(out int ready);
            reader.ReadValueSafe(out connectedMask);
            reader.ReadValueSafe(out int panel);
            reader.ReadValueSafe(out int dialogue);
            reader.ReadValueSafe(out panelAt);
            reader.ReadValueSafe(out nextInputAt);
            reader.ReadValueSafe(out countdownAt);
            reader.ReadValueSafe(out selectedAnimals[0]);
            reader.ReadValueSafe(out selectedAnimals[1]);
            reader.ReadValueSafe(out bool paused);
            GameplayPaused = paused;
            revision = incoming;
            ReadyMask = ready;
            PanelIndex = panel;
            DialogueIndex = dialogue;
            if (CurrentStage == Stage.Lobby && (Stage)stage == Stage.Intro) Progress = new AdventureProgress(demoMode);
            CurrentStage = (Stage)stage;
            if (CurrentStage == Stage.Loading && Progress != null) Progress.IntroCompleted = true;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (network != null && network.IsListening && messaging != null)
            {
                messaging.UnregisterNamedMessageHandler(InputMessage);
                messaging.UnregisterNamedMessageHandler(StateMessage);
            }
            Instance = null;
        }
    }
}
