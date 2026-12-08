using UnityEngine;
using UnityEngine.UI;

namespace JpGame.UI
{
    /// <summary>
    /// Real-time procedural animated backdrop for the v4 Login and Home front-end
    /// screens. Loads unified key art (UI/art-login-dusk-v4, UI/art-home-day-v4)
    /// and drives slow camera push/parallax, neon breathing glows, wet-road
    /// reflections, atmospheric rain streaks, sunlit sky rays, and pooled sakura
    /// petals with zero per-frame allocations (no MP4, no frame sequences).
    ///
    /// Call SetHomeBackdropEnabled(false) when a real-time 3D city scene replaces
    /// the 2D Home background in a future milestone.
    /// </summary>
    public class FrontEndBackdrop : MonoBehaviour
    {
        public enum BackdropMode { None, Login, Home }

        private const string LoginArtPath = "UI/art-login-dusk-v4";
        private const string LoginArtFallbackPath = "UI/art-login-dusk";
        private const string HomeArtPath = "UI/art-home-day-v4";
        private const string HomeArtFallbackPath = "UI/art-home-day";

        // Camera slow-push & parallax specs (matched 1:1 to approved v4 preview)
        private const float LoginBaseScale = 1.05f;
        private const float LoginPushAmplitude = 0.03f;
        private const float LoginPushSpeed = 0.32f;
        private const float LoginDriftX = 14f;
        private const float LoginDriftY = 5f;

        private const float HomeBaseScale = 1.05f;
        private const float HomePushAmplitude = 0.02f;
        private const float HomePushSpeed = 0.28f;
        private const float HomeDriftX = 12f;
        private const float HomeDriftY = 4f;
        private const float HomeBaseOffsetY = 8f;
        private const float ForegroundParallaxMultiplier = 1.45f;

        // Fixed effect pool counts (zero per-frame allocations)
        private const int RainCount = 42;
        private const int SakuraCount = 22;
        private const int SkyRayCount = 2;

        private struct NeonSpot
        {
            public Vector2 Anchor;
            public Vector2 Size;
            public Color Tint;
            public float Speed;
            public float Phase;
            public float MinAlpha;
            public float MaxAlpha;
        }

        private struct ReflectionBand
        {
            public Vector2 Anchor;
            public Vector2 Size;
            public Color Tint;
            public float Speed;
            public float Phase;
            public float DriftX;
        }

        private struct RainState
        {
            public RectTransform Rect;
            public Vector2 Pos;
            public float SpeedY;
            public float SpeedX;
        }

        private struct PetalState
        {
            public RectTransform Rect;
            public Vector2 Pos;
            public float FallSpeed;
            public float DriftSpeed;
            public float SwayFreq;
            public float SwayAmp;
            public float Phase;
            public float RotSpeed;
            public float Angle;
        }

        // Exact v4 neon positions mapped to normalized (x/1920, 1 - y/1080)
        private static readonly NeonSpot[] LoginNeons =
        {
            new NeonSpot { Anchor = new Vector2(260f / 1920f, 1f - 380f / 1080f), Size = new Vector2(360f, 360f), Tint = new Color(48f / 255f, 225f / 255f, 245f / 255f, 1f), Speed = 1.15f, Phase = 0.0f, MinAlpha = 0.09f, MaxAlpha = 0.20f },
            new NeonSpot { Anchor = new Vector2(1450f / 1920f, 1f - 380f / 1080f), Size = new Vector2(410f, 410f), Tint = new Color(62f / 255f, 220f / 255f, 255f / 255f, 1f), Speed = 1.05f, Phase = 1.6f, MinAlpha = 0.09f, MaxAlpha = 0.21f },
            new NeonSpot { Anchor = new Vector2(1710f / 1920f, 1f - 400f / 1080f), Size = new Vector2(310f, 310f), Tint = new Color(255f / 255f, 160f / 255f, 72f / 255f, 1f), Speed = 0.90f, Phase = 3.1f, MinAlpha = 0.08f, MaxAlpha = 0.19f },
            new NeonSpot { Anchor = new Vector2(210f / 1920f, 1f - 620f / 1080f), Size = new Vector2(290f, 290f), Tint = new Color(255f / 255f, 138f / 255f, 68f / 255f, 1f), Speed = 0.96f, Phase = 4.5f, MinAlpha = 0.08f, MaxAlpha = 0.18f },
        };

