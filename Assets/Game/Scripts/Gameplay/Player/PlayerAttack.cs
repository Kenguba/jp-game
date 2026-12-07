using UnityEngine;
using JpGame.Monsters;
using JpGame.Weapons;

namespace JpGame.Player
{
    /// <summary>
    /// Attack input router. A press raycasts into the world to find the aim
    /// point (a tapped monster if there is one, otherwise a point along the
    /// tap ray) and forwards press/release to the WeaponController — the
    /// equipped weapon alone decides what happens (melee arc, bow charge,
    /// gun shot). Whether a hit monster carried the target kana is judged
    /// inside Monster.TakeDamage via GameManager.ResolveHit.
    ///
    /// Touch input arrives as mouse events on Android with Unity's default
    /// settings, so the mouse path below covers taps and holds too. Holding
    /// matters: it is how the bow draws.
    /// </summary>
    public class PlayerAttack : MonoBehaviour
    {
        public Camera worldCamera;
        public WeaponController weaponController;
        public float maxTapDistance = 60f;
        public LayerMask tapMask = ~0;

        private Vector3 _aimPoint;
        private bool _pressing;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (weaponController == null) weaponController = GetComponent<WeaponController>();
        }

        private void Update()
        {
            if (weaponController == null) return;

            if (Input.GetMouseButtonDown(0))
            {
                _aimPoint = ComputeAimPoint(Input.mousePosition);
                _pressing = true;
                weaponController.AttackDown(_aimPoint);
            }
            else if (_pressing && Input.GetMouseButton(0))
            {
                // Keep the aim fresh while holding (bow draw tracking).
                _aimPoint = ComputeAimPoint(Input.mousePosition);
            }
            else if (_pressing && Input.GetMouseButtonUp(0))
            {
                _pressing = false;
                weaponController.AttackUp(_aimPoint);
            }
        }

        private Vector3 ComputeAimPoint(Vector3 screenPosition)
        {
            if (worldCamera == null) return transform.position + transform.forward * 10f;
            var ray = worldCamera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out var hit, maxTapDistance, tapMask))
            {
                var monster = hit.collider.GetComponentInParent<Monster>();
                if (monster != null && monster.IsAlive)
                    return monster.transform.position + Vector3.up * 1.2f;
                return hit.point;
            }
            return ray.GetPoint(maxTapDistance);
        }
    }
}
