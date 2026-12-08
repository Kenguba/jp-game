using UnityEngine;
using UnityEngine.EventSystems;

namespace JpGame.UI
{
    /// <summary>
    /// Floating MOBA-style joystick. The component sits on an invisible
    /// touch zone covering the left part of the screen; wherever the
    /// thumb lands inside the zone becomes the stick's origin, the knob
    /// follows within the radius, and when the thumb drags past the
    /// radius the base itself glides along so the direction never
    /// saturates early. On release the base eases back to its home
    /// corner. PlayerController only ever reads Direction.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler,
        IDragHandler, IPointerUpHandler
    {
        [Tooltip("The stick's base disc (a child of the touch zone).")]
        public RectTransform baseRect;
        [Tooltip("The knob disc (a child of the base).")]
        public RectTransform knobRect;
        [Tooltip("Optional directional arc rotated toward stick angle while dragging.")]
        public RectTransform directionIndicator;
        [Tooltip("Optional CanvasGroup faded to idleAlpha when released.")]
        public CanvasGroup visualGroup;
        public float idleAlpha = 0.68f;

        [Tooltip("Stick radius in UI units.")]
        public float radius = 110f;

        /// <summary>Current stick direction, magnitude 0..1.</summary>
        public Vector2 Direction { get; private set; }

        private RectTransform _zone;
        private Vector2 _home;
        private int _activePointer = -1;
        private bool _returning;

        private void Awake()
        {
            _zone = (RectTransform)transform;
            if (baseRect != null) _home = baseRect.anchoredPosition;
            ResetStickVisuals();
        }

        private void OnDisable() => ResetAll();

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ResetAll();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointer != -1 || baseRect == null) return;
            _activePointer = eventData.pointerId;
            _returning = false;
            if (visualGroup != null) visualGroup.alpha = 1f;
            if (ToLocal(eventData.position, out var local))
                baseRect.anchoredPosition = local;
            UpdateStick(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointer) return;
            UpdateStick(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointer) return;
            _activePointer = -1;
            ResetStickVisuals();
            _returning = true;
        }

        private void ResetAll()
        {
            _activePointer = -1;
            _returning = false;
            if (baseRect != null) baseRect.anchoredPosition = _home;
            ResetStickVisuals();
        }

        private void ResetStickVisuals()
        {
            Direction = Vector2.zero;
            if (knobRect != null) knobRect.anchoredPosition = Vector2.zero;
            if (directionIndicator != null) directionIndicator.gameObject.SetActive(false);
            if (visualGroup != null) visualGroup.alpha = idleAlpha;
        }

        private void Update()
        {
            if (!_returning || baseRect == null) return;
            baseRect.anchoredPosition = Vector2.Lerp(
                baseRect.anchoredPosition, _home, 14f * Time.deltaTime);
            if ((baseRect.anchoredPosition - _home).sqrMagnitude < 4f)
            {
                baseRect.anchoredPosition = _home;
                _returning = false;
            }
        }

        private void UpdateStick(Vector2 screenPosition)
        {
            if (baseRect == null || knobRect == null) return;
            if (!ToLocal(screenPosition, out var local)) return;

            var delta = local - baseRect.anchoredPosition;
            if (delta.magnitude > radius)
            {
                // Thumb outran the stick: glide the base along with it,
                // keeping the knob pinned at the rim.
                baseRect.anchoredPosition += delta - delta.normalized * radius;
                delta = delta.normalized * radius;
            }
            knobRect.anchoredPosition = delta;
            Direction = delta / radius;

            if (directionIndicator != null)
            {
                var show = Direction.sqrMagnitude > 0.04f;
                if (directionIndicator.gameObject.activeSelf != show)
                    directionIndicator.gameObject.SetActive(show);
                if (show)
                {
                    var deg = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg - 90f;
                    directionIndicator.localRotation = Quaternion.Euler(0f, 0f, deg);
                }
            }
        }

        private bool ToLocal(Vector2 screenPosition, out Vector2 local)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _zone, screenPosition, null, out local);
        }
    }
}
