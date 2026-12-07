using System.Collections.Generic;
using UnityEngine;
using JpGame.Core;
using JpGame.World;

namespace JpGame.Monsters
{
    /// <summary>
    /// Keeps each unlocked zone populated: one monster per kana of the zone's
    /// row, so the current quest target is always somewhere in the world to
    /// hunt. When a monster dies, it respawns after a delay carrying a kana
    /// from the same row (preferring ones not yet cleared). The Boss area is
    /// populated only from the BossReview mistake queue.
    /// </summary>
    public class MonsterSpawner : MonoBehaviour
    {
        public GameObject monsterPrefab;
        public Transform player;
        public float respawnDelay = 2.5f;

        private readonly List<Monster> _pool = new List<Monster>();
        private readonly System.Random _rng = new System.Random();
        private WorldZone[] _zones;

        private void Start()
        {
            _zones = FindObjectsOfType<WorldZone>();
            foreach (var zone in _zones)
            {
                if (zone.IsBossArea) continue;
                SpawnZonePopulation(zone);
            }
        }

        private void SpawnZonePopulation(WorldZone zone)
        {
            var row = KanaData.Row(zone.rowIndex);
            foreach (var kana in row)
                Spawn(zone, kana);
        }

        private Monster Spawn(WorldZone zone, KanaEntry kana)
        {
            var go = monsterPrefab != null
                ? Instantiate(monsterPrefab)
                : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = $"Monster_{kana.Glyph}";
            go.transform.position = zone.RandomPoint(_rng) + Vector3.up * 1f;
            var monster = go.GetComponent<Monster>() ?? go.AddComponent<Monster>();
            monster.Init(kana, zone, player, _rng);
            _pool.Add(monster);
            return monster;
        }

        /// <summary>Populate the boss area from the mistake queue (Boss entry).</summary>
        public void SpawnBossPopulation(WorldZone bossZone)
        {
            ClearBossPopulation();
            foreach (var kana in GameManager.Instance.Review.Snapshot())
                Spawn(bossZone, kana);
        }

        private void ClearBossPopulation()
        {
            foreach (var monster in _pool)
                if (monster.IsAlive && monster.transform.position.z > WorldBuilder.BossCenter.z - 12f)
                    monster.Die();
        }
    }
}
