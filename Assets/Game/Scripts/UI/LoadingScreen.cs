using UnityEngine;
using UnityEngine.UI;

namespace FDSGAME.UI
{
    /// <summary>
    /// Loading screen shown by the Boot scene while catalogs preload, the
    /// projectile pool warms up, and the world scene loads async. Renders a
    /// procedural chamfered neon sci-fi progress bar aligned with StartScreen's
    /// visual language (zero external disk assets) behind the unchanged
    /// Show/SetProgress/Hide API.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        // ---- single-point visual & spacing specs (1920x1080 reference) --------

        private static readonly Vector2 RefResolution = new Vector2(1920f, 1080f);
        private static readonly string[] PreferredOsFonts =
        {
            "Noto Sans CJK SC",
            "Noto Sans SC",
            "Droid Sans Fallback",
            "PingFang SC",
            "Microsoft YaHei",
            "WenQuanYi Micro Hei",
            "Roboto",
            "Arial",
        };

        // Spacing tokens per README universal spacing rules
        private const float Space8 = 8f;
        private const float Space12 = 12f;
        private const float Space16 = 16f;
        private const float Space24 = 24f;
        private const float Space32 = 32f;

        private const float BarWidth = 760f;
        private const float BarHeight = 32f;
        private const int BarChamfer = 10;
        private const float BarInnerPad = 4f;
        private const float GlowWidth = 824f;
        private const float GlowHeight = 84f;

        private static readonly Color BgColor = new Color(10f / 255f, 16f / 255f, 26f / 255f, 1f);
        private static readonly Color FrameFillDark = new Color(10f / 255f, 20f / 255f, 34f / 255f, 0.96f);
        private static readonly Color FrameFillTop = new Color(18f / 255f, 34f / 255f, 54f / 255f, 0.96f);
        private static readonly Color NeonCyan = new Color(56f / 255f, 226f / 255f, 255f / 255f, 1f);
        private static readonly Color NeonBlue = new Color(24f / 255f, 152f / 255f, 238f / 255f, 1f);
        private static readonly Color GoldHighlight = new Color(244f / 255f, 226f / 255f, 174f / 255f, 1f);
        private static readonly Color TextIce = new Color(234f / 255f, 244f / 255f, 252f / 255f, 0.96f);
        private static readonly Color TextMuted = new Color(156f / 255f, 186f / 255f, 208f / 255f, 0.92f);

        private Canvas _canvas;
        private Image _barFill;
        private Text _percentText;
        private Text _stepText;
        private Font _uiFont;

        // Runtime-owned procedural assets (disposed in OnDestroy)
        private Texture2D _frameTex;
        private Sprite _frameSprite;
        private Texture2D _fillTex;
        private Sprite _fillSprite;
        private Texture2D _glowTex;
        private Sprite _glowSprite;
        private Texture2D _ruleTex;
        private Sprite _ruleSprite;

        private void OnDestroy()
        {
            if (_frameSprite != null) Destroy(_frameSprite);
            if (_frameTex != null) Destroy(_frameTex);
            if (_fillSprite != null) Destroy(_fillSprite);
            if (_fillTex != null) Destroy(_fillTex);
            if (_glowSprite != null) Destroy(_glowSprite);
            if (_glowTex != null) Destroy(_glowTex);
            if (_ruleSprite != null) Destroy(_ruleSprite);
            if (_ruleTex != null) Destroy(_ruleTex);
        }

