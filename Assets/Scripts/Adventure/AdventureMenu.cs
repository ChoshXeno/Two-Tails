using System;
using System.Linq;
using TMPro;
using TwoTails.Prototype;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TwoTails.Adventure
{
    [DisallowMultipleComponent]
    public sealed class AdventureMenu : MonoBehaviour
    {
        private enum Page { Main, Play, LocalNew, OnlineNew, Settings, Keybinds, Sound, Exit, Disconnected, LocalReady, Room, Intro }
        private static readonly Color Cream = new(.98f, .91f, .76f);
        private static readonly Color Honey = new(.96f, .72f, .36f);
        private static readonly Color Deep = new(.04f, .12f, .14f);
        private static readonly Color Moss = new(.12f, .24f, .23f);

        [SerializeField] private Texture2D background;
        [SerializeField] private Sprite foxPortrait, monkeyPortrait;
        [SerializeField] private InputActionAsset localBindings;
        [SerializeField] private AdventureAudio audioSettings;
        [SerializeField, TextArea] private string playerOneCamera;
        [SerializeField, TextArea] private string playerTwoCamera;
        [SerializeField, TextArea] private string vision;

        private AdventureFlow flow;
        private InputActionAsset inputs;
        private InputAction[] interact;
        private RectTransform safe, content;
        private AudioSource music, effects;
        private Page page;
        private Text status, codeLabel;
        private readonly Text[] ready = new Text[2];
        private Button create, join, leave, copy, roomReady, back;
        private readonly Button[] animalCards = new Button[2];
        private readonly Outline[] animalHighlights = new Outline[2];
        private InputField code;
        private RawImage storyImage, previousImage;
        private Image curtain;
        private RectTransform introBackdrop, chapter;
        private TextMeshProUGUI storyCaption, storySpeaker, pageNumber, continueHint;
        private RectTransform skipControl, skipFill;
        private bool skipPointerHeld, skipRequested;
        private float skipHeld;
        private const float SkipHoldSeconds = 1.25f;
        private AudioSource ambience;
        private int shownPanel = -1, shownDialogue = -1;
        private const float SplashMusicFadeSeconds = .45f;
        private bool chapterShown;
        private bool finalPagePlayed;
        private int previousPeers = -1;
        private bool leavingRoom;
        private string roomEntryNotice;
        private string exitHint;

        private void Start()
        {
            flow = AdventureFlow.Instance;
            if (flow == null) { Debug.LogError("The Adventure menu requires an AdventureFlow.", this); return; }
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            audioSettings.ApplySaved();
            music = gameObject.AddComponent<AudioSource>();
            music.outputAudioMixerGroup = audioSettings.Music;
            music.loop = true;
            effects = gameObject.AddComponent<AudioSource>();
            effects.outputAudioMixerGroup = audioSettings.Sfx;
            flow.ConfigureAudio(audioSettings);
            PlayMenuMusic();
            inputs = Instantiate(localBindings);
            interact = new[] { inputs.FindActionMap("Gameplay", true).FindAction("Interact", true),
                inputs.FindActionMap("DebugPlayer2", true).FindAction("Interact", true) };
            foreach (var action in interact) action.Enable();

            var canvas = PrototypeTestMenu.CanvasRoot("Two Tails Main Menu");
            canvas.transform.SetParent(transform, false);
            var canvasRoot = (RectTransform)canvas.transform;
            var surround = Box(canvasRoot, "Woodland backdrop", Vector2.zero, Vector2.one, Deep);
            if (background != null)
            {
                var backdrop = Area(surround, "Forest", Vector2.zero, Vector2.one);
                var image = backdrop.gameObject.AddComponent<RawImage>();
                image.texture = background;
                image.color = new Color(.67f, .81f, .77f);
                image.raycastTarget = false;
                var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = (float)background.width / background.height;
            }
            safe = Area(canvasRoot, "Safe Area", Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<PrototypeSafeArea>();
            if (AdventureFlow.ResumeOnlineMenu)
            {
                AdventureFlow.ResumeOnlineMenu = false;
                Show(Page.Disconnected);
            }
            else Show(Page.Main);
        }

        private void Update()
        {
            if (flow == null) return;
            if (flow.CurrentStage is AdventureFlow.Stage.Intro or AdventureFlow.Stage.Chapter or AdventureFlow.Stage.Loading)
            {
                if (page != Page.Intro) Show(Page.Intro);
                UpdateIntroSkip();
                if (!skipRequested && interact.Any(a => a.WasPressedThisFrame())) flow.Advance();
                DrawIntro();
                return;
            }
            if (page == Page.Intro) Show(flow.Mode == AdventureMode.Online ? Page.Room : Page.LocalReady);
            if (page == Page.LocalReady)
            {
                for (int seat = 0; seat < 2; seat++)
                    if (interact[seat].WasPressedThisFrame()) { PlayEffect(audioSettings.confirm); flow.ToggleReady(seat); }
                DrawReady();
            }
            if (page == Page.Room)
            {
                if (flow.Room.IsConnected && !code.isFocused && interact[0].WasPressedThisFrame())
                { PlayEffect(audioSettings.confirm); flow.ToggleReady(); }
                int seat = flow.LocalSeat;
                int peers = flow.Room.IsConnected && seat >= 0 ? flow.ConnectedMask & ~(1 << seat) : 0;
                if (previousPeers >= 0 && peers != previousPeers)
                {
                    if ((peers & ~previousPeers) != 0) PlayEffect(audioSettings.joined);
                    if ((previousPeers & ~peers) != 0) PlayEffect(audioSettings.left);
                }
                previousPeers = peers;
                DrawRoom();
            }
        }

        private void Show(Page next)
        {
            if (content != null)
            {
                content.gameObject.SetActive(false);
                Destroy(content.gameObject);
            }
            if (page == Page.Intro && next != Page.Intro)
            {
                PlayMenuMusic();
                if (curtain != null) Destroy(curtain.gameObject);
                if (introBackdrop != null) Destroy(introBackdrop.gameObject);
                if (chapter != null) Destroy(chapter.gameObject);
            }
            page = next;
            var wide = next is Page.Keybinds or Page.LocalReady or Page.Room or Page.Disconnected;
            content = next == Page.Intro ? Area(safe, "Storybook Intro", Vector2.zero, Vector2.one) :
                Box(safe, next.ToString(), wide ? new Vector2(.14f, .07f) : new Vector2(.075f, .10f),
                    wide ? new Vector2(.86f, .93f) : new Vector2(.455f, .90f), new Color(.035f, .105f, .11f, .96f));
            switch (next)
            {
                case Page.Main:
                    Title("Two Tails", "");
                    ButtonAt(content, "Play", .53f, () => Show(Page.Play));
                    ButtonAt(content, "Settings", .36f, () => Show(Page.Settings));
                    ButtonAt(content, "Exit", .19f, () => Show(Page.Exit));
                    break;
                case Page.Play:
                    Title("Play", "Choose how to explore together");
                    ButtonAt(content, "Online Play", .54f, () => Show(Page.OnlineNew));
                    ButtonAt(content, "Split Screen", .37f, () => Show(Page.LocalNew));
                    ButtonAt(content, "Return", .17f, () => Show(Page.Main));
                    break;
                case Page.LocalNew:
                case Page.OnlineNew:
                    bool online = next == Page.OnlineNew;
                    Title(online ? "Online Play" : "Split Screen", "Start a new adventure");
                    ButtonAt(content, "New Game", .50f, () =>
                    {
                        flow.OpenLobby(online ? AdventureMode.Online : AdventureMode.SplitScreen);
                        Show(online ? Page.Room : Page.LocalReady);
                    });
                    ButtonAt(content, "Return", .27f, () => Show(Page.Play));
                    break;
                case Page.Settings:
                    Title("Settings", "");
                    ButtonAt(content, "Keybinds", .54f, () => Show(Page.Keybinds));
                    ButtonAt(content, "Sound Settings", .37f, () => Show(Page.Sound));
                    ButtonAt(content, "Return", .17f, () => Show(Page.Main));
                    break;
                case Page.Keybinds: BuildKeybinds(); break;
                case Page.Sound: BuildSound(); break;
                case Page.Disconnected:
                    Title("Player Disconnected", "The other player disconnected or the connection was lost.");
                    ButtonAt(content, "Return to Main Menu", .42f, () => Show(Page.Main));
                    break;
                case Page.Exit:
                    Title("Leave Two Tails?", "Are you sure you want to leave?");
                    ButtonAt(content, "Exit", .50f, Exit);
                    ButtonAt(content, "Cancel", .28f, () => Show(Page.Main));
                    status = Label(content, "", new Vector2(.06f, .04f), new Vector2(.94f, .15f), 23);
                    break;
                case Page.LocalReady:
                    Title("Split Screen", "Both players must be ready");
                    PlayerCard(0, true);
                    PlayerCard(1, true);
                    status = Label(content, "", new Vector2(.05f, .16f), new Vector2(.95f, .24f), 26);
                    ButtonAt(content, "Return", .09f, () =>
                    {
                        flow.OpenLobby(AdventureMode.SplitScreen);
                        Show(Page.LocalNew);
                    }, .35f, .095f);
                    DrawReady();
                    break;
                case Page.Room: BuildRoom(); break;
                case Page.Intro: BuildIntro(); break;
            }
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void Title(string title, string subtitle)
        {
            Label(content, title, new Vector2(.04f, .77f), new Vector2(.96f, .95f),
                page == Page.Main ? 87 : 59).color = Honey;
            if (!string.IsNullOrEmpty(subtitle))
                Label(content, subtitle, new Vector2(.05f, .68f), new Vector2(.95f, .78f), 26);
        }

        private void BuildKeybinds()
        {
            Label(content, "Keybinds", new Vector2(.04f, .84f), new Vector2(.96f, .97f), 58).color = Honey;
            Label(content, Bindings("Gameplay", "Player 1 · Fox", playerOneCamera),
                new Vector2(.05f, .22f), new Vector2(.48f, .81f), 27).alignment = TextAnchor.UpperLeft;
            Label(content, Bindings("DebugPlayer2", "Player 2 · Monkey", playerTwoCamera),
                new Vector2(.52f, .22f), new Vector2(.95f, .81f), 27).alignment = TextAnchor.UpperLeft;
            Label(content, vision + "\nOnline touch: stick to move, Interact and Jump buttons, drag to orbit, pinch to zoom.",
                new Vector2(.05f, .14f), new Vector2(.95f, .26f), 22);
            ButtonAt(content, "Return", .075f, () => Show(Page.Settings), .34f, .09f);
        }

        private string Bindings(string map, string heading, string camera)
        {
            var actionMap = localBindings.FindActionMap(map, true);
            string KeyList(string name)
            {
                var action = actionMap.FindAction(name);
                if (action == null) return "";
                var values = new System.Collections.Generic.List<string>();
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.isComposite)
                    {
                        int end = i + 1;
                        while (end < action.bindings.Count && action.bindings[end].isPartOfComposite) end++;
                        if (Enumerable.Range(i + 1, end - i - 1)
                            .Any(index => action.bindings[index].effectivePath.StartsWith("<Keyboard>", StringComparison.Ordinal)))
                            values.Add(action.GetBindingDisplayString(i));
                        i = end - 1;
                    }
                    else if (binding.effectivePath.StartsWith("<Keyboard>", StringComparison.Ordinal))
                        values.Add(action.GetBindingDisplayString(i));
                }
                return string.Join(" / ", values.Distinct());
            }
            string interactKeys = KeyList("Interact");
            string surface = KeyList("Surface");
            return $"{heading}\n\nMove  {KeyList("Move")}\nJump  {KeyList("Jump")}\nInteract / pull  {interactKeys}\n" +
                $"Climb  Move into vines; hold {interactKeys} on a rope\n" +
                (string.IsNullOrEmpty(surface) ? "" : $"Surface / animal action  {surface}\n") + camera;
        }

        private void BuildSound()
        {
            Title("Sound Settings", "Adjust each audio channel");
            BuildVolumeSliders(content, audioSettings);
            ButtonAt(content, "Return", .10f, () => { PlayerPrefs.Save(); Show(Page.Settings); }, .55f, .10f);
        }

        internal static void BuildVolumeSliders(RectTransform content, AdventureAudio audioSettings)
        {
            string[] labels = { "Master Volume", "Music Volume", "SFX Volume" };
            for (int i = 0; i < labels.Length; i++)
            {
                int channel = i;
                float y = .60f - i * .16f;
                var value = Label(content, "", new Vector2(.10f, y), new Vector2(.90f, y + .06f), 26);
                value.alignment = TextAnchor.MiddleLeft;
                var track = Area(content, labels[i], new Vector2(.12f, y - .075f), new Vector2(.88f, y - .005f));
                var slider = track.gameObject.AddComponent<Slider>();
                slider.minValue = 0;
                slider.maxValue = 100;
                slider.wholeNumbers = true;
                Box(track, "Track", new Vector2(0, .39f), new Vector2(1, .61f), Moss);
                var fill = Box(track, "Fill", new Vector2(0, .39f), new Vector2(1, .61f), Honey);
                slider.fillRect = fill;
                var handleArea = Area(track, "Handle Area", Vector2.zero, Vector2.one);
                var handle = Box(handleArea, "Thumb", new Vector2(0, .12f), new Vector2(0, .88f), Cream);
                handle.offsetMin = new Vector2(-12, 0);
                handle.offsetMax = new Vector2(12, 0);
                handle.GetComponent<Image>().raycastTarget = true;
                slider.handleRect = handle;
                slider.targetGraphic = handle.GetComponent<Image>();
                track.gameObject.AddComponent<Image>().color = Color.clear;
                slider.SetValueWithoutNotify(audioSettings.GetVolume(channel));
                value.text = $"{labels[channel]}   {slider.value:0}%";
                slider.onValueChanged.AddListener(v =>
                {
                    audioSettings.SetVolume(channel, v);
                    value.text = $"{labels[channel]}   {v:0}%";
                });
            }
        }

        private void PlayerCard(int seat, bool interactive)
        {
            float x = seat == 0 ? .05f : .52f;
            var card = Box(content, seat == 0 ? "Fox" : "Monkey",
                new Vector2(x, interactive ? .27f : .31f), new Vector2(x + .43f, .67f), Moss);
            string species = seat == 0 ? "Fox" : "Monkey";
            string identity = interactive ? $"Player {seat + 1} · {species}" : species;
            Label(card, identity,
                new Vector2(.02f, .76f), new Vector2(.98f, .97f), 36).color = Honey;
            var portrait = Area(card, "Portrait", new Vector2(.24f, .26f), new Vector2(.76f, .75f))
                .gameObject.AddComponent<Image>();
            portrait.sprite = seat == 0 ? foxPortrait : monkeyPortrait;
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            ready[seat] = Label(card, "Not Ready", new Vector2(.02f, interactive ? .16f : .04f),
                new Vector2(.98f, interactive ? .34f : .28f), 27);
            if (interactive) ButtonAt(card, "Toggle Ready", .10f, () => flow.ToggleReady(seat), .77f, .17f);
            else
            {
                var background = card.GetComponent<Image>();
                background.raycastTarget = true;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => { PlayEffect(audioSettings.confirm); flow.SelectAnimal(seat); });
                AddHover(button);
                animalCards[seat] = button;
                var outline = card.gameObject.AddComponent<Outline>();
                outline.effectColor = Honey;
                outline.effectDistance = new Vector2(3f, 3f);
                outline.enabled = false;
                animalHighlights[seat] = outline;
            }
        }

        private void DrawReady()
        {
            for (int i = 0; i < 2; i++)
                ready[i].text = (flow.ReadyMask & (1 << i)) != 0 ? "Ready" : "Not Ready";
            status.text = flow.CountdownRemaining >= 0
                ? $"Starting adventure in {Mathf.CeilToInt((float)flow.CountdownRemaining)}…"
                : "Press your Interact key or tap your Ready button.";
        }

        private void BuildRoom()
        {
            Title("Online Room", "Play with one friend by invitation");
            var field = Box(content, "Invitation Code", new Vector2(.06f, .51f), new Vector2(.56f, .62f), Moss);
            field.GetComponent<Image>().raycastTarget = true;
            code = field.gameObject.AddComponent<InputField>();
            code.characterLimit = 24;
            code.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            code.lineType = InputField.LineType.SingleLine;
            code.textComponent = Label(field, "", new Vector2(.04f, .04f), new Vector2(.96f, .96f), 33);
            var placeholder = Label(field, "Invitation code", new Vector2(.04f, .04f), new Vector2(.96f, .96f), 30);
            placeholder.color = new Color(.76f, .81f, .75f);
            code.placeholder = placeholder;
            join = ButtonAt(content, "Join Room", .565f, () => { roomEntryNotice = null; _ = flow.Room.JoinAsync(code.text); }, .32f, .11f, .76f);
            create = ButtonAt(content, "Create Room", .40f, () => { roomEntryNotice = null; _ = flow.Room.CreateAsync(); }, .45f, .11f);
            PlayerCard(0, false);
            PlayerCard(1, false);
            codeLabel = Label(content, "", new Vector2(.04f, .23f), new Vector2(.60f, .30f), 31);
            copy = ButtonAt(content, "Copy Code", .265f, () => GUIUtility.systemCopyBuffer = flow.Room.JoinCode, .30f, .075f, .77f);
            status = Label(content, "", new Vector2(.04f, .14f), new Vector2(.96f, .23f), 26);
            back = ButtonAt(content, "Return", .085f, () => Show(Page.OnlineNew), .26f, .09f, .19f);
            roomReady = ButtonAt(content, "Ready", .085f, () => flow.ToggleReady(), .30f, .09f);
            leave = ButtonAt(content, "Leave Room", .085f, LeaveOrCancel, .26f, .09f, .81f);
            DrawRoom();
        }

        private void DrawRoom()
        {
            bool connected = flow.Room.IsConnected;
            code.gameObject.SetActive(!connected);
            join.gameObject.SetActive(!connected);
            create.gameObject.SetActive(!connected);
            join.interactable = create.interactable = flow.Room.CanOpen;
            code.interactable = flow.Room.CanOpen;
            back.interactable = flow.Room.CanSwitchMode;
            leave.gameObject.SetActive(connected || flow.Room.CanCancel);
            leave.GetComponentInChildren<Text>().text = connected ? "Leave Room" : "Cancel";
            roomReady.gameObject.SetActive(connected);
            int localSeat = flow.LocalSeat;
            int mine = flow.SelectedAnimal(localSeat);
            int theirs = localSeat >= 0 ? flow.SelectedAnimal(1 - localSeat) : -1;
            bool localReady = localSeat >= 0 && (flow.ReadyMask & (1 << localSeat)) != 0;
            bool remoteReady = localSeat >= 0 && (flow.ReadyMask & (1 << (1 - localSeat))) != 0;
            roomReady.interactable = connected && mine >= 0;
            roomReady.GetComponentInChildren<Text>().text = localReady ? "Unready" : "Ready";
            copy.gameObject.SetActive(connected && !string.IsNullOrEmpty(flow.Room.JoinCode));
            codeLabel.text = connected ? (string.IsNullOrEmpty(flow.Room.JoinCode) ? "Joined by invitation" : $"Code  {flow.Room.JoinCode}") : "";
            for (int i = 0; i < 2; i++)
            {
                var card = animalCards[i];
                card.gameObject.SetActive(connected);
                card.interactable = connected && !localReady && theirs != i;
                card.targetGraphic.color = mine == i ? new Color(.38f, .25f, .10f) : theirs == i ? Deep : Moss;
                animalHighlights[i].enabled = mine == i;
                ready[i].color = mine == i ? Honey : Cream;
                ready[i].text = mine == i ? (localReady ? "Your animal · Ready" : "Your animal") :
                    theirs == i ? (remoteReady ? "Taken · Ready" : "Taken") : "Available";
            }
            status.text = !connected ? roomEntryNotice ?? flow.Room.Status : flow.CountdownRemaining >= 0
                ? $"Starting adventure in {Mathf.CeilToInt((float)flow.CountdownRemaining)}…"
                : mine < 0 ? "Tap Fox or Monkey to choose." : flow.ConnectedMask != 3
                    ? "Waiting for another player…" : localReady
                        ? "Waiting for your partner to ready up." : "Press Ready or tap your animal again to release it.";
        }

        private async void LeaveOrCancel()
        {
            if (leavingRoom) return;
            if (flow.Room.CanCancel) { flow.Room.Cancel(); return; }
            if (flow.LocalSeat >= 0 && (flow.ReadyMask & (1 << flow.LocalSeat)) != 0)
                flow.ToggleReady();
            leavingRoom = true;
            try { await flow.Room.LeaveAsync(); }
            finally { leavingRoom = false; }
        }

        private void BuildIntro()
        {
            skipPointerHeld = skipRequested = false;
            skipHeld = 0f;
            shownPanel = shownDialogue = -1;
            chapterShown = false;
            finalPagePlayed = false;
            introBackdrop = Box(safe.parent, "Storybook paper", Vector2.zero, Vector2.one,
                new Color32(249, 240, 222, 255));
            introBackdrop.SetSiblingIndex(safe.GetSiblingIndex());
            var tap = introBackdrop.gameObject.AddComponent<Button>();
            introBackdrop.GetComponent<Image>().raycastTarget = true;
            tap.transition = Selectable.Transition.None;
            tap.navigation = new Navigation { mode = Navigation.Mode.None };
            tap.onClick.AddListener(flow.Advance);

            var art = Area(content, "Illustration area", new Vector2(.04f, .235f), new Vector2(.96f, .97f));
            previousImage = Illustration(art, "Previous illustration");
            storyImage = Illustration(art, "Current illustration");
            storySpeaker = StoryText(content, "Speaker", "", .182f, .231f, 32);
            storyCaption = StoryText(content, "Narration or dialogue", "", .066f, .183f, 41);
            pageNumber = StoryText(content, "Page number", "", .014f, .059f, 23);
            continueHint = StoryText(content, "Continue hint", "Tap anywhere to continue", .014f, .059f, 23);
            pageNumber.rectTransform.anchorMax = new Vector2(.26f, .059f);
            pageNumber.alignment = TextAlignmentOptions.Left;
            continueHint.rectTransform.anchorMin = new Vector2(.53f, .014f);
            continueHint.alignment = TextAlignmentOptions.Right;

            skipControl = Box(content, "Skip intro", new Vector2(.76f, .94f), new Vector2(.98f, .995f), Deep);
            skipControl.GetComponent<Image>().raycastTarget = true;
            var skipLabel = StoryText(skipControl, "Hold prompt", "Hold to skip / Esc", .22f, 1f, 24);
            skipLabel.color = Cream;
            skipLabel.raycastTarget = false;
            var track = Box(skipControl, "Skip progress track", new Vector2(.06f, .10f), new Vector2(.94f, .22f), Moss);
            track.GetComponent<Image>().raycastTarget = false;
            skipFill = Box(track, "Skip progress", Vector2.zero, new Vector2(0f, 1f), Honey);
            skipFill.GetComponent<Image>().raycastTarget = false;
            var holdEvents = skipControl.gameObject.AddComponent<EventTrigger>();
            void BindHold(EventTriggerType type, bool held)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(_ => skipPointerHeld = held);
                holdEvents.triggers.Add(entry);
            }
            BindHold(EventTriggerType.PointerDown, true);
            BindHold(EventTriggerType.PointerUp, false);
            BindHold(EventTriggerType.PointerExit, false);

            curtain = Box(safe.parent, "Storybook fade", Vector2.zero, Vector2.one, Color.clear).GetComponent<Image>();
            chapter = Area(safe.parent, "Chapter title", Vector2.zero, Vector2.one);
            chapter.gameObject.AddComponent<PrototypeSafeArea>();
            var chapterTitle = StoryText(chapter, "Title", "TWO TAILS", .56f, .73f, 92);
            chapterTitle.fontStyle = FontStyles.Bold;
            StoryText(chapter, "Chapter", "Chapter One", .44f, .53f, 42).color = Cream;
            StoryText(chapter, "Subtitle", "The Search Begins", .29f, .45f, 64).color = Cream;
            chapterTitle.color = Cream;
            chapter.gameObject.SetActive(false);

            ambience = introBackdrop.gameObject.AddComponent<AudioSource>();
            ambience.outputAudioMixerGroup = audioSettings.Sfx;
            ambience.loop = true;
            music.volume = 1f;
            if (flow.Intro.music != null) { music.clip = flow.Intro.music; music.Play(); }
        }

        private static RawImage Illustration(RectTransform parent, string name)
        {
            var area = Area(parent, name, Vector2.zero, Vector2.one);
            var fit = area.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var image = area.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        private static void SetIllustration(RawImage image, Texture texture)
        {
            image.texture = texture;
            if (texture != null)
                image.GetComponent<AspectRatioFitter>().aspectRatio = (float)texture.width / texture.height;
        }

        private TextMeshProUGUI StoryText(Transform parent, string name, string value, float bottom, float top, int size)
        {
            var label = Area(parent, name, new Vector2(.075f, bottom), new Vector2(.925f, top))
                .gameObject.AddComponent<TextMeshProUGUI>();
            if (flow.Intro.font != null) label.font = flow.Intro.font;
            label.text = value;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .65f;
            label.fontSizeMax = size;
            label.color = new Color32(70, 46, 33, 255);
            label.raycastTarget = false;
            return label;
        }

        private void UpdateIntroSkip()
        {
            bool inIntro = flow.CurrentStage == AdventureFlow.Stage.Intro;
            skipControl.gameObject.SetActive(inIntro);
            if (!inIntro) return;
            bool held = Application.isFocused && (skipPointerHeld || Keyboard.current?.escapeKey.isPressed == true);
            if (!held)
            {
                skipHeld = 0f;
                skipRequested = false;
            }
            else if (!skipRequested)
            {
                skipHeld += Time.unscaledDeltaTime;
                if (skipHeld >= SkipHoldSeconds)
                {
                    skipRequested = true;
                    flow.SkipIntro();
                }
            }
            skipFill.anchorMax = new Vector2(Mathf.Clamp01(skipHeld / SkipHoldSeconds), 1f);
        }

        private void DrawIntro()
        {
            var data = flow.Intro;
            int panel = flow.PanelIndex;
            if (panel < 0 || panel >= data.panels.Length) return;
            float age = (float)flow.PanelAge;

            if (flow.CurrentStage != AdventureFlow.Stage.Intro)
            {
                if (!finalPagePlayed)
                {
                    finalPagePlayed = true;
                    PlayEffect(audioSettings.lastPage);
                }
                float fade = Mathf.Clamp01(age / data.finalFadeDuration);
                curtain.color = new Color(0, 0, 0, fade);
                if (fade >= 1 && !chapterShown)
                {
                    chapterShown = true;
                    chapter.gameObject.SetActive(true);
                    ambience.Stop();
                    PlayEffect(audioSettings.load);
                }
                if (chapterShown && music.isPlaying)
                {
                    music.volume = Mathf.MoveTowards(music.volume, 0f, Time.unscaledDeltaTime / SplashMusicFadeSeconds);
                    if (music.volume <= 0f) music.Stop();
                }
                return;
            }

            var entry = data.panels[panel];
            int line = flow.DialogueIndex;
            if (shownPanel != panel)
            {
                SetIllustration(previousImage, panel > 0 ? data.panels[panel - 1].illustration : null);
                SetIllustration(storyImage, entry.illustration);
                if (panel > 0 && data.pageTurn != null) effects.PlayOneShot(data.pageTurn);
                if (entry.audio != null) effects.PlayOneShot(entry.audio);
                if (ambience.clip != entry.ambience)
                {
                    ambience.Stop();
                    ambience.clip = entry.ambience;
                    if (ambience.clip != null) ambience.Play();
                }
                pageNumber.text = $"{panel + 1} / {data.panels.Length}";
                shownDialogue = -1;
                shownPanel = panel;
            }
            if (shownDialogue != line)
            {
                shownDialogue = line;
                var dialogue = entry.dialogue != null && line < entry.dialogue.Length ? entry.dialogue[line] : null;
                var speaker = dialogue?.speaker ?? entry.speaker;
                storySpeaker.text = speaker == StorybookIntro.Speaker.Narrator ? "" : speaker.ToString();
                storySpeaker.color = speaker == StorybookIntro.Speaker.Fox
                    ? new Color32(155, 72, 29, 255) : new Color32(65, 100, 62, 255);
                storyCaption.text = dialogue?.text ?? entry.caption;
            }

            float imageFade = line == 0 ? Mathf.SmoothStep(0, 1, age / data.FadeFor(panel)) : 1;
            previousImage.enabled = panel > 0 && imageFade < 1;
            storyImage.color = new Color(1, 1, 1, imageFade);
            float textFade = Mathf.SmoothStep(0, 1, age / data.textFadeDuration);
            storySpeaker.alpha = storyCaption.alpha = textFade;
            continueHint.alpha = flow.CanAdvance ? .8f : .35f;
        }

        private void Exit()
        {
            if (Application.isEditor) exitHint = "Exit confirmed. The Editor remains open.";
            else if (Application.platform == RuntimePlatform.IPhonePlayer) exitHint = "Use your device's Home gesture to leave.";
            else Application.Quit();
            status.text = exitHint;
        }

        private void OnDestroy()
        {
            if (inputs == null) return;
            inputs.Disable();
            Destroy(inputs);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) PlayerPrefs.Save();
        }

        private void PlayMenuMusic()
        {
            music.volume = 1f;
            music.clip = audioSettings.menuMusic;
            if (music.clip != null) music.Play();
        }

        private void PlayEffect(AudioClip clip)
        {
            if (clip != null) effects.PlayOneShot(clip);
        }

        internal static RectTransform Area(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = PrototypeTestMenu.Rect(name, parent, min, Vector2.zero);
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Box(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var rect = Area(parent, name, min, max);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static Text Label(Transform parent, string value, Vector2 min, Vector2 max, int size)
        {
            var label = PrototypeTestMenu.TextAt(parent, value, min, Vector2.zero, size);
            label.rectTransform.anchorMax = max;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.color = Cream;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = size;
            return label;
        }

        private Button ButtonAt(Transform parent, string title, float y, Action click,
            float width = .70f, float height = .13f, float x = .5f)
        {
            var button = StyledButton(parent, title, y, () =>
            {
                PlayEffect(title is "Return" or "Cancel" or "Leave Room" ? audioSettings.back : audioSettings.confirm);
                click();
            }, width, height, x);
            AddHover(button);
            return button;
        }

        private void AddHover(Button button)
        {
            var trigger = button.gameObject.AddComponent<EventTrigger>();
            var hover = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            hover.callback.AddListener(_ => { if (button.IsInteractable()) PlayEffect(audioSettings.hover); });
            trigger.triggers.Add(hover);
        }

        internal static Button StyledButton(Transform parent, string title, float y, Action click,
            float width = .70f, float height = .13f, float x = .5f)
        {
            var rect = Box(parent, title, new Vector2(x - width * .5f, y - height * .5f),
                new Vector2(x + width * .5f, y + height * .5f), Color.white);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Moss;
            colors.highlightedColor = new Color(.25f, .38f, .32f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.33f, .35f, .23f);
            colors.disabledColor = new Color(.13f, .17f, .17f, .7f);
            colors.fadeDuration = .12f;
            button.colors = colors;
            button.onClick.AddListener(() => click());
            Label(rect, title, new Vector2(.03f, .08f), new Vector2(.97f, .92f), 35);
            return button;
        }
    }
}
