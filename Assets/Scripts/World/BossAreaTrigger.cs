using UnityEngine;
using JpGame.Core;
using JpGame.Monsters;

namespace JpGame.World
{
    /// <summary>
    /// Walking into the boss area switches the quest to Boss mode (mistake
    /// review kana only) and populates the area from the mistake queue.
    /// Walking out returns to exploration mode.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BossAreaTrigger : MonoBehaviour
    {
        public WorldZone bossZone;
        public MonsterSpawner spawner;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            GameManager.Instance.EnterBossArea();
            if (spawner != null && bossZone != null)
                spawner.SpawnBossPopulation(bossZone);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            GameManager.Instance.ExitBossArea();
        }
    }
}
