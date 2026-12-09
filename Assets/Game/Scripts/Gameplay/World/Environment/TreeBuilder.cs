using UnityEngine;
using FDSGAME.Gameplay;

namespace FDSGAME.World
{
    /// <summary>
    /// Trees: Kenney Nature Kit models (CC0, flat-coloured materials).
    /// The kit has no pink sakura, so sakura spots take its red-leaf
    /// fall tree as the coloured variant. A slim BoxCollider around
    /// the trunk replaces the old trunk cylinder collider, so the
    /// player still cannot walk through a tree.
    /// </summary>
    public static class TreeBuilder
    {
        private const float TreeHeight = 4.2f;

        public static GameObject BuildTree(Transform parent, Vector3 position,
                                           bool sakura, System.Random rng)
        {
            var root = new GameObject(sakura ? "Sakura" : "Tree");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

            var path = sakura
                ? ModelLibrary.SakuraTreeModel
                : ModelLibrary.TreeModels[rng.Next(ModelLibrary.TreeModels.Length)];
            var height = TreeHeight * (0.85f + (float)rng.NextDouble() * 0.45f);
            var model = ModelLibrary.InstantiateFitted(path, height, out var bounds);
            if (model == null) return root;
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = new Vector3(
                -bounds.center.x, -bounds.min.y, -bounds.center.z);

            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, height / 2f, 0f);
            collider.size = new Vector3(0.5f, height, 0.5f);
            return root;
        }
    }
}
