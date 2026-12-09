using UnityEngine;
using FDSGAME.Gameplay;

namespace FDSGAME.Monsters
{
    /// <summary>Which rigged body a monster wears (picked by zone in
    /// MonsterSpawner): KayKit skeletons in the kana zones, Quaternius
    /// monsters for variety and the Boss area.</summary>
    public enum MonsterVisualKind
    {
        SkeletonWarrior,
        SkeletonRogue,
        SkeletonMage,
        Demon,
        Yeti,
        GreenBlob,
    }

    /// <summary>
    /// A monster's body under the Monster root. The Monster component
    /// keeps all movement and judgement; this dresses the root, turns
    /// the body to face its travel direction (the root itself never
    /// rotates — Monster moves by position only), and plays hit/death
    /// clips off the Monster's public state (IsAlive / LastDamageTaken).
    /// </summary>
    public class MonsterVisual : MonoBehaviour
    {
        private Monster _monster;
        private SkeletalAnimator _anim;
        private Transform _model;
        private Vector3 _lastPosition;
        private float _lastDamageTaken;
        private float _fullSpeed = 3f;

        public float DeathDuration => _anim != null ? _anim.DeathDuration : 0f;

        /// <summary>Fitted body height in metres (feet to head), kept
        /// so head-height attachments — the health bar — can sit just
        /// above the skull of any body kind.</summary>
        public float BodyHeight { get; private set; } = 2f;

        public static MonsterVisual Attach(GameObject root, MonsterVisualKind kind)
        {
            var visual = root.AddComponent<MonsterVisual>();
            visual.Build(kind);
            return visual;
        }

        private void Build(MonsterVisualKind kind)
        {
            string modelPath;
            float height;
            switch (kind)
            {
                case MonsterVisualKind.SkeletonRogue:
                    modelPath = ModelLibrary.SkeletonRogueModel; height = 2.0f; break;
                case MonsterVisualKind.SkeletonMage:
                    modelPath = ModelLibrary.SkeletonMageModel; height = 2.0f; break;
                case MonsterVisualKind.Demon:
                    modelPath = ModelLibrary.DemonModel; height = 3.1f; break;
                case MonsterVisualKind.Yeti:
                    modelPath = ModelLibrary.YetiModel; height = 2.3f; break;
                case MonsterVisualKind.GreenBlob:
                    modelPath = ModelLibrary.GreenBlobModel; height = 1.6f; break;
                default:
                    modelPath = ModelLibrary.SkeletonWarriorModel; height = 2.0f; break;
            }
            BodyHeight = height;
            var kayKit = kind == MonsterVisualKind.SkeletonWarrior ||
                         kind == MonsterVisualKind.SkeletonRogue ||
                         kind == MonsterVisualKind.SkeletonMage;
            var clipPaths = kayKit ? ModelLibrary.RigMediumClips : new[] { modelPath };

            var model = ModelLibrary.InstantiateFitted(modelPath, height, out _);
            if (model == null) return;
            model.transform.SetParent(transform, false);
            // Monster roots ride 1 m up (the old capsule's centre);
            // the model's feet belong on the ground.
            model.transform.localPosition = new Vector3(0f, -1f, 0f);
            _model = model.transform;

            _anim = gameObject.AddComponent<SkeletalAnimator>();
            var ok = _anim.Init(model, ModelLibrary.LoadAvatar(modelPath),
                ModelLibrary.FindClip(clipPaths, "Idle_A", "Idle"),
                ModelLibrary.FindClip(clipPaths, "Walking_A", "Walking", "Walk"),
                ModelLibrary.FindClip(clipPaths, "Running_A", "Running", "Run"),
                ModelLibrary.FindClip(clipPaths, "Melee_1H_Attack", "Punch", "Bite", "Attack"),
                ModelLibrary.FindClip(clipPaths, "Hit_A", "HitReact", "HitRecieve", "Hit"),
                ModelLibrary.FindClip(clipPaths, "Death_A", "Death"));
            if (!ok)
            {
                Destroy(_anim);
                _anim = null;
            }

            _monster = GetComponent<Monster>();
            _lastPosition = transform.position;
            if (_monster != null) _fullSpeed = Mathf.Max(_monster.chaseSpeed, 0.1f);
        }

        /// <summary>Death clip via the shared driver; false = hide at once.</summary>
        public bool PlayDeath() => _anim != null && _anim.PlayDeath();

        public void Revive()
        {
            if (_anim != null) _anim.Revive();
            _lastPosition = transform.position;
        }

        private void Update()
        {
            var delta = transform.position - _lastPosition;
            _lastPosition = transform.position;
            delta.y = 0f;
            var speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;

            if (_anim != null)
            {
                _anim.MoveBlend = Mathf.Clamp01(speed / _fullSpeed);
                // Clip rate follows the real speed: the walk clip is
                // authored around wanderSpeed, the run clip around
                // chaseSpeed, so each plays at 1x exactly when the
                // body moves at the speed it was made for.
                var nominal = speed < _fullSpeed * 0.5f
                    ? Mathf.Max(_monster != null ? _monster.wanderSpeed : 1.6f, 0.1f)
                    : _fullSpeed;
                _anim.LocomotionRate = speed < 0.05f
                    ? 1f
                    : Mathf.Clamp(speed / nominal, 0.5f, 1.6f);
            }

            // Face the travel direction.
            if (_model != null && delta.sqrMagnitude > 0.000001f)
            {
                var target = Quaternion.LookRotation(delta.normalized, Vector3.up);
                _model.rotation = Quaternion.Slerp(
                    _model.rotation, target, 10f * Time.deltaTime);
            }

            // A survived hit changed LastDamageTaken: play the reaction.
            if (_monster != null && _anim != null &&
                !Mathf.Approximately(_monster.LastDamageTaken, _lastDamageTaken))
            {
                _lastDamageTaken = _monster.LastDamageTaken;
                if (_monster.IsAlive) _anim.PlayHit();
            }
        }
    }
}
