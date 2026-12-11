using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TwoTails.Prototype
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(PrototypeMotor))]
    public sealed class PrototypeLocalInput : MonoBehaviour
    {
        [SerializeField, Tooltip("Input Actions asset shared by the local prototype characters.")] private InputActionAsset actions;
        [SerializeField, Tooltip("This character's action map. Use Gameplay for P1 or DebugPlayer2 for P2.")] private string actionMap = "Gameplay";
        [SerializeField, Tooltip("Receives the single interaction request emitted by a button press.")] private PrototypeInteractor interactor;

        private InputActionAsset instance;
        private InputActionMap gameplay;
        private InputAction move;
        private InputAction interact;
        private InputAction jump; private InputAction surface;
        private PrototypeMotor motor;
        private bool hasFocus;
        private bool paused;
        private bool waitForNeutral;
        private bool externalInput;
        private bool externalInteract;
        private bool storyConsumedHold;
        private Vector2 hudDirection;
        private bool hudInteract, hudUp, hudDown;

        internal void SetHudTouch(Vector2 direction, bool held, bool up, bool down)
        {
            hudDirection = direction;
            hudInteract = held;
            hudUp = up;
            hudDown = down;
        }

        internal void TouchInteract()
        {
            if (Story?.HasActiveDialogue == true)
            {
                if (hasFocus && !paused && Time.timeScale > 0 && !EditingText && !motor.IsRecovering)
                    storyConsumedHold = Story.ConsumeInteract(motor, dialogueFirst: true);
                return;
            }
            OnInteract(default);
        }

        internal void TouchInteractReleased()
        {
            hudInteract = false;
            if (interact?.IsPressed() != true) OnInteractReleased(default);
        }

        internal void TouchJump() => OnJump(default);
        internal void TouchBuild() => OnAuxiliary(default);
        internal TwoTails.Level1.Level1Story Story { get; set; }
        internal static bool EditingText
        {
            get
            {
                var events = EventSystem.current;
                if (events == null) return false;
                var selected = events.currentSelectedGameObject;
                return selected != null && selected.TryGetComponent<InputField>(out var field) && field.isFocused;
            }
        }
        public event System.Action InteractionPressed;
        public bool IsInteractHeld => motor != null && !storyConsumedHold && !motor.StoryLocked &&
            (externalInput ? externalInteract : isActiveAndEnabled && hasFocus && !paused && !EditingText &&
            (hudInteract || interact?.IsPressed() == true));

        internal void ApplySceneInput(Vector2 direction, bool hold, bool press, bool jumpPressed, bool auxiliaryHeld,
            int storyRevision = -1, bool dialogueFirst = false)
        {
            if (motor == null) return;
            externalInput = true;
            if (externalInteract && !hold) motor.ReleaseGrip();
            externalInteract = hold;
            if (!hold) storyConsumedHold = false;
            if (press && (dialogueFirst || motor.StoryLocked || !motor.IsOnRope && !motor.IsGripping) &&
                Story?.ConsumeInteract(motor, storyRevision, dialogueFirst) == true)
            {
                storyConsumedHold = hold;
                press = false;
            }
            if (motor.StoryLocked || motor.IsRecovering) return;
            motor.SetMoveInput(direction);
            motor.SetRopeClimb(IsInteractHeld, auxiliaryHeld);
            if (jumpPressed) motor.RequestJump();
            if (press && !motor.IsOnRope) InteractionPressed?.Invoke();
        }

        private void Awake()
        {
            motor = GetComponent<PrototypeMotor>();
            instance = Instantiate(actions);
            gameplay = instance.FindActionMap(actionMap, true);
            move = gameplay.FindAction("Move", true);
            interact = gameplay.FindAction("Interact", true);
            jump=gameplay.FindAction("Jump"); surface=gameplay.FindAction("Surface");
        }

        private void OnEnable()
        {
            hasFocus = Application.isFocused;
            interact.performed += OnInteract;
            interact.canceled += OnInteractReleased;
            if(jump!=null) jump.performed+=OnJump;
            if (surface != null) surface.performed += OnAuxiliary;
            gameplay.Enable();
        }

        private void OnDisable()
        {
            interact.performed -= OnInteract;
            interact.canceled -= OnInteractReleased;
            if(jump!=null) jump.performed-=OnJump;
            if (surface != null) surface.performed -= OnAuxiliary;
            gameplay.Disable();
            motor.ClearPendingInput();
        }

        private void OnDestroy()
        {
            Destroy(instance);
        }

        private void OnApplicationFocus(bool focused)
        {
            hasFocus = focused;
            if (focused)
                return;

            waitForNeutral = true;
            motor.ClearPendingInput();
        }

        private void Update()
        {
            if (!hasFocus || paused || Time.timeScale == 0 || motor.StoryLocked || motor.IsRecovering)
                return;
            if (EditingText)
            {
                waitForNeutral = true;
                motor.ClearPendingInput();
                return;
            }

            Vector2 input = hudDirection != Vector2.zero ? hudDirection : move.ReadValue<Vector2>();
            if (waitForNeutral)
            {
                waitForNeutral = input.sqrMagnitude > 0.0001f || jump?.IsPressed()==true || surface?.IsPressed()==true;
                return;
            }

            motor.SetMoveInput(input);
            motor.SetRopeClimb(IsInteractHeld || hudUp, hudDown || surface?.IsPressed() == true);
            GetComponent<PrototypeSwimmer>()?.SetInput(hudUp || surface?.IsPressed() == true, hudDown || jump?.IsPressed() == true);
        }

        private void OnAuxiliary(InputAction.CallbackContext context)
        {
            if (hasFocus && !paused && Time.timeScale > 0 && !EditingText && !motor.IsOnRope && !motor.StoryLocked && !motor.IsRecovering)
                GetComponent<AnimalMechanicsActor>()?.RequestBuild();
        }

        private void OnJump(InputAction.CallbackContext context) { if(hasFocus && !paused && Time.timeScale > 0 && !EditingText && !motor.StoryLocked && !motor.IsRecovering) motor.RequestJump(); }

        private void OnInteract(InputAction.CallbackContext context)
        {
            if (!hasFocus || paused || Time.timeScale == 0 || EditingText || motor.IsRecovering)
                return;

            if (motor.StoryLocked)
            {
                Story?.ConsumeInteract(motor);
                return;
            }
            if (motor.IsOnRope) return;
            if(motor.TryGrip())return;
            if(GetComponent<AnimalMechanicsActor>()?.TryRequest()==true)return;
            if (interactor != null && interactor.TryInteract() && Story != null) return;
            if (Story?.ConsumeInteract(motor) == true)
            {
                storyConsumedHold = true;
                return;
            }
            InteractionPressed?.Invoke();
        }

        private void OnInteractReleased(InputAction.CallbackContext context)
        {
            storyConsumedHold = false;
            motor.ReleaseGrip();
        }

        private void OnApplicationPause(bool value)
        {
            paused = value;
            waitForNeutral = true;
            motor.ClearPendingInput();
        }
    }
}
