using TwoTails.Prototype;
using TwoTails.Level1;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TwoTails.Adventure
{
    public sealed class AdventurePause : MonoBehaviour
    {
        private enum Page { Main, Settings, Exit }
        private AdventureAudio settings;
        private AudioSource effects;
        private RectTransform safe, panel;
        private Button pauseButton;
        private Page page;
        private bool paused, exiting;
        private float previousTimeScale;
        private bool previousAudioPause, previousCursorVisible;
        private CursorLockMode previousCursorLock;

        internal void Initialize(AdventureAudio audio)
        {
            settings = audio;
            settings.ApplySaved();
            var music = gameObject.AddComponent<AudioSource>();
            music.outputAudioMixerGroup = settings.Music;
            music.clip = settings.levelOneMusic;
            music.loop = true;
            music.playOnAwake = false;
            if (music.clip != null) music.Play();
            effects = gameObject.AddComponent<AudioSource>();
            effects.outputAudioMixerGroup = settings.Sfx;
            effects.ignoreListenerPause = true;
            effects.playOnAwake = false;

            if (EventSystem.current == null)
                new GameObject("Pause Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = PrototypeTestMenu.CanvasRoot("Pause Menu");
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().sortingOrder = 30000;
            safe = AdventureMenu.Area(canvas.transform, "Safe Area", Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<PrototypeSafeArea>();
            pauseButton = AdventureMenu.StyledButton(safe, "Pause", .943f, Toggle, .15f, .09f);
            var style = GameplayHudTheme.Current;
            var buttonRect = (RectTransform)pauseButton.transform;
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(.5f, 1f);
            buttonRect.sizeDelta = new Vector2(88f, 88f);
            buttonRect.anchoredPosition = new Vector2(0f, -54f);
            var pauseLabel = pauseButton.GetComponentInChildren<Text>();
            if (pauseLabel != null) pauseLabel.enabled = false;
            pauseButton.image.sprite = style.button;
            pauseButton.image.color = Color.white;
            pauseButton.image.preserveAspect = true;
            var buttonColors = pauseButton.colors;
            buttonColors.normalColor = Color.white;
            buttonColors.highlightedColor = new Color(.92f, 1f, .9f);
            buttonColors.selectedColor = buttonColors.highlightedColor;
            buttonColors.pressedColor = new Color(.78f, .87f, .75f);
            pauseButton.colors = buttonColors;
            GameplayHudTheme.Art(buttonRect, "Pause icon", new Vector2(.5f, .5f), new Vector2(34f, 34f), style.pause);
        }

        private bool CanPause => AdventureFlow.Instance == null ||
            AdventureFlow.Instance.CurrentStage == AdventureFlow.Stage.Gameplay;

        private void Update()
        {
            bool online = AdventureFlow.Instance != null && AdventureFlow.Instance.HasOnlineSession;
            if (online) SetPaused(AdventureFlow.Instance.GameplayPaused);
            pauseButton.gameObject.SetActive(CanPause && !paused && !exiting);
            var keyboard = Keyboard.current;
            if (keyboard == null || (!keyboard.escapeKey.wasPressedThisFrame && !keyboard.pKey.wasPressedThisFrame)) return;
            if (paused && page != Page.Main) Show(Page.Main);
            else Toggle();
        }

        private void Toggle()
        {
            if (exiting || !CanPause) return;
            if (AdventureFlow.Instance != null && AdventureFlow.Instance.HasOnlineSession)
                AdventureFlow.Instance.RequestPause(!paused);
            else SetPaused(!paused);
        }

        private void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            if (paused)
            {
                previousTimeScale = Time.timeScale;
                previousAudioPause = AudioListener.pause;
                previousCursorLock = Cursor.lockState;
                previousCursorVisible = Cursor.visible;
                Time.timeScale = 0;
                AudioListener.pause = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                Show(Page.Main);
            }
            else
            {
                Time.timeScale = previousTimeScale;
                AudioListener.pause = previousAudioPause;
                Cursor.lockState = previousCursorLock;
                Cursor.visible = previousCursorVisible;
                ClosePanel();
            }
        }

        private void Show(Page next)
        {
            if (exiting) return;
            page = next;
            ClosePanel();
            panel = AdventureMenu.Area(safe.parent, "Pause Overlay", Vector2.zero, Vector2.one);
            panel.gameObject.AddComponent<Image>().color = new Color(.025f, .06f, .06f, .93f);
            var card = AdventureMenu.Area(panel, "Pause Controls", new Vector2(.23f, .13f), new Vector2(.77f, .87f));
            var title = PrototypeTestMenu.TextAt(card, next switch
            {
                Page.Settings => "Sound Settings",
                Page.Exit => "All progress is unsaved. Are you sure?",
                _ => "Paused"
            }, new Vector2(.04f, .70f), Vector2.zero, 34);
            title.rectTransform.anchorMax = new Vector2(.96f, .91f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;
            title.alignment = TextAnchor.MiddleCenter;
            title.resizeTextForBestFit = true;
            switch (next)
            {
                case Page.Main:
                    Button(card, "Resume", .58f, Toggle);
                    Button(card, "Settings", .40f, () => Show(Page.Settings));
                    Button(card, "Exit", .22f, () => Show(Page.Exit));
                    break;
                case Page.Settings:
                    AdventureMenu.BuildVolumeSliders(card, settings);
                    Button(card, "Return", .10f, () => { PlayerPrefs.Save(); Show(Page.Main); }, true);
                    break;
                case Page.Exit:
                    Button(card, "Yes", .49f, ExitGameplay);
                    Button(card, "No", .28f, () => Show(Page.Main), true);
                    break;
            }
        }

        private void ClosePanel()
        {
            if (panel == null) return;
            var events = EventSystem.current;
            if (events != null)
            {
                var selected = events.currentSelectedGameObject;
                if (selected == null || selected.transform.IsChildOf(panel))
                    events.SetSelectedGameObject(null);
            }
            panel.gameObject.SetActive(false);
            Destroy(panel.gameObject);
            panel = null;
        }

        private void Button(Transform parent, string title, float y, System.Action action, bool back = false)
        {
            AdventureMenu.StyledButton(parent, title, y, () =>
            {
                var clip = back ? settings.back : settings.confirm;
                if (clip != null) effects.PlayOneShot(clip);
                action();
            });
        }

        private void ExitGameplay()
        {
            exiting = true;
            PlayerPrefs.Save();
            if (AdventureFlow.Instance != null) AdventureFlow.Instance.ExitGameplay();
            else SceneManager.LoadSceneAsync("MainMenu");
        }

        private void OnDestroy()
        {
            SetPaused(false);
        }
    }
}
