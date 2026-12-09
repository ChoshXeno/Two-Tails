using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace TwoTails.Prototype
{
    // The background receives a pointer only when no foreground UI claims its press.
    [DefaultExecutionOrder(10)]
    public sealed class PrototypeOrbitDrag : MonoBehaviour, IPointerDownHandler, IDragHandler,
        IPointerUpHandler, IInitializePotentialDragHandler, ICancelHandler, IScrollHandler
    {
        [SerializeField, Tooltip("P1 camera that receives screen-space drag deltas.")] private PrototypeFollowCamera orbit;
        private int? mousePointer;
        private readonly List<(int Id, Vector2 Position)> touches = new();
        private int? previousFirst;
        private int? previousSecond;
        private Vector2 previousPosition;
        private float previousSpread;
        private System.Action<Vector2> tap;
        private int? tapPointer;
        private Vector2 tapStart;
        private float tapTime;
        private bool tapMoved;
        private int tapReleaseFrame = -1;
        private Vector2 tapRelease;
        private bool tapWasTouch;
        private InputAction mousePress;
        private Vector2 rawMouseStart;
        private bool rawMouseDragged;
        private static bool EditingText => EventSystem.current?.currentSelectedGameObject?
            .GetComponent<UnityEngine.UI.InputField>()?.isFocused == true;

        public void Configure(PrototypeFollowCamera camera, System.Action<Vector2> onTap = null)
        {
            orbit = camera;
            tap = onTap;
            if (tap == null || mousePress != null) return;
            mousePress = new InputAction("Signal Pointer", InputActionType.Button, "<Mouse>/leftButton");
            mousePress.started += OnMousePressed;
            mousePress.canceled += OnMouseReleased;
            if (isActiveAndEnabled) mousePress.Enable();
        }

        private void OnMousePressed(InputAction.CallbackContext context)
        {
            rawMouseStart = ((Mouse)context.control.device).position.ReadValue();
            rawMouseDragged = false;
        }

        private void OnMouseReleased(InputAction.CallbackContext context)
        {
            rawMouseDragged = (((Mouse)context.control.device).position.ReadValue() - rawMouseStart).sqrMagnitude > 16;
        }

        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = tap != null;

        public void OnPointerDown(PointerEventData data)
        {
            if (EditingText)
                return;
            if (data.button != PointerEventData.InputButton.Left)
                return;

            if (data is ExtendedPointerEventData extended &&
                extended.pointerType != UIPointerType.Touch && extended.pointerType != UIPointerType.MouseOrPen)
                return;

            if (data is ExtendedPointerEventData pointer && pointer.pointerType == UIPointerType.Touch)
            {
                if (FindTouch(data.pointerId) < 0)
                    touches.Add((data.pointerId, data.position));
                mousePointer = null;
            }
            else if (touches.Count == 0 && !mousePointer.HasValue)
            {
                mousePointer = data.pointerId;
            }
            if (tapPointer.HasValue || touches.Count > 1)
                tapMoved = true;
            else if (tap != null)
            {
                tapPointer = data.pointerId;
                tapStart = data.position;
                tapTime = Time.unscaledTime;
                tapMoved = false;
                tapWasTouch = FindTouch(data.pointerId) >= 0;
                tapReleaseFrame = -1;
            }
        }

        public void OnDrag(PointerEventData data)
        {
            if (EditingText)
            {
                ClearPointers();
                return;
            }
            int index = FindTouch(data.pointerId);
            if (tapPointer == data.pointerId && data.delta.sqrMagnitude > 0)
                tapMoved = true;
            if (index >= 0)
                touches[index] = (data.pointerId, data.position);
            else if (mousePointer == data.pointerId && touches.Count == 0 && orbit != null)
                orbit.AddDrag(data.delta, false);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (tapPointer == data.pointerId)
            {
                bool onSurface = data.pointerCurrentRaycast.gameObject == gameObject;
                bool singleTouch = UnityEngine.InputSystem.Touchscreen.current is not { } screen ||
                    System.Linq.Enumerable.Count(screen.touches, touch => touch.press.isPressed) <= 1;
                if (!EditingText && !tapMoved && !data.dragging && onSurface && singleTouch &&
                    Time.unscaledTime - tapTime <= .35f && (data.position - tapStart).sqrMagnitude <= 16)
                {
                    tapReleaseFrame = Time.frameCount;
                    tapRelease = data.position;
                }
                tapPointer = null;
            }
            int index = FindTouch(data.pointerId);
            if (index >= 0)
                touches.RemoveAt(index);
            else if (mousePointer == data.pointerId)
                mousePointer = null;
        }

        public void OnScroll(PointerEventData data)
        {
            if (!EditingText && orbit != null && touches.Count == 0 && data.currentInputModule != null)
                orbit.AddWheelZoom(data.currentInputModule.ConvertPointerEventScrollDeltaToTicks(data.scrollDelta).y);
        }

        private void Update()
        {
            if (tapPointer.HasValue && UnityEngine.InputSystem.Touchscreen.current is { } screen &&
                System.Linq.Enumerable.Count(screen.touches, touch => touch.press.isPressed) > 1)
                tapMoved = true;
            if (tapReleaseFrame >= 0 && Time.frameCount > tapReleaseFrame)
            {
                tapReleaseFrame = -1;
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (!EditingText && !tapMoved && (tapWasTouch || (!rawMouseDragged &&
                    (mouse == null || (mouse.position.ReadValue() - tapStart).sqrMagnitude <= 16))))
                    tap?.Invoke(tapRelease);
            }
            if (EditingText)
                ClearPointers();
            if (touches.Count == 0 || orbit == null)
            {
                previousFirst = previousSecond = null;
                return;
            }

            var first = touches[0];
            if (touches.Count == 1)
            {
                if (previousFirst == first.Id && !previousSecond.HasValue)
                    orbit.AddDrag(first.Position - previousPosition, true);
                previousFirst = first.Id;
                previousSecond = null;
                previousPosition = first.Position;
                return;
            }

            var second = touches[1];
            float spread = Vector2.Distance(first.Position, second.Position);
            float shortEdge = Mathf.Min(Screen.width, Screen.height);
            if (previousFirst == first.Id && previousSecond == second.Id && shortEdge > 0f)
                orbit.AddPinchZoom((spread - previousSpread) / shortEdge);
            previousFirst = first.Id;
            previousSecond = second.Id;
            previousSpread = spread;
        }

        private int FindTouch(int id)
        {
            for (int index = 0; index < touches.Count; index++)
            {
                if (touches[index].Id == id)
                    return index;
            }

            return -1;
        }

        private void ClearPointers()
        {
            mousePointer = previousFirst = previousSecond = null;
            tapPointer = null;
            tapReleaseFrame = -1;
            touches.Clear();
        }

        public void OnCancel(BaseEventData data) => ClearPointers();
        private void OnEnable() => mousePress?.Enable();
        private void OnDisable()
        {
            mousePress?.Disable();
            ClearPointers();
        }
        private void OnDestroy() => mousePress?.Dispose();
        private void OnApplicationFocus(bool focused) { if (!focused) ClearPointers(); }
        private void OnApplicationPause(bool paused) { if (paused) ClearPointers(); }
    }
}
