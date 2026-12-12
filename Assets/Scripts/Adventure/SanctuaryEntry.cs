using System.Collections;
using TwoTails.Prototype;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TwoTails.Adventure
{
    [DefaultExecutionOrder(-100)]
    public sealed class SanctuaryEntry : MonoBehaviour
    {
        [SerializeField] private GameObject splitRig;
        [SerializeField] private PrototypeFollowCamera onlineView;
        [SerializeField, Min(.01f)] private float revealDuration = .6f;

        private IEnumerator Start()
        {
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = PrototypeTestMenu.CanvasRoot("Sanctuary Reveal");
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().sortingOrder = 50;
            var fade = PrototypeTestMenu.Rect("Fade", canvas.transform, Vector2.zero, Vector2.zero);
            fade.anchorMax = Vector2.one;
            var image = fade.gameObject.AddComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;

            var flow = AdventureFlow.Instance;
            if (flow != null && flow.Mode == AdventureMode.Online)
            {
                // Sanctuary contains local Fox and Monkey controller prefabs for
                // split-screen. Keep them dormant when online network players spawn.
                if (splitRig != null) splitRig.SetActive(false);
                onlineView.gameObject.SetActive(true);
                var network = NetworkManager.Singleton;
                while (network != null && network.IsListening && network.LocalClient?.PlayerObject == null)
                    yield return null;
                foreach (var player in FindObjectsByType<NetworkPlayerPrototype>())
                    player.ActivateAdventurePlayer(onlineView);
                if (Application.isMobilePlatform) BuildTouchControls();
            }
            else if (splitRig != null)
            {
                // This rig owns both scene controllers: P1 Fox and P2 Monkey.
                splitRig.SetActive(true);
                SanctuaryDam.Install(splitRig);
            }
            flow?.EnterGameplay();

            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < revealDuration)
            {
                image.color = new Color(0, 0, 0, 1f - (Time.unscaledTime - start) / revealDuration);
                yield return null;
            }
            Destroy(canvas);
        }

        private void BuildTouchControls()
        {
            var canvas = PrototypeTestMenu.CanvasRoot("Sanctuary Touch Controls");
            canvas.transform.SetParent(transform, false);
            var safe = PrototypeTestMenu.Rect("Safe Area", canvas.transform, Vector2.zero, Vector2.zero);
            safe.anchorMax = Vector2.one;
            safe.gameObject.AddComponent<PrototypeSafeArea>();
            var drag = PrototypeTestMenu.Rect("Orbit", safe, Vector2.zero, Vector2.zero);
            drag.anchorMax = Vector2.one;
            drag.gameObject.AddComponent<Image>().color = Color.clear;
            drag.gameObject.AddComponent<PrototypeOrbitDrag>().Configure(onlineView);
            var stickBase = PrototypeTestMenu.Rect("Movement", safe, new Vector2(.13f, .21f), new Vector2(212, 212));
            stickBase.gameObject.AddComponent<Image>().color = new Color(.13f, .28f, .27f, .68f);
            var thumb = PrototypeTestMenu.Rect("Thumb", stickBase, Vector2.one * .5f, new Vector2(110, 110));
            thumb.gameObject.AddComponent<Image>().color = new Color(.63f, .74f, .63f, .85f);
            var stick = thumb.gameObject.AddComponent<OnScreenStick>();
            stick.controlPath = "<Gamepad>/leftStick";
            stick.movementRange = 75;
            stick.useIsolatedInputActions = true;
            TouchButton(safe, "Interact", new Vector2(.91f, .26f), "<Gamepad>/buttonWest");
            TouchButton(safe, "Jump", new Vector2(.81f, .13f), "<Gamepad>/buttonSouth");
        }

        private static void TouchButton(Transform safe, string title, Vector2 anchor, string path)
        {
            var rect = PrototypeTestMenu.Rect(title, safe, anchor, new Vector2(145, 104));
            rect.gameObject.AddComponent<Image>().color = new Color(.13f, .28f, .27f, .78f);
            rect.gameObject.AddComponent<OnScreenButton>().controlPath = path;
            PrototypeTestMenu.TextAt(rect, title, Vector2.one * .5f, rect.sizeDelta, 25);
        }
    }
}
