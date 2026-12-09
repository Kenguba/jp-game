using UnityEngine;
using FDSGAME.Utils;

namespace FDSGAME.Weapons
{
    /// <summary>
    /// Singleton pool for all projectiles (arrows and bullets share it).
    /// Created and warmed up by the loading flow (Bootstrap) before the
    /// world scene loads, so gameplay never allocates per shot.
    /// </summary>
    public class ProjectilePool : MonoBehaviour
    {
        public static ProjectilePool Instance { get; private set; }

        private ObjectPool<Projectile> _pool;

        public static ProjectilePool Create(int warmUpCount)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("ProjectilePool");
            DontDestroyOnLoad(go);
            var pool = go.AddComponent<ProjectilePool>();
            pool.Init(warmUpCount);
            return pool;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Init(int warmUpCount)
        {
            Instance = this;
            _pool = new ObjectPool<Projectile>(CreateProjectile, transform);
            _pool.WarmUp(warmUpCount);
        }

        public void WarmUp(int count)
        {
            if (_pool == null) Init(0);
            _pool.WarmUp(count);
        }

        public Projectile Get() => _pool.Get();
        public void Release(Projectile projectile) => _pool.Release(projectile);

        private static Projectile CreateProjectile()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Projectile";
            go.transform.localScale = Vector3.one * 0.18f;
            var collider = go.GetComponent<Collider>();
            collider.isTrigger = true;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            return go.AddComponent<Projectile>();
        }
    }
}
