using TwoTails.Prototype;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TwoTails.Level1
{
    public sealed class Level1ShowcaseGravity : MonoBehaviour
    {
        [SerializeField] private PrototypeMotor[] players;
        [SerializeField, Range(.15f, 1f)] private float lightGravityScale = .35f;
        [SerializeField] private bool showStatus = true;
        private InputAction toggle;
        private Text status;
        private bool lighter;

        private void OnEnable()
        {
            toggle = new InputAction("Showcase gravity", InputActionType.Button, "<Keyboard>/g");
            toggle.performed += Toggle;
            toggle.Enable();
        }

        private void Start()
        {
            if (!showStatus) return;
            var canvas = PrototypeTestMenu.CanvasRoot("Showcase Gravity HUD");
            canvas.transform.SetParent(transform, false);
            status = PrototypeTestMenu.TextAt(canvas.transform, "G  |  Normal gravity",
                new Vector2(.5f, .04f), new Vector2(345, 48), 24);
            status.gameObject.AddComponent<Outline>().effectColor = Color.black;
        }

        private void Toggle(InputAction.CallbackContext _)
        {
            if (!Level1ShowcaseCheckpoints.CanUseShortcuts) return;
            lighter = !lighter;
            foreach (var player in players)
                if (player != null) player.FallingGravityScale = lighter ? lightGravityScale : 1f;
            if (status != null) status.text = lighter ? "G  |  Low gravity" : "G  |  Normal gravity";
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
