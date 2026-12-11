using UnityEngine;
using FDSGAME.Gameplay;
using FDSGAME.Weapons;

namespace FDSGAME.Player
{
    /// <summary>
    /// The player's body: a KayKit Knight (Humanoid skeletal model)
    /// standing in for the old capsule mesh. Movement stays on the
    /// root (CharacterController + PlayerController); this component
    /// only dresses the root and feeds the SkeletalAnimator from the
    /// root's actual displacement and the weapon system's attack event.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerVisual : MonoBehaviour
    {
        private const float ModelHeight = 1.98f;

        private SkeletalAnimator _anim;
        private Vector3 _lastPosition;
        private WeaponController _weapons;

        public void Init(WeaponController weapons)
        {
            _weapons = weapons;
            var model = ModelLibrary.InstantiateFitted(
                ModelLibrary.KnightModel, ModelHeight, out _);
            if (model == null) return;
            model.name = "Knight";
            model.transform.SetParent(transform, false);
            // The root sits at the CharacterController's centre (1 m
            // above the ground); the model's feet belong at the bottom
            // of the capsule, not at its centre.
            model.transform.localPosition = new Vector3(0f, -1f, 0f);

            // Weapons belong in the hand, not at a guessed offset: the
            // KayKit rig carries a dedicated handslot.r bone that its
            // weapon props are authored for. Hand it to the weapon
            // system in place of its placeholder anchor.
            var slot = FindBone(model.transform, "handslot.r") ??
                       FindBone(model.transform, "hand.r");
            if (slot != null && _weapons != null)
                _weapons.SetHandAnchor(slot);

            _anim = gameObject.AddComponent<SkeletalAnimator>();
            var clips = ModelLibrary.RigMediumClips;
            var ok = _anim.Init(model, ModelLibrary.LoadAvatar(ModelLibrary.KnightModel),
                ModelLibrary.FindClip(clips, "Idle_A", "Idle"),
                ModelLibrary.FindClip(clips, "Walking_A", "Walking"),
                ModelLibrary.FindClip(clips, "Running_A", "Running"),
                ModelLibrary.FindClip(clips, "Melee_1H_Attack"),
                ModelLibrary.FindClip(clips, "Hit_A", "Hit"),
                null);
            if (!ok)
            {
                Destroy(_anim);
                _anim = null;
                return;
            }

            _lastPosition = transform.position;
            if (_weapons != null) _weapons.OnAttackStarted += OnAttackStarted;
        }

        public void ShiftOrigin(Vector3 delta) => _lastPosition += delta;

        private void OnAttackStarted()
        {
            if (_anim != null) _anim.PlayAttack();
        }

        private static Transform FindBone(Transform root, string boneName)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (string.Equals(child.name, boneName,
                        System.StringComparison.OrdinalIgnoreCase))
                    return child;
            return null;
        }

        private void Update()
        {
            if (_anim == null) return;
            var delta = transform.position - _lastPosition;
            _lastPosition = transform.position;
            delta.y = 0f;
            var speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
            _anim.MoveBlend = Mathf.Clamp01(speed / 5f);
            // Walk is fully weighted at 2.5 m/s, run at 5 m/s (the
            // blend denominators), so those are the clips' nominal
            // speeds for rate matching.
            var nominal = speed < 2.5f ? 2.5f : 5f;
            _anim.LocomotionRate = speed < 0.05f
                ? 1f
                : Mathf.Clamp(speed / nominal, 0.5f, 1.6f);
        }

        private void OnDestroy()
        {
            if (_weapons != null) _weapons.OnAttackStarted -= OnAttackStarted;
        }
    }
}
