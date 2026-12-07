using UnityEngine;
using JpGame.Core;

namespace JpGame.World
{
    /// <summary>
    /// Procedurally builds the V1 island at runtime so the whole world exists
    /// in code (no hand-authored scene assets needed for the scaffold):
    /// - one ground island, a cross path, placeholder houses / trees / rocks
    /// - three row zones laid out west / center / east (あ, か, さ)
    /// - two ZoneGates between them, and the Boss area at the far end (north)
    /// Real art replaces these placeholders later; layout numbers live here.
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

        private void Awake()
        {
            Build();
        }

        public void Build()
        {
            var root = new GameObject("Island");
            root.transform.SetParent(transform, false);

            MakeGround(root.transform);
            MakePath(root.transform);
            for (var row = 0; row < ZoneCenters.Length; row++)
                MakeZone(root.transform, row);
            MakeBossArea(root.transform);
            ScatterProps(root.transform);
        }

        private void MakeGround(Transform parent)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(parent, false);
            ground.transform.position = new Vector3(0f, -0.5f, 10f);
            ground.transform.localScale = new Vector3(110f, 1f, 100f);
            Apply(ground, groundMaterial);
        }

        private void MakePath(Transform parent)
        {
            var path = GameObject.CreatePrimitive(PrimitiveType.Cube);
            path.name = "Path";
            path.transform.SetParent(parent, false);
            path.transform.position = new Vector3(0f, 0.02f, 0f);
            path.transform.localScale = new Vector3(100f, 0.05f, 4f);
            Apply(path, pathMaterial);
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
        }

        private void MakeBossArea(Transform parent)
        {
            var bossGo = new GameObject("BossArea");
            bossGo.transform.SetParent(parent, false);
            var zone = bossGo.AddComponent<WorldZone>();
            zone.rowIndex = -1;
            zone.bounds = new Bounds(BossCenter + Vector3.up * 2f,
                new Vector3(24f, 10f, 24f));

            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "BossMarker";
            marker.transform.SetParent(parent, false);
            marker.transform.position = BossCenter + Vector3.up * 0.5f;
            marker.transform.localScale = new Vector3(4f, 0.5f, 4f);
            Apply(marker, propMaterial);
        }

        private void ScatterProps(Transform parent)
        {
            var rng = new System.Random(20261207);
            string[] kinds = { "House", "Tree", "Rock" };
            for (var i = 0; i < 36; i++)
            {
                var kind = kinds[i % kinds.Length];
                var prop = GameObject.CreatePrimitive(
                    kind == "House" ? PrimitiveType.Cube :
                    kind == "Tree" ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
                prop.name = $"Prop_{kind}_{i}";
                prop.transform.SetParent(parent, false);
                prop.transform.position = new Vector3(
                    rng.Next(-52, 53), 0.8f, rng.Next(-38, 40));
                prop.transform.localScale = kind == "Rock"
                    ? Vector3.one * 1.2f
                    : new Vector3(1.5f, 2.5f, 1.5f);
                Apply(prop, propMaterial);
            }
        }

        private static void Apply(GameObject go, Material material)
        {
            if (material == null) return;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }
    }
}
