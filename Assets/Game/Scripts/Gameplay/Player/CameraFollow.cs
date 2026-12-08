using UnityEngine;

namespace JpGame.Player
{
    /// <summary>
    /// Third-person follow camera (00008R): the follow behaviour is the
    /// original smoothed chase at the authored offset, but the offset
    /// now rides on a player-controlled orbit — dragging on the right
    /// half of the screen (UIManager's drag surface forwards deltas to
    /// DragRotate) yaws the camera around the player and adjusts the
    /// pitch within a clamp, Peace Elite style. With no drag input the
    /// camera simply follows at the current orbit angle, exactly as
    /// before; movement input is camera-relative (PlayerController),
    /// so the pair stays consistent at any yaw.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 9f, -7f);
        public float smoothTime = 0.15f;

        private const float MinPitch = 26f;
        private const float MaxPitch = 68f;
        private const float YawPerPixel = 0.22f;
        private const float PitchPerPixel = 0.15f;

        private Vector3 _velocity;
        private float _yaw;
        private float _pitch;
        private float _distance;

        private void Awake()
        {
            _distance = offset.magnitude;
            var flat = Mathf.Sqrt(offset.x * offset.x + offset.z * offset.z);
            _pitch = Mathf.Atan2(offset.y, flat) * Mathf.Rad2Deg;
            _yaw = 0f;
        }

        /// <summary>One drag step from the right-half touch surface, in
        /// screen pixels: horizontal swings the view around the player,
        /// vertical raises/lowers the camera between the pitch clamps.</summary>
        public void DragRotate(float dxPixels, float dyPixels)
        {
            _yaw += dxPixels * YawPerPixel;
            _pitch = Mathf.Clamp(_pitch - dyPixels * PitchPerPixel, MinPitch, MaxPitch);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            var pitchRad = _pitch * Mathf.Deg2Rad;
            var local = new Vector3(0f, Mathf.Sin(pitchRad), -Mathf.Cos(pitchRad)) * _distance;
            var desired = target.position + Quaternion.Euler(0f, _yaw, 0f) * local;
            transform.position = Vector3.SmoothDamp(
                transform.position, desired, ref _velocity, smoothTime);
            transform.LookAt(target.position);
        }
    }
}
