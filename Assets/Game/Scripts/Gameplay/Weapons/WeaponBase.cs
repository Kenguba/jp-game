using UnityEngine;
using FDSGAME.Data;

namespace FDSGAME.Weapons
{
    /// <summary>
    /// Base class for the three weapon archetypes. A weapon instance is a
    /// component on a child object of the player's hand anchor; its stats all
    /// come from its WeaponDefinition row — behaviour classes hold no
    /// per-weapon numbers.
    ///
    /// Input model (mobile + editor): AttackDown = finger/mouse pressed,
    /// AttackUp = released. Melee and Gun act on Down; Bow charges between
    /// Down and Up. aimPoint is where the player is aiming (a tapped
    /// monster's position, or a point ahead of the player).
    /// </summary>
    public abstract class WeaponBase : MonoBehaviour
    {
        public WeaponDefinition Definition { get; private set; }
        protected Transform Owner { get; private set; }      // the player
        protected Transform AimOrigin { get; private set; }  // hand anchor

        private float _nextAttackTime;

        public virtual void Init(WeaponDefinition definition, Transform owner, Transform aimOrigin)
        {
            Definition = definition;
            Owner = owner;
            AimOrigin = aimOrigin;
        }

        protected bool CanAttack => Time.time >= _nextAttackTime;

        protected void ConsumeCooldown()
        {
            _nextAttackTime = Time.time + Definition.attackInterval;
        }

        /// <summary>Muzzle / hand position projectiles start from.</summary>
        protected Vector3 Origin =>
            AimOrigin != null ? AimOrigin.position : Owner.position + Vector3.up * 1.2f;

        public abstract void AttackDown(Vector3 aimPoint);
        public virtual void AttackUp(Vector3 aimPoint) { }
        public virtual void Reload() { }

        /// <summary>Short HUD string, e.g. gun ammo "7/12". Empty = nothing to show.</summary>
        public virtual string StatusText => "";

        public virtual void OnEquip() => gameObject.SetActive(true);
        public virtual void OnUnequip() => gameObject.SetActive(false);
    }
}
