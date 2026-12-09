using System;
using System.Collections.Generic;
using FDSGAME.Data;

namespace FDSGAME.Weapons
{
    /// <summary>
    /// What the player owns. New weapons are granted here (quest rewards,
    /// drops, row clears); WeaponController equips from this list only.
    /// </summary>
    public class WeaponInventory : UnityEngine.MonoBehaviour
    {
        private readonly List<string> _ownedIds = new List<string>();

        public IReadOnlyList<string> OwnedIds => _ownedIds;
        public event Action OnInventoryChanged;

        public bool Owns(string weaponId) => _ownedIds.Contains(weaponId);

        public bool Add(string weaponId)
        {
            if (WeaponCatalog.Find(weaponId) == null || Owns(weaponId)) return false;
            _ownedIds.Add(weaponId);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void AddStarters()
        {
            foreach (var id in WeaponCatalog.StarterWeaponIds) Add(id);
        }

        public WeaponDefinition DefinitionAt(int index)
        {
            if (index < 0 || index >= _ownedIds.Count) return null;
            return WeaponCatalog.Find(_ownedIds[index]);
        }
    }
}