        private static readonly ReflectionBand[] LoginReflections =
        {
            new ReflectionBand { Anchor = new Vector2(380f / 1920f, 1f - 910f / 1080f), Size = new Vector2(310f, 54f), Tint = new Color(64f / 255f, 215f / 255f, 245f / 255f, 0.18f), Speed = 1.25f, Phase = 0.7f, DriftX = 12f },
            new ReflectionBand { Anchor = new Vector2(1520f / 1920f, 1f - 900f / 1080f), Size = new Vector2(340f, 58f), Tint = new Color(255f / 255f, 165f / 255f, 85f / 255f, 0.18f), Speed = 1.15f, Phase = 2.4f, DriftX = 14f },
        };

        private RectTransform _root;
        private GameObject _loginGroup;
        private GameObject _homeGroup;
        private RectTransform _loginArtRect;
        private RectTransform _loginFgLayer;
        private RectTransform _homeArtRect;
        private RectTransform _homeFgLayer;

        private Texture2D _homeArtTexture;

        private Image[] _neonImages;
        private RectTransform[] _reflectionRects;
        private Image[] _reflectionImages;
        private RainState[] _rainDrops;
        private RectTransform[] _skyRayRects;
        private Image[] _skyRayImages;
        private PetalState[] _petals;

        // Procedural runtime-owned assets (disposed in OnDestroy)
        private Texture2D _glowTex;
        private Sprite _glowSprite;
        private Texture2D _petalTex;
        private Sprite _petalSprite;
        private Texture2D _bandTex;
        private Sprite _bandSprite;
        private Texture2D _rainTex;
        private Sprite _rainSprite;

        private BackdropMode _mode = BackdropMode.None;
        private bool _homeBackdropEnabled = true;
        private bool _built;

        /// <summary>
        /// Exposes the loaded Home key art texture so StartScreen can reuse it
        /// directly for the avatar and target banner portrait crops without
        /// issuing duplicate Resources.Load calls.
        /// </summary>
        public Texture2D HomeArtTexture => _homeArtTexture;

        public void Initialize(Transform parent)
        {
            if (_built) return;
            _built = true;

            BuildProceduralSprites();

            var rootGo = new GameObject("FrontEndBackdrop");
            rootGo.transform.SetParent(parent, false);
            _root = rootGo.AddComponent<RectTransform>();
            Stretch(_root);
            rootGo.AddComponent<RectMask2D>();

            _loginGroup = BuildLoginLayer(_root);
            _homeGroup = BuildHomeLayer(_root);
            SetMode(BackdropMode.None);
        }

        public void SetMode(BackdropMode mode)
        {
            _mode = mode;
            if (!_built) return;

            var showRoot = mode != BackdropMode.None && (mode != BackdropMode.Home || _homeBackdropEnabled);
            _root.gameObject.SetActive(showRoot);
            if (_loginGroup != null) _loginGroup.SetActive(mode == BackdropMode.Login);
            if (_homeGroup != null) _homeGroup.SetActive(mode == BackdropMode.Home && _homeBackdropEnabled);
        }

        /// <summary>
        /// Toggles the 2D animated Home backdrop. Set to false when a real-time
        /// 3D city scene is mounted behind the Home Canvas.
        /// </summary>
        public void SetHomeBackdropEnabled(bool enabled)
        {
            _homeBackdropEnabled = enabled;
            if (_mode == BackdropMode.Home) SetMode(BackdropMode.Home);
        }

        private void Update()
        {
            if (!_built || _mode == BackdropMode.None) return;

            var t = Time.unscaledTime;
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (_mode == BackdropMode.Login)
                UpdateLoginAnimation(t, dt);
            else if (_mode == BackdropMode.Home && _homeBackdropEnabled)
                UpdateHomeAnimation(t, dt);
        }

        private void OnDestroy()
        {
            if (_glowSprite != null) Destroy(_glowSprite);
            if (_glowTex != null) Destroy(_glowTex);
            if (_petalSprite != null) Destroy(_petalSprite);
            if (_petalTex != null) Destroy(_petalTex);
            if (_bandSprite != null) Destroy(_bandSprite);
            if (_bandTex != null) Destroy(_bandTex);
            if (_rainSprite != null) Destroy(_rainSprite);
            if (_rainTex != null) Destroy(_rainTex);
        }

        // ---- layer builders ---------------------------------------------------

