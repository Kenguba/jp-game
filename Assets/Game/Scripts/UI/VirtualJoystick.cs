using UnityEngine;
using UnityEngine.EventSystems;

namespace FDSGAME.UI
{
    /// <summary>
    /// MOBA-style joystick with two modes (player setting, default
    /// fixed): 固定 — the base stays at its home corner and only the
    /// knob travels; 跟随 (FloatingMode) — wherever the thumb lands
    /// inside the zone becomes the stick's origin, the knob follows
    /// within the radius, and when the thumb drags past the radius
    /// the base itself glides along so the direction never saturates
    /// early; on release the base eases back home.
    ///
    /// In both modes the base centre is clamped so the whole disc
    /// always stays inside the touch zone (which lives inside the
    /// safe area): the follow-the-thumb snap used to centre the disc
    /// on a thumb pressed at the screen corner and leave half of it
    /// off-screen. PlayerController only ever reads Direction.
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

        /// <summary>跟随摇杆 when true; 固定摇杆 (base pinned home)
        /// when false. Set from the persisted player setting.</summary>
        public bool FloatingMode { get; set; }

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
            if (knobRect != null) knobRect.localScale = new Vector3(0.9f, 0.9f, 1f);
            if (FloatingMode && ToLocal(eventData.position, out var local))
                baseRect.anchoredPosition = ClampBase(local);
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
            _returning = FloatingMode;
        }

        private void ResetAll()
        {
            _activePointer = -1;
            _returning = false;
            if (baseRect != null) baseRect.anchoredPosition = ClampBase(_home);
            ResetStickVisuals();
        }

        private void ResetStickVisuals()
        {
            Direction = Vector2.zero;
            if (knobRect != null)
            {
                knobRect.anchoredPosition = Vector2.zero;
                knobRect.localScale = Vector3.one;
            }
            if (directionIndicator != null) directionIndicator.gameObject.SetActive(false);
            if (visualGroup != null) visualGroup.alpha = idleAlpha;
        }

        /// <summary>Keeps the whole base disc inside the touch zone:
        /// the centre may roam only within the zone shrunk by the
        /// disc's half size (plus a small breathing margin).</summary>
        private Vector2 ClampBase(Vector2 position)
        {
            if (baseRect == null || _zone == null) return position;
            var half = baseRect.sizeDelta.x * 0.5f + 6f;
            var size = _zone.rect.size;
            position.x = size.x > half * 2f
                ? Mathf.Clamp(position.x, half, size.x - half)
                : size.x * 0.5f;
            position.y = size.y > half * 2f
                ? Mathf.Clamp(position.y, half, size.y - half)
                : size.y * 0.5f;
            return position;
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
                if (FloatingMode)
                {
                    // Thumb outran the stick: glide the base along
                    // with it (clamped inside the zone), keeping the
                    // knob pinned at the rim.
                    baseRect.anchoredPosition = ClampBase(
                        baseRect.anchoredPosition + delta - delta.normalized * radius);
                    delta = local - baseRect.anchoredPosition;
                    if (delta.magnitude > radius)
                        delta = delta.normalized * radius;
                }
                else
                {
                    // Fixed base: the knob alone saturates at the rim.
                    delta = delta.normalized * radius;
                }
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
