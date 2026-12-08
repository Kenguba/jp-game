using UnityEngine;

namespace JpGame.Player
{
    /// <summary>
    /// Smooth third-person follow camera for world exploration: automatically
    /// follows behind the player while moving, and switches to manual orbit
    /// direction once the player drags the right-side screen area.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        private const float ReferenceHeight = 1080f;
        private const float YawSensitivity = 0.24f;
        private const float PitchSensitivity = 0.16f;
        private const float MinPitch = 16f;
        private const float MaxPitch = 62f;
        private const float LookHeight = 1.35f;
        private const float AutoFollowYawSpeed = 2.0f;
        private const float DragSmoothTime = 0.025f;
        private const float MinMoveSqrForFollow = 0.0004f;

        public Transform target;
        public Vector3 offset = new Vector3(0f, 9f, -7f);
        public float smoothTime = 0.15f;

        private Vector3 _velocity;
        private Vector3 _lastTargetPos;
        private float _yaw;
        private float _pitch;
        private float _distance;
        private bool _initialized;
        private bool _manualOrbitActive;
        private bool _dragging;

        public void SetDragging(bool dragging) => _dragging = dragging;

        public void RotateBy(Vector2 screenDelta)
        {
            EnsureInitialized();
            var scale = ReferenceHeight / Mathf.Max(1f, Screen.height);
            _yaw = Mathf.Repeat(_yaw + screenDelta.x * scale * YawSensitivity, 360f);
            _pitch = Mathf.Clamp(_pitch - screenDelta.y * scale * PitchSensitivity, MinPitch, MaxPitch);
            _manualOrbitActive = true;
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            var delta = offset - Vector3.up * LookHeight;
            _distance = Mathf.Max(2f, delta.magnitude);
            _yaw = Mathf.Atan2(-delta.x, -delta.z) * Mathf.Rad2Deg;
            _pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(delta.y / _distance, -0.99f, 0.99f)) * Mathf.Rad2Deg, MinPitch, MaxPitch);
            if (target != null) _lastTargetPos = target.position;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            EnsureInitialized();

            var moveDelta = target.position - _lastTargetPos;
            _lastTargetPos = target.position;
            moveDelta.y = 0f;
            if (!_manualOrbitActive && moveDelta.sqrMagnitude > MinMoveSqrForFollow)
            {
                var camForward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
                if (Vector3.Dot(moveDelta.normalized, camForward) >= -0.65f)
                {
                    var blend = 1f - Mathf.Exp(-AutoFollowYawSpeed * Time.deltaTime);
                    _yaw = Mathf.LerpAngle(_yaw, target.eulerAngles.y, blend);
                }
            }

            var focus = target.position + Vector3.up * LookHeight;
            var desired = focus + Quaternion.Euler(_pitch, _yaw, 0f) * new Vector3(0f, 0f, -_distance);
            var activeSmooth = _dragging ? DragSmoothTime : smoothTime;
            transform.position = Vector3.SmoothDamp(
                transform.position, desired, ref _velocity, activeSmooth);
            transform.LookAt(focus);
        }
    }
}