        private GameObject BuildLoginLayer(Transform parent)
        {
            var group = CreateFullContainer(parent, "LoginBackdrop");
            _loginArtRect = CreateKeyArt(group.transform, "LoginKeyArt",
                LoginArtPath, LoginArtFallbackPath,
                new Color(0.06f, 0.11f, 0.18f, 1f), out _);

            var fgGo = CreateFullContainer(group.transform, "LoginParallaxFx");
            _loginFgLayer = (RectTransform)fgGo.transform;

            _neonImages = new Image[LoginNeons.Length];
            for (var i = 0; i < LoginNeons.Length; i++)
            {
                var spec = LoginNeons[i];
                var img = CreateFxImage(_loginFgLayer, "NeonGlow_" + i, _glowSprite, spec.Tint);
                img.rectTransform.anchorMin = spec.Anchor;
                img.rectTransform.anchorMax = spec.Anchor;
                img.rectTransform.sizeDelta = spec.Size;
                _neonImages[i] = img;
            }

            _reflectionRects = new RectTransform[LoginReflections.Length];
            _reflectionImages = new Image[LoginReflections.Length];
            for (var i = 0; i < LoginReflections.Length; i++)
            {
                var spec = LoginReflections[i];
                var img = CreateFxImage(_loginFgLayer, "StreetReflect_" + i, _bandSprite, spec.Tint);
                img.rectTransform.anchorMin = spec.Anchor;
                img.rectTransform.anchorMax = spec.Anchor;
                img.rectTransform.sizeDelta = spec.Size;
                _reflectionRects[i] = img.rectTransform;
                _reflectionImages[i] = img;
            }

            // Subtle atmospheric rain streaks
            var rainContainer = CreateFullContainer(group.transform, "RainStreaks");
            _rainDrops = new RainState[RainCount];
            for (var i = 0; i < RainCount; i++)
            {
                var depth = (i % 4) / 3f;
                var len = Mathf.Lerp(24f, 46f, depth);
                var alpha = Mathf.Lerp(0.11f, 0.27f, depth);
                var img = CreateFxImage(rainContainer.transform, "Rain_" + i, _rainSprite,
                    new Color(185f / 255f, 225f / 255f, 248f / 255f, alpha));
                img.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(2f, len);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -9f);

                var x = -980f + ((i * 223) % 1960);
                var y = -560f + ((i * 157) % 1120);
                img.rectTransform.anchoredPosition = new Vector2(x, y);

                _rainDrops[i] = new RainState
                {
                    Rect = img.rectTransform,
                    Pos = new Vector2(x, y),
                    SpeedY = Mathf.Lerp(780f, 1280f, depth),
                    SpeedX = Mathf.Lerp(-95f, -155f, depth),
                };
            }

            return group;
        }

        private GameObject BuildHomeLayer(Transform parent)
        {
            var group = CreateFullContainer(parent, "HomeBackdrop");
            _homeArtRect = CreateKeyArt(group.transform, "HomeKeyArt",
                HomeArtPath, HomeArtFallbackPath,
                new Color(0.48f, 0.72f, 0.92f, 1f), out _homeArtTexture);

            var fgGo = CreateFullContainer(group.transform, "HomeParallaxFx");
            _homeFgLayer = (RectTransform)fgGo.transform;

            _skyRayRects = new RectTransform[SkyRayCount];
            _skyRayImages = new Image[SkyRayCount];
            for (var i = 0; i < SkyRayCount; i++)
            {
                var img = CreateFxImage(_homeFgLayer, "SkyRay_" + i, _glowSprite,
                    new Color(1.00f, 0.97f, 0.91f, 0.11f));
                img.rectTransform.anchorMin = new Vector2(0.36f + i * 0.22f, 0.82f - i * 0.04f);
                img.rectTransform.anchorMax = img.rectTransform.anchorMin;
                img.rectTransform.sizeDelta = new Vector2(680f, 360f);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -24f + i * 6f);
                _skyRayRects[i] = img.rectTransform;
                _skyRayImages[i] = img;
            }

