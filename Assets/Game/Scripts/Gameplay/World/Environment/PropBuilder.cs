using UnityEngine;
using FDSGAME.Gameplay;

namespace FDSGAME.World
{
    /// <summary>
    /// Village props: rocks, fences, stone lamps, dirt paths and the torii
    /// gate. Rocks are Kenney Nature Kit models (CC0); the rest are still
    /// primitives on shared palette materials. Solid props keep a
    /// collider, flat/trim pieces drop theirs.
    /// </summary>
    public static class PropBuilder
    {
        public static GameObject BuildRock(Transform parent, Vector3 position, System.Random rng)
        {
            var root = new GameObject("Rock");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

            var path = ModelLibrary.RockModels[rng.Next(ModelLibrary.RockModels.Length)];
            var height = 0.9f * (0.7f + (float)rng.NextDouble() * 1.0f);
            var model = ModelLibrary.InstantiateFitted(path, height, out var bounds);
            if (model == null) return root;
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = new Vector3(
                -bounds.center.x, -bounds.min.y + 0.05f, -bounds.center.z);

            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, bounds.size.y / 2f, 0f);
            collider.size = bounds.size;
            return root;
        }

        /// <summary>A fence run along +X from position, length metres.</summary>
        public static GameObject BuildFence(Transform parent, Vector3 position, float length, float rotationY)
        {
            var root = new GameObject("Fence");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);

            var posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.6f) + 1);
            for (var i = 0; i < posts; i++)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "FencePost";
                post.transform.SetParent(root.transform, false);
                post.transform.localPosition = new Vector3(-length / 2f + i * 1.6f, 0.5f, 0f);
                post.transform.localScale = new Vector3(0.14f, 1.0f, 0.14f);
                Apply(post, EnvironmentPalette.WoodDark);
            }
            for (var h = 0; h < 2; h++)
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = "FenceRail";
                rail.transform.SetParent(root.transform, false);
                rail.transform.localPosition = new Vector3(0f, 0.35f + h * 0.35f, 0f);
                rail.transform.localScale = new Vector3(length, 0.09f, 0.07f);
                Apply(rail, EnvironmentPalette.Wood);
                Object.Destroy(rail.GetComponent<Collider>());
            }
            return root;
        }

        /// <summary>Stone lantern （石灯笼）: base, pole, glowing head, cap.</summary>
        public static GameObject BuildLamp(Transform parent, Vector3 position)
        {
            var root = new GameObject("Lamp");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            AddPart(root, "LampBase", new Vector3(0f, 0.15f, 0f), new Vector3(0.7f, 0.3f, 0.7f),
                EnvironmentPalette.Rock, keepCollider: true);
            AddPart(root, "LampPole", new Vector3(0f, 0.85f, 0f), new Vector3(0.28f, 1.1f, 0.28f),
                EnvironmentPalette.Rock, keepCollider: false);
            AddPart(root, "LampHead", new Vector3(0f, 1.65f, 0f), new Vector3(0.62f, 0.5f, 0.62f),
                EnvironmentPalette.LampGlow, keepCollider: false);
            AddPart(root, "LampCap", new Vector3(0f, 2.0f, 0f), new Vector3(0.85f, 0.18f, 0.85f),
                EnvironmentPalette.Rock, keepCollider: false);
            return root;
        }

        /// <summary>Flat dirt path strip between two points (same height).</summary>
        public static GameObject BuildPath(Transform parent, Vector3 from, Vector3 to, float width)
        {
            var mid = (from + to) / 2f;
            var length = Vector3.Distance(from, to);
            var path = GameObject.CreatePrimitive(PrimitiveType.Cube);
            path.name = "DirtPath";
            path.transform.SetParent(parent, false);
            path.transform.position = new Vector3(mid.x, 0.04f, mid.z);
            path.transform.localScale = new Vector3(length, 0.05f, width);
            path.transform.rotation = Quaternion.Euler(
                0f, Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg - 90f, 0f);
            Apply(path, EnvironmentPalette.DirtPath);
            Object.Destroy(path.GetComponent<Collider>());
            return path;
        }

        /// <summary>Torii-style gate marking the Boss area entrance.</summary>
        public static GameObject BuildTorii(Transform parent, Vector3 position, float rotationY)
        {
            var root = new GameObject("Torii");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);

            for (var side = -1; side <= 1; side += 2)
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = "ToriiPillar";
                pillar.transform.SetParent(root.transform, false);
                pillar.transform.localPosition = new Vector3(side * 2.1f, 2.2f, 0f);
                pillar.transform.localScale = new Vector3(0.42f, 2.2f, 0.42f);
                Apply(pillar, EnvironmentPalette.Torii);
            }
            AddPart(root, "ToriiTop", new Vector3(0f, 4.7f, 0f), new Vector3(6.4f, 0.42f, 0.55f),
                EnvironmentPalette.Torii, keepCollider: false);
            AddPart(root, "ToriiSecond", new Vector3(0f, 3.9f, 0f), new Vector3(5.2f, 0.30f, 0.42f),
                EnvironmentPalette.Torii, keepCollider: false);
            AddPart(root, "ToriiCenter", new Vector3(0f, 4.3f, 0f), new Vector3(0.34f, 1.1f, 0.34f),
                EnvironmentPalette.Torii, keepCollider: false);
            return root;
        }

        private static void AddPart(GameObject root, string name, Vector3 localPos,
                                    Vector3 scale, Material material, bool keepCollider)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = scale;
            Apply(part, material);
            if (!keepCollider) Object.Destroy(part.GetComponent<Collider>());
        }

        private static void Apply(GameObject go, Material material)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }
    }
}
