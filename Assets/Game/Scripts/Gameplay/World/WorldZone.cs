using UnityEngine;

namespace FDSGAME.World
{
    /// <summary>
    /// One explorable zone of the island, bound to a gojuon row.
    /// Monsters spawn and wander inside this zone's bounds only.
    /// </summary>
    public class WorldZone : MonoBehaviour
    {
        [Tooltip("Gojuon row index this zone belongs to (0=あ, 1=か, 2=さ). -1 = boss area.")]
        public int rowIndex = 0;

        /// <summary>Index into CityBuilder.CombatBounds for city combat
        /// zones (rowIndex past the last kana row); -1 elsewhere.</summary>
        public int cityAreaIndex = -1;
        public Bounds bounds = new Bounds(Vector3.zero, new Vector3(30f, 10f, 30f));

        public bool IsBossArea => rowIndex < 0;

        public Vector3 RandomPoint(System.Random rng)
        {
            return new Vector3(
                bounds.center.x + (float)(rng.NextDouble() - 0.5) * bounds.size.x,
                bounds.center.y,
                bounds.center.z + (float)(rng.NextDouble() - 0.5) * bounds.size.z);
        }

        public bool Contains(Vector3 position)
        {
            return bounds.Contains(new Vector3(position.x, bounds.center.y, position.z));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = IsBossArea ? Color.red : Color.cyan;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
    }
}
