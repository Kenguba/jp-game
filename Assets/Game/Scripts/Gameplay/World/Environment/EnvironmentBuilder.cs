using UnityEngine;
using FDSGAME.Core;

namespace FDSGAME.World
{
    /// <summary>
    /// Builds the island's Japanese village environment (called by
    /// WorldBuilder after ground/zones exist). Everything is procedural
    /// primitives on shared palette materials, parented under
    /// Environment/{Houses,Trees,Rocks,Fences,Lamps,Paths,Signs,Gates}.
    ///
    /// Per-zone flavour:
    /// - あ zone (west): the village centre — most houses, lamps, the 村 sign
    /// - か zone (centre): the grove — dense trees incl. sakura, a few houses
    /// - さ zone (east): rocky, lamp-lit approach toward the Boss area
    /// - Boss area (north): torii gate at its entrance, ringed by rocks/lamps
    /// Dirt paths connect zone centres and run north to the Boss area.
    /// Placement is deterministic (fixed seed) and keeps the central path
    /// strip and zone centres clear so gameplay space stays open.
    /// </summary>
    public static class EnvironmentBuilder
    {
        private const int Seed = 20261208;

        public static void Build(Transform parent)
        {
            var rng = new System.Random(Seed);
            var root = new GameObject("Environment");
            root.transform.SetParent(parent, false);

            var houses = Group(root.transform, "Houses");
            var trees = Group(root.transform, "Trees");
            var rocks = Group(root.transform, "Rocks");
            var fences = Group(root.transform, "Fences");
            var lamps = Group(root.transform, "Lamps");
            var paths = Group(root.transform, "Paths");
            var signs = Group(root.transform, "Signs");
            var gates = Group(root.transform, "Gates");

            var a = WorldBuilder.ZoneCenters[0];
            var ka = WorldBuilder.ZoneCenters[1];
            var sa = WorldBuilder.ZoneCenters[2];
            var boss = WorldBuilder.BossCenter;

            // ---- paths: west-east through the zones, then north to Boss ----
            PropBuilder.BuildPath(paths, a + new Vector3(-14f, 0f, 0f), ka + new Vector3(14f, 0f, 0f), 3.4f);
            PropBuilder.BuildPath(paths, ka + new Vector3(-14f, 0f, 0f), sa + new Vector3(14f, 0f, 0f), 3.4f);
            PropBuilder.BuildPath(paths, ka, boss + new Vector3(0f, 0f, -10f), 3.0f);

            // ---- あ zone: village centre ----
            var villageSpots = new[]
            {
                new Vector3(-44f, 0f, -9f), new Vector3(-44f, 0f, 8f),
                new Vector3(-26f, 0f, -10f), new Vector3(-26f, 0f, 9f),
                new Vector3(-36f, 0f, -13f), new Vector3(-35f, 0f, 13f),
            };
            for (var i = 0; i < villageSpots.Length; i++)
                HouseBuilder.BuildHouse(houses, villageSpots[i],
                    villageSpots[i].z < 0 ? 0f : 180f, i, rng);
            SignBuilder.BuildSign(signs, new Vector3(-35f, 0f, 4.5f), 90f,
                "あの村", "a no mura — あ行の村");
            ScatterTrees(trees, a, 7, 0.25f, rng);
            ScatterLamps(lamps, a, rng);
            PropBuilder.BuildFence(fences, new Vector3(-41f, 0f, -14.5f), 10f, 0f);
            PropBuilder.BuildFence(fences, new Vector3(-29f, 0f, 14.5f), 10f, 0f);

            // ---- か zone: grove ----
            HouseBuilder.BuildHouse(houses, new Vector3(-8f, 0f, -11f), 20f, 1, rng);
            HouseBuilder.BuildHouse(houses, new Vector3(9f, 0f, 11f), 200f, 2, rng);
            SignBuilder.BuildSign(signs, new Vector3(0f, 0f, 4.5f), 90f,
                "かの林", "ka no hayashi — か行の林");
            ScatterTrees(trees, ka, 20, 0.45f, rng);
            ScatterRocks(rocks, ka, 4, rng);
            ScatterLamps(lamps, ka, rng);

            // ---- さ zone: rocky, lamp-lit ----
            HouseBuilder.BuildHouse(houses, new Vector3(28f, 0f, -11f), -15f, 0, rng);
            SignBuilder.BuildSign(signs, new Vector3(35f, 0f, 4.5f), 90f,
                "さの岩場", "sa no iwaba — さ行の岩場");
            ScatterTrees(trees, sa, 6, 0.15f, rng);
            ScatterRocks(rocks, sa, 14, rng);
            LampsAlongPath(lamps, sa, boss, rng);

            // ---- Boss area: torii + ring ----
            PropBuilder.BuildTorii(gates, new Vector3(0f, 0f, 32f), 0f);
            SignBuilder.BuildSign(signs, new Vector3(3.4f, 0f, 30f), 180f,
                "ボス", "まちがえた かなが まつ");
            ScatterRocks(rocks, boss, 8, rng);
            ScatterLamps(lamps, boss, rng);

            Debug.Log("[Environment] village built: houses/trees/rocks/lamps/paths/signs/torii placed.");
        }

        private static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>Random point inside a zone, off the central path strip.</summary>
        private static Vector3 ZoneSpot(Vector3 center, System.Random rng)
        {
            float x, z;
            do
            {
                x = center.x + (float)(rng.NextDouble() - 0.5) * (WorldBuilder.ZoneSize - 4f);
                z = center.z + (float)(rng.NextDouble() - 0.5) * (WorldBuilder.ZoneSize - 4f);
            } while (Mathf.Abs(z - center.z) < 3.2f); // keep the east-west path clear
            return new Vector3(x, 0f, z);
        }

        private static void ScatterTrees(Transform parent, Vector3 center, int count,
                                         float sakuraChance, System.Random rng)
        {
            for (var i = 0; i < count; i++)
                TreeBuilder.BuildTree(parent, ZoneSpot(center, rng),
                    rng.NextDouble() < sakuraChance, rng);
        }

        private static void ScatterRocks(Transform parent, Vector3 center, int count, System.Random rng)
        {
            for (var i = 0; i < count; i++)
                PropBuilder.BuildRock(parent, ZoneSpot(center, rng), rng);
        }

        private static void ScatterLamps(Transform parent, Vector3 center, System.Random rng)
        {
            PropBuilder.BuildLamp(parent, center + new Vector3(-6f, 0f, 3.2f));
            PropBuilder.BuildLamp(parent, center + new Vector3(6f, 0f, -3.2f));
        }

        private static void LampsAlongPath(Transform parent, Vector3 from, Vector3 boss, System.Random rng)
        {
            for (var i = 0; i < 3; i++)
            {
                var z = 8f + i * 9f;
                PropBuilder.BuildLamp(parent, new Vector3(-2.4f, 0f, z));
                PropBuilder.BuildLamp(parent, new Vector3(2.4f, 0f, z + 4f));
            }
        }
    }
}
