using System.Collections.Generic;
using UnityEngine;
using FDSGAME.Gameplay;

namespace FDSGAME.World
{
    /// <summary>
    /// The modern Japanese city district (00006R, buildings replaced in
    /// 00009R, reworked in 26.12.10-00001R): a new slab grafted onto
    /// the island's south edge. The building stock is the Kobo town-
    /// buildings pack plus Polyfork Little Tokyo shophouses, converted
    /// from the GLB originals with their palette / vertex colours
    /// baked into flat materials (the pack FBXs' external palette
    /// texture never bound in the build, which is why the old facades
    /// rendered as plain dark boxes). The 00001R rework raises the
    /// whole district toward native model heights (the 24F tower is
    /// the landmark again at 42 m, the backdrop row out-tops the
    /// street row), rotates in the colour variants that had never
    /// been placed (tenant _c, office _b, kanban base/_c, shop-house
    /// base, danchi base, wooden base), and adds three new models:
    /// the danchi water tower over the residential blocks, a two-
    /// storey shophouse at the shopping row's west end, and Vinish's
    /// larger public bathhouse (flat-baked the same way) in place of
    /// the Little Tokyo one. Every placement below was AABB-checked
    /// against the fitted footprints: no two buildings overlap
    /// beyond the corner touches the 00009R layout already shipped,
    /// and every landmark keeps >2 m clearance. DPC sampler props
    /// stay.
    /// Layout, in the same data-driven spirit as the village:
    /// - one east-west main street with a crossing at its east end
    /// - north row: office / high-rise zone (24F tower as the landmark)
    /// - a taller backdrop row behind it for skyline depth
    /// - south row: shopping street (shop houses, a konbini, a parlour)
    /// - west end: residential zone (danchi blocks + modern houses)
    /// - east end: station corner (ticket machine, crossing signals),
    ///   a bathhouse, and a schoolyard corner (cherry tree)
    /// Buildings are fitted by measured height through ModelLibrary and
    /// get a bounds-fitted BoxCollider, exactly like HouseBuilder, and
    /// register with BuildingOcclusion for camera collision + fading.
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

