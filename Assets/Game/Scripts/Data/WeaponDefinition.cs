using System;

namespace FDSGAME.Data
{
    public enum WeaponCategory { Melee, Ranged }

    /// <summary>
    /// Behaviour archetype. Twenty weapons are data rows (WeaponCatalog);
    /// only these three archetypes have code, everything else is parameters.
    /// </summary>
    public enum WeaponArchetype { Melee, Bow, Gun }

    /// <summary>
    /// One weapon = one row of data. This plain data class is the single
    /// source of truth for weapon stats in V1; a ScriptableObject wrapper
    /// (one .asset per weapon under Assets/Game/ScriptableObjects/Weapons)
    /// can be generated from the catalog in the Editor later without any
    /// call-site change, because everything reads stats through here.
    /// </summary>
    [Serializable]
    public class WeaponDefinition
    {
        public string id;                 // stable key, e.g. "dao", "qiang_spear"
        public string displayName;        // Chinese name shown in UI, e.g. "刀"
        public WeaponCategory category;   // Melee / Ranged
        public WeaponArchetype archetype; // which behaviour class runs it
        public float damage;              // per hit (bow: fully-charged hit)
        public float range;               // metres (melee reach / max shot distance)
        public float attackInterval;      // seconds between attacks (cooldown)
        public float arcAngle;            // melee swing arc, degrees (0 for ranged)
        public float projectileSpeed;     // m/s (0 for pure melee)
        public int magazineSize;          // gun only; 0 = no magazine (melee/bow)
        public float reloadTime;          // gun only, seconds
        public float maxChargeTime;       // bow only, seconds to full draw

        public bool IsRanged => category == WeaponCategory.Ranged;
    }
}
