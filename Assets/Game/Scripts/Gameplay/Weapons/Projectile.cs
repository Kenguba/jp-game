using UnityEngine;
using JpGame.Gameplay;

namespace JpGame.Weapons
{
    /// <summary>
    /// One pooled projectile (arrow / bullet). Flies straight, damages the
    /// first IDamageable it touches (never its owner), then returns to the
    /// pool. No Instantiate/Destroy at runtime — see ProjectilePool.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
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
            transform.position += _direction * step;
            _travelled += step;
            if (_travelled >= _maxDistance) Release();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!InFlight) return;
            if (_attacker != null && other.transform.IsChildOf(_attacker.transform)) return;

            var target = other.GetComponentInParent<IDamageable>();
            if (target != null && target.IsAlive)
                target.TakeDamage(_damage, _attacker);
            Release();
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
