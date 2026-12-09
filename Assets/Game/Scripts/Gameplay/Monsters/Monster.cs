using System.Collections;
using UnityEngine;
using JpGame.Core;
using JpGame.Gameplay;
using JpGame.World;

namespace JpGame.Monsters
{
    /// <summary>How a landed hit ended for the monster (hit-feel hook).</summary>
    public enum HitOutcome
    {
        Damaged,
        Killed,
        WrongKana,
    }

    /// <summary>
    /// A monster roaming its zone, carrying one kana (shown on a floating
    /// label above it). Wander AI: picks random points inside its zone; when
    /// the player comes close it approaches the player (but never leaves the
    /// zone), so the player must hunt and tap it.
    /// </summary>
    public class Monster : MonoBehaviour, IDamageable
    {
        /// <summary>
        /// The one damage event every weapon funnels into (raised inside
        /// TakeDamage, after the judgement): HitFeedback hangs impact
        /// VFX, sound and damage numbers on it, so feel can never
        /// diverge from damage again.
        /// (monster, amount, attacker, outcome)
        /// </summary>
        public static event System.Action<Monster, float, GameObject, HitOutcome> HitTaken;
        public KanaEntry Kana { get; private set; }
        public bool IsAlive { get; private set; } = true;

        /// <summary>
        /// City / dev-mode targets (00007R): no kana, no quest judgement —
        /// weapon damage simply drains the HP pool, so the city works as
        /// a shooting range while the island keeps its kana loop.
        /// </summary>
        public bool FreeCombat { get; private set; }
        public WorldZone Zone => _zone;
        public float DiedAt { get; private set; } = -1f;

        /// <summary>Real hit points (the head health bar's one source):
        /// weapon damage subtracts here inside TakeDamage and death is
        /// Hp reaching zero — nothing else keeps a copy. Boss-area
        /// bodies carry a deeper pool than street/row monsters.</summary>
        public float MaxHp { get; private set; } = DefaultMaxHp;
        public float Hp { get; private set; }
        public float HpFraction => MaxHp > 0f ? Hp / MaxHp : 0f;

        private const float DefaultMaxHp = 40f;
        private const float BossMaxHp = 120f;

        public float wanderSpeed = 1.6f;
        public float chaseSpeed = 3.0f;
        public float aggroRange = 9f;

        private WorldZone _zone;
        private Transform _player;
        private Vector3 _wanderTarget;
        private TextMesh _label;
        private MonsterHealthBar _healthBar;
        private System.Random _rng;
        private Coroutine _hideRoutine;
        private float _homeY = MonsterSpawner.GroundRootY;

        public void Init(KanaEntry kana, WorldZone zone, Transform player, System.Random rng)
        {
            Kana = kana;
            _zone = zone;
            _player = player;
            _rng = rng;
            _wanderTarget = transform.position;
            _homeY = transform.position.y;
            MakeLabel();
            ResetHp();
            MakeHealthBar();
        }

        /// <summary>Free-combat setup for city targets: same wander /
        /// chase body, no kana label and no quest judgement.</summary>
        public void InitCity(WorldZone zone, Transform player, System.Random rng)
        {
            FreeCombat = true;
            _zone = zone;
            _player = player;
            _rng = rng;
            _wanderTarget = transform.position;
            _homeY = transform.position.y;
            ResetHp();
            MakeHealthBar();
        }

        private void ResetHp()
        {
            MaxHp = _zone != null && _zone.IsBossArea ? BossMaxHp : DefaultMaxHp;
            Hp = MaxHp;
        }

        /// <summary>The head bar sits just above the fitted body's
        /// skull (the root rides 1 m up, so local head height is
        /// BodyHeight − 1). Boss bars ride a touch higher and wider —
        /// MonsterHealthBar handles the size.</summary>
        private void MakeHealthBar()
        {
            var boss = _zone != null && _zone.IsBossArea;
            if (_healthBar != null)
            {
                _healthBar.SetFraction(1f);
                _healthBar.SetVisible(true);
                return;
            }
            var visual = GetComponent<MonsterVisual>();
            var bodyHeight = visual != null ? visual.BodyHeight : 2f;
            var topY = bodyHeight - (boss ? 0.55f : 0.7f);
            _healthBar = MonsterHealthBar.Attach(gameObject, topY, boss);
        }

