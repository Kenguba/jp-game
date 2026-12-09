using UnityEngine;
using FDSGAME.Core;
using FDSGAME.Monsters;
using FDSGAME.UI;

namespace FDSGAME.World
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
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (!gm.EnterBossArea())
            {
                UIManager.Instance?.ShowBossNotice("暂无错题，先去探索各区吧！");
                return;
            }
            if (spawner != null && bossZone != null)
                spawner.SpawnBossPopulation(bossZone);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            GameManager.Instance?.ExitBossArea();
        }
    }
}
