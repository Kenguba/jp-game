using System.Collections.Generic;
using UnityEngine;
using JpGame.Core;
using JpGame.World;

namespace JpGame.Monsters
{
    /// <summary>
    /// Keeps each unlocked zone populated: one monster per kana of the zone's
    /// row, so the current quest target is always somewhere in the world to
    /// hunt. City combat zones (and, in development mode, the Boss area)
    /// instead hold free-combat targets that respawn on a delay; the Boss
    /// review population still comes from the BossReview mistake queue.
    /// </summary>
    public class MonsterSpawner : MonoBehaviour
    {
        public GameObject monsterPrefab;
        public Transform player;
        public float respawnDelay = 2.5f;

        /// <summary>Delay before a dead city target walks again.</summary>
        public float cityRespawnDelay = 6f;

        private readonly List<Monster> _pool = new List<Monster>();
        private readonly List<Monster> _cityPool = new List<Monster>();
        private readonly System.Random _rng = new System.Random();
        private WorldZone[] _zones;
        private int _spawnCount;
        private int _citySpawnCount;

        private void Start()
        {
            _zones = FindObjectsOfType<WorldZone>();
            foreach (var zone in _zones)
            {
                if (zone.IsBossArea)
                {
                    // Development mode (00007R): the Boss area is open
                    // from the start, so it holds free-combat targets
                    // even before any mistake queue exists. The review
                    // population (SpawnBossPopulation) still replaces
                    // them when a real Boss run begins.
                    SpawnCityZone(zone, 3);
                    continue;
                }
                if (zone.rowIndex >= KanaData.RowCount)
                {
                    SpawnCityPopulation(zone);
                    continue;
                }
                SpawnZonePopulation(zone);
            }
        }

        /// <summary>City targets keep coming: a dead one respawns in
        /// its own area after a pacing delay, so the streets never
        /// stay empty for long.</summary>
        private void Update()
        {
            foreach (var monster in _cityPool)
            {
                if (monster.IsAlive || monster.Zone == null ||
                    monster.Zone.IsBossArea)
                    continue;
                if (Time.time - monster.DiedAt < cityRespawnDelay) continue;
                monster.Respawn(
                    monster.Zone.RandomPoint(_rng) + Vector3.up * 1f,
                    monster.Kana);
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
            var monster = CreateMonster(zone);
            monster.gameObject.name = $"Monster_{kana.Glyph}";
            monster.Init(kana, zone, player, _rng);
            return monster;
        }

        /// <summary>Builds the monster root (collider capsule + rigged
        /// body) without any quest setup; callers Init it as a kana
        /// monster or a free-combat city target.</summary>
        private Monster CreateMonster(WorldZone zone)
        {
            GameObject go;
            if (monsterPrefab != null)
            {
                go = Instantiate(monsterPrefab);
            }
            else
            {
                go = new GameObject();
                // The old primitive capsule carried the collider the
                // weapon raycasts and projectiles hit; the bare root
                // keeps the same capsule so hits land exactly as before.
                var collider = go.AddComponent<CapsuleCollider>();
                collider.height = 2f;
                collider.radius = 0.5f;
            }
            go.name = "Monster";
            go.transform.position = zone.RandomPoint(_rng) + Vector3.up * 1f;
            var monster = go.GetComponent<Monster>() ?? go.AddComponent<Monster>();
            if (monsterPrefab == null)
                MonsterVisual.Attach(go, VisualKindFor(zone));
            _pool.Add(monster);
            return monster;
        }

        private void SpawnCityPopulation(WorldZone zone)
        {
            var count = zone.cityAreaIndex >= 0 &&
                        zone.cityAreaIndex < CityBuilder.CombatCounts.Length
                ? CityBuilder.CombatCounts[zone.cityAreaIndex]
                : 3;
            SpawnCityZone(zone, count);
        }

        /// <summary>
        /// Free-combat targets for one city area (or the dev-mode Boss
        /// area): same bodies and pools as the island monsters, but no
        /// kana — any hit kills, per the city shooting brief.
        /// </summary>
        private void SpawnCityZone(WorldZone zone, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var monster = CreateMonster(zone);
                monster.InitCity(zone, player, _rng);
                _cityPool.Add(monster);
            }
        }

        /// <summary>Body per zone: skeletons carry the kana rows, with a
        /// Quaternius monster mixed into the later rows; the Boss area
        /// alternates the two big Quaternius bodies.</summary>
        private MonsterVisualKind VisualKindFor(WorldZone zone)
        {
            var n = _spawnCount++;
            if (zone.IsBossArea)
                return n % 2 == 0 ? MonsterVisualKind.Demon : MonsterVisualKind.Yeti;
            if (zone.rowIndex >= KanaData.RowCount)
            {
                // City targets cycle the full body stock.
                var kinds = new[]
                {
                    MonsterVisualKind.SkeletonWarrior, MonsterVisualKind.SkeletonRogue,
                    MonsterVisualKind.SkeletonMage, MonsterVisualKind.GreenBlob,
                    MonsterVisualKind.Yeti,
                };
                return kinds[_citySpawnCount++ % kinds.Length];
            }
            switch (zone.rowIndex)
            {
                case 1:
                    return n % 2 == 0 ? MonsterVisualKind.SkeletonRogue
                                      : MonsterVisualKind.GreenBlob;
                case 2:
                    return n % 2 == 0 ? MonsterVisualKind.SkeletonMage
                                      : MonsterVisualKind.Yeti;
                default:
                    return MonsterVisualKind.SkeletonWarrior;
            }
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
