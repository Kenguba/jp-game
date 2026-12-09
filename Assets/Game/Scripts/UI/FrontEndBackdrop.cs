using UnityEngine;
using UnityEngine.UI;

namespace FDSGAME.UI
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

        // Camera slow-push & parallax specs (21:9 full-body framing safe across 16:9..21:9)
        private const float LoginBaseScale = 1.02f;
        private const float LoginPushAmplitude = 0.015f;
        private const float LoginPushSpeed = 0.32f;
        private const float LoginDriftX = 12f;
        private const float LoginDriftY = 3f;

        private const float HomeBaseScale = 1.02f;
        private const float HomePushAmplitude = 0.015f;
        private const float HomePushSpeed = 0.28f;
        private const float HomeDriftX = 10f;
        private const float HomeDriftY = 3f;
        private const float HomeBaseOffsetY = 0f;
        private const float ForegroundParallaxMultiplier = 1.45f;

        // Fixed effect pool counts (zero per-frame allocations)
        private const int RainCount = 42;
        private const int BokehCount = 14;
        private const int MistCount = 2;
        private const int ShaftCount = 2;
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

        private struct BokehState
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Pos;
            public float SpeedY;
            public float SwayAmp;
            public float SwayFreq;
            public float Phase;
            public Color BaseTint;
            public float MinAlpha;
            public float MaxAlpha;
        }

        private struct MistState
        {
            public RectTransform Rect;
            public Image Image;
            public float BaseX;
            public float BaseY;
            public float DriftAmp;
            public float Speed;
            public float Phase;
            public float BaseAlpha;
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
        private RectTransform[] _shaftRects;
        private Image[] _shaftImages;
        private MistState[] _streetMists;
        private BokehState[] _bokehMotes;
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
        private Texture2D _vignetteTex;
        private Sprite _vignetteSprite;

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
            if (_vignetteSprite != null) Destroy(_vignetteSprite);
            if (_vignetteTex != null) Destroy(_vignetteTex);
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

            // Diagonal upper-center volumetric light shafts (Wild Rift login depth)
            var shaftContainer = CreateFullContainer(group.transform, "VolumetricShafts");
            _shaftRects = new RectTransform[ShaftCount];
            _shaftImages = new Image[ShaftCount];
            for (var i = 0; i < ShaftCount; i++)
            {
                var isCyan = i == 0;
                var img = CreateFxImage(shaftContainer.transform, "LoginShaft_" + i, _bandSprite,
                    isCyan
                        ? new Color(80f / 255f, 215f / 255f, 255f / 255f, 0.065f)
                        : new Color(255f / 255f, 198f / 255f, 130f / 255f, 0.055f));
                img.rectTransform.anchorMin = new Vector2(isCyan ? 0.38f : 0.62f, 0.78f);
                img.rectTransform.anchorMax = img.rectTransform.anchorMin;
                img.rectTransform.sizeDelta = new Vector2(1180f, 340f);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, isCyan ? -28f : 24f);
                _shaftRects[i] = img.rectTransform;
                _shaftImages[i] = img;
            }

            // Slow-drifting low street-level mist bands near bottom 18%
            var mistContainer = CreateFullContainer(group.transform, "StreetMist");
            _streetMists = new MistState[MistCount];
            for (var i = 0; i < MistCount; i++)
            {
                var baseX = i == 0 ? -340f : 320f;
                var baseY = i == 0 ? -345f : -372f;
                var baseA = i == 0 ? 0.095f : 0.080f;
                var img = CreateFxImage(mistContainer.transform, "StreetMist_" + i, _bandSprite,
                    new Color(145f / 255f, 195f / 255f, 230f / 255f, baseA));
                img.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(1160f, 240f);
                img.rectTransform.anchoredPosition = new Vector2(baseX, baseY);
                _streetMists[i] = new MistState
                {
                    Rect = img.rectTransform,
                    Image = img,
                    BaseX = baseX,
                    BaseY = baseY,
                    DriftAmp = 65f + i * 20f,
                    Speed = 0.22f + i * 0.07f,
                    Phase = i * 2.1f,
                    BaseAlpha = baseA,
                };
            }

            // Pooled floating neon bokeh motes
            var bokehContainer = CreateFullContainer(group.transform, "NeonBokeh");
            _bokehMotes = new BokehState[BokehCount];
            for (var i = 0; i < BokehCount; i++)
            {
                var isWarm = (i % 3) == 1;
                var sz = 8f + (i % 5) * 3f;
                var tint = isWarm
                    ? new Color(1.00f, 0.68f, 0.34f, 1f)
                    : new Color(0.32f, 0.88f, 1.00f, 1f);
                var minA = 0.08f + (i % 3) * 0.03f;
                var maxA = minA + 0.16f;
                var img = CreateFxImage(bokehContainer.transform, "Bokeh_" + i, _glowSprite,
                    new Color(tint.r, tint.g, tint.b, minA));
                img.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(sz, sz);

                var x = -880f + ((i * 271) % 1760);
                var y = -480f + ((i * 193) % 960);
                img.rectTransform.anchoredPosition = new Vector2(x, y);

                _bokehMotes[i] = new BokehState
                {
                    Rect = img.rectTransform,
                    Image = img,
                    Pos = new Vector2(x, y),
                    SpeedY = 14f + (i % 4) * 5f,
                    SwayAmp = 10f + (i % 3) * 5f,
                    SwayFreq = 0.7f + (i % 4) * 0.2f,
                    Phase = i * 0.87f,
                    BaseTint = tint,
                    MinAlpha = minA,
                    MaxAlpha = maxA,
                };
            }

            // Theatrical framing vignette (keeps central operator bright, enriches corners)
            var vignette = CreateFxImage(group.transform, "LoginVignette", _vignetteSprite,
                new Color(0.015f, 0.035f, 0.065f, 0.48f));
            Stretch(vignette.rectTransform);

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

            // Gentle daytime corner framing vignette for crisp bare HUD contrast
            var vignette = CreateFxImage(group.transform, "HomeVignette", _vignetteSprite,
                new Color(0.03f, 0.06f, 0.12f, 0.20f));
            Stretch(vignette.rectTransform);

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

            for (var i = 0; i < _shaftRects.Length; i++)
            {
                var wave = 0.5f + 0.5f * Mathf.Sin(t * (0.42f + i * 0.11f) + i * 1.9f);
                var c = _shaftImages[i].color;
                c.a = Mathf.Lerp(0.045f, 0.085f, wave);
                _shaftImages[i].color = c;
                var sx = (i == 0 ? 1f : -1f) * Mathf.Sin(t * 0.25f + i) * 18f;
                _shaftRects[i].anchoredPosition = new Vector2(sx, 0f);
            }

            for (var i = 0; i < _streetMists.Length; i++)
            {
                var m = _streetMists[i];
                var s = Mathf.Sin(t * m.Speed + m.Phase);
                m.Rect.anchoredPosition = new Vector2(m.BaseX + s * m.DriftAmp, m.BaseY + Mathf.Cos(t * m.Speed * 0.7f + m.Phase) * 8f);
                var c = m.Image.color;
                c.a = Mathf.Lerp(0.07f, 0.11f, 0.5f + 0.5f * s);
                m.Image.color = c;
            }

            for (var i = 0; i < _bokehMotes.Length; i++)
            {
                var b = _bokehMotes[i];
                b.Pos.y += b.SpeedY * dt;
                b.Pos.x += Mathf.Sin(t * b.SwayFreq + b.Phase) * b.SwayAmp * dt;
                if (b.Pos.y > 560f)
                {
                    b.Pos.y = -550f;
                    b.Pos.x = -880f + ((i * 271 + Mathf.FloorToInt(t * 43f)) % 1760);
                }
                b.Rect.anchoredPosition = b.Pos;
                var c = b.BaseTint;
                c.a = Mathf.Lerp(b.MinAlpha, b.MaxAlpha, 0.5f + 0.5f * Mathf.Sin(t * 1.3f + b.Phase));
                b.Image.color = c;
                _bokehMotes[i] = b;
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
                var flutter = 0.62f + 0.38f * Mathf.Abs(Mathf.Cos(t * (p.SwayFreq * 1.35f) + p.Phase));
                p.Rect.localScale = new Vector3(flutter, 1f, 1f);
                _petals[i] = p;
            }
        }

        // ---- procedural texture helpers (0 extra disk assets) -----------------

        private void BuildProceduralSprites()
        {
            _glowTex = CreateRadialGlowTexture(64);
            _glowSprite = Sprite.Create(_glowTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);

            _petalTex = CreatePetalTexture(48);
            _petalSprite = Sprite.Create(_petalTex, new Rect(0, 0, 48, 48), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);

            _bandTex = CreateSoftBandTexture(64, 16);
            _bandSprite = Sprite.Create(_bandTex, new Rect(0, 0, 64, 16), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);

            _rainTex = CreateRainStreakTexture(4, 32);
            _rainSprite = Sprite.Create(_rainTex, new Rect(0, 0, 4, 32), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);

            _vignetteTex = CreateVignetteTexture(128);
            _vignetteSprite = Sprite.Create(_vignetteTex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
        }

        private static Texture2D CreateRadialGlowTexture(int size)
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
                    var d = Mathf.Sqrt(nx * nx + ny * ny);
                    var a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.1f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreatePetalTexture(int size)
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
                    // Teardrop petal body tapering toward base (left) with delicate V-notch at tip (right)
                    var pinch = Mathf.Lerp(1.75f, 0.92f, Mathf.Clamp01((nx + 0.85f) * 0.58f));
                    var py = ny * pinch;
                    var dBody = Mathf.Sqrt(nx * nx + py * py) - 0.82f;
                    var tipNotch = (nx - 0.62f) - Mathf.Abs(ny) * 0.85f;
                    var sd = Mathf.Max(dBody, tipNotch);
                    var a = Mathf.Clamp01(0.5f - sd * (size * 0.28f));

                    var tipMix = Mathf.Clamp01((nx + 0.7f) * 0.65f);
                    var col = Color.Lerp(new Color(1f, 0.96f, 0.98f, 1f), new Color(1f, 0.78f, 0.87f, 1f), tipMix);
                    col.a = a;
                    pixels[y * size + x] = col;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateVignetteTexture(int size)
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
                    var r = Mathf.Sqrt(nx * nx * 0.72f + ny * ny * 0.95f);
                    var edge = Mathf.SmoothStep(0.32f, 1.18f, r);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, edge);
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
