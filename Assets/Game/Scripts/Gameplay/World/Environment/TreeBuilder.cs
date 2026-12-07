using UnityEngine;

namespace JpGame.World
{
    /// <summary>
    /// Low-poly trees: a trunk cylinder with a capsule collider (player can't
    /// walk through), and a canopy of two-three flattened spheres. Sakura
    /// variant swaps the canopy material to pink and rounds the canopy.
    /// </summary>
    public static class TreeBuilder
    {
        public static GameObject BuildTree(Transform parent, Vector3 position,
                                           bool sakura, System.Random rng)
        {
            var root = new GameObject(sakura ? "Sakura" : "Tree");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            var scale = 0.85f + (float)rng.NextDouble() * 0.5f;
            root.transform.localScale = Vector3.one * scale;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(root.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            trunk.transform.localScale = new Vector3(0.42f, 1.1f, 0.42f);
            Apply(trunk, EnvironmentPalette.Trunk);
            // Trunk keeps its cylinder collider — that's the tree's collider.

            var canopyMat = sakura ? EnvironmentPalette.Sakura
                : (rng.Next(2) == 0 ? EnvironmentPalette.Leaf : EnvironmentPalette.LeafDark);
            var blobs = sakura ? 3 : 2;
            for (var i = 0; i < blobs; i++)
            {
                var blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                blob.name = "Canopy";
                blob.transform.SetParent(root.transform, false);
                blob.transform.localPosition = new Vector3(
                    (float)(rng.NextDouble() - 0.5) * 0.9f,
                    2.6f + i * 0.55f,
                    (float)(rng.NextDouble() - 0.5) * 0.9f);
                var r = 1.25f - i * 0.28f;
                blob.transform.localScale = new Vector3(r * 2f, r * 1.5f, r * 2f);
                Apply(blob, canopyMat);
                Object.Destroy(blob.GetComponent<Collider>());
            }
            return root;
        }

        private static void Apply(GameObject go, Material material)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }
    }
}
