using System.Collections.Generic;
using UnityEngine;
using FDSGAME.Gameplay;

namespace FDSGAME.Npcs
{
    /// <summary>
    /// A city NPC: one of the Sh4rkDev Everyday NPC sample bodies
    /// (Humanoid rig, its own Idle/Walk clips in the FBX) dressed onto a
    /// bare root and driven by the shared SkeletalAnimator. It strolls a
    /// closed waypoint loop — walk a leg, pause and idle at the corner,
    /// walk on — so the modern district reads as lived-in. Movement is
    /// plain transform steering (the district ground is flat); there is
    /// no combat or interaction on these bodies.
    ///
    /// Only the office worker and the nurse are ever spawned; the
    /// sample's third character (a zombie) is excluded by design.
    /// </summary>
    public class CityNpc : MonoBehaviour
    {
        public static readonly List<CityNpc> Active = new List<CityNpc>();

        private const float ModelHeight = 1.7f;
        private const float WalkSpeed = 1.3f;
        private const float TurnSpeed = 8f;

        private SkeletalAnimator _anim;
        private Vector3[] _loop;
        private int _nextPoint;
        private float _pauseLeft;
        private bool _walking;

        /// <summary>Spawns the district's strollers: office workers and
        /// nurses alternating around the sidewalk loop, phase-shifted so
        /// they do not march in a line.</summary>
        public static void Populate(Transform parent, Vector3[] loop)
        {
            var models = new[]
            {
                ModelLibrary.OfficeWorkerModel, ModelLibrary.NurseModel,
                ModelLibrary.OfficeWorkerModel, ModelLibrary.NurseModel,
            };
            for (var i = 0; i < models.Length; i++)
            {
                var go = new GameObject("CityNpc_" + i);
                go.transform.SetParent(parent, false);
                var npc = go.AddComponent<CityNpc>();
                var start = i % loop.Length;
                npc.Init(models[i], loop, start, (start + 1) % loop.Length);
                Active.Add(npc);
            }
            Debug.Log($"[CityNpc] {models.Length} NPCs strolling the district.");
        }

        private void Init(string modelPath, Vector3[] loop, int startPoint, int targetPoint)
        {
            _loop = loop;
            transform.position = loop[startPoint % loop.Length];
            _nextPoint = targetPoint % loop.Length;
            _walking = true;

            var model = ModelLibrary.InstantiateFitted(modelPath, ModelHeight, out _);
            if (model == null) return;
            model.transform.SetParent(transform, false);

            _anim = gameObject.AddComponent<SkeletalAnimator>();
            var own = new[] { modelPath };
            var ok = _anim.Init(model, ModelLibrary.LoadAvatar(modelPath),
                ModelLibrary.FindClip(own, "Idle"),
                ModelLibrary.FindClip(own, "Walk"),
                ModelLibrary.FindClip(own, "Run", "Walk"),
                null, null, null);
            if (!ok)
            {
                Destroy(_anim);
                _anim = null;
            }
            else
            {
                // The stroll is a constant speed; rate the walk clip
                // once for it (its own clips are authored near 1.4 m/s).
                _anim.LocomotionRate = WalkSpeed / 1.4f;
            }
        }

        private void OnDestroy()
        {
            Active.Remove(this);
        }

        private void Update()
        {
            if (_loop == null || _loop.Length == 0) return;

            if (_pauseLeft > 0f)
            {
                _pauseLeft -= Time.deltaTime;
                SetBlend(0f);
                if (_pauseLeft <= 0f) _walking = true;
                return;
            }
            if (!_walking) return;

            var target = _loop[_nextPoint];
            var toTarget = target - transform.position;
            toTarget.y = 0f;
            var distance = toTarget.magnitude;
            if (distance < 0.35f)
            {
                _nextPoint = (_nextPoint + 1) % _loop.Length;
                _walking = false;
                _pauseLeft = 1.5f + (transform.position.x % 1f + 1f) * 1.2f;
                SetBlend(0f);
                return;
            }

            var direction = toTarget / distance;
            var targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, TurnSpeed * Time.deltaTime);
            transform.position += direction * (WalkSpeed * Time.deltaTime);
            SetBlend(0.5f); // SkeletalAnimator: 0.5 = full walk
        }

        private void SetBlend(float blend)
        {
            if (_anim != null) _anim.MoveBlend = blend;
        }
    }
}
