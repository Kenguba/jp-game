using UnityEngine;
using FDSGAME.Gameplay;

namespace FDSGAME.Weapons
{
    /// <summary>
    /// Arc-slash melee archetype: 刀/剑/斧/钺/锤… and the long weapons
    /// （长枪/戟/槊/镋/叉/棍） all run through here — reach and arc come from
    /// the data row, so a spear is just a melee row with range 3.4 and a
    /// narrow arc. A swing tests a sphere ahead of the player and damages
    /// every IDamageable inside the arc.
    /// </summary>
    public class MeleeWeapon : WeaponBase
    {
        public override void AttackDown(Vector3 aimPoint)
        {
            if (!CanAttack) return;
            ConsumeCooldown();

            var center = Owner.position + Owner.forward * (Definition.range * 0.5f);
            var hits = Physics.OverlapSphere(center, Definition.range * 0.6f);
            foreach (var hit in hits)
            {
                var target = hit.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;
                var comp = target as Component;
                if (comp == null || comp.transform == Owner) continue;

                var toTarget = comp.transform.position - Owner.position;
                toTarget.y = 0f;
                // Point-blank (standing inside the target) has no
                // meaningful angle — it is inside the arc by definition.
                // The old code skipped such targets outright, so an
                // overlapped monster could never be hit.
                if (toTarget.sqrMagnitude >= 0.0001f &&
                    Vector3.Angle(Owner.forward, toTarget) > Definition.arcAngle * 0.5f)
                    continue;

                target.TakeDamage(Definition.damage, Owner.gameObject);
            }
        }
    }
}
