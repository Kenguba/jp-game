using UnityEngine;
using FDSGAME.Gameplay;

namespace FDSGAME.World
{
    /// <summary>
    /// Village houses: Kenney Suburban models (CC0) placed where the
    /// old primitive houses stood — same spots, rotations and variant
    /// rhythm from EnvironmentBuilder, so the village layout is
    /// unchanged. A BoxCollider fitted to the model's measured bounds
    /// replaces the old walls collider and keeps the player out.
    /// </summary>
    public static class HouseBuilder
    {
        private const float HouseHeight = 3.9f;

        public static GameObject BuildHouse(Transform parent, Vector3 position,
                                            float rotationY, int variant, System.Random rng)
        {
            var root = new GameObject($"House_v{variant}");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);

            var path = ModelLibrary.HouseModels[variant % ModelLibrary.HouseModels.Length];
            var height = HouseHeight * (0.92f + (float)rng.NextDouble() * 0.16f);
            var model = ModelLibrary.InstantiateFitted(path, height, out var bounds);
            if (model == null) return root;
            model.transform.SetParent(root.transform, false);
            // Model origins sit on the ground; centre the footprint on
            // the root so the collider and the visual agree.
            model.transform.localPosition = new Vector3(
                -bounds.center.x, -bounds.min.y, -bounds.center.z);

            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, bounds.size.y / 2f, 0f);
            collider.size = bounds.size;
            return root;
        }
    }
}