        private void MakeLabel()
        {
            var labelGo = new GameObject("KanaLabel");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            _label = labelGo.AddComponent<TextMesh>();
            _label.text = Kana.Glyph;
            _label.fontSize = 64;
            _label.characterSize = 0.35f;
            _label.alignment = TextAlignment.Center;
            _label.anchor = TextAnchor.MiddleCenter;
            _label.color = Color.white;
        }

        private void Update()
        {
            if (!IsAlive) return;

            // Label always faces the camera.
            if (_label != null && Camera.main != null)
                _label.transform.rotation = Camera.main.transform.rotation;

            Vector3 destination;
            float speed;
            if (_player != null &&
                Vector3.Distance(transform.position, _player.position) < aggroRange)
            {
                destination = _player.position;
                speed = chaseSpeed;
            }
            else
            {
                if (Vector3.Distance(transform.position, _wanderTarget) < 0.6f && _zone != null)
                    _wanderTarget = _zone.RandomPoint(_rng);
                destination = _wanderTarget;
                speed = wanderSpeed;
            }

            var next = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);
            // The wrong-hit hop lifts the root; glide back to the home
            // height instead of accumulating altitude with every hop.
            next.y = Mathf.MoveTowards(transform.position.y, _homeY, 3f * Time.deltaTime);
            // Clamp into the zone instead of rejecting the step: the old
            // reject-gate froze a chasing monster at the boundary for as
            // long as the player stood outside its zone.
            next = ClampToZone(next);
            if (!BlockedByWorld(next))
            {
                transform.position = next;
            }
            else if (destination == _wanderTarget && _zone != null)
            {
                // A wall ate this wander leg: pick a new target.
                _wanderTarget = _zone.RandomPoint(_rng);
            }
        }

        /// <summary>Keeps a ground position inside the monster's zone
        /// (the Boss area roams free, as before).</summary>
        private Vector3 ClampToZone(Vector3 position)
        {
            if (_zone == null || _zone.IsBossArea) return position;
            var b = _zone.bounds;
            position.x = Mathf.Clamp(position.x, b.min.x + 0.6f, b.max.x - 0.6f);
            position.z = Mathf.Clamp(position.z, b.min.z + 0.6f, b.max.z - 0.6f);
            return position;
        }

        /// <summary>
        /// Real collision for a transform-driven body: one capsule cast
        /// along the step (no allocation). Buildings, props and the
        /// player's own capsule block the move; triggers never do. The
        /// cast starts inside the monster's own capsule, which the sweep
        /// ignores, and its underside rides above the flat path strips
        /// (≤0.07 m) so they never register as walls.
        /// </summary>
        private bool BlockedByWorld(Vector3 next)
        {
            var delta = next - transform.position;
            delta.y = 0f;
            var distance = delta.magnitude;
            if (distance < 0.001f) return false;
            var low = transform.position + Vector3.up * 0.55f;
            var high = transform.position + Vector3.up * 1.45f;
            if (!Physics.CapsuleCast(low, high, 0.45f, delta / distance,
                                     out var hit, distance + 0.05f))
                return false;
            if (hit.collider.isTrigger) return false;
            return hit.transform != transform && !hit.transform.IsChildOf(transform);
        }

        /// <summary>
        /// All weapon damage arrives here (IDamageable) and subtracts
        /// from Hp; death is Hp reaching zero. The kana judgement still
        /// lives in GameManager.ResolveHit, but it now runs only on the
        /// killing blow of the correct target, so its bookkeeping
        /// (score, row progress, next target) fires exactly once per
        /// kill, as it did when every correct hit killed outright.
        /// A wrong-kana hit still deals the monster no damage at all —
        /// ResolveHit runs at once for its mistake bookkeeping and the
        /// monster hops instead.
        /// </summary>
        public float LastDamageTaken { get; private set; }

