using UnityEngine;

namespace JpGame.Player
{
    /// <summary>Smooth third-person follow camera for world exploration.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 9f, -7f);
        public float smoothTime = 0.15f;

        private Vector3 _velocity;

        private void LateUpdate()
        {
            if (target == null) return;
            var desired = target.position + offset;
            transform.position = Vector3.SmoothDamp(
                transform.position, desired, ref _velocity, smoothTime);
            transform.LookAt(target.position);
        }
    }
}
