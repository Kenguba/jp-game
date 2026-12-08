using UnityEngine;
using JpGame.UI;

namespace JpGame.Player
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

        /// <summary>Development-mode teleport: move the body without
        /// the controller sweeping through everything in between.</summary>
        public void TeleportTo(Vector3 position)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            _dashDistanceLeft = 0f;
            _velocity = Vector3.zero;
            MoveDirection = Vector3.zero;
            _controller.enabled = false;
            transform.position = position;
            _controller.enabled = true;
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