        private void EnsureBuilt()
        {
            if (_canvas != null) return;

            _uiFont = ResolveFont();
            BuildSprites();

            var canvasGo = new GameObject("LoadingCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = RefResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var bg = MakeImage(canvasGo.transform, "Background", BgColor);
            Stretch(bg.rectTransform);

            // Subtle ambient radial halo behind the center lockup
            var halo = MakeSpriteImage(canvasGo.transform, "AmbientHalo", _glowSprite,
                new Color(NeonCyan.r, NeonCyan.g, NeonCyan.b, 0.14f));
            halo.rectTransform.anchoredPosition = new Vector2(0f, Space12);
            halo.rectTransform.sizeDelta = new Vector2(960f, 340f);

            var title = MakeText(canvasGo.transform, "Title", "JP GAME", 68, FontStyle.Bold, GoldHighlight);
            title.rectTransform.anchoredPosition = new Vector2(0f, BarHeight * 0.5f + Space32 + Space32 + Space16);
            AddShadow(title.gameObject, 2f, -3f, 0.85f);

            var rule = MakeSpriteImage(canvasGo.transform, "TitleRule", _ruleSprite, Color.white);
            rule.rectTransform.anchoredPosition = new Vector2(0f, BarHeight * 0.5f + Space32 + Space8);
            rule.rectTransform.sizeDelta = new Vector2(280f, 2f);

            // Soft neon under-glow behind the chamfered progress bar
            var barGlow = MakeSpriteImage(canvasGo.transform, "BarGlow", _glowSprite,
                new Color(NeonCyan.r, NeonCyan.g, NeonCyan.b, 0.24f));
            barGlow.rectTransform.anchoredPosition = Vector2.zero;
            barGlow.rectTransform.sizeDelta = new Vector2(GlowWidth, GlowHeight);

            // Chamfered neon-bordered sci-fi track
            var barBg = MakeSpriteImage(canvasGo.transform, "BarBackground", _frameSprite, Color.white);
            barBg.rectTransform.anchoredPosition = Vector2.zero;
            barBg.rectTransform.sizeDelta = new Vector2(BarWidth, BarHeight);

            // Tech gradient fill nested cleanly inside the chamfered frame
            _barFill = MakeSpriteImage(canvasGo.transform, "BarFill", _fillSprite, Color.white);
            _barFill.type = Image.Type.Filled;
            _barFill.fillMethod = Image.FillMethod.Horizontal;
            _barFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _barFill.rectTransform.anchoredPosition = Vector2.zero;
            _barFill.rectTransform.sizeDelta = new Vector2(BarWidth - BarInnerPad * 2f, BarHeight - BarInnerPad * 2f);
            _barFill.fillAmount = 0f;

            _stepText = MakeText(canvasGo.transform, "Step", "加载中…", 28, FontStyle.Normal, TextIce);
            _stepText.rectTransform.anchoredPosition = new Vector2(0f, -(BarHeight * 0.5f + Space24 + Space12));
            AddShadow(_stepText.gameObject, 1f, -2f, 0.80f);

            _percentText = MakeText(canvasGo.transform, "Percent", "0%", 26, FontStyle.Bold, NeonCyan);
            _percentText.rectTransform.anchoredPosition = new Vector2(0f, -(BarHeight * 0.5f + Space24 + Space32 + Space24));
            AddShadow(_percentText.gameObject, 1f, -2f, 0.80f);
        }

        public void Show()
        {
            EnsureBuilt();
            _canvas.gameObject.SetActive(true);
            SetProgress(0f, "加载中…");
        }

        public void Hide()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        public void SetProgress(float progress, string step = null)
        {
            EnsureBuilt();
            var clamped = Mathf.Clamp01(progress);
            if (_barFill != null) _barFill.fillAmount = clamped;
            if (_percentText != null)
                _percentText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
            if (step != null && _stepText != null) _stepText.text = step;
        }

        // ---- procedural sci-fi texture builders (0 extra disk assets) ---------

        private void BuildSprites()
        {
            _frameTex = CreateChamferFrameTexture((int)BarWidth, (int)BarHeight, BarChamfer);
            _frameSprite = ToSprite(_frameTex);

            var fillW = (int)(BarWidth - BarInnerPad * 2f);
            var fillH = (int)(BarHeight - BarInnerPad * 2f);
            _fillTex = CreateTechFillTexture(fillW, fillH, Mathf.Max(4, BarChamfer - 3));
            _fillSprite = ToSprite(_fillTex);

            _glowTex = CreateRadialGlowTexture(64);
            _glowSprite = ToSprite(_glowTex);

            _ruleTex = CreateAccentRuleTexture(128);
            _ruleSprite = ToSprite(_ruleTex);
        }

        private static Texture2D CreateChamferFrameTexture(int width, int height, int chamfer)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color[width * height];

            for (var y = 0; y < height; y++)
            {
                var v = (float)y / Mathf.Max(1, height - 1);
                var fillBase = Color.Lerp(FrameFillDark, FrameFillTop, v);
                for (var x = 0; x < width; x++)
                {
                    var d = ChamferSdf(x + 0.5f, y + 0.5f, width, height, chamfer);
                    if (d > 1.2f)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    var aa = Mathf.Clamp01(1f - d);
                    var col = fillBase;

                    // Crisp 2px electric cyan neon border + subtle inner sheen
                    if (d > -2.1f)
                    {
                        var borderT = Mathf.Clamp01((d + 2.1f) / 2.1f);
                        var rim = Color.Lerp(NeonBlue, NeonCyan, 0.55f + 0.45f * v);
                        col = Color.Lerp(col, rim, borderT);
                    }
                    else if (d > -4.0f)
                    {
                        col = Color.Lerp(col, NeonCyan, 0.14f);
                    }

                    // Gold corner micro-ticks at left & right chamfers
                    var nearLeftTick = x >= chamfer + 2 && x <= chamfer + 14 && (y == 2 || y == height - 3);
                    var nearRightTick = x >= width - chamfer - 15 && x <= width - chamfer - 3 && (y == 2 || y == height - 3);
                    if (nearLeftTick || nearRightTick)
                        col = Color.Lerp(col, GoldHighlight, 0.72f);

                    col.a *= aa;
                    pixels[y * width + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateTechFillTexture(int width, int height, int chamfer)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color[width * height];

            for (var y = 0; y < height; y++)
            {
                var v = (float)y / Mathf.Max(1, height - 1);
                // Top specular band + deep cyan-blue body
                var vertBoost = Mathf.Exp(-Mathf.Pow((v - 0.78f) * 3.4f, 2f)) * 0.28f;
                for (var x = 0; x < width; x++)
                {
                    var d = ChamferSdf(x + 0.5f, y + 0.5f, width, height, chamfer);
                    if (d > 1.0f)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    var u = (float)x / Mathf.Max(1, width - 1);
                    var col = Color.Lerp(NeonBlue, NeonCyan, Mathf.SmoothStep(0f, 1f, u));
                    // Subtle diagonal tech chevrons
                    var stripe = ((x - y) % 28 + 28) % 28;
                    if (stripe < 6)
                        col = Color.Lerp(col, Color.white, 0.12f);

                    // Warm gold-white energy edge near the leading right tip
                    if (u > 0.90f)
                        col = Color.Lerp(col, GoldHighlight, (u - 0.90f) / 0.10f * 0.55f);

                    col = Color.Lerp(col, Color.white, vertBoost);
                    col.a = Mathf.Clamp01(1f - d);
                    pixels[y * width + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static float ChamferSdf(float px, float py, float w, float h, float c)
        {
            var dx = Mathf.Abs(px - w * 0.5f) - (w * 0.5f);
            var dy = Mathf.Abs(py - h * 0.5f) - (h * 0.5f);
            var box = Mathf.Max(dx, dy);
            var diag = (Mathf.Abs(px - w * 0.5f) + Mathf.Abs(py - h * 0.5f) - (w * 0.5f + h * 0.5f - c)) * 0.70710678f;
            return Mathf.Max(box, diag);
        }

        private static Texture2D CreateRadialGlowTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color[size * size];
            var half = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                var dy = (y - half) / half;
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - half) / half;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateAccentRuleTexture(int width)
        {
            var tex = new Texture2D(width, 2, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color[width * 2];
            for (var x = 0; x < width; x++)
            {
                var u = (float)x / Mathf.Max(1, width - 1);
                var env = Mathf.Sin(u * Mathf.PI);
                var col = Color.Lerp(NeonCyan, GoldHighlight, env * 0.65f);
                col.a = env * 0.85f;
                pixels[x] = col;
                pixels[width + x] = col;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Sprite ToSprite(Texture2D tex) =>
            Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);

        // ---- UI helpers -------------------------------------------------------

        private static Font ResolveFont()
        {
            var osFont = Font.CreateDynamicFontFromOSFont(PreferredOsFonts, 32);
            return osFont != null ? osFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            return image;
        }

        private static Image MakeSpriteImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var image = MakeImage(parent, name, color);
            image.sprite = sprite;
            return image;
        }

        private Text MakeText(Transform parent, string name, string text, int size, FontStyle style, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.font = _uiFont;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(960f, 90f);
            return label;
        }

        private static void AddShadow(GameObject go, float x, float y, float alpha)
        {
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(x, y);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
