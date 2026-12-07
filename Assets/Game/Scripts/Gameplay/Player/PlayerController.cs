using UnityEngine;
using JpGame.UI;

namespace JpGame.Player
{
    /// <summary>
    /// Free-roam movement for the open world: mobile virtual joystick drives a
    /// CharacterController; the character faces its movement direction.
    /// Keyboard (WASD / arrows) works as an editor/desktop fallback.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float moveSpeed = 5f;
        public float rotationSpeed = 12f;
        public VirtualJoystick joystick;

        private CharacterController _controller;
        private Vector3 _velocity;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            var input = ReadInput();
            var move = new Vector3(input.x, 0f, input.y);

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