        // Landmark points are viewpoints ON open street / plaza ground
        // in front of each district, never district centres: the old
        // centre points landed inside the fitted building colliders
        // once the 00009R models replaced the 00008R stock (office
        // point inside mansion_10f, shopping point inside the konbini,
        // housing point inside danchi_5f), and a body teleported into
        // a collider is pushed out through the floor (see
        // PlayerController.TeleportTo). Every point below was checked
        // against all 24 fitted footprints with >2 m to spare.
        public static readonly Landmark[] Landmarks =
        {
            new Landmark("办公区", new Vector3(-16f, 0f, -56f)),
            new Landmark("商店街", new Vector3(0f, 0f, -50f)),
            new Landmark("住宅区", new Vector3(-44f, 0f, -50f)),
            new Landmark("车站", new Vector3(50f, 0f, -50f)),
            new Landmark("学校", new Vector3(48f, 0f, -64f)),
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

        // Building models: path suffix under Models/Environment/City/.
        // tb_* = Kobo town buildings (GLB-baked), lt_* = Polyfork
        // Little Tokyo, vn_* = Vinish. Colour variants (_b/_c) are
        // separate files.
        private static readonly Placement[] Buildings =
        {
            // Office / high-rise row (north side, facing the street)
            new Placement("tb_tower_mansion_24f_01", new Vector3(-38f, 0f, -63f), 180f, 42f),
            new Placement("tb_mansion_10f_01",      new Vector3(-19f, 0f, -63.5f), 180f, 27f),
            new Placement("tb_office_building_8f_01", new Vector3(-1f, 0f, -63f), 180f, 22f),
            new Placement("tb_tenant_building_7f_01_c", new Vector3(12.5f, 0f, -62.5f), 90f, 22f),
            new Placement("tb_pencil_building_6f_01_b", new Vector3(25f, 0f, -63f), 180f, 20f),
            new Placement("tb_office_building_8f_01_b", new Vector3(36.5f, 0f, -63f), 180f, 24f),
            // Backdrop row (skyline depth behind the office row)
            new Placement("tb_mansion_10f_01_b",    new Vector3(-47f, 0f, -74.8f), 180f, 28f),
            new Placement("tb_mansion_10f_01_c",    new Vector3(24f, 0f, -74.4f), 180f, 28f),
            new Placement("tb_tenant_building_7f_01_b", new Vector3(47f, 0f, -74.8f), 90f, 26f),
            // Shopping row (south side of the street)
            new Placement("lt_two_storey_shophouse", new Vector3(-44.5f, 0f, -38.3f), 0f, 8f),
            new Placement("lt_wide_shophouse",      new Vector3(-36.5f, 0f, -38.3f), 0f, 8.5f),
            new Placement("tb_shop_house_3f_01",    new Vector3(-27.5f, 0f, -39.3f), 0f, 10f),
            new Placement("lt_three_storey_shophouse", new Vector3(-20f, 0f, -38.3f), 0f, 9.5f),
            new Placement("lt_convenience_store",   new Vector3(-11f, 0f, -38.3f), 0f, 5.5f),
            new Placement("tb_kanban_shop_2f_01",   new Vector3(0.5f, 0f, -39.3f), 0f, 6.8f),
            new Placement("tb_kanban_shop_2f_01_c", new Vector3(6.5f, 0f, -39.3f), 0f, 6.8f),
            new Placement("tb_warehouse_workshop_01", new Vector3(16f, 0f, -38f), 0f, 8f),
            new Placement("tb_parking_garage_3f_01", new Vector3(30f, 0f, -39f), 0f, 9f),
            new Placement("lt_amusement_parlour",   new Vector3(42f, 0f, -38f), 0f, 9f),
            new Placement("vn_public_bathhouse",    new Vector3(53.5f, 0f, -39.5f), 0f, 9.5f),
            // Residential west end
            new Placement("tb_danchi_5f_01",        new Vector3(-51f, 0f, -58f), 90f, 14f),
            new Placement("tb_danchi_4f_01",        new Vector3(-51f, 0f, -44f), 90f, 11.5f),
            new Placement("tb_danchi_water_tower_01", new Vector3(-58.5f, 0f, -63f), 0f, 18f),
            new Placement("tb_wooden_apartment_2f_01", new Vector3(-46f, 0f, -71f), 0f, 6.5f),
            new Placement("tb_house_modern_2f_01_b", new Vector3(-31f, 0f, -72f), 0f, 6f),
            new Placement("tb_house_tile_2f_01_c",  new Vector3(-24f, 0f, -72f), 0f, 6f),
        };

        // DPC sampler props (indices into ModelLibrary.CityPropModels).
        private static readonly Placement[] Props =
        {
            new Placement("JB_Ticket_Machine",          new Vector3(48f, 0f, -46f), -90f, 1.8f),
            new Placement("JB_Crossing_Signal_Left_Lit", new Vector3(53f, 0f, -53f), 0f, 3.2f),
            new Placement("JB_Pivot_Arm_Lowered",       new Vector3(55f, 0f, -53f), 0f, 2.6f),
            new Placement("JB_Vending_Red_On",          new Vector3(-12f, 0f, -43.6f), 180f, 1.9f),
            new Placement("JB_Capsule_Machine_Row",     new Vector3(8f, 0f, -56.4f), 0f, 1.6f),
            new Placement("JB_Red_Postbox",             new Vector3(20f, 0f, -56.4f), 0f, 1.2f),
            new Placement("JB_Transformer_Pole",        new Vector3(-28f, 0f, -56.4f), 0f, 7f),
            new Placement("JB_Transformer_Pole",        new Vector3(0f, 0f, -43.6f), 0f, 7f),
            new Placement("JB_Transformer_Pole",        new Vector3(28f, 0f, -56.4f), 0f, 7f),
            new Placement("JB_Ramen_Noren",             new Vector3(-6f, 0f, -41.5f), 0f, 2.6f),
            new Placement("JB_Maple_Late_Autumn",       new Vector3(-28f, 0f, -43.6f), 0f, 5f),
            new Placement("JB_Maple_Late_Autumn",       new Vector3(26f, 0f, -56.4f), 0f, 5f),
            new Placement("JS_Yard_Tree_Cherry",        new Vector3(49.5f, 0f, -69.5f), 0f, 5.5f),
        };

        public static void Build(Transform parent)
        {
            BuildingOcclusion.Clear();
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
            // City slab: paved extension of the island to the south.
            // Top sits 0.02 above the island ground so the overlap band
            // never z-fights. The whole district floor is pavement
            // (00009R) — no grass between buildings.
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "CitySlab";
            slab.transform.SetParent(parent, false);
            slab.transform.position = new Vector3(0f, -0.48f, -57f);
            slab.transform.localScale = new Vector3(124f, 1f, 46f);
            Apply(slab, PavementMaterial(30f, 11f));

            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "MainStreet";
            road.transform.SetParent(parent, false);
            road.transform.position = new Vector3(0f, 0.03f, -50f);
            road.transform.localScale = new Vector3(116f, 0.05f, 7f);
            Apply(road, EnvironmentPalette.LampPole);

            // Sidewalk strips flanking the main street (the NPC loop
            // walks on these), light concrete against the asphalt.
            foreach (var z in new[] { -45.3f, -54.7f })
            {
                var walk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                walk.name = "Sidewalk";
                walk.transform.SetParent(parent, false);
                walk.transform.position = new Vector3(0f, 0.03f, z);
                walk.transform.localScale = new Vector3(116f, 0.06f, 2.4f);
                Apply(walk, EnvironmentPalette.Plaster);
            }

            // Station plaza pad under the crossing props (east end).
            var plaza = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plaza.name = "StationPlaza";
            plaza.transform.SetParent(parent, false);
            plaza.transform.position = new Vector3(50f, 0.02f, -50f);
            plaza.transform.localScale = new Vector3(24f, 0.04f, 20f);
            Apply(plaza, PavementMaterial(6f, 5f));

            // Connector path from the village's south edge to the street.
            var connector = GameObject.CreatePrimitive(PrimitiveType.Cube);
            connector.name = "CityConnector";
            connector.transform.SetParent(parent, false);
            connector.transform.position = new Vector3(0f, 0.03f, -27f);
            connector.transform.localScale = new Vector3(5f, 0.05f, 14f);
            Apply(connector, EnvironmentPalette.DirtPath);
        }

        /// <summary>
        /// Concrete paving material from the shared tile texture
        /// (2 m slabs, grout lines). One material per repeat scale —
        /// the slab and the plaza — built at runtime like every other
        /// palette material in this code-built scene.
        /// </summary>
        private static Material PavementMaterial(float repeatX, float repeatY)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Unlit/Color");
            var mat = new Material(shader) { name = "CityPavement" };
            var tex = Resources.Load<Texture2D>(
                "Models/Environment/City/pavement_tiles");
            if (tex != null)
            {
                mat.mainTexture = tex;
                mat.mainTextureScale = new Vector2(repeatX, repeatY);
            }
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.05f);
            return mat;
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
            BuildingOcclusion.Register(root, collider);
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
