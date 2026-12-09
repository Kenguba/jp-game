using UnityEngine;
using FDSGAME.UI;

namespace FDSGAME.Player
{
    /// <summary>
    /// Free-roam movement for the open world: mobile virtual joystick drives a
    /// CharacterController; the character faces its movement direction.
    /// Keyboard (WASD / arrows) works as an editor/desktop fallback.
    /// Joystick input is camera-relative (00008R): pushing "up" moves away
    /// from the camera, so movement stays natural after the player drags
    /// the camera around — at the default camera yaw this is identical
    /// to the old world-axis mapping.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float moveSpeed = 5f;
        public float rotationSpeed = 12f;
        public VirtualJoystick joystick;

        private CharacterController _controller;
        private Vector3 _velocity;

        // Dash state (driven by SkillController through Dash()).
        private Vector3 _dashDirection;
        private float _dashDistanceLeft;
        private float _dashSpeed;

        public bool IsDashing => _dashDistanceLeft > 0f;

        /// <summary>Current world-space move direction from the stick
        /// (camera-relative, zero when idle). Skills read this so a dash
        /// follows the same direction the player is actually moving.</summary>
        public Vector3 MoveDirection { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        private static readonly Collider[] OverlapHits = new Collider[16];

        /// <summary>Development-mode teleport: move the body without
        /// the controller sweeping through everything in between.
        ///
        /// The destination is guaranteed free space before the body is
        /// placed. A CharacterController that starts a frame embedded
        /// in a collider is depenetrated by the physics solver along
        /// the contact of least resistance — and a building's fitted
        /// BoxCollider sits with its bottom face exactly on the ground
        /// plane, coplanar with the capsule's feet, so that path leads
        /// DOWN through the floor slab and the body ends up under the
        /// world (00009R: three dev-panel landmarks were inside the
        /// new models' footprints). If the requested point ever ends
        /// up embedded again, walk outward in a horizontal spiral to
        /// the nearest clear spot instead of placing the body inside
        /// geometry. The camera is then snapped onto the body so the
        /// first frame after the teleport is a normal follow view,
        /// not a SmoothDamp flight through the ground.</summary>
        public void TeleportTo(Vector3 position)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            _dashDistanceLeft = 0f;
            _velocity = Vector3.zero;
            MoveDirection = Vector3.zero;
            _controller.enabled = false;
            transform.position = FindClearSpot(position);
            _controller.enabled = true;

            var cam = Camera.main;
            var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
            if (follow != null) follow.SnapToTarget();
        }

        /// <summary>The requested point, or the nearest horizontally
        /// offset point where the body capsule overlaps nothing solid.
        /// The test capsule is inset a touch (segment ±0.4, radius
        /// 0.48 against the real ±0.5 / 0.5) so that resting contact
        /// with the ground itself never counts as embedded.</summary>
        private Vector3 FindClearSpot(Vector3 position)
        {
            if (!OverlapsBody(position)) return position;
            for (var radius = 1f; radius <= 8.01f; radius += 1f)
            {
                for (var step = 0; step < 8; step++)
                {
                    var angle = step * Mathf.PI / 4f;
                    var candidate = position + new Vector3(
                        Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    if (!OverlapsBody(candidate)) return candidate;
                }
            }
            return position;
        }

        private bool OverlapsBody(Vector3 position)
        {
            var count = Physics.OverlapCapsuleNonAlloc(
                position + Vector3.up * -0.4f, position + Vector3.up * 0.4f,
                0.48f, OverlapHits, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var hit = OverlapHits[i];
                if (hit == null || hit == (Collider)_controller ||
                    hit.transform.IsChildOf(transform))
                    continue;
                // Floors and low platforms are support, not embedding:
                // the ground slabs, road strips and the flat Boss
                // marker disc (whose top is the Boss landing plane)
                // must never count, or working destinations would be
                // "repaired" away. A hazard is geometry taller than
                // the body, or any solid that swallows the body's
                // centre outright.
                var bounds = hit.bounds;
                if (bounds.size.y > 2.2f) return true;
                bounds.Expand(-0.1f);
                if (bounds.Contains(position)) return true;
            }
            return false;
        }

        /// <summary>Starts a dash: the player covers distance along
        /// worldDirection over duration seconds, overriding normal
        /// movement until the distance is spent.</summary>
        public void Dash(Vector3 worldDirection, float distance, float duration)
        {
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude < 0.001f || duration <= 0f) return;
            _dashDirection = worldDirection.normalized;
            _dashDistanceLeft = distance;
            _dashSpeed = distance / duration;
            transform.rotation = Quaternion.LookRotation(_dashDirection, Vector3.up);
        }

        private void Update()
        {
            if (IsDashing)
            {
                var step = Mathf.Min(_dashSpeed * Time.deltaTime, _dashDistanceLeft);
                _dashDistanceLeft -= step;
                _velocity.y = Physics.gravity.y * Time.deltaTime; // stay grounded
                _controller.Move(_dashDirection * step + _velocity * Time.deltaTime);
                return;
            }

            var input = ReadInput();
            var camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            var move = Quaternion.Euler(0f, camYaw, 0f) * new Vector3(input.x, 0f, input.y);
            MoveDirection = move.sqrMagnitude > 0.001f ? move.normalized : Vector3.zero;

            if (move.sqrMagnitude > 0.001f)
            {
                var targetRotation = Quaternion.LookRotation(move, Vector3.up);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }

            _velocity.y = Physics.gravity.y * Time.deltaTime; // stay grounded
            _controller.Move((move * moveSpeed + _velocity) * Time.deltaTime);
        }

        private Vector2 ReadInput()
        {
            if (joystick != null && joystick.Direction.sqrMagnitude > 0.01f)
                return joystick.Direction;

            return new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical"));
        }
    }
}
