using System.Collections;
using UnityEngine;
using JpGame.Core;
using JpGame.Gameplay;
using JpGame.World;

namespace JpGame.Monsters
{
    /// <summary>
    /// A monster roaming its zone, carrying one kana (shown on a floating
    /// label above it). Wander AI: picks random points inside its zone; when
    /// the player comes close it approaches the player (but never leaves the
    /// zone), so the player must hunt and tap it.
    /// </summary>
    public class Monster : MonoBehaviour, IDamageable
    {
        public KanaEntry Kana { get; private set; }
        public bool IsAlive { get; private set; } = true;

        /// <summary>
        /// City / dev-mode targets (00007R): no kana, no quest judgement —
        /// any weapon hit kills, so the city works as a shooting range
        /// while the island keeps its kana loop untouched.
        /// </summary>
        public bool FreeCombat { get; private set; }
        public WorldZone Zone => _zone;
        public float DiedAt { get; private set; } = -1f;

        public float wanderSpeed = 1.6f;
        public float chaseSpeed = 3.0f;
        public float aggroRange = 9f;

        private WorldZone _zone;
        private Transform _player;
        private Vector3 _wanderTarget;
        private TextMesh _label;
        private System.Random _rng;
        private Coroutine _hideRoutine;

        public void Init(KanaEntry kana, WorldZone zone, Transform player, System.Random rng)
        {
            Kana = kana;
            _zone = zone;
            _player = player;
            _rng = rng;
            _wanderTarget = transform.position;
            MakeLabel();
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
            next.y = transform.position.y;
            if (_zone == null || _zone.Contains(next) || _zone.IsBossArea)
                transform.position = next;
        }

        /// <summary>
        /// All weapon damage arrives here (IDamageable). The kana judgement
        /// lives in GameManager.ResolveHit: a correct-kana hit kills (V1 —
        /// weapon damage numbers are recorded for later Boss/HP scaling),
        /// a wrong-kana hit deals no damage and the monster hops instead.
        /// </summary>
        public float LastDamageTaken { get; private set; }

        public void TakeDamage(float amount, GameObject attacker)
        {
            if (!IsAlive) return;
            LastDamageTaken = amount;

            if (FreeCombat)
            {
                Die();
                return;
            }

            var gm = GameManager.Instance;
            if (gm != null && !gm.ResolveHit(Kana))
            {
                OnSurvivedWrongHit();
                return;
            }
            Die();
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
            IsAlive = true;
            gameObject.SetActive(true);
        }
    }
}
