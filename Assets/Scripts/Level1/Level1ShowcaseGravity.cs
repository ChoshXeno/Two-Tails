using TwoTails.Prototype;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TwoTails.Level1
{
    public sealed class Level1ShowcaseGravity : MonoBehaviour
    {
        [SerializeField] private PrototypeMotor[] players;
        [SerializeField, Range(.15f, 1f)] private float lightGravityScale = .35f;
        private InputAction toggle;
        private bool lighter;

        private void OnEnable()
        {
            toggle = new InputAction("Showcase gravity", InputActionType.Button, "<Keyboard>/g");
            toggle.performed += Toggle;
            toggle.Enable();
        }

        private void Toggle(InputAction.CallbackContext _)
        {
            if (!Level1ShowcaseCheckpoints.CanUseShortcuts) return;
            lighter = !lighter;
            foreach (var player in players)
                if (player != null) player.FallingGravityScale = lighter ? lightGravityScale : 1f;
        }

        private void Update()
        {
            if (!lighter || Level1ShowcaseCheckpoints.HasLocalAuthority) return;
            lighter = false;
            foreach (var player in players)
                if (player != null) player.FallingGravityScale = 1f;
        }

        private void OnDisable()
        {
            if (toggle != null)
            {
                toggle.performed -= Toggle;
                toggle.Dispose();
                toggle = null;
            }
            foreach (var player in players)
                if (player != null) player.FallingGravityScale = 1f;
            lighter = false;
        }
    }
}
