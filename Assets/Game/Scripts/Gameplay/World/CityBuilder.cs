using System.Collections.Generic;
using UnityEngine;
using JpGame.Gameplay;

namespace JpGame.World
{
    /// <summary>
    /// The modern Japanese city district (00006R): a new slab grafted onto
    /// the island's south edge, built from the Kobo town-buildings pack
    /// (CC-free commercial license, FBX) with DPC sampler street props.
    /// Layout, in the same data-driven spirit as the village:
    /// - one east-west main street with a crossing at its east end
    /// - north row: office / high-rise zone (24F tower as the landmark)
    /// - south row: shopping street (shop houses, a kanban shop, stalls)
    /// - west end: residential zone (danchi blocks + modern houses)
    /// - east end: station corner (ticket machine, crossing signals) and
    ///   a schoolyard corner (cherry tree behind a fence line)
    /// Buildings are fitted by measured height through ModelLibrary and
    /// get a bounds-fitted BoxCollider, exactly like HouseBuilder.
    /// Landmarks + the NPC sidewalk loop are published for MapView and
    /// CityNpc — layout numbers live here and nowhere else.
    /// </summary>
    public static class CityBuilder
    {
        public const string DistrictName = "现代城区";

        /// <summary>District ground slab bounds (for the map).</summary>
        public static readonly Bounds DistrictBounds =
            new Bounds(new Vector3(0f, 0f, -57f), new Vector3(124f, 1f, 46f));

        public struct Landmark
        {
            public string Name;
            public Vector3 Position;
            public Landmark(string name, Vector3 position)
            {
                Name = name;
                Position = position;
            }
        }

        public static readonly Landmark[] Landmarks =
        {
            new Landmark("办公区", new Vector3(-16f, 0f, -62f)),
            new Landmark("商店街", new Vector3(0f, 0f, -40f)),
            new Landmark("住宅区", new Vector3(-48f, 0f, -56f)),
            new Landmark("车站", new Vector3(50f, 0f, -50f)),
            new Landmark("学校", new Vector3(44f, 0f, -68f)),
        };

        /// <summary>Closed sidewalk loop the city NPCs stroll along.</summary>
        public static readonly Vector3[] SidewalkLoop =
        {
            new Vector3(-32f, 0f, -44.5f), new Vector3(32f, 0f, -44.5f),
            new Vector3(32f, 0f, -55.5f), new Vector3(-32f, 0f, -55.5f),
        };

        /// <summary>
        /// Open ground where city combat targets roam (00007R): the main
        /// street band between the two building rows, the residential
        /// west end, and the station / school corner in the east. Kept
        /// clear of building footprints so targets stay on streets and
        /// sidewalks. MonsterSpawner populates these as WorldZones with
        /// rowIndex = KanaData.RowCount (past the last kana row).
        /// </summary>
        public static readonly Bounds[] CombatBounds =
        {
            new Bounds(new Vector3(0f, 2f, -50f), new Vector3(60f, 10f, 12f)),
            new Bounds(new Vector3(-47f, 2f, -57f), new Vector3(18f, 10f, 18f)),
            new Bounds(new Vector3(48f, 2f, -57f), new Vector3(20f, 10f, 26f)),
        };

        /// <summary>How many free-combat targets each CombatBounds area holds.</summary>
        public static readonly int[] CombatCounts = { 5, 3, 3 };

        private struct Placement
        {
            public string Model;
            public Vector3 Position;
            public float RotationY;
            public float Height;
            public Placement(string model, Vector3 position, float rotationY, float height)
            {
                Model = model;
                Position = position;
                RotationY = rotationY;
                Height = height;
            }
        }

        // Kobo buildings: path suffix under Models/Environment/City/.
        private static readonly Placement[] Buildings =
        {
            // Office / high-rise row (north side, facing the street)
            new Placement("tb_tower_mansion_24f_01", new Vector3(-38f, 0f, -63f), 180f, 40f),
            new Placement("tb_mansion_10f_01",      new Vector3(-20f, 0f, -63f), 180f, 26f),
            new Placement("tb_office_building_8f_01", new Vector3(-4f, 0f, -63f), 180f, 21f),
            new Placement("tb_tenant_building_7f_01", new Vector3(10f, 0f, -63f), 180f, 18f),
            new Placement("tb_pencil_building_6f_01", new Vector3(22f, 0f, -63f), 180f, 16f),
            new Placement("tb_mansion_5f_01",       new Vector3(36f, 0f, -63f), 180f, 14f),
            // Shopping row (south side of the street)
            new Placement("tb_shop_house_3f_01",    new Vector3(-16f, 0f, -38f), 0f, 9.5f),
            new Placement("tb_kanban_shop_2f_01",   new Vector3(-6f, 0f, -38f), 0f, 7.5f),
            new Placement("tb_kanban_shop_2f_01",   new Vector3(4f, 0f, -38f), 0f, 7.8f),
            new Placement("tb_warehouse_workshop_01", new Vector3(16f, 0f, -38f), 0f, 8f),
            new Placement("tb_parking_garage_3f_01", new Vector3(30f, 0f, -39f), 0f, 9f),
            // Residential west end
            new Placement("tb_danchi_5f_01",        new Vector3(-51f, 0f, -58f), 90f, 14f),
            new Placement("tb_danchi_4f_01",        new Vector3(-51f, 0f, -44f), 90f, 11.5f),
            new Placement("tb_wooden_apartment_2f_01", new Vector3(-46f, 0f, -71f), 0f, 6.5f),
            new Placement("tb_house_modern_2f_01",  new Vector3(-34f, 0f, -72f), 0f, 6f),
            new Placement("tb_house_tile_2f_01",    new Vector3(-24f, 0f, -72f), 0f, 6f),
        };

