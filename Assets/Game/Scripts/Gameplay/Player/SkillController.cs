using System;
using UnityEngine;
using JpGame.Data;
using JpGame.Gameplay;
using JpGame.Weapons;

namespace JpGame.Player
{
    /// <summary>
    /// Player skills (00006R): one universal dash plus one special per
    /// weapon archetype, bound to the HUD fan buttons. All numbers live
    /// in the SkillSpec table below (data-driven, in the spirit of
    /// WeaponCatalog) — a skill reads the equipped weapon's own data row
    /// for its base damage/range so balancing a weapon rebalances its
    /// skill. Cooldowns are exposed as 0..1 fractions for the HUD's
    /// radial sweep overlays.
    ///
    /// - Dash （疾风步）: universal; dashes along the joystick direction
    ///   (or facing when the stick is idle) via PlayerController.Dash.
    /// - Melee 旋风斩： a full-circle slash around the player.
    /// - Bow 五连箭雨： five arrows fanned across the facing direction.
    /// - Gun 穿甲重击： one heavy piercing shot along the facing.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(WeaponController))]
    public class SkillController : MonoBehaviour
    {
        private struct SkillSpec
        {
            public string Name;
            public float Cooldown;
            public float DamageScale;
            public SkillSpec(string name, float cooldown, float damageScale)
            {
                Name = name;
                Cooldown = cooldown;
                DamageScale = damageScale;
            }
        }

        private static readonly SkillSpec DashSpec = new SkillSpec("疾风步", 4f, 0f);
        private const float DashDistance = 4.5f;
        private const float DashDuration = 0.22f;

        private static SkillSpec SpecFor(WeaponArchetype archetype)
        {
            switch (archetype)
            {
                case WeaponArchetype.Bow: return new SkillSpec("五连箭雨", 7f, 0.6f);
                case WeaponArchetype.Gun: return new SkillSpec("穿甲重击", 5f, 2.5f);
                default: return new SkillSpec("旋风斩", 6f, 1.6f);
            }
        }

        public event Action OnSkillCast;

        private PlayerController _movement;
        private WeaponController _weapons;
        private float _skillReadyAt;
        private float _dashReadyAt;

        public string WeaponSkillName =>
            _weapons != null && _weapons.CurrentDefinition != null
                ? SpecFor(_weapons.CurrentDefinition.archetype).Name
                : "技能";

        public string DashName => DashSpec.Name;

        public float WeaponSkillCooldown01 => Cooldown01(
            _skillReadyAt, _weapons != null && _weapons.CurrentDefinition != null
                ? SpecFor(_weapons.CurrentDefinition.archetype).Cooldown : 1f);

        public float DashCooldown01 => Cooldown01(_dashReadyAt, DashSpec.Cooldown);

        public float WeaponSkillSecondsLeft => Mathf.Max(0f, _skillReadyAt - Time.time);
        public float DashSecondsLeft => Mathf.Max(0f, _dashReadyAt - Time.time);

        private static float Cooldown01(float readyAt, float cooldown)
        {
            var left = readyAt - Time.time;
            return left <= 0f ? 0f : Mathf.Clamp01(left / Mathf.Max(0.01f, cooldown));
        }

        private void Awake()
        {
            _movement = GetComponent<PlayerController>();
            _weapons = GetComponent<WeaponController>();
        }

        public bool CastDash()
        {
            if (Time.time < _dashReadyAt || _movement == null) return false;
            // Dash along the actual (camera-relative) move direction;
            // the old world-axis stick conversion would dash sideways
            // once the camera has been dragged around.
            var direction = _movement.MoveDirection;
            if (direction.sqrMagnitude < 0.001f) direction = transform.forward;
            _movement.Dash(direction, DashDistance, DashDuration);
            _dashReadyAt = Time.time + DashSpec.Cooldown;
            OnSkillCast?.Invoke();
            return true;
        }

        public bool CastWeaponSkill()
        {
            var definition = _weapons != null ? _weapons.CurrentDefinition : null;
            if (definition == null || Time.time < _skillReadyAt) return false;
            var spec = SpecFor(definition.archetype);

            switch (definition.archetype)
            {
                case WeaponArchetype.Bow: CastArrowFan(definition, spec); break;
                case WeaponArchetype.Gun: CastHeavyShot(definition, spec); break;
                default: CastWhirlwind(definition, spec); break;
            }

            _skillReadyAt = Time.time + spec.Cooldown;
            _weapons.NotifySkillAttack();
            OnSkillCast?.Invoke();
            return true;
        }

        private void CastWhirlwind(WeaponDefinition definition, SkillSpec spec)
        {
            var radius = definition.range + 0.9f;
            var hits = Physics.OverlapSphere(transform.position, radius);
            foreach (var hit in hits)
            {
                var target = hit.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;
                var comp = target as Component;
                if (comp == null || comp.transform == transform) continue;
                target.TakeDamage(definition.damage * spec.DamageScale, gameObject);
            }
        }

        private void CastArrowFan(WeaponDefinition definition, SkillSpec spec)
        {
            if (ProjectilePool.Instance == null) return;
            var origin = transform.position + Vector3.up * 1.2f + transform.forward * 0.5f;
            for (var i = -2; i <= 2; i++)
            {
                var arrow = ProjectilePool.Instance.Get();
                if (arrow == null) continue;
                var direction = Quaternion.Euler(0f, i * 6f, 0f) * transform.forward;
                arrow.Launch(origin, direction, definition.projectileSpeed,
                    definition.damage * spec.DamageScale, definition.range, gameObject);
            }
        }

        private void CastHeavyShot(WeaponDefinition definition, SkillSpec spec)
        {
            if (ProjectilePool.Instance == null) return;
            var bullet = ProjectilePool.Instance.Get();
            if (bullet == null) return;
            var origin = transform.position + Vector3.up * 1.2f + transform.forward * 0.5f;
            bullet.Launch(origin, transform.forward, definition.projectileSpeed,
                definition.damage * spec.DamageScale, definition.range, gameObject);
        }
    }
}
