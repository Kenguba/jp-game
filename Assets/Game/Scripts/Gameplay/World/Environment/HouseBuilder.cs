using UnityEngine;

namespace JpGame.World
{
    /// <summary>
    /// Japanese village houses from primitives: plaster/wood walls, a pitched
    /// roof made of two sloped panels, a door and a lit window. Variants come
    /// from parameters (size, roof material, rotation) — not subclasses.
    /// One BoxCollider on the walls keeps the player out.
    /// </summary>
    public static class HouseBuilder
    {
        public static GameObject BuildHouse(Transform parent, Vector3 position,
                                            float rotationY, int variant, System.Random rng)
        {
            var root = new GameObject($"House_v{variant}");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);

            var width = 4.2f + (float)rng.NextDouble() * 1.4f;
            var depth = 3.6f + (float)rng.NextDouble() * 1.2f;
            var wallH = 2.6f;

            // Walls (+ the house collider)
            var walls = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walls.name = "Walls";
            walls.transform.SetParent(root.transform, false);
            walls.transform.localPosition = new Vector3(0f, wallH / 2f, 0f);
            walls.transform.localScale = new Vector3(width, wallH, depth);
            Apply(walls, variant % 2 == 0 ? EnvironmentPalette.Plaster : EnvironmentPalette.Wood);
            var collider = walls.GetComponent<BoxCollider>();
            if (collider == null) collider = walls.AddComponent<BoxCollider>();

            // Wooden base trim
            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "BaseTrim";
            trim.transform.SetParent(root.transform, false);
            trim.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            trim.transform.localScale = new Vector3(width + 0.25f, 0.5f, depth + 0.25f);
            Apply(trim, EnvironmentPalette.WoodDark);
            Object.Destroy(trim.GetComponent<Collider>());

            // Pitched roof: two sloped panels meeting at the ridge.
            var roofMat = variant % 3 == 0 ? EnvironmentPalette.RoofRed
                        : variant % 3 == 1 ? EnvironmentPalette.RoofGrey
                        : EnvironmentPalette.RoofBlue;
            var panelLen = Mathf.Sqrt((width / 2f + 0.5f) * (width / 2f + 0.5f) + 1.3f * 1.3f);
            for (var side = -1; side <= 1; side += 2)
            {
                var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.name = side < 0 ? "Roof_L" : "Roof_R";
                panel.transform.SetParent(root.transform, false);
                panel.transform.localPosition = new Vector3(
                    side * (width / 4f + 0.12f), wallH + 0.62f, 0f);
                panel.transform.localScale = new Vector3(panelLen, 0.14f, depth + 0.9f);
                panel.transform.localRotation = Quaternion.Euler(0f, 0f, side * -38f);
                Apply(panel, roofMat);
                Object.Destroy(panel.GetComponent<Collider>());
            }
            // Ridge beam
            var ridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ridge.name = "Ridge";
            ridge.transform.SetParent(root.transform, false);
            ridge.transform.localPosition = new Vector3(0f, wallH + 1.32f, 0f);
            ridge.transform.localScale = new Vector3(0.28f, 0.22f, depth + 0.95f);
            Apply(ridge, EnvironmentPalette.WoodDark);
            Object.Destroy(ridge.GetComponent<Collider>());

            // Door (front, +Z face) and a warm window beside it
            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "Door";
            door.transform.SetParent(root.transform, false);
            door.transform.localPosition = new Vector3(-width * 0.22f, 0.85f, depth / 2f + 0.03f);
            door.transform.localScale = new Vector3(0.9f, 1.7f, 0.08f);
            Apply(door, EnvironmentPalette.WoodDark);
            Object.Destroy(door.GetComponent<Collider>());

            var window = GameObject.CreatePrimitive(PrimitiveType.Cube);
            window.name = "Window";
            window.transform.SetParent(root.transform, false);
            window.transform.localPosition = new Vector3(width * 0.24f, 1.5f, depth / 2f + 0.03f);
            window.transform.localScale = new Vector3(1.0f, 0.8f, 0.08f);
            Apply(window, EnvironmentPalette.LampGlow);
            Object.Destroy(window.GetComponent<Collider>());

            return root;
        }

        private static void Apply(GameObject go, Material material)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }
    }
}
