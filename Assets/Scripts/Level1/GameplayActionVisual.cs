using UnityEngine;
using UnityEngine.UI;
using TwoTails.Prototype;

namespace TwoTails.Level1
{
    internal sealed class GameplayActionVisual : MonoBehaviour
    {
        private GameplayHudTheme theme;
        [SerializeField] private Image hit, background, icon, incoming;
        [SerializeField] private CanvasGroup fade;
        private float mix = 1f;
        private static GameplayActionVisual template;

        internal static GameplayActionVisual Create(Transform parent, string name, Vector2 anchor, Vector2 offset)
        {
            if (template == null) template = Resources.Load<GameObject>("GameplayActionButton")?.GetComponent<GameplayActionVisual>();
            var visual = template != null ? Instantiate(template, parent, false) : CreateTemplate(parent);
            visual.theme = GameplayHudTheme.Current;
            visual.name = name;
            var rect = (RectTransform)visual.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            return visual;
        }

        internal static GameplayActionVisual CreateTemplate(Transform parent)
        {
            var rect = PrototypeTestMenu.Rect("Gameplay Action Button", parent, new Vector2(.5f, .5f), new Vector2(140, 140));
            var visual = rect.gameObject.AddComponent<GameplayActionVisual>();
            visual.hit = rect.gameObject.AddComponent<Image>();
            visual.hit.color = Color.clear;
            visual.fade = rect.gameObject.AddComponent<CanvasGroup>();
            var center = new Vector2(.5f, .5f);
            visual.background = GameplayHudTheme.Art(rect, "Background", center, new Vector2(118, 118), GameplayHudTheme.Current.button);
            visual.icon = GameplayHudTheme.Art(visual.background.transform, "Icon", center, new Vector2(63, 63), null);
            visual.incoming = GameplayHudTheme.Art(visual.background.transform, "Incoming icon", center, new Vector2(63, 63), null);
            return visual;
        }

        internal void Present(Sprite sprite, bool enabled, bool active, bool held)
        {
            if (incoming.sprite != sprite)
            {
                icon.sprite = mix < .5f && icon.sprite != null ? icon.sprite : incoming.sprite;
                incoming.sprite = sprite;
                mix = icon.sprite == null ? 1f : 0f;
            }
            hit.raycastTarget = enabled;
            float dt = Time.unscaledDeltaTime;
            mix = Mathf.MoveTowards(mix, 1f, dt / Mathf.Max(.01f, theme.iconTransition));
            icon.color = new Color(1f, 1f, 1f, 1f - mix);
            incoming.color = new Color(1f, 1f, 1f, mix);
            fade.alpha = Mathf.MoveTowards(fade.alpha, enabled ? 1f : theme.disabledAlpha,
                dt / Mathf.Max(.01f, theme.stateTransition));
            float scale = Mathf.MoveTowards(background.transform.localScale.x, held ? theme.pressedScale : 1f,
                dt * (1f - theme.pressedScale) / Mathf.Max(.01f, held ? theme.pressTime : theme.releaseTime));
            background.transform.localScale = Vector3.one * scale;
            background.color = Color.Lerp(background.color, active ? theme.active : held ? new Color(.87f, .94f, .84f) : Color.white,
                dt / Mathf.Max(.01f, theme.stateTransition));
        }

        internal static Sprite ContextIcon(GameplayHudTheme theme, PrototypeMotor motor, AnimalMechanicsActor mechanics)
        {
            if (mechanics != null && mechanics.HasStrikeTarget) return theme.strike;
            if (mechanics != null && mechanics.HasPickupTarget) return theme.log;
            return theme.paw;
        }
    }
    internal sealed class GameplayStickThumb : MonoBehaviour
    {
        private RectTransform handle, thumb;
        internal void Bind(RectTransform source, RectTransform art) { handle = source; thumb = art; }

        private void LateUpdate()
        {
            Vector2 position = handle.anchoredPosition;
            thumb.anchoredPosition = position != Vector2.zero ? position :
                Vector2.MoveTowards(thumb.anchoredPosition, Vector2.zero, Time.unscaledDeltaTime * 650f);
        }
    }
}
