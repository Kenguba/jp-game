using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FDSGAME.World
{
    /// <summary>
    /// The island's shared material palette. Every environment object uses
    /// one of these cached materials — never a per-object material — so draw
    /// calls stay sane on mobile. The same colours exist as .mat assets
    /// under Assets/Game/Art/Materials for editor-side work; this class is
    /// the runtime source (code-built scenes can't reference assets that
    /// were never assigned in an editor).
    /// </summary>
    public static class EnvironmentPalette
    {
        private static readonly Dictionary<string, Material> Cache =
            new Dictionary<string, Material>();

        private static Shader ResolveShader()
        {
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                var urp = Shader.Find("Universal Render Pipeline/Lit");
                if (urp != null) return urp;
            }
            return Shader.Find("Standard")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Unlit/Color");
        }

        private static Material Get(string name, Color color, Color emission = default)
        {
            if (Cache.TryGetValue(name, out var mat) && mat != null) return mat;

            var shader = ResolveShader();
            if (shader == null)
                throw new InvalidOperationException(
                    "EnvironmentPalette: no usable shader found in this build.");
            mat = new Material(shader) { name = name };
            // URP Lit uses _BaseColor; Standard uses _Color. Set both.
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (emission != default)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            }
            Cache[name] = mat;
            return mat;
        }

        public static Material Grass    => Get("Grass",    new Color(0.36f, 0.58f, 0.28f));
        public static Material Plaster  => Get("Plaster",  new Color(0.93f, 0.90f, 0.84f));
        public static Material Wood     => Get("Wood",     new Color(0.55f, 0.38f, 0.24f));
        public static Material WoodDark => Get("WoodDark", new Color(0.36f, 0.24f, 0.15f));
        public static Material RoofRed  => Get("RoofRed",  new Color(0.62f, 0.25f, 0.18f));
        public static Material RoofGrey => Get("RoofGrey", new Color(0.32f, 0.34f, 0.38f));
        public static Material RoofBlue => Get("RoofBlue", new Color(0.25f, 0.36f, 0.48f));
        public static Material Leaf     => Get("Leaf",     new Color(0.30f, 0.55f, 0.28f));
        public static Material LeafDark => Get("LeafDark", new Color(0.20f, 0.42f, 0.22f));
        public static Material Sakura   => Get("Sakura",   new Color(0.98f, 0.72f, 0.80f));
        public static Material Trunk    => Get("Trunk",    new Color(0.42f, 0.29f, 0.18f));
        public static Material Rock     => Get("Rock",     new Color(0.52f, 0.52f, 0.55f));
        public static Material DirtPath => Get("DirtPath", new Color(0.66f, 0.55f, 0.40f));
        public static Material Torii    => Get("Torii",    new Color(0.78f, 0.16f, 0.10f));
        public static Material LampPole => Get("LampPole", new Color(0.20f, 0.20f, 0.22f));
        public static Material LampGlow => Get("LampGlow",
            new Color(1.00f, 0.85f, 0.55f), new Color(1.00f, 0.75f, 0.35f) * 1.6f);
    }
}
