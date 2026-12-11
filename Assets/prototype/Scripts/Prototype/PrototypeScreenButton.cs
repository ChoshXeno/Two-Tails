using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;

namespace TwoTails.Prototype
{
    public sealed class PrototypeScreenButton : OnScreenButton, IPointerDownHandler, IPointerUpHandler
    {
        private int? pointerId;
        internal bool Held => pointerId.HasValue;

        internal void RebindWhenReleased(string path)
        {
            if (Held || controlPath == path) return;
            // OnScreenControl initializes immediately when its path changes.
            // Unregister the old control before assigning a new path.
            bool wasEnabled = enabled;
            if (wasEnabled) enabled = false;
            controlPath = path;
            if (wasEnabled) enabled = true;
        }

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            if (pointerId.HasValue || eventData.button != PointerEventData.InputButton.Left)
                return;

            pointerId = eventData.pointerId;
            base.OnPointerDown(eventData);
        }

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData)
        {
            if (pointerId == eventData.pointerId)
                Release();
        }

        protected override void OnDisable()
        {
            Release();
            base.OnDisable();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                Release();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                Release();
        }

        private void Release()
        {
            if (!pointerId.HasValue)
                return;

            pointerId = null;
            base.OnPointerUp(null);
        }
    }
}
