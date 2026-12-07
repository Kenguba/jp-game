using UnityEngine;
using UnityEngine.EventSystems;

namespace JpGame.UI
{
    /// <summary>
    /// Minimal on-screen joystick: drag inside the base circle; Direction is a
    /// normalized Vector2 (x = right, y = forward) read by PlayerController.
    /// Attach to the joystick base UI element, with the knob as a child image.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float radius = 60f;

        public Vector2 Direction { get; private set; }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            var baseRect = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                baseRect, eventData.position, eventData.pressEventCamera, out var local);
            var clamped = Vector2.ClampMagnitude(local, radius);
            Direction = clamped / radius;
            if (knob != null) knob.anchoredPosition = clamped;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Direction = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
        }
    }
}