        public void TakeDamage(float amount, GameObject attacker)
        {
            if (!IsAlive) return;
            LastDamageTaken = amount;

            if (FreeCombat)
            {
                if (!ApplyHpDamage(amount))
                {
                    ApplyKnockback(attacker, 0.25f);
                    HitTaken?.Invoke(this, amount, attacker, HitOutcome.Damaged);
                    Debug.Log($"[Monster] hit free-combat amount={amount} -> hp {Hp}/{MaxHp}");
                    return;
                }
                ApplyKnockback(attacker, 0.45f);
                Die();
                HitTaken?.Invoke(this, amount, attacker, HitOutcome.Killed);
                Debug.Log($"[Monster] hit free-combat amount={amount} -> died");
                return;
            }

            var gm = GameManager.Instance;
            var isTarget = gm == null ||
                (gm.HasTarget && gm.CurrentTarget != null &&
                 gm.CurrentTarget.Glyph == Kana.Glyph);
            if (!isTarget)
            {
                if (gm != null) gm.ResolveHit(Kana);
                OnSurvivedWrongHit();
                ApplyKnockback(attacker, 0.25f);
                HitTaken?.Invoke(this, amount, attacker, HitOutcome.WrongKana);
                Debug.Log($"[Monster] hit kana={Kana.Glyph} amount={amount} -> wrong kana, survived");
                return;
            }
            if (!ApplyHpDamage(amount))
            {
                ApplyKnockback(attacker, 0.25f);
                HitTaken?.Invoke(this, amount, attacker, HitOutcome.Damaged);
                Debug.Log($"[Monster] hit kana={Kana.Glyph} amount={amount} -> hp {Hp}/{MaxHp}");
                return;
            }
            if (gm != null) gm.ResolveHit(Kana);
            ApplyKnockback(attacker, 0.45f);
            Die();
            HitTaken?.Invoke(this, amount, attacker, HitOutcome.Killed);
            Debug.Log($"[Monster] hit kana={Kana.Glyph} amount={amount} -> died");
        }

        /// <summary>Subtracts real damage and pushes the new fraction
        /// to the head bar in the same call, so the bar moves the
        /// instant the hit lands. Returns true when the hit killed.</summary>
        private bool ApplyHpDamage(float amount)
        {
            Hp = Mathf.Max(0f, Hp - amount);
            if (_healthBar != null) _healthBar.SetFraction(HpFraction);
            return Hp <= 0f;
        }

        /// <summary>External shove (the shockwave skill): the same
        /// zone-clamped knockback a landed hit applies, exposed for
        /// effects that push without dealing damage themselves.</summary>
        public void KnockbackFrom(GameObject source, float distance) =>
            ApplyKnockback(source, distance);

        /// <summary>A landed hit shoves the body away from the attacker
        /// (clamped into the zone), on top of the hit clip the visual
        /// already plays off LastDamageTaken.</summary>
        private void ApplyKnockback(GameObject attacker, float distance)
        {
            if (attacker == null) return;
            var away = transform.position - attacker.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) return;
            var next = transform.position + away.normalized * distance;
            next.y = transform.position.y;
            transform.position = ClampToZone(next);
        }

        public void OnSurvivedWrongHit()
        {
            // Small hop so the player gets feedback that this was the wrong one.
            transform.position += Vector3.up * 0.3f;
        }

        public void Die()
        {
            IsAlive = false;
            DiedAt = Time.time;
            if (_healthBar != null) _healthBar.SetVisible(false);
            // A rigged body plays its death clip before vanishing. The
            // judgement state (IsAlive) flips immediately either way,
            // so gameplay timing is unchanged — only the hide defers.
            var visual = GetComponent<MonsterVisual>();
            if (visual != null && visual.PlayDeath())
            {
                if (_hideRoutine != null) StopCoroutine(_hideRoutine);
                _hideRoutine = StartCoroutine(HideAfterDeath(visual.DeathDuration));
                return;
            }
            gameObject.SetActive(false);
        }

        private IEnumerator HideAfterDeath(float delay)
        {
            yield return new WaitForSeconds(delay);
            _hideRoutine = null;
            gameObject.SetActive(false);
        }

        public void Respawn(Vector3 position, KanaEntry kana)
        {
            if (_hideRoutine != null)
            {
                StopCoroutine(_hideRoutine);
                _hideRoutine = null;
            }
            var visual = GetComponent<MonsterVisual>();
            if (visual != null) visual.Revive();
            Kana = kana;
            if (_label != null) _label.text = kana.Glyph;
            transform.position = position;
            _homeY = position.y;
            ResetHp();
            if (_healthBar != null)
            {
                _healthBar.SetFraction(1f);
                _healthBar.SetVisible(true);
            }
            IsAlive = true;
            gameObject.SetActive(true);
        }
    }
}
