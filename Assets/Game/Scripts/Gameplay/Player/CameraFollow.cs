using UnityEngine;
using FDSGAME.World;

namespace FDSGAME.Player
{
    /// <summary>
    /// Smooth third-person follow camera for world exploration: automatically
    /// follows behind the player while moving, and switches to manual orbit
    /// direction once the player drags the right-side screen area.
    ///
    /// Camera physics (00009R): the boom is sphere-cast against the
    /// registered city building colliders (BuildingOcclusion) — when a
    /// facade blocks the desired position the boom shortens, then eases
    /// back out once the way is clear, so the camera never clips inside
    /// a building. The same registry drives the occlusion fade that
    /// keeps the player visible behind buildings.
    ///
    /// 00013R: the boom no longer snaps — it travels at a bounded speed
    /// in both directions, so collision no longer makes the character
    /// jump in scale; the pitch range is open nearly pole to pole (ken:
    /// the camera must look up at the sky as well as down); and ground
    /// collision is part of the orbit math itself — the desired position
    /// is clamped to the ground floor before smoothing, so no pitch or
    /// boom state can put the camera underground.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        private const float ReferenceHeight = 1080f;
        private const float YawSensitivity = 0.24f;
        private const float PitchSensitivity = 0.16f;
        // Pitch is the camera's elevation over the focus: +65 looks
        // steeply down, -55 up at the sky, 0 is level with the focus.
        // 00004R narrows the 00013R pole-to-pole range to ken's
        // shooter framing (shoulder height, 4 m boom); yaw is
        // unbounded.
        private const float MinPitch = -55f;
        private const float MaxPitch = 65f;
        private const float LookHeight = 1.5f;
        private const float AutoFollowYawSpeed = 2.0f;
        private const float DragSmoothTime = 0.025f;
        private const float MinMoveSqrForFollow = 0.0004f;
        private const float BoomRadius = 0.35f;
        private const float BoomMargin = 0.12f;
        private const float BoomMin = 0.6f;
        private const float BoomRecoverSpeed = 4f;
        private const float BoomRetractSpeed = 20f;
        private const float MinCameraHeight = 0.55f;

        public Transform target;
        public Vector3 offset = new Vector3(0f, 2f, -4f);
        public float smoothTime = 0.15f;

        private Vector3 _velocity;
        private Vector3 _lastTargetPos;
        private float _yaw;
        private float _pitch;
        private float _distance;
        private float _boom;
        private bool _initialized;
        private bool _manualOrbitActive;
        private bool _dragging;
        private readonly RaycastHit[] _boomHits = new RaycastHit[8];

        public void SetDragging(bool dragging) => _dragging = dragging;

        public void ShiftOrigin(Vector3 delta)
        {
            transform.position += delta;
            _lastTargetPos += delta;
        }

        /// <summary>
        /// Teleport snap: place the camera at the follow position for
        /// the target's current spot immediately, discarding any
        /// SmoothDamp velocity. Without this, a cross-map teleport
        /// leaves the camera flying in a straight line from the old
        /// spot to the new one — straight through the ground slab and
        /// buildings (00009R dev-panel teleports). Called by
        /// PlayerController.TeleportTo.
        /// </summary>
        public void SnapToTarget()
        {
            if (target == null) return;
            EnsureInitialized();
            _velocity = Vector3.zero;
            _lastTargetPos = target.position;
            var focus = target.position + Vector3.up * LookHeight;
            var orbitDir = Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.back;
            _boom = BoomCast(focus, orbitDir);
            var position = focus + orbitDir * _boom;
            // Same ground floor as LateUpdate: the snapped first
            // frame must obey it too, not just the smoothed frames.
            if (position.y < MinCameraHeight) position.y = MinCameraHeight;
            transform.position = position;
            transform.LookAt(focus);
            // Run one occlusion pass at the snapped position so a
            // building the teleport landed behind starts fading on
            // the first frame instead of one LateUpdate later.
            BuildingOcclusion.Tick(transform.position, focus, Time.deltaTime);
        }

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
            _boom = _distance;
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
            var orbitDir = Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.back;

            // Boom collision: travel toward the cast limit at a bounded
            // speed in both directions (fast in, slow out). The 00009R
            // snap-in moved the camera several metres in a single
            // frame, which read on the phone as the character suddenly
            // growing or shrinking (00013R).
            var allowed = BoomCast(focus, orbitDir);
            var boomSpeed = allowed < _boom ? BoomRetractSpeed : BoomRecoverSpeed;
            _boom = Mathf.MoveTowards(_boom, allowed, boomSpeed * Time.deltaTime);

            var desired = focus + orbitDir * _boom;
            // Ground collision, applied to the desired position before
            // smoothing: with the pitch range open, looking up puts the
            // desired camera below the ground plane, and a floor applied
            // only to the smoothed output fights the damp (its velocity
            // keeps pushing down through the floor). Clamping the goal
            // makes the camera settle onto the floor plane instead. The
            // post-damp clamp below stays as an overshoot safety net.
            if (desired.y < MinCameraHeight) desired.y = MinCameraHeight;
            var activeSmooth = _dragging ? DragSmoothTime : smoothTime;
            var position = Vector3.SmoothDamp(
                transform.position, desired, ref _velocity, activeSmooth);
            if (position.y < MinCameraHeight) position.y = MinCameraHeight;
            transform.position = position;
            transform.LookAt(focus);

            BuildingOcclusion.Tick(transform.position, focus, Time.deltaTime);
        }

        /// <summary>
        /// Furthest the boom may extend toward orbitDir before a
        /// registered building collider blocks it. Only building
        /// colliders count — the cast ignores the player, monsters,
        /// props and ground, exactly like the occlusion registry.
        /// </summary>
        private float BoomCast(Vector3 focus, Vector3 orbitDir)
        {
            var count = Physics.SphereCastNonAlloc(
                focus, BoomRadius, orbitDir, _boomHits, _distance, ~0,
                QueryTriggerInteraction.Ignore);
            var best = _distance;
            for (var i = 0; i < count; i++)
            {
                if (!BuildingOcclusion.IsBuildingCollider(_boomHits[i].collider))
                    continue;
                var d = _boomHits[i].distance - BoomMargin;
                if (d < best) best = d;
            }
            return Mathf.Max(BoomMin, best);
        }
    }
}
