using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TwoTails.Prototype;

namespace TwoTails.Level1
{
    public sealed class GameplayHudTheme : ScriptableObject
    {
        internal static GameplayHudTheme Current => Resources.Load<GameplayHudTheme>("GameplayHudTheme");

        public Sprite paw, vine, strike, log, jump, up, down, signal, build, nightVision, pause;
        public Sprite button, stickRing, stickHandle, dialogue, nameTag;
        public TMP_FontAsset dialogueFont;
        public Color fox = new Color32(221, 139, 69, 255);
        public Color monkey = new Color32(221, 182, 79, 255);
        public Color beaver = new Color32(164, 123, 89, 255);
        public Color otter = new Color32(99, 158, 175, 255);
        public Color rabbit = new Color32(201, 154, 179, 255);
        public Color elephant = new Color32(146, 155, 184, 255);
        public Color ink = new Color32(81, 77, 61, 255);
        public Color active = new Color32(191, 250, 213, 255);
        [Range(0, 1)] public float disabledAlpha = .38f;
        [Range(.5f, 1)] public float pressedScale = .94f;
        [Min(.01f)] public float iconTransition = .15f, stateTransition = .15f;
        [Min(.01f)] public float pressTime = .08f, releaseTime = .12f;
        [Min(.01f)] public float fadeIn = .2f, fadeOut = .15f;
        [Min(0)] public float rise = 10f;

        internal Color SpeakerColor(string speaker) => speaker switch
        {
            "Fox" => fox, "Monkey" => monkey, "Beaver" => beaver, "Otter" => otter,
            "Rabbit" => rabbit, "Elephant" => elephant, _ => Color.white
        };

        internal static Image Art(Transform parent, string name, Vector2 anchor, Vector2 size, Sprite sprite)
        {
            var rect = PrototypeTestMenu.Rect(name, parent, anchor, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }
    }
}
