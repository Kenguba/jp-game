using System;
using UnityEngine;
using FDSGAME.Data;
using FDSGAME.Gameplay;
using FDSGAME.Weapons;

namespace FDSGAME.Player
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
    ///
    /// Three universal extra skills sit beside the archetype skill
    /// (00009R follow-up), each on its own HUD button and cooldown,
    /// all reading the equipped weapon's damage row and all dealing
    /// damage through the same IDamageable.TakeDamage path as every
    /// other hit (so the [Monster] hit log and HitFeedback apply):
    /// - 雷霆万钧： lightning strikes the nearest target in 15 m,
    ///   splashing half damage to its neighbours within 3.5 m.
    /// - 连珠爆射： six pooled projectiles in a 0.35 s burst along
    ///   the facing (melee weapons borrow a base projectile speed).
    /// - 震荡冲击： a radial shockwave — damage plus a hard shove
    ///   (Monster.KnockbackFrom) on everything within 4.6 m.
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

        private static readonly SkillSpec[] ExtraSpecs =
        {
            new SkillSpec("雷霆万钧", 10f, 2.2f),
            new SkillSpec("连珠爆射", 8f, 0.45f),
            new SkillSpec("震荡冲击", 9f, 1.3f),
        };

        public const int ExtraSkillCount = 3;
        private const float LightningRange = 15f;
        private const float LightningSplashRadius = 3.5f;
        private const float ShockwaveRadius = 4.6f;
        private const int BurstCount = 6;
        private const float BurstInterval = 0.07f;

        public event Action OnSkillCast;

        private PlayerController _movement;
        private WeaponController _weapons;
        private float _skillReadyAt;
        private float _dashReadyAt;
        private readonly float[] _extraReadyAt = new float[ExtraSkillCount];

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

        public string ExtraSkillName(int index) => ExtraSpecs[index].Name;

        public float ExtraSkillCooldown01(int index) =>
            Cooldown01(_extraReadyAt[index], ExtraSpecs[index].Cooldown);

        public float ExtraSkillSecondsLeft(int index) =>
            Mathf.Max(0f, _extraReadyAt[index] - Time.time);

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

        // Universal extra skills --------------------------------------

        public bool CastExtraSkill(int index)
        {
            var definition = _weapons != null ? _weapons.CurrentDefinition : null;
            if (definition == null || index < 0 || index >= ExtraSkillCount) return false;
            if (Time.time < _extraReadyAt[index]) return false;
            var spec = ExtraSpecs[index];

            var fired = false;
            switch (index)
            {
                case 0: fired = CastLightning(definition, spec); break;
                case 1:
                    if (ProjectilePool.Instance != null)
                    {
                        StartCoroutine(BurstRoutine(definition, spec));
                        fired = true;
                    }
                    break;
                case 2: CastShockwave(definition, spec); fired = true; break;
            }
            if (!fired) return false;

            _extraReadyAt[index] = Time.time + spec.Cooldown;
            _weapons.NotifySkillAttack();
            OnSkillCast?.Invoke();
            return true;
        }

        /// <summary>Nearest living damageable in range eats the bolt;
        /// anything alive near it takes half. No target, no cast —
        /// the cooldown is not consumed.</summary>
        private bool CastLightning(WeaponDefinition definition, SkillSpec spec)
        {
            var hits = Physics.OverlapSphere(transform.position, LightningRange);
            IDamageable primary = null;
            var primaryPos = Vector3.zero;
            var bestSqr = float.MaxValue;
            foreach (var hit in hits)
            {
                var target = hit.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;
                var comp = target as Component;
                if (comp == null || comp.transform == transform) continue;
                var sqr = (comp.transform.position - transform.position).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                bestSqr = sqr;
                primary = target;
                primaryPos = comp.transform.position;
            }
            if (primary == null) return false;

            var damage = definition.damage * spec.DamageScale;
            primary.TakeDamage(damage, gameObject);
            var splash = Physics.OverlapSphere(primaryPos, LightningSplashRadius);
            foreach (var hit in splash)
            {
                var target = hit.GetComponentInParent<IDamageable>();
                if (target == null || target == primary || !target.IsAlive) continue;
                var comp = target as Component;
                if (comp == null || comp.transform == transform) continue;
                target.TakeDamage(damage * 0.5f, gameObject);
            }
            return true;
        }

        private System.Collections.IEnumerator BurstRoutine(
            WeaponDefinition definition, SkillSpec spec)
        {
            var speed = Mathf.Max(definition.projectileSpeed, 30f);
            for (var i = 0; i < BurstCount; i++)
            {
                var bullet = ProjectilePool.Instance != null
                    ? ProjectilePool.Instance.Get() : null;
                if (bullet != null)
                {
                    var origin = transform.position + Vector3.up * 1.2f +
                                 transform.forward * 0.5f;
                    var direction = Quaternion.Euler(0f, (i - 2.5f) * 1.1f, 0f) *
                                    transform.forward;
                    bullet.Launch(origin, direction, speed,
                        definition.damage * spec.DamageScale,
                        definition.range + 4f, gameObject);
                }
                if (i + 1 < BurstCount)
                    yield return new WaitForSeconds(BurstInterval);
            }
        }

        private void CastShockwave(WeaponDefinition definition, SkillSpec spec)
        {
            var hits = Physics.OverlapSphere(transform.position, ShockwaveRadius);
            foreach (var hit in hits)
            {
                var target = hit.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;
                var comp = target as Component;
                if (comp == null || comp.transform == transform) continue;
                target.TakeDamage(definition.damage * spec.DamageScale, gameObject);
                if (target is FDSGAME.Monsters.Monster monster)
                    monster.KnockbackFrom(gameObject, 1.7f);
            }
        }
    }
}