        // DPC sampler props (indices into ModelLibrary.CityPropModels).
        private static readonly Placement[] Props =
        {
            new Placement("JB_Ticket_Machine",          new Vector3(48f, 0f, -46f), -90f, 1.8f),
            new Placement("JB_Crossing_Signal_Left_Lit", new Vector3(53f, 0f, -53f), 0f, 3.2f),
            new Placement("JB_Pivot_Arm_Lowered",       new Vector3(55f, 0f, -53f), 0f, 2.6f),
            new Placement("JB_Vending_Red_On",          new Vector3(-12f, 0f, -43.6f), 180f, 1.9f),
            new Placement("JB_Capsule_Machine_Row",     new Vector3(8f, 0f, -43.6f), 180f, 1.6f),
            new Placement("JB_Red_Postbox",             new Vector3(20f, 0f, -56.4f), 0f, 1.2f),
            new Placement("JB_Transformer_Pole",        new Vector3(-28f, 0f, -56.4f), 0f, 7f),
            new Placement("JB_Transformer_Pole",        new Vector3(0f, 0f, -43.6f), 0f, 7f),
            new Placement("JB_Transformer_Pole",        new Vector3(28f, 0f, -56.4f), 0f, 7f),
            new Placement("JB_Ramen_Noren",             new Vector3(-6f, 0f, -41.5f), 0f, 2.6f),
            new Placement("JB_Maple_Late_Autumn",       new Vector3(-28f, 0f, -43.6f), 0f, 5f),
            new Placement("JB_Maple_Late_Autumn",       new Vector3(26f, 0f, -56.4f), 0f, 5f),
            new Placement("JS_Yard_Tree_Cherry",        new Vector3(44f, 0f, -68f), 0f, 5.5f),
        };

        public static void Build(Transform parent)
        {
            var root = new GameObject("CityDistrict");
            root.transform.SetParent(parent, false);

            BuildGround(root.transform);
            var buildings = Group(root.transform, "Buildings");
            foreach (var p in Buildings) PlaceFitted(buildings, p, true);
            var props = Group(root.transform, "Props");
            foreach (var p in Props) PlaceFitted(props, p, false);

            // Combat zones for the city target population. rowIndex sits
            // past the last kana row so MonsterSpawner routes them to
            // its free-combat population instead of the kana rows.
            for (var i = 0; i < CombatBounds.Length; i++)
            {
                var zoneGo = new GameObject($"CityCombatZone_{i}");
                zoneGo.transform.SetParent(root.transform, false);
                var zone = zoneGo.AddComponent<WorldZone>();
                zone.rowIndex = 3;
                zone.cityAreaIndex = i;
                zone.bounds = CombatBounds[i];
            }

            Debug.Log($"[City] modern district built: {Buildings.Length} buildings, " +
                      $"{Props.Length} props on the south slab.");
        }

        private static void BuildGround(Transform parent)
        {
            // City slab: concrete extension of the island to the south.
            // Top sits 0.02 above the island ground so the overlap band
            // never z-fights.
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "CitySlab";
            slab.transform.SetParent(parent, false);
            slab.transform.position = new Vector3(0f, -0.48f, -57f);
            slab.transform.localScale = new Vector3(124f, 1f, 46f);
            Apply(slab, EnvironmentPalette.Rock);

            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "MainStreet";
            road.transform.SetParent(parent, false);
            road.transform.position = new Vector3(0f, 0.03f, -50f);
            road.transform.localScale = new Vector3(116f, 0.05f, 7f);
            Apply(road, EnvironmentPalette.LampPole);

            // Connector path from the village's south edge to the street.
            var connector = GameObject.CreatePrimitive(PrimitiveType.Cube);
            connector.name = "CityConnector";
            connector.transform.SetParent(parent, false);
            connector.transform.position = new Vector3(0f, 0.03f, -27f);
            connector.transform.localScale = new Vector3(5f, 0.05f, 14f);
            Apply(connector, EnvironmentPalette.DirtPath);
        }

        private static void PlaceFitted(Transform parent, Placement p, bool collide)
        {
            var root = new GameObject(p.Model);
            root.transform.SetParent(parent, false);
            root.transform.position = p.Position;
            root.transform.rotation = Quaternion.Euler(0f, p.RotationY, 0f);

            var model = ModelLibrary.InstantiateFitted(
                ModelLibrary.CityPrefix + p.Model, p.Height, out var bounds);
            if (model == null) return;
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = new Vector3(
                -bounds.center.x, -bounds.min.y, -bounds.center.z);

            if (!collide) return;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, bounds.size.y / 2f, 0f);
            collider.size = bounds.size;
        }

        private static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void Apply(GameObject go, Material material)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }
    }
}
