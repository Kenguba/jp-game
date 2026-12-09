using UnityEngine;
using FDSGAME.Gameplay;

namespace FDSGAME.Weapons
{
    /// <summary>
    /// One pooled projectile (arrow / bullet). Flies straight, damages the
    /// first IDamageable on its path (never its owner), stops at walls,
    /// then returns to the pool. No Instantiate/Destroy at runtime — see
    /// ProjectilePool.
    ///
    /// The hit test is a swept sphere cast along each frame's step, not
    /// a physics trigger: at 60 m/s a trigger body teleports past a 1 m
    /// capsule between physics steps on a slow device and never fires
    /// OnTriggerEnter (the pre-00008R behaviour — bullets passed through
    /// monsters point-blank). The cast covers the whole step, so speed
    /// and frame rate can no longer tunnel through a target.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        private Vector3 _direction;
        private float _speed;
        private float _damage;
        private float _maxDistance;
        private float _travelled;
        private GameObject _attacker;

        public bool InFlight { get; private set; }

        public void Launch(Vector3 origin, Vector3 direction, float speed,
                           float damage, float maxDistance, GameObject attacker)
        {
            transform.position = origin;
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _maxDistance = maxDistance;
            _travelled = 0f;
            _attacker = attacker;
            InFlight = true;
            transform.rotation = Quaternion.LookRotation(_direction);
        }

        private void Update()
        {
            if (!InFlight) return;
            var step = _speed * Time.deltaTime;
            var origin = transform.position;

            var count = Physics.SphereCastNonAlloc(
                origin, 0.18f, _direction, Hits, step, ~0,
                QueryTriggerInteraction.Ignore);
            var found = false;
            var best = default(RaycastHit);
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                // Never hit the shooter (their capsule surrounds the
                // hand the shot leaves from).
                if (_attacker != null && hit.transform.IsChildOf(_attacker.transform))
                    continue;
                if (!found || hit.distance < best.distance)
                {
                    best = hit;
                    found = true;
                }
            }

            if (found)
            {
                var target = best.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                    target.TakeDamage(_damage, _attacker);
                Release();
                return;
            }

            transform.position = origin + _direction * step;
            _travelled += step;
            if (_travelled >= _maxDistance) Release();
        }

        private void Release()
        {
            InFlight = false;
            if (ProjectilePool.Instance != null)
                ProjectilePool.Instance.Release(this);
            else
                gameObject.SetActive(false);
        }
    }
}
