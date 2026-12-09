using UnityEngine;

namespace FDSGAME.Weapons
{
    /// <summary>
    /// Bow archetype （弓）: press to draw, release to loose. Charge scales
    /// damage from 40% (snap shot) to 100% (full draw) over the row's
    /// maxChargeTime. Arrows come from the shared ProjectilePool.
    /// </summary>
    public class BowWeapon : WeaponBase
    {
        private bool _drawing;
        private float _drawStartTime;

        /// <summary>0..1 while drawing, for a future draw-progress UI.</summary>
        public float Charge01 => _drawing
            ? Mathf.Clamp01((Time.time - _drawStartTime) / Definition.maxChargeTime)
            : 0f;

        public override void AttackDown(Vector3 aimPoint)
        {
            if (!CanAttack || _drawing) return;
            _drawing = true;
            _drawStartTime = Time.time;
        }

        public override void AttackUp(Vector3 aimPoint)
        {
            if (!_drawing) return;
            _drawing = false;
            ConsumeCooldown();

            var charge = Charge01AtRelease();
            var origin = Origin;
            var direction = (aimPoint - origin);
            if (direction.sqrMagnitude < 0.0001f) direction = Owner.forward;
            direction.Normalize();

            var arrow = ProjectilePool.Instance != null ? ProjectilePool.Instance.Get() : null;
            if (arrow == null) return;
            var damage = Definition.damage * Mathf.Lerp(0.4f, 1f, charge);
            arrow.Launch(origin, direction, Definition.projectileSpeed,
                         damage, Definition.range, Owner.gameObject);
        }

        private float Charge01AtRelease()
        {
            return Mathf.Clamp01((Time.time - _drawStartTime) / Definition.maxChargeTime);
        }

        public override void OnUnequip()
        {
            _drawing = false;
            base.OnUnequip();
        }
    }
}
