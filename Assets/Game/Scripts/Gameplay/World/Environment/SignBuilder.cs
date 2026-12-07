using UnityEngine;

namespace JpGame.World
{
    /// <summary>
    /// Wooden signboards whose text doubles as learning content: zone signs
    /// show the row's kana and romaji, the village sign shows a greeting word.
    ///
    /// Renderer note: labels use legacy TextMesh — the same as monster kana
    /// labels — because TextMeshPro needs a bundled CJK SDF font asset to
    /// render Japanese at all, and no font asset exists in the project yet.
    /// All sign content is created here in one place, so swapping the label
    /// renderer when a Noto Sans JP TMP font lands is a one-file change.
    /// </summary>
    public static class SignBuilder
    {
        public static GameObject BuildSign(Transform parent, Vector3 position, float rotationY,
                                           string mainText, string subText)
        {
            var root = new GameObject($"Sign_{mainText}");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);

            for (var side = -1; side <= 1; side += 2)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "SignPost";
                post.transform.SetParent(root.transform, false);
                post.transform.localPosition = new Vector3(side * 0.85f, 0.8f, 0f);
                post.transform.localScale = new Vector3(0.16f, 1.6f, 0.16f);
                Apply(post, EnvironmentPalette.WoodDark);
            }

            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "SignBoard";
            board.transform.SetParent(root.transform, false);
            board.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            board.transform.localScale = new Vector3(2.4f, 1.1f, 0.12f);
            Apply(board, EnvironmentPalette.Wood);
            // Board keeps its box collider: signs are solid.

            MakeLabel(root.transform, mainText, new Vector3(0f, 1.72f, 0.09f), 0.42f, 64);
            if (!string.IsNullOrEmpty(subText))
                MakeLabel(root.transform, subText, new Vector3(0f, 1.28f, 0.09f), 0.20f, 40);
            return root;
        }

        private static void MakeLabel(Transform parent, string text, Vector3 localPos,
                                      float characterSize, int fontSize)
        {
            var go = new GameObject("SignText");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = fontSize;
            mesh.characterSize = characterSize;
            mesh.alignment = TextAlignment.Center;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.color = new Color(0.16f, 0.10f, 0.05f);
        }

        private static void Apply(GameObject go, Material material)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }
    }
}