            var petalContainer = CreateFullContainer(_homeFgLayer, "SakuraParticles");
            _petals = new PetalState[SakuraCount];
            for (var i = 0; i < SakuraCount; i++)
            {
                var depth = (i % 5) / 4f;
                var size = Mathf.Lerp(14f, 30f, depth);
                var alpha = Mathf.Lerp(0.55f, 0.88f, depth);
                var tint = Color.Lerp(
                    new Color(1.00f, 0.83f, 0.90f, alpha),
                    new Color(1.00f, 0.76f, 0.85f, alpha),
                    (i * 37 % 100) / 100f);

                var img = CreateFxImage(petalContainer.transform, "Petal_" + i, _petalSprite, tint);
                img.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(size, size * 0.56f);

                var x = -980f + ((i * 197) % 1960);
                var y = -560f + ((i * 131) % 1120);
                img.rectTransform.anchoredPosition = new Vector2(x, y);

                _petals[i] = new PetalState
                {
                    Rect = img.rectTransform,
                    Pos = new Vector2(x, y),
                    FallSpeed = Mathf.Lerp(46f, 88f, depth),
                    DriftSpeed = -Mathf.Lerp(32f, 70f, depth),
                    SwayFreq = 1.05f + (i % 4) * 0.32f,
                    SwayAmp = 14f + depth * 18f,
                    Phase = i * 0.73f,
                    RotSpeed = (i % 2 == 0 ? 1f : -1f) * Mathf.Lerp(26f, 64f, depth),
                    Angle = (i * 41f) % 360f,
                };
            }

