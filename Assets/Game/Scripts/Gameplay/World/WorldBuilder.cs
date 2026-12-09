using UnityEngine;
using FDSGAME.Core;

namespace FDSGAME.World
{
    /// <summary>
    /// Procedurally builds the V1 island at runtime so the whole world exists
    /// in code (no hand-authored scene assets needed for the scaffold):
    /// - one ground island and a main path strip (layout lives here)
    /// - three row zones laid out west / center / east (あ, か, さ)
    /// - two ZoneGates between them, and the Boss area at the far end (north)
    /// - the full village environment (houses, trees, rocks, fences, lamps,
    ///   dirt paths, signboards, torii) is built by EnvironmentBuilder
    /// Real art replaces the primitive meshes later; layout numbers live here.
    /// </summary>
    public class WorldBuilder : MonoBehaviour
    {
        public Material groundMaterial;
        public Material pathMaterial;
        public Material propMaterial;

        /// <summary>Zone centers, indexed by row. Boss area is separate.</summary>
        public static readonly Vector3[] ZoneCenters =
        {
            new Vector3(-35f, 0f, 0f),  // あ zone (start, west)
            new Vector3(0f, 0f, 0f),    // か zone (center village)
            new Vector3(35f, 0f, 0f),   // さ zone (east)
        };
        public static readonly Vector3 BossCenter = new Vector3(0f, 0f, 45f);
        public const float ZoneSize = 30f;

        public BossAreaTrigger BossTrigger { get; private set; }

        private Transform _root;

        /// <summary>
        /// Stage 1 of the world build: island root, ground and main path.
        /// The build is driven stage by stage from WorldBootstrap — there
        /// is deliberately no Awake auto-build: a build fired from inside
        /// AddComponent cannot be guarded or stage-logged by its caller,
        /// which is exactly how a device-only failure used to die silently
        /// and leave an empty skybox behind.
        /// </summary>
        public void BuildGround()
        {
            var root = new GameObject("Island");
            root.transform.SetParent(transform, false);
            _root = root.transform;
            MakeGround(_root);
            MakePath(_root);
        }

        /// <summary>Stage 2: the three row zones, their gates, the Boss area.</summary>
        public void BuildZones()
        {
            if (_root == null) _root = transform;
            for (var row = 0; row < ZoneCenters.Length; row++)
                MakeZone(_root, row);
            MakeBossArea(_root);
        }

        /// <summary>Stage 3: the village environment on top of the zones.</summary>
        public void BuildEnvironment()
        {
            if (_root == null) _root = transform;
            EnvironmentBuilder.Build(_root);
        }

        /// <summary>Stage 4: the modern city district on the island's
        /// south slab (00006R) — its own ground, buildings and props,
        /// laid out by CityBuilder.</summary>
        public void BuildCity()
        {
            if (_root == null) _root = transform;
            CityBuilder.Build(_root);
        }

        private void MakeGround(Transform parent)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(parent, false);
            ground.transform.position = new Vector3(0f, -0.5f, 10f);
            ground.transform.localScale = new Vector3(110f, 1f, 100f);
            Apply(ground, groundMaterial != null ? groundMaterial : EnvironmentPalette.Grass);
        }

        private void MakePath(Transform parent)
        {
            var path = GameObject.CreatePrimitive(PrimitiveType.Cube);
            path.name = "Path";
            path.transform.SetParent(parent, false);
            path.transform.position = new Vector3(0f, 0.02f, 0f);
            path.transform.localScale = new Vector3(100f, 0.05f, 4f);
            Apply(path, pathMaterial != null ? pathMaterial : EnvironmentPalette.DirtPath);
        }

        private void MakeZone(Transform parent, int row)
        {
            var zoneGo = new GameObject($"Zone_{KanaData.RowNames[row]}");
            zoneGo.transform.SetParent(parent, false);
            var zone = zoneGo.AddComponent<WorldZone>();
            zone.rowIndex = row;
            zone.bounds = new Bounds(
                ZoneCenters[row] + Vector3.up * 2f,
                new Vector3(ZoneSize, 10f, ZoneSize));

            if (row == 0) return; // start zone: no gate

            var gateGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gateGo.name = $"Gate_ToRow{row}";
            gateGo.transform.SetParent(parent, false);
            gateGo.transform.position = new Vector3(
                (ZoneCenters[row - 1].x + ZoneCenters[row].x) / 2f, 1.5f, 0f);
            gateGo.transform.localScale = new Vector3(1f, 3f, 4f);
            var gate = gateGo.AddComponent<ZoneGate>();
            gate.leadsToRow = row;
            gate.gateVisual = gateGo;
            Apply(gateGo, EnvironmentPalette.WoodDark);
        }

        private void MakeBossArea(Transform parent)
        {
            var bossGo = new GameObject("BossArea");
            bossGo.transform.SetParent(parent, false);
            var zone = bossGo.AddComponent<WorldZone>();
            zone.rowIndex = -1;
            zone.bounds = new Bounds(BossCenter + Vector3.up * 2f,
                new Vector3(24f, 10f, 24f));

            var trigger = bossGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = BossCenter + Vector3.up * 2f;
            trigger.size = new Vector3(24f, 10f, 24f);
            BossTrigger = bossGo.AddComponent<BossAreaTrigger>();
            BossTrigger.bossZone = zone;

            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "BossMarker";
            marker.transform.SetParent(parent, false);
            marker.transform.position = BossCenter + Vector3.up * 0.5f;
            marker.transform.localScale = new Vector3(4f, 0.5f, 4f);
            Apply(marker, propMaterial != null ? propMaterial : EnvironmentPalette.Rock);
        }

        private static void Apply(GameObject go, Material material)
        {
            if (material == null) return;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }
    }
}
