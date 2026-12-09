using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace FDSGAME.Gameplay
{
    /// <summary>
    /// Drives one rigged model with skeletal clips through a
    /// PlayableGraph — no AnimatorController asset needed, which keeps
    /// the code-built world free of hand-authored controller files.
    /// One mixer blends idle/walk/run by speed; attack and hit
    /// reactions are short weight envelopes on top; death takes the
    /// whole mixer over.
    ///
    /// Skeletal only, per project rule: clips are bone curves
    /// retargeted by the Animator's Avatar — no frame or vertex
    /// animation anywhere.
    /// </summary>
    public class SkeletalAnimator : MonoBehaviour
    {
        private const int IdleInput = 0;
        private const int WalkInput = 1;
        private const int RunInput = 2;
        private const int AttackInput = 3;
        private const int HitInput = 4;
        private const int DeathInput = 5;
        private const int InputCount = 6;

        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable _walkPlayable;
        private AnimationClipPlayable _runPlayable;
        private AnimationClipPlayable _attackPlayable;
        private AnimationClipPlayable _hitPlayable;
        private AnimationClipPlayable _deathPlayable;
        private float _attackLength;
        private float _hitLength;
        private float _attackTime = -1f;
        private float _hitTime = -1f;
        private float _lastRate = 1f;
        private bool _dead;

        /// <summary>Locomotion blend 0..1 (0 = idle, ~0.5 = walk, 1 = run).</summary>
        public float MoveBlend { get; set; }

        /// <summary>
        /// Playback rate for the walk/run clips, fed by the owning
        /// visual from the body's actual speed versus the speed the
        /// clips were authored for, so feet track the ground instead
        /// of skating. 1 = authored rate.
        /// </summary>
        public float LocomotionRate { get; set; } = 1f;

        /// <summary>How long the death clip needs on screen (capped).</summary>
        public float DeathDuration { get; private set; }

        public bool Init(GameObject model, Avatar avatar,
                         AnimationClip idle, AnimationClip walk, AnimationClip run,
                         AnimationClip attack, AnimationClip hit, AnimationClip death)
        {
            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) return false;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (avatar != null) animator.avatar = avatar;

            // Skinned meshes keep their bind-pose bounds around the
            // model origin; without this a body can vanish when its
            // origin leaves the frustum even though it is on screen.
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                renderer.updateWhenOffscreen = true;

            // Locomotion clips are continuous by contract, but the
            // packs reach the build as one-shot clips (their import
            // loop flag does not survive the fresh CI import), so an
            // un-looped walk played once, clamped on its last frame
            // and the body slid with frozen legs. The driver owns the
            // contract: force looping here, on the clips themselves,
            // instead of trusting per-file import settings.
            if (idle != null) idle.wrapMode = WrapMode.Loop;
            if (walk != null) walk.wrapMode = WrapMode.Loop;
            if (run != null) run.wrapMode = WrapMode.Loop;

            _graph = PlayableGraph.Create("SkeletalAnimator");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(_graph, "Animation", animator);
            _mixer = AnimationMixerPlayable.Create(_graph, InputCount);
            output.SetSourcePlayable(_mixer);

            Connect(IdleInput, idle);
            _walkPlayable = Connect(WalkInput, walk);
            _runPlayable = Connect(RunInput, run);
            _attackPlayable = Connect(AttackInput, attack);
            _hitPlayable = Connect(HitInput, hit);
            _deathPlayable = Connect(DeathInput, death);
            _attackLength = attack != null ? attack.length : 0f;
            _hitLength = hit != null ? hit.length : 0f;
            DeathDuration = death != null ? Mathf.Min(death.length, 1.6f) : 0f;

            _mixer.SetInputWeight(IdleInput, 1f);
            _graph.Play();
            return true;
        }

        private AnimationClipPlayable Connect(int input, AnimationClip clip)
        {
            if (clip == null) return default;
            var playable = AnimationClipPlayable.Create(_graph, clip);
            _graph.Connect(playable, 0, _mixer, input);
            _mixer.SetInputWeight(input, 0f);
            return playable;
        }

        public void PlayAttack()
        {
            if (_dead || _attackLength <= 0f) return;
            _attackPlayable.SetTime(0);
            _attackTime = 0f;
        }

        public void PlayHit()
        {
            if (_dead || _hitLength <= 0f) return;
            _hitPlayable.SetTime(0);
            _hitTime = 0f;
        }

        /// <summary>Starts the death clip; false when the rig has none.</summary>
        public bool PlayDeath()
        {
            if (DeathDuration <= 0f) return false;
            _dead = true;
            _deathPlayable.SetTime(0);
            return true;
        }

        public void Revive()
        {
            _dead = false;
            _attackTime = -1f;
            _hitTime = -1f;
        }

        private void Update()
        {
            if (!_graph.IsValid()) return;

            var rate = Mathf.Clamp(LocomotionRate, 0.3f, 2f);
            if (Mathf.Abs(rate - _lastRate) > 0.01f)
            {
                _lastRate = rate;
                if (_walkPlayable.IsValid()) _walkPlayable.SetSpeed(rate);
                if (_runPlayable.IsValid()) _runPlayable.SetSpeed(rate);
            }

            var attackW = Envelope(ref _attackTime, _attackLength);
            var hitW = Envelope(ref _hitTime, _hitLength);
            var deathW = _dead ? 1f : 0f;
            var locoW = Mathf.Clamp01(1f - attackW - hitW - deathW);

            var blend = Mathf.Clamp01(MoveBlend);
            var idleW = locoW * (blend < 0.5f ? 1f - blend * 2f : 0f);
            var walkW = locoW * (blend < 0.5f ? blend * 2f : 2f - blend * 2f);
            var runW = locoW * (blend < 0.5f ? 0f : blend * 2f - 1f);

            _mixer.SetInputWeight(IdleInput, idleW);
            _mixer.SetInputWeight(WalkInput, walkW);
            _mixer.SetInputWeight(RunInput, runW);
            _mixer.SetInputWeight(AttackInput, attackW);
            _mixer.SetInputWeight(HitInput, hitW);
            _mixer.SetInputWeight(DeathInput, deathW);
        }

        /// <summary>0..1 envelope over a one-shot clip: quick fade-in,
        /// hold, fade out over the tail. Advances the timer.</summary>
        private static float Envelope(ref float time, float length)
        {
            if (time < 0f || length <= 0f) return 0f;
            time += Time.deltaTime;
            if (time >= length)
            {
                time = -1f;
                return 0f;
            }
            var t = time / length;
            if (t < 0.15f) return t / 0.15f;
            if (t > 0.7f) return 1f - (t - 0.7f) / 0.3f;
            return 1f;
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