            return group;
        }

        // ---- per-frame real-time animation ------------------------------------

        private void UpdateLoginAnimation(float t, float dt)
        {
            var push = LoginBaseScale + Mathf.Sin(t * LoginPushSpeed) * LoginPushAmplitude;
            var dx = Mathf.Sin(t * 0.22f) * LoginDriftX;
            var dy = Mathf.Cos(t * 0.18f) * LoginDriftY;

            _loginArtRect.localScale = new Vector3(push, push, 1f);
            _loginArtRect.anchoredPosition = new Vector2(dx, dy);

            _loginFgLayer.localScale = new Vector3(
                1f + (push - LoginBaseScale) * ForegroundParallaxMultiplier,
                1f + (push - LoginBaseScale) * ForegroundParallaxMultiplier, 1f);
            _loginFgLayer.anchoredPosition = new Vector2(
                dx * ForegroundParallaxMultiplier, dy * ForegroundParallaxMultiplier);

            for (var i = 0; i < LoginNeons.Length; i++)
            {
                var spec = LoginNeons[i];
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * spec.Speed + spec.Phase);
                var flicker = 0.94f + 0.06f * Mathf.Sin(t * (spec.Speed * 4.3f) + spec.Phase);
                var c = spec.Tint;
                c.a = Mathf.Lerp(spec.MinAlpha, spec.MaxAlpha, pulse) * flicker;
                _neonImages[i].color = c;
            }

            for (var i = 0; i < LoginReflections.Length; i++)
            {
                var spec = LoginReflections[i];
                var wave = Mathf.Sin(t * spec.Speed + spec.Phase);
                _reflectionRects[i].anchoredPosition = new Vector2(
                    wave * spec.DriftX,
                    Mathf.Cos(t * spec.Speed * 0.7f + spec.Phase) * 2.5f);
                var c = spec.Tint;
                c.a = spec.Tint.a * (0.65f + 0.35f * (0.5f + 0.5f * wave));
                _reflectionImages[i].color = c;
            }

            for (var i = 0; i < _rainDrops.Length; i++)
            {
                var r = _rainDrops[i];
                r.Pos.y -= r.SpeedY * dt;
                r.Pos.x += r.SpeedX * dt;

                if (r.Pos.y < -580f)
                {
                    r.Pos.y = 580f + (i % 5) * 18f;
                    r.Pos.x = -960f + ((i * 193 + Mathf.FloorToInt(t * 97f)) % 1980);
                }
                else if (r.Pos.x < -1000f)
                {
                    r.Pos.x += 2000f;
                }

                r.Rect.anchoredPosition = r.Pos;
                _rainDrops[i] = r;
            }
        }

        private void UpdateHomeAnimation(float t, float dt)
        {
            var push = HomeBaseScale + Mathf.Sin(t * HomePushSpeed) * HomePushAmplitude;
            var dx = Mathf.Sin(t * 0.20f) * HomeDriftX;
            var dy = HomeBaseOffsetY + Mathf.Cos(t * 0.16f) * HomeDriftY;

            _homeArtRect.localScale = new Vector3(push, push, 1f);
            _homeArtRect.anchoredPosition = new Vector2(dx, dy);

            _homeFgLayer.anchoredPosition = new Vector2(
                dx * ForegroundParallaxMultiplier, (dy - HomeBaseOffsetY) * ForegroundParallaxMultiplier);

            for (var i = 0; i < _skyRayRects.Length; i++)
            {
                var drift = Mathf.Sin(t * (0.24f + i * 0.06f) + i * 1.8f);
                _skyRayRects[i].anchoredPosition = new Vector2(drift * 48f, Mathf.Cos(t * 0.18f + i) * 10f);
                var c = _skyRayImages[i].color;
                c.a = 0.08f + 0.07f * (0.5f + 0.5f * drift);
                _skyRayImages[i].color = c;
            }

            for (var i = 0; i < _petals.Length; i++)
            {
                var p = _petals[i];
                p.Pos.y -= p.FallSpeed * dt;
                p.Pos.x += (p.DriftSpeed + Mathf.Sin(t * p.SwayFreq + p.Phase) * p.SwayAmp) * dt;
                p.Angle += p.RotSpeed * dt;

                if (p.Pos.y < -600f || p.Pos.x < -1040f)
                {
                    p.Pos.y = 590f + (i % 5) * 26f;
                    p.Pos.x = -760f + ((i * 211 + Mathf.FloorToInt(t * 37f)) % 1840);
                }

                p.Rect.anchoredPosition = p.Pos;
                p.Rect.localRotation = Quaternion.Euler(0f, 0f, p.Angle);
                _petals[i] = p;
            }
        }

        // ---- procedural texture helpers (0 extra disk assets) -----------------

        private void BuildProceduralSprites()
        {
            _glowTex = CreateRadialTexture(64, false);
            _glowSprite = Sprite.Create(_glowTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);

            _petalTex = CreateRadialTexture(32, true);
            _petalSprite = Sprite.Create(_petalTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);

            _bandTex = CreateSoftBandTexture(64, 16);
            _bandSprite = Sprite.Create(_bandTex, new Rect(0, 0, 64, 16), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);

            _rainTex = CreateRainStreakTexture(4, 32);
            _rainSprite = Sprite.Create(_rainTex, new Rect(0, 0, 4, 32), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
        }

        private static Texture2D CreateRadialTexture(int size, bool petalShape)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[size * size];
            var half = (size - 1) * 0.5f;

            for (var y = 0; y < size; y++)
            {
                var ny = (y - half) / half;
                for (var x = 0; x < size; x++)
                {
                    var nx = (x - half) / half;
                    float a;
                    if (petalShape)
                    {
                        var px = nx;
                        var py = ny * (1.25f - 0.25f * nx);
                        var d = Mathf.Sqrt(px * px + py * py);
                        a = Mathf.Clamp01((1f - d) * 3.2f);
                    }
                    else
                    {
                        var d = Mathf.Sqrt(nx * nx + ny * ny);
                        a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.1f);
                    }
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateSoftBandTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            {
                var vy = Mathf.Sin((y + 0.5f) / height * Mathf.PI);
                for (var x = 0; x < width; x++)
                {
                    var vx = Mathf.Sin((x + 0.5f) / width * Mathf.PI);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, vx * vy * vy);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateRainStreakTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            {
                var vy = Mathf.Sin((y + 0.5f) / height * Mathf.PI);
                for (var x = 0; x < width; x++)
                {
                    var vx = Mathf.Sin((x + 0.5f) / width * Mathf.PI);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, vx * vy);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static GameObject CreateFullContainer(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            Stretch(rect);
            return go;
        }

        private static RectTransform CreateKeyArt(Transform parent, string name,
            string primaryPath, string fallbackPath, Color fallbackColor, out Texture2D loadedTex)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var raw = go.AddComponent<RawImage>();
            raw.raycastTarget = false;

            loadedTex = Resources.Load<Texture2D>(primaryPath);
            if (loadedTex == null && !string.IsNullOrEmpty(fallbackPath))
                loadedTex = Resources.Load<Texture2D>(fallbackPath);

            if (loadedTex != null)
            {
                raw.texture = loadedTex;
                raw.color = Color.white;
                var fitter = go.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = (float)loadedTex.width / Mathf.Max(1, loadedTex.height);
            }
            else
            {
                raw.color = fallbackColor;
                Debug.LogWarning($"[FrontEndBackdrop] Key art not found at Resources/{primaryPath}; using fallback color.");
            }

            var rect = raw.rectTransform;
            Stretch(rect);
            return rect;
        }

        private static Image CreateFxImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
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
