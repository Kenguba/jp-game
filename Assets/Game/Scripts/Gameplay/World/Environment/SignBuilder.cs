using System;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace FDSGAME.World
{
    /// <summary>
    /// Wooden signboards whose text doubles as learning content: zone signs
    /// show the row's kana and romaji, the village sign shows a greeting word.
    ///
    /// Renderer: uses TextMeshPro with a cached runtime dynamic SDF font built
    /// from Resources/Fonts/NotoSansJP (kept alive by TmpShaderPreprocess).
    /// All sign content stays centralized here; if the font or SDF shader is
    /// unavailable in a stripped build, labels fall back cleanly to TextMesh.
    /// </summary>
    public static class SignBuilder
    {
        private const string FontResourcePath = "Fonts/NotoSansJP";
        private const string TmpShaderName = "TextMeshPro/Mobile/Distance Field";
        private static readonly Color InkColor = new Color(0.16f, 0.10f, 0.05f);

        private static TMP_FontAsset _cachedFont;
        private static bool _fallbackLogged;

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

            MakeLabel(root.transform, mainText, new Vector3(0f, 1.72f, 0.09f), 0.42f, 64, true);
            if (!string.IsNullOrEmpty(subText))
                MakeLabel(root.transform, subText, new Vector3(0f, 1.28f, 0.09f), 0.20f, 40, false);
            return root;
        }

        /// <summary>
        /// Shared Japanese TMP dynamic SDF font cache (reusable by Monster labels later).
        /// </summary>
        internal static bool TryGetJapaneseFont(out TMP_FontAsset fontAsset)
        {
            if (_cachedFont != null)
            {
                fontAsset = _cachedFont;
                return true;
            }
            fontAsset = null;

            var sdfShader = Shader.Find(TmpShaderName);
            if (sdfShader == null) return false;

            var srcFont = Resources.Load<Font>(FontResourcePath);
            if (srcFont == null) return false;

            var created = TMP_FontAsset.CreateFontAsset(
                srcFont, 44, 4, GlyphRenderMode.SDFAA, 512, 512);
            if (created == null) return false;

            created.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            if (created.material != null) created.material.shader = sdfShader;
            _cachedFont = created;
            fontAsset = created;
            return true;
        }

        private static void MakeLabel(Transform parent, string text, Vector3 localPos,
                                      float characterSize, int fontSize, bool isMain)
        {
            var go = new GameObject("SignText");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            if (TryGetJapaneseFont(out var fontAsset))
            {
                // Keep inactive while assigning font/material so TMP.OnEnable
                // never dereferences a missing TMP_Settings.defaultFontAsset.
                go.SetActive(false);
                TextMeshPro tmp = null;
                try
                {
                    tmp = go.AddComponent<TextMeshPro>();
                    tmp.font = fontAsset;
                    if (fontAsset.material != null)
                        tmp.fontSharedMaterial = fontAsset.material;
                    tmp.text = text;
                    tmp.color = InkColor;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.textWrappingMode = TextWrappingModes.NoWrap;
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = isMain ? 1.8f : 1.0f;
                    tmp.fontSizeMax = isMain ? 4.2f : 2.0f;
                    tmp.rectTransform.sizeDelta = new Vector2(2.2f, isMain ? 0.50f : 0.30f);
                    go.SetActive(true);
                    return;
                }
                catch (Exception e)
                {
                    if (tmp != null) UnityEngine.Object.Destroy(tmp);
                    go.SetActive(true);
                    LogFallbackOnce($"TMP setup failed ({e.Message}); falling back to TextMesh.");
                }
            }
            else
            {
                LogFallbackOnce("Japanese TMP font or SDF shader unavailable; falling back to TextMesh.");
            }

            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = fontSize;
            mesh.characterSize = characterSize;
            mesh.alignment = TextAlignment.Center;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.color = InkColor;
        }

        private static void LogFallbackOnce(string reason)
        {
            if (_fallbackLogged) return;
            _fallbackLogged = true;
            Debug.LogWarning($"[SignBuilder] {reason}");
        }

        private static void Apply(GameObject go, Material material)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }
    }
}
