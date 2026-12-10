using TwoTails.Prototype;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace TwoTails.Level1
{
    internal sealed class LocalGameplayHud : MonoBehaviour
    {
        private PrototypeMotor motor;
        private PrototypeLocalInput input;
        private PrototypeInteractor interactor;
        private AnimalMechanicsActor mechanics;
        private PrototypeSwimmer swimmer;
        private Level1Story story;
        private Level1Traversal traversal;
        private GameplayHudTheme theme;
        private GameplayActionVisual interact, jump, down;
        private GameplayTouchPointer movement, interactTouch, jumpTouch, downTouch;
        private RectTransform thumb;

        internal static void Build(Level1Story story, Level1Traversal traversal, PrototypeMotor[] players)
        {
            if (EventSystem.current == null)
                new GameObject("Gameplay Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = PrototypeTestMenu.CanvasRoot("Local Gameplay HUD");
            canvas.transform.SetParent(story.transform, false);
            canvas.GetComponent<Canvas>().sortingOrder = 30;
            var safe = PrototypeTestMenu.Rect("Safe Area", canvas.transform, Vector2.zero, Vector2.zero);
            safe.anchorMax = Vector2.one;
            safe.gameObject.AddComponent<PrototypeSafeArea>();
            for (int seat = 0; seat < players.Length; seat++)
            {
                var area = PrototypeTestMenu.Rect($"Player {seat + 1}", safe, new Vector2(seat * .5f, 0), Vector2.zero);
                area.anchorMax = new Vector2((seat + 1) * .5f, 1);
                area.gameObject.AddComponent<LocalGameplayHud>().Initialize(players[seat], story, traversal);
            }
        }

        private void Initialize(PrototypeMotor actor, Level1Story owner, Level1Traversal levelTraversal)
        {
            motor = actor;
            input = actor.GetComponent<PrototypeLocalInput>();
            interactor = actor.GetComponent<PrototypeInteractor>();
            mechanics = actor.GetComponent<AnimalMechanicsActor>();
            swimmer = actor.GetComponent<PrototypeSwimmer>();
            story = owner;
            traversal = levelTraversal;
            theme = GameplayHudTheme.Current;
            var size = new Vector2(168, 168);
            var ring = GameplayHudTheme.Art(transform, "Stick", Vector2.zero, size, theme.stickRing);
            ring.rectTransform.anchoredPosition = new Vector2(113, 113);
            ring.raycastTarget = true;
            ring.color = new Color(1, 1, 1, .72f);
            thumb = GameplayHudTheme.Art(ring.transform, "Thumb", new Vector2(.5f, .5f), new Vector2(72, 72), theme.stickHandle).rectTransform;
            movement = ring.gameObject.AddComponent<GameplayTouchPointer>();
            interact = GameplayActionVisual.Create(transform, "Interact", new Vector2(1, 0), new Vector2(-229, 92));
            jump = GameplayActionVisual.Create(transform, "Jump", new Vector2(1, 0), new Vector2(-82, 237));
            down = GameplayActionVisual.Create(transform, "Ability", new Vector2(1, 0), new Vector2(-82, 92));
            interactTouch = interact.gameObject.AddComponent<GameplayTouchPointer>();
            jumpTouch = jump.gameObject.AddComponent<GameplayTouchPointer>();
            downTouch = down.gameObject.AddComponent<GameplayTouchPointer>();
            interactTouch.Pressed += Interact;
            interactTouch.Released += input.TouchInteractReleased;
            jumpTouch.Pressed += Jump;
            downTouch.Pressed += Auxiliary;
        }

        private bool Swimming => swimmer != null && swimmer.IsSwimming;
        private bool Climbing => motor.IsOnRope || motor.IsClimbing;
        private FoxSignal Signal => FoxSignal.For(motor.gameObject.scene);

        private void Interact()
        {
            if (Climbing && !story.HasActiveDialogue) input.TouchJump();
            else input.TouchInteract();
        }

        private void Jump()
        {
            if (!Climbing && !Swimming) input.TouchJump();
        }

        private void Auxiliary()
        {
            if (Climbing || Swimming || Time.timeScale == 0) return;
            if (Signal != null && FoxSignal.CanUse(motor)) Signal.Toggle(motor);
            else input.TouchBuild();
        }

        private void Update()
        {
            bool playable = motor.isActiveAndEnabled && !motor.IsRecovering && !motor.StoryLocked && Time.timeScale > 0;
            bool dialogue = story.HasActiveDialogue;
            bool climbing = Climbing;
            bool swimming = Swimming;
            var signal = Signal;
            bool fox = signal != null && FoxSignal.CanUse(motor);
            bool beaver = mechanics != null && mechanics.IsBeaver;
            var feedback = interactor != null ? interactor.GetFeedback() : PrototypeInteractor.Feedback.Hidden;
            bool available = feedback is PrototypeInteractor.Feedback.OpenDoor or PrototypeInteractor.Feedback.CloseDoor
                || motor.ContextHint != null || motor.IsGripping || traversal != null && traversal.WantsGameplayInteract(motor)
                || (mechanics != null && !string.IsNullOrEmpty(mechanics.Prompt));
            Sprite context = dialogue ? theme.paw : climbing ? theme.vine : GameplayActionVisual.ContextIcon(theme, motor, mechanics);
            interact.Present(context, dialogue || playable && (available || climbing), false, interactTouch.Held);
            jump.Present(climbing || swimming ? theme.up : theme.jump, playable, false, jumpTouch.Held);
            down.Present(climbing || swimming ? theme.down : fox ? theme.signal : beaver ? theme.build : theme.down,
                playable && (climbing || swimming || fox || beaver), fox && signal.HudActive, downTouch.Held);
            var direction = movement.Direction;
            if (motor.IsClimbing && !motor.IsOnRope && (jumpTouch.Held || downTouch.Held))
                direction.y = (jumpTouch.Held ? 1 : 0) - (downTouch.Held ? 1 : 0);
            input.SetHudTouch(direction, interactTouch.Held && !climbing,
                (climbing || swimming) && jumpTouch.Held, (climbing || swimming) && downTouch.Held);
            thumb.anchoredPosition = Vector2.MoveTowards(thumb.anchoredPosition, movement.Direction * 55f, Time.unscaledDeltaTime * 610f);
        }

        private void OnDisable()
        {
            if (input != null) input.SetHudTouch(Vector2.zero, false, false, false);
        }
    }

    internal sealed class GameplayTouchPointer : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        private int? pointer;
        internal event System.Action Pressed, Released;
        internal bool Held => pointer.HasValue;
        internal Vector2 Direction { get; private set; }

        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue || data.button != PointerEventData.InputButton.Left) return;
            pointer = data.pointerId;
            OnDrag(data);
            Pressed?.Invoke();
        }

        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out var local))
                Direction = Vector2.ClampMagnitude(local / 55f, 1f);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (pointer == data.pointerId) Clear();
        }

        private void Clear()
        {
            bool wasHeld = Held;
            pointer = null;
            Direction = Vector2.zero;
            if (wasHeld) Released?.Invoke();
        }
        private void OnDisable() => Clear();
        private void OnApplicationFocus(bool focused) { if (!focused) Clear(); }
        private void OnApplicationPause(bool paused) { if (paused) Clear(); }
    }
}
