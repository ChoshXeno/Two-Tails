using TMPro;
using System;
using System.Collections.Generic;
using System.Linq;
using TwoTails.Prototype;
using TwoTails.Adventure;
using UnityEngine;
using UnityEngine.UI;

namespace TwoTails.Level1
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    public sealed class Level1Story : MonoBehaviour
    {
        private enum Phase { Exploring, WaitingForDialogue, Camera, Beaver, Finished, Returning, Returned }
        private enum Eligibility { Either, Fox, Monkey, Together }

        [Serializable]
        private sealed class Arrival
        {
            public int marker;
            public BoxCollider area;
            public string dialogue;
            public Eligibility dialogueEligibility;
            public string checkpoint;
            public int checkpointIndex;
            public Eligibility checkpointEligibility;
            public Transform foxRespawn, monkeyRespawn;
            public bool requiresFerry;
        }

        [SerializeField] private PrototypeMotor[] players;
        [SerializeField] private Level1Traversal traversal;
        [SerializeField] private Level1CrateLoop crates;
        [SerializeField] private Arrival[] arrivals;
        [SerializeField] private BoxCollider endingArea;
        [SerializeField] private Transform beaver, shotAnchor, lookAt, foxSanctuary, monkeySanctuary;
        [SerializeField, Min(.1f)] private float transitionDuration = 1.8f;
        [SerializeField, Min(0)] private float dialogueStartDelay = .25f;
        [SerializeField, Range(0, 90)] private float cinematicFov;
        [SerializeField] private Vector3 cameraOffset;
        [SerializeField] private AnimationCurve cameraEasing = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private AudioClip levelCompleteSound;
        private AdventureAudio dialogueAudio;
        private AudioSource dialogueEffects;
        [SerializeField] private Sprite foxPortrait, monkeyPortrait;
        [SerializeField] private bool logEvents;

        private readonly Queue<(int sequence, int first)> pending = new();
        private readonly HashSet<int> accepted = new();
        private readonly HashSet<int> completed = new();
        private readonly int[] checkpointProgress = new int[2];
        private readonly Transform[] sampledCheckpoints = new Transform[2];
        private float crateHintDue = -1f;
        private bool crateDelivered;
        private int sequence = -1, line, firstSeat, revision, readyMask, cameraReadyMask;
        private int ravineArrivals, platformArrivals, firstPlatformSeat = -1;
        private int lastAdvanceFrame = -1;
        private bool finalText, presented;
        private const float CharactersPerSecond = 42f;
        private const float AutoAdvanceDelay = 5f;
        private float revealStarted, phaseStarted, autoAdvanceRemaining;
        private Phase phase;
        private GameObject canvas;
        private RectTransform dialoguePanel, completionPanel;
        private Text completionLabel, foxReady, monkeyReady;
        private TextMeshProUGUI speakerLabel, speechLabel, advanceLabel;
        private Image speakerTag;
        private CanvasGroup dialogueFade;
        private GameplayHudTheme hudTheme;
        private Color tagColor;
        private float dialogueOpacity;
        private CanvasGroup completionFade;
        private Image blackout;

        internal int Revision => revision;
        internal bool Cinematic => phase >= Phase.Camera && phase < Phase.Returned;
        internal bool Finished => phase == Phase.Finished;
        internal bool CameraAcknowledgementNeeded => phase == Phase.Camera;
        internal bool LocalCameraReady => Time.unscaledTime >= phaseStarted + transitionDuration + dialogueStartDelay;

        internal bool HasActiveDialogue => sequence >= 0 || phase == Phase.Finished;
        public string DialogueStatus => sequence < 0 ? phase.ToString() :
            $"{phase} · {Level1DialogueLines.Sequences[sequence].id} · line {line + 1} · {pending.Count} queued";
        public string PlatformArrivalStatus => firstPlatformSeat < 0 ? "Waiting" :
            $"{players[firstPlatformSeat].name} arrived first · {(platformArrivals == 3 ? "both arrived" : "waiting for the other player")}";
        public string CheckpointStatus => checkpointProgress[0] == 0 && checkpointProgress[1] == 0 ? "Level start" :
            $"{players[0].StoryCheckpoint?.parent.name ?? "Start"} / {players[1].StoryCheckpoint?.parent.name ?? "Start"}";

        private void Awake()
        {
            if (players == null || players.Length != 2 || players.Any(p => p == null))
            {
                enabled = false;
                return;
            }
            foreach (var actor in players)
                actor.GetComponent<PrototypeLocalInput>().Story = this;
        }

        private void Start()
        {
            foreach (var audio in FindObjectsByType<Level1GameplayAudio>())
            {
                if (audio.gameObject.scene != gameObject.scene) continue;
                dialogueAudio = audio.AdventureAudioSettings;
                break;
            }
            if (gameObject.scene.name == "Level1_Final")
                LocalGameplayHud.Build(this, traversal, players);
        }

        private void OnDestroy()
        {
            if (canvas != null) Destroy(canvas);
            foreach (var anchor in sampledCheckpoints)
                if (anchor != null) Destroy(anchor.gameObject);
        }

        private void Update()
        {
            if (gameObject.scene.name == "Level1_Final_Online"
                ? Unity.Netcode.NetworkManager.Singleton is { IsListening: true, IsServer: true }
                : Level1CrateLoop.HasAuthority())
            {
                if (phase < Phase.Camera) SampleArrival();
                if (sequence >= 0 && Time.timeScale > 0f && lastAdvanceFrame != Time.frameCount)
                {
                    autoAdvanceRemaining -= Time.unscaledDeltaTime;
                    if (autoAdvanceRemaining <= 0f) AdvanceLine();
                }
                if (phase == Phase.Camera && LocalCameraReady &&
                    (!Online || cameraReadyMask == 3 || Time.unscaledTime - phaseStarted > transitionDuration + 8f))
                {
                    SetPhase(Phase.Beaver);
                    Enqueue("E10_01_BeaverFound", allowEnding: true);
                }
                if (phase == Phase.Returning && Online && Unity.Netcode.NetworkManager.Singleton.ConnectedClients.Count < 2)
                {
                    readyMask = 0;
                    SetPhase(Phase.Finished);
                }
                if (phase == Phase.Finished && Online && Unity.Netcode.NetworkManager.Singleton.ConnectedClients.Count < 2)
                    readyMask &= 1;
                if (phase == Phase.Returning && Time.unscaledTime - phaseStarted >= .65f) ReturnToSanctuary();
            }
            UpdatePresentation();
        }

        private bool Online => Unity.Netcode.NetworkManager.Singleton is { IsListening: true };

        private void SampleArrival()
        {
            bool together = ArrivalMask(endingArea) == 3;
            foreach (var entry in arrivals)
            {
                int mask = ArrivalMask(entry.area);
                if (entry.marker == 27) continue;
                if (entry.marker == 19)
                {
                    crateDelivered |= crates != null && crates.SecondCrateTouches(entry.area);
                    if (crateDelivered) UpdateCheckpoint(entry, 1);
                }
                else
                    UpdateCheckpoint(entry, mask);
                if (entry.marker == 20 && (mask & 1) != 0 && crateHintDue < 0f && !crateDelivered)
                    crateHintDue = Time.time + 30f;
                if (phase != Phase.Exploring) continue;
                if (entry.marker == 17) { TrackPlatform(mask); continue; }
                if (entry.marker is 14 or 20 or 22 or 23 || string.IsNullOrEmpty(entry.dialogue)) continue;
                if (entry.marker == 11)
                {
                    ravineArrivals |= mask;
                    mask = ravineArrivals;
                }
                if (Eligible(mask, entry.dialogueEligibility)) Enqueue(entry.dialogue);
            }
            if (phase == Phase.Exploring)
            {
                if (!crateDelivered && crateHintDue >= 0f && Time.time >= crateHintDue)
                    Enqueue("E04_07_CrateHint");
                if (traversal.FirstStoneSwapCompleted) Enqueue("E03_04_FirstStoneSwap");
                if (crates.BridgeLoweredOnce) Enqueue("E04_06_BridgeFirstActivated");
                if (traversal.OtterRescued) Enqueue("E06_01_OtterRescued");
                if (traversal.FerryCompleted) Enqueue("E06_02_OtterTransportCompleted");
                if (together) SetPhase(Phase.WaitingForDialogue);
            }
            if (phase != Phase.WaitingForDialogue) return;
            if (!together) SetPhase(Phase.Exploring);
            else if (sequence < 0 && pending.Count == 0)
            {
                foreach (var actor in players) actor.SetStoryLocked(true);
                cameraReadyMask = 1;
                SetPhase(Phase.Camera);
            }
        }

        private int ArrivalMask(BoxCollider area)
        {
            if (area == null || !area.enabled || !area.gameObject.activeInHierarchy) return 0;
            int mask = 0;
            for (int seat = 0; seat < players.Length; seat++)
            {
                var player = players[seat];
                if (!player.isActiveAndEnabled || player.IsRecovering) continue;
                var body = player.GetComponent<CharacterController>();
                if (!body.enabled) continue;
                var center = player.transform.TransformPoint(body.center);
                var feet = center - Vector3.up * (body.height * .5f - body.radius);
                if ((area.ClosestPoint(center) - center).sqrMagnitude <= body.radius * body.radius ||
                    (area.ClosestPoint(feet) - feet).sqrMagnitude <= body.radius * body.radius)
                    mask |= 1 << seat;
            }
            return mask;
        }

        private static bool Eligible(int mask, Eligibility eligibility) => eligibility switch
        {
            Eligibility.Fox => (mask & 1) != 0,
            Eligibility.Monkey => (mask & 2) != 0,
            Eligibility.Together => mask == 3,
            _ => mask != 0
        };

        private void TrackPlatform(int mask)
        {
            int newArrivals = mask & ~platformArrivals;
            if (newArrivals == 0) return;
            platformArrivals |= newArrivals;
            if (firstPlatformSeat < 0)
            {
                firstPlatformSeat = (newArrivals & 1) != 0 ? 0 : 1;
                Enqueue("E04_02_FirstAnimalReachedPlatform", firstPlatformSeat);
            }
            if (platformArrivals == 3) Enqueue("E04_03_SeesawCleared");
        }

        private void UpdateCheckpoint(Arrival entry, int mask)
        {
            bool newCheckpoint = entry.marker is 14 or 16 or 17 or 20 or 26;
            if (!newCheckpoint && entry.checkpointIndex <= 0) return;
            int progress = entry.marker == 19 ? 205 : entry.marker * 10;
            for (int seat = 0; seat < players.Length; seat++)
            {
                var eligibility = entry.marker is 14 or 19 or 20 ? Eligibility.Fox : entry.checkpointEligibility;
                if (progress <= checkpointProgress[seat] || !Eligible(mask & (1 << seat), eligibility)) continue;
                var anchor = seat == 0 ? entry.foxRespawn : entry.monkeyRespawn;
                if (anchor == null)
                {
                    var player = players[seat];
                    if (!newCheckpoint || !player.CanLoadMovingSupport) continue;
                    anchor = sampledCheckpoints[seat];
                    if (anchor == null)
                        sampledCheckpoints[seat] = anchor = new GameObject(player.name + " Respawn").transform;
                    anchor.SetParent(entry.area.transform);
                    anchor.SetPositionAndRotation(player.transform.position, player.Facing.rotation);
                }
                checkpointProgress[seat] = progress;
                players[seat].StoryCheckpoint = anchor;
                if (logEvents) Debug.Log($"{players[seat].name} reached {entry.checkpoint}", this);
            }
        }

        private void Enqueue(string id, int first = 0, bool allowEnding = false)
        {
            if (phase != Phase.Exploring && !allowEnding) return;
            int index = Array.FindIndex(Level1DialogueLines.Sequences, item => item.id == id);
            if (index < 0 || !accepted.Add(index)) return;
            if (logEvents) Debug.Log($"Queued {id}", this);
            pending.Enqueue((index, first));
            if (sequence < 0) StartNext();
        }

        private void StartNext()
        {
            (sequence, firstSeat) = pending.Count == 0 ? (-1, 0) : pending.Dequeue();
            line = 0;
            BeginLine();
        }

        private void BeginLine()
        {
            finalText = false;
            revealStarted = Time.unscaledTime;
            autoAdvanceRemaining = sequence >= 0
                ? AutoAdvanceDelay + CurrentLine.text.Length / CharactersPerSecond
                : 0f;
            revision++;
        }

        internal bool ConsumeInteract(PrototypeMotor actor, int observedRevision = -1, bool dialogueFirst = false)
        {
            int seat = Array.IndexOf(players, actor);
            if (seat < 0 || !Level1CrateLoop.HasAuthority()) return false;
            if (phase is Phase.Camera or Phase.Returning) return true;
            if (sequence < 0 && phase != Phase.Finished) return false;
            if (phase == Phase.Finished)
            {
                if ((observedRevision >= 0 && observedRevision != revision) || lastAdvanceFrame == Time.frameCount)
                    return true;
                readyMask ^= 1 << seat;
                if (readyMask == 3 && (!Online || Unity.Netcode.NetworkManager.Singleton.ConnectedClients.Count >= 2))
                    SetPhase(Phase.Returning);
                return true;
            }
            if (!dialogueFirst && phase != Phase.Beaver && (traversal.WantsGameplayInteract(actor) || actor.ContextHint != null))
                return false;
            if ((observedRevision >= 0 && observedRevision != revision) || lastAdvanceFrame == Time.frameCount)
                return true;
            lastAdvanceFrame = Time.frameCount;
            PlayDialogueAdvanceSound();
            if (Online)
                FindFirstObjectByType<Level1OnlinePlay>()?.SendDialogueAdvanceSound();
            if (!finalText && Time.unscaledTime - revealStarted < CurrentLine.text.Length / CharactersPerSecond)
            {
                finalText = true;
                autoAdvanceRemaining = AutoAdvanceDelay;
                revision++;
                return true;
            }
            AdvanceLine();
            return true;
        }

        internal void PlayDialogueAdvanceSound() =>
            PlayDialogueSound(dialogueAudio != null ? dialogueAudio.hover : null, 0.5f);

        private void PlayDialogueSound(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            if (dialogueEffects == null)
            {
                dialogueEffects = gameObject.AddComponent<AudioSource>();
                dialogueEffects.playOnAwake = false;
                dialogueEffects.outputAudioMixerGroup = dialogueAudio.Sfx;
            }
            dialogueEffects.PlayOneShot(clip, volume);
        }

        private void AdvanceLine()
        {
            lastAdvanceFrame = Time.frameCount;
            if (++line < Level1DialogueLines.Sequences[sequence].lines.Length)
            {
                BeginLine();
                return;
            }
            completed.Add(sequence);
            StartNext();
            if (phase == Phase.Beaver)
            {
                readyMask = 0;
                SetPhase(Phase.Finished);
                PlayCompletionSound();
            }
        }

        private (string speaker, string text) CurrentLine => Level1DialogueLines.Sequences[sequence].lines[line];

        private void SetPhase(Phase value)
        {
            phase = value;
            phaseStarted = Time.unscaledTime;
            revision++;
        }

        internal void ConfirmCamera(int seat, int observedRevision)
        {
            if (phase == Phase.Camera && observedRevision == revision) cameraReadyMask |= 1 << seat;
        }

        internal void WriteSnapshot(out int rev, out int active, out int lineIndex, out int first,
            out bool full, out byte ending, out int ready)
        {
            rev = revision; active = sequence; lineIndex = line; first = firstSeat;
            full = finalText; ending = (byte)phase; ready = readyMask;
        }

        internal void ReadSnapshot(int rev, int active, int lineIndex, int first, bool full, byte ending, int ready)
        {
            if (rev < revision) return;
            if (active != sequence || lineIndex != line) revealStarted = Time.unscaledTime;
            if (phase != (Phase)ending)
            {
                phaseStarted = Time.unscaledTime;
                if ((Phase)ending == Phase.Finished) PlayCompletionSound();
                if ((Phase)ending == Phase.Returned)
                {
                    PlaceAtSanctuary(players[0], foxSanctuary, false);
                    PlaceAtSanctuary(players[1], monkeySanctuary, false);
                }
            }
            revision = rev; sequence = active; line = lineIndex; firstSeat = first;
            finalText = full; phase = (Phase)ending; readyMask = ready;
        }

        internal void ResetRun()
        {
            pending.Clear();
            accepted.Clear();
            completed.Clear();
            Array.Clear(checkpointProgress, 0, checkpointProgress.Length);
            crateDelivered = false;
            crateHintDue = -1f;
            ravineArrivals = platformArrivals = readyMask = cameraReadyMask = 0;
            firstPlatformSeat = -1;
            sequence = -1;
            revision = 0;
            phase = Phase.Exploring;
            foreach (var player in players)
            {
                player.StoryCheckpoint = null;
                player.SetStoryLocked(false);
            }
        }

        private void ReturnToSanctuary()
        {
            for (int seat = 0; seat < players.Length; seat++)
            {
                var actor = players[seat];
                PlaceAtSanctuary(actor, seat == 0 ? foxSanctuary : monkeySanctuary, true);
                actor.SetStoryLocked(false);
            }
            readyMask = 0;
            SetPhase(Phase.Returned);
        }

        private static void PlaceAtSanctuary(PrototypeMotor actor, Transform anchor, bool authority)
        {
            if (anchor == null) return;
            if (authority)
            {
                actor.StoryCheckpoint = anchor;
                actor.Warp(anchor.position);
            }
            else actor.transform.position = anchor.position;
            actor.Facing.rotation = anchor.rotation;
        }

        private void PlayCompletionSound()
        {
            if (levelCompleteSound != null)
                AudioSource.PlayClipAtPoint(levelCompleteSound, beaver.position);
        }

        private void UpdatePresentation()
        {
            if (!presented && (sequence >= 0 || Cinematic)) BuildPresentation();
            if (!presented) return;
            float transition = Mathf.Clamp01((Time.unscaledTime - phaseStarted) / .65f);
            float darkness = phase == Phase.Returning ? transition : phase == Phase.Returned ? 1f - transition : 0f;
            blackout.color = new Color(0, 0, 0, darkness);
            foreach (var camera in Camera.allCameras)
                if (camera.gameObject.scene == gameObject.scene && camera.TryGetComponent<PrototypeFollowCamera>(out var follow))
                    follow.SetCinematic(Cinematic ? shotAnchor : null, lookAt != null ? lookAt : beaver,
                        transitionDuration, cameraEasing, cameraOffset, cinematicFov);

            bool showing = sequence >= 0;
            if (showing && !dialoguePanel.gameObject.activeSelf && dialogueAudio != null)
                PlayDialogueSound(dialogueAudio.dialoguePop);
            float fadeTime = showing ? hudTheme.fadeIn : hudTheme.fadeOut;
            dialogueOpacity = Mathf.MoveTowards(dialogueOpacity, showing ? 1f : 0f,
                Time.unscaledDeltaTime / Mathf.Max(.01f, fadeTime));
            dialogueFade.alpha = Mathf.SmoothStep(0f, 1f, dialogueOpacity);
            dialoguePanel.anchoredPosition = Vector2.down * (hudTheme.rise * (1f - dialogueFade.alpha));
            dialoguePanel.gameObject.SetActive(showing || dialogueOpacity > 0f);
            if (showing)
            {
                var row = CurrentLine;
                speakerLabel.text = row.speaker switch
                {
                    "First Animal" => firstSeat == 0 ? "Fox" : "Monkey",
                    "Other Animal" => firstSeat == 0 ? "Monkey" : "Fox",
                    _ => row.speaker
                };
                int letters = finalText ? row.text.Length :
                    Mathf.Min(row.text.Length, Mathf.FloorToInt((Time.unscaledTime - revealStarted) * CharactersPerSecond));
                if (speechLabel.text != row.text) speechLabel.text = row.text;
                speechLabel.maxVisibleCharacters = letters;
                var desired = hudTheme.SpeakerColor(speakerLabel.text);
                tagColor = Color.Lerp(tagColor, desired, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                speakerTag.color = tagColor;
                speakerTag.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    Mathf.Clamp(speakerLabel.preferredWidth + 44f, 113f, 235f));
                advanceLabel.alpha = letters == row.text.Length ? .9f + .1f * Mathf.Sin(Time.unscaledTime * 3f) : .56f;
            }
            completionPanel.gameObject.SetActive(phase is Phase.Finished or Phase.Returning);
            if (!completionPanel.gameObject.activeSelf) return;
            completionFade.alpha = phase == Phase.Returning ? 1f : Mathf.Clamp01((Time.unscaledTime - phaseStarted) * 4f);
            completionLabel.text = phase == Phase.Returning ? "Returning to Sanctuary…" :
                $"Press Interact when you're ready.\n{((readyMask & 1) != 0 ? 1 : 0) + ((readyMask & 2) != 0 ? 1 : 0)} / 2 players ready";
            foxReady.text = (readyMask & 1) != 0 ? "Fox\nReady" : "Fox\nNot Ready";
            monkeyReady.text = (readyMask & 2) != 0 ? "Monkey\nReady" : "Monkey\nNot Ready";
        }

        private void BuildPresentation()
        {
            presented = true;
            canvas = PrototypeTestMenu.CanvasRoot("Level 1 Shared Dialogue");
            canvas.GetComponent<Canvas>().sortingOrder = 35;
            var safe = PrototypeTestMenu.Rect("Safe Area", canvas.transform, Vector2.zero, Vector2.zero);
            safe.anchorMax = Vector2.one;
            safe.gameObject.AddComponent<PrototypeSafeArea>();
            hudTheme = GameplayHudTheme.Current;
            float bottom = Online ? .07f : .33f;
            float side = Online ? .22f : .29f;
            dialoguePanel = Panel(safe, "Dialogue", new Vector2(side, bottom), new Vector2(1f - side, bottom + .19f));
            dialoguePanel.gameObject.SetActive(false);
            var artwork = dialoguePanel.GetComponent<Image>();
            artwork.sprite = hudTheme.dialogue;
            artwork.type = Image.Type.Sliced;
            artwork.pixelsPerUnitMultiplier = 1.65f;
            artwork.color = Color.white;
            dialogueFade = dialoguePanel.gameObject.AddComponent<CanvasGroup>();
            dialogueFade.alpha = 0f;
            dialogueFade.blocksRaycasts = false;
            var tag = GameplayHudTheme.Art(dialoguePanel, "Speaker tag", new Vector2(.055f, .96f),
                new Vector2(142, 49), hudTheme.nameTag);
            tag.preserveAspect = false;
            tag.rectTransform.pivot = new Vector2(0f, .5f);
            tag.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -4f);
            speakerTag = tag;
            tagColor = Color.white;
            speakerLabel = DialogueText(tag.rectTransform, "Speaker", Vector2.zero, Vector2.one, 25);
            speakerLabel.alignment = TextAlignmentOptions.Center;
            speakerLabel.fontStyle = FontStyles.Bold;
            speakerLabel.color = new Color32(42, 30, 24, 255);
            speechLabel = DialogueText(dialoguePanel, "Line", new Vector2(.065f, .22f),
                new Vector2(.94f, .83f), 31);
            speechLabel.enableAutoSizing = false;
            speechLabel.textWrappingMode = TextWrappingModes.Normal;
            speechLabel.overflowMode = TextOverflowModes.Truncate;
            advanceLabel = DialogueText(dialoguePanel, "Advance", new Vector2(.56f, .045f),
                new Vector2(.93f, .19f), 19);
            advanceLabel.alignment = TextAlignmentOptions.MidlineRight;
            advanceLabel.text = "Press Interact to continue";
            completionPanel = Panel(safe, "Finished", new Vector2(.20f, .18f), new Vector2(.80f, .82f));
            completionFade = completionPanel.gameObject.AddComponent<CanvasGroup>();
            Label(completionPanel, "Title", "Finished!", .80f, 68, new Color(.96f, .76f, .42f));
            Label(completionPanel, "Subtitle", "Together, you made it.", .66f, 36, Color.white);
            foxReady = Label(completionPanel, "Fox ready", "", .40f, 34, Color.white, .28f);
            monkeyReady = Label(completionPanel, "Monkey ready", "", .40f, 34, Color.white, .72f);
            completionLabel = Label(completionPanel, "Ready instructions", "", .16f, 28, Color.white);
            AddPortrait(completionPanel, foxPortrait, .28f);
            AddPortrait(completionPanel, monkeyPortrait, .72f);
            var fade = Panel(canvas.transform, "Return Fade", Vector2.zero, Vector2.one);
            blackout = fade.GetComponent<Image>();
        }

        private TextMeshProUGUI DialogueText(Transform parent, string name, Vector2 min, Vector2 max, float size)
        {
            var rect = PrototypeTestMenu.Rect(name, parent, Vector2.zero, Vector2.zero);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (hudTheme.dialogueFont != null) text.font = hudTheme.dialogueFont;
            text.fontSize = size;
            text.fontSizeMax = size;
            text.color = hudTheme.ink;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform Panel(Transform parent, string label, Vector2 min, Vector2 max)
        {
            var rect = PrototypeTestMenu.Rect(label, parent, Vector2.zero, Vector2.zero);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(.11f, .17f, .16f, .95f);
            image.raycastTarget = false;
            return rect;
        }

        private static Text Label(Transform parent, string name, string value, float y, int size, Color color, float x = .5f)
        {
            var text = PrototypeTestMenu.TextAt(parent, value, new Vector2(x, y), Vector2.zero, size);
            text.gameObject.name = name;
            float half = x == .5f ? .47f : .20f;
            text.rectTransform.anchorMin = new Vector2(x - half, y - .17f);
            text.rectTransform.anchorMax = new Vector2(x + half, y + .17f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = size;
            text.color = color;
            return text;
        }

        private static void AddPortrait(Transform parent, Sprite sprite, float x)
        {
            if (sprite == null) return;
            var image = PrototypeTestMenu.Rect("Portrait", parent, new Vector2(x, .56f), new Vector2(72, 72))
                .gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (arrivals == null) return;
            foreach (var entry in arrivals)
            {
                if (entry?.area == null) continue;
                Gizmos.matrix = entry.area.transform.localToWorldMatrix;
                Gizmos.color = entry.checkpointIndex == 0 ? new Color(.8f, .65f, .2f) : Color.cyan;
                Gizmos.DrawWireCube(entry.area.center, entry.area.size);
                Gizmos.matrix = Matrix4x4.identity;
                DrawAnchor(entry.foxRespawn);
                DrawAnchor(entry.monkeyRespawn);
            }
        }

        private static void DrawAnchor(Transform anchor)
        {
            if (anchor == null) return;
            Gizmos.DrawWireSphere(anchor.position, .15f);
            Gizmos.DrawRay(anchor.position, anchor.forward * .8f);
        }
    }
}
