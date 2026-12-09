using UnityEngine;
using UnityEngine.EventSystems;
using FDSGAME.Monsters;
using FDSGAME.UI;
using FDSGAME.Weapons;

namespace FDSGAME.Player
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
                if (UIManager.IsAnyModalOpen || IsPointerOverUI()) return;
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

        /// <summary>HUD attack button pressed: attack toward the facing
        /// direction (the MOBA fan button path — no tap raycast).</summary>
        public void PressAttack()
        {
            if (weaponController == null || _pressing) return;
            _aimPoint = transform.position + transform.forward * 12f + Vector3.up * 1.2f;
            _pressing = true;
            weaponController.AttackDown(_aimPoint);
        }

        /// <summary>HUD attack button released (bow draw release).</summary>
        public void ReleaseAttack()
        {
            if (!_pressing) return;
            _pressing = false;
            weaponController?.AttackUp(_aimPoint);
        }

        private static bool IsPointerOverUI()
        {
            var es = EventSystem.current;
            if (es == null) return false;
            if (Input.touchCount > 0)
            {
                for (var i = 0; i < Input.touchCount; i++)
                    if (es.IsPointerOverGameObject(Input.GetTouch(i).fingerId)) return true;
                return false;
            }
            return es.IsPointerOverGameObject();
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
