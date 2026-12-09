using System.Collections;
using UnityEngine;

namespace FDSGAME.Weapons
{
    /// <summary>
    /// Firearm archetype （火枪）: fast projectile shots from a magazine;
    /// empty magazine (or pressing reload) triggers a timed reload.
    /// </summary>
    public class GunWeapon : WeaponBase
    {
        public int AmmoInMagazine { get; private set; }
        public bool IsReloading { get; private set; }

        public override string StatusText =>
            IsReloading ? "装弹中…" : $"{AmmoInMagazine}/{Definition.magazineSize}";

        public override void Init(Data.WeaponDefinition definition, Transform owner, Transform aimOrigin)
        {
            base.Init(definition, owner, aimOrigin);
            AmmoInMagazine = definition.magazineSize;
        }

        public override void AttackDown(Vector3 aimPoint)
        {
            if (!CanAttack || IsReloading) return;
            if (AmmoInMagazine <= 0) { Reload(); return; }
            ConsumeCooldown();
            AmmoInMagazine--;

            var origin = Origin;
            var direction = aimPoint - origin;
            if (direction.sqrMagnitude < 0.0001f) direction = Owner.forward;
            direction.Normalize();

            var bullet = ProjectilePool.Instance != null ? ProjectilePool.Instance.Get() : null;
            if (bullet != null)
                bullet.Launch(origin, direction, Definition.projectileSpeed,
                              Definition.damage, Definition.range, Owner.gameObject);

            if (AmmoInMagazine <= 0) Reload();
        }

        public override void Reload()
        {
            if (IsReloading || AmmoInMagazine >= Definition.magazineSize) return;
            StartCoroutine(ReloadRoutine());
        }

        private IEnumerator ReloadRoutine()
        {
            IsReloading = true;
            yield return new WaitForSeconds(Definition.reloadTime);
            AmmoInMagazine = Definition.magazineSize;
            IsReloading = false;
        }

        public override void OnUnequip()
        {
            // Switching away cancels a reload in progress.
            StopAllCoroutines();
            IsReloading = false;
            base.OnUnequip();
        }
    }
}
