using UnityEngine;

namespace FDSGAME.Gameplay
{
    /// <summary>
    /// Everything a weapon can hurt implements this. Weapons never touch
    /// concrete classes (Monster today, breakables/Boss parts later) — damage
    /// only ever flows through TakeDamage.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }

        /// <param name="amount">Damage from the weapon's data row.</param>
        /// <param name="attacker">Who dealt it (the player object).</param>
        void TakeDamage(float amount, GameObject attacker);
    }
}
