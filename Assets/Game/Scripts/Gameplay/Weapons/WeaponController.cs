using System;
using System.Collections.Generic;
using UnityEngine;
using FDSGAME.Data;

namespace FDSGAME.Weapons
{
    /// <summary>
    /// The player's weapon brain: owns the equipped WeaponBase instance,
    /// creates archetype components on demand from catalog rows, and is the
    /// ONLY entry point for attack input (PlayerAttack routes taps here).
    ///
    /// Switching: mobile uses the HUD next-weapon button / weapon wheel
    /// (UIManager calls SwitchNext); in the editor, number keys 1-9,0 pick a
    /// slot, the mouse wheel cycles, and R reloads a firearm.
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        public WeaponInventory inventory;
        public Transform handAnchor;

        /// <summary>True while handAnchor is still the Awake placeholder;
        /// PlayerVisual replaces it with the knight's hand-slot bone.</summary>
        private bool _anchorIsPlaceholder;

        private readonly Dictionary<string, WeaponBase> _instances =
            new Dictionary<string, WeaponBase>();

        public WeaponBase Current { get; private set; }
        public WeaponDefinition CurrentDefinition => Current != null ? Current.Definition : null;
        public int CurrentIndex { get; private set; } = -1;

        public event Action<WeaponDefinition> OnWeaponChanged;
        public event Action<string> OnStatusChanged;

        /// <summary>Raised on every attack press, before the weapon
        /// itself resolves it — the player's body animation hooks here.</summary>
        public event Action OnAttackStarted;

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<WeaponInventory>();
            if (handAnchor == null)
            {
                var anchor = new GameObject("HandAnchor");
                anchor.transform.SetParent(transform, false);
                anchor.transform.localPosition = new Vector3(0.45f, 1.25f, 0.35f);
                handAnchor = anchor.transform;
                _anchorIsPlaceholder = true;
            }
        }

        /// <summary>
        /// Points the weapon instances at the rig's real hand-slot bone
        /// (called by PlayerVisual once the knight model exists). Any
        /// instance already created under the placeholder is re-parented
        /// so its in-hand model follows the hand from the first frame.
        /// </summary>
        public void SetHandAnchor(Transform anchor)
        {
            if (anchor == null || anchor == handAnchor) return;
            foreach (var instance in _instances.Values)
                instance.transform.SetParent(anchor, false);
            if (_anchorIsPlaceholder && handAnchor != null)
                Destroy(handAnchor.gameObject);
            handAnchor = anchor;
            _anchorIsPlaceholder = false;
        }

        private void Start()
        {
            if (inventory != null && inventory.OwnedIds.Count > 0 && Current == null)
                EquipIndex(0);
        }

        private void Update()
        {
            PollEditorInput();
            if (Current != null) OnStatusChanged?.Invoke(Current.StatusText);
        }

        // ---- equipping ----------------------------------------------------

        public bool Equip(string weaponId)
        {
            if (inventory == null || !inventory.Owns(weaponId)) return false;
            return EquipIndex(IndexOf(weaponId));
        }

        public bool EquipIndex(int index)
        {
            var definition = inventory != null ? inventory.DefinitionAt(index) : null;
            if (definition == null) return false;

            if (Current != null) Current.OnUnequip();
            Current = GetOrCreateInstance(definition);
            CurrentIndex = index;
            Current.OnEquip();
            OnWeaponChanged?.Invoke(definition);
            OnStatusChanged?.Invoke(Current.StatusText);
            return true;
        }

        public void SwitchNext()
        {
            if (inventory == null || inventory.OwnedIds.Count == 0) return;
            EquipIndex((CurrentIndex + 1) % inventory.OwnedIds.Count);
        }

        public void SwitchPrevious()
        {
            if (inventory == null || inventory.OwnedIds.Count == 0) return;
            var count = inventory.OwnedIds.Count;
            EquipIndex((CurrentIndex - 1 + count) % count);
        }

        private int IndexOf(string weaponId)
        {
            for (var i = 0; i < inventory.OwnedIds.Count; i++)
                if (inventory.OwnedIds[i] == weaponId) return i;
            return -1;
        }

        private WeaponBase GetOrCreateInstance(WeaponDefinition definition)
        {
            if (_instances.TryGetValue(definition.id, out var existing)) return existing;

            var go = new GameObject($"Weapon_{definition.id}");
            go.transform.SetParent(handAnchor, false);
            go.transform.localPosition = Vector3.zero;

            WeaponBase weapon;
            switch (definition.archetype)
            {
                case WeaponArchetype.Bow: weapon = go.AddComponent<BowWeapon>(); break;
                case WeaponArchetype.Gun: weapon = go.AddComponent<GunWeapon>(); break;
                default: weapon = go.AddComponent<MeleeWeapon>(); break;
            }
            weapon.Init(definition, transform, handAnchor);
            WeaponVisual.Attach(weapon);
            weapon.OnUnequip();
            _instances[definition.id] = weapon;
            return weapon;
        }

        // ---- attack routing (called by PlayerAttack) ----------------------

        public void AttackDown(Vector3 aimPoint)
        {
            OnAttackStarted?.Invoke();
            Current?.AttackDown(aimPoint);
        }

        /// <summary>Lets SkillController trigger the attack animation for
        /// a skill cast without going through a normal weapon attack.</summary>
        public void NotifySkillAttack() => OnAttackStarted?.Invoke();
        public void AttackUp(Vector3 aimPoint) => Current?.AttackUp(aimPoint);
        public void Reload() => Current?.Reload();

        // ---- editor / desktop testing input -------------------------------

        private void PollEditorInput()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (inventory == null) return;
            for (var i = 0; i < 10 && i < inventory.OwnedIds.Count; i++)
            {
                var key = i == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + i;
                if (Input.GetKeyDown(key)) EquipIndex(i);
            }
            var wheel = Input.GetAxis("Mouse ScrollWheel");
            if (wheel > 0.01f) SwitchNext();
            else if (wheel < -0.01f) SwitchPrevious();
            if (Input.GetKeyDown(KeyCode.R)) Reload();
#endif
        }
    }
}
