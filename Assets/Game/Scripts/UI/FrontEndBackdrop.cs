using System;
using UnityEngine;
using UnityEngine.UI;

namespace JpGame.UI
{
    /// <summary>
    /// Real-time procedural animated backdrop for the Login and Home front-end
    /// screens. Uses layered RectTransform camera push/parallax plus lightweight
    /// memory-generated sprites (no MP4, no frame sequences, zero extra texture
    /// footprint beyond the two key art images).
    ///
    /// Call SetHomeBackdropEnabled(false) when a real-time 3D city scene replaces
    /// the 2D Home background in a future milestone.
    /// </summary>
    public class FrontEndBackdrop : MonoBehaviour
    {
        public enum BackdropMode { None, Login, Home }

        private const string LoginArtPath = "UI/art-login-dusk";
        private const string HomeArtPath = "UI/art-home-day";

        // Camera slow-push & parallax specs
        private const float BaseOverscanScale = 1.07f;
        private const float LoginPushAmplitude = 0.028f;
        private const float LoginPushSpeed = 0.22f;
        private const float LoginDriftX = 18f;
        private const float LoginDriftY = 8f;
        private const float HomePushAmplitude = 0.024f;
        private const float HomePushSpeed = 0.19f;
        private const float HomeDriftX = 16f;
        private const float HomeDriftY = 7f;
        private const float ForegroundParallaxMultiplier = 1.65f;

        // Effect pool counts (fixed, zero per-frame allocations)
        private const int SakuraCount = 22;
        private const int MistCount = 2;
        private const int CloudRayCount = 3;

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

        private struct PetalState
        {
            public RectTransform Rect;
            public Image Graphic;
            public Vector2 Pos;
            public float FallSpeed;
            public float DriftSpeed;
            public float SwayFreq;
            public float SwayAmp;
            public float Phase;
            public float RotSpeed;
            public float Angle;
        }

        private static readonly NeonSpot[] LoginNeons =
        {
            new NeonSpot { Anchor = new Vector2(0.24f, 0.72f), Size = new Vector2(460f, 340f), Tint = new Color(0.16f, 0.90f, 1.00f, 1f), Speed = 1.15f, Phase = 0.0f, MinAlpha = 0.10f, MaxAlpha = 0.30f },
            new NeonSpot { Anchor = new Vector2(0.37f, 0.76f), Size = new Vector2(360f, 300f), Tint = new Color(1.00f, 0.56f, 0.24f, 1f), Speed = 0.85f, Phase = 1.4f, MinAlpha = 0.08f, MaxAlpha = 0.26f },
            new NeonSpot { Anchor = new Vector2(0.45f, 0.52f), Size = new Vector2(280f, 240f), Tint = new Color(0.98f, 0.36f, 0.68f, 1f), Speed = 1.45f, Phase = 2.6f, MinAlpha = 0.09f, MaxAlpha = 0.27f },
            new NeonSpot { Anchor = new Vector2(0.61f, 0.54f), Size = new Vector2(320f, 260f), Tint = new Color(0.18f, 0.94f, 0.92f, 1f), Speed = 1.05f, Phase = 3.8f, MinAlpha = 0.10f, MaxAlpha = 0.28f },
            new NeonSpot { Anchor = new Vector2(0.89f, 0.48f), Size = new Vector2(420f, 300f), Tint = new Color(1.00f, 0.62f, 0.26f, 1f), Speed = 0.78f, Phase = 0.9f, MinAlpha = 0.12f, MaxAlpha = 0.30f },
            new NeonSpot { Anchor = new Vector2(0.09f, 0.45f), Size = new Vector2(380f, 280f), Tint = new Color(1.00f, 0.58f, 0.28f, 1f), Speed = 0.92f, Phase = 4.5f, MinAlpha = 0.10f, MaxAlpha = 0.26f },
        };

        private static readonly ReflectionBand[] LoginReflections =
        {
            new ReflectionBand { Anchor = new Vector2(0.24f, 0.14f), Size = new Vector2(420f, 54f), Tint = new Color(1.00f, 0.54f, 0.34f, 0.24f), Speed = 1.35f, Phase = 0.2f, DriftX = 14f },
            new ReflectionBand { Anchor = new Vector2(0.40f, 0.19f), Size = new Vector2(340f, 44f), Tint = new Color(0.96f, 0.40f, 0.72f, 0.22f), Speed = 1.65f, Phase = 1.7f, DriftX = 12f },
            new ReflectionBand { Anchor = new Vector2(0.62f, 0.16f), Size = new Vector2(380f, 50f), Tint = new Color(0.20f, 0.92f, 0.96f, 0.24f), Speed = 1.45f, Phase = 3.1f, DriftX = 15f },
            new ReflectionBand { Anchor = new Vector2(0.82f, 0.12f), Size = new Vector2(440f, 56f), Tint = new Color(1.00f, 0.62f, 0.30f, 0.22f), Speed = 1.20f, Phase = 4.4f, DriftX = 16f },
        };

        private RectTransform _root;
        private GameObject _loginGroup;
        private GameObject _homeGroup;
        private RectTransform _loginArtRect;
        private RectTransform _loginFgLayer;
        private RectTransform _homeArtRect;
        private RectTransform _homeFgLayer;

        private Image[] _neonImages;
        private RectTransform[] _reflectionRects;
        private Image[] _reflectionImages;
        private RectTransform[] _mistRects;
        private RectTransform[] _cloudRayRects;
        private Image[] _cloudRayImages;
        private PetalState[] _petals;

        // Procedural runtime-owned assets (disposed in OnDestroy)
        private Texture2D _glowTex;
        private Sprite _glowSprite;
        private Texture2D _petalTex;
        private Sprite _petalSprite;
        private Texture2D _bandTex;
        private Sprite _bandSprite;

        private BackdropMode _mode = BackdropMode.None;
        private bool _homeBackdropEnabled = true;
        private bool _built;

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
                UpdateLoginAnimation(t);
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
        }

        // ---- layer builders ---------------------------------------------------

        private GameObject BuildLoginLayer(Transform parent)
        {
            var group = CreateFullContainer(parent, "LoginBackdrop");
            _loginArtRect = CreateKeyArt(group.transform, "LoginKeyArt", LoginArtPath,
                new Color(0.06f, 0.11f, 0.18f, 1f));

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

            _mistRects = new RectTransform[MistCount];
            for (var i = 0; i < MistCount; i++)
            {
                var tint = new Color(0.55f, 0.80f, 0.95f, i == 0 ? 0.10f : 0.07f);
                var img = CreateFxImage(_loginFgLayer, "MistBand_" + i, _bandSprite, tint);
                img.rectTransform.anchorMin = new Vector2(0.5f, i == 0 ? 0.34f : 0.50f);
                img.rectTransform.anchorMax = new Vector2(0.5f, i == 0 ? 0.34f : 0.50f);
                img.rectTransform.sizeDelta = new Vector2(2200f, 260f + i * 90f);
                _mistRects[i] = img.rectTransform;
            }

            return group;
        }

        private GameObject BuildHomeLayer(Transform parent)
        {
            var group = CreateFullContainer(parent, "HomeBackdrop");
            _homeArtRect = CreateKeyArt(group.transform, "HomeKeyArt", HomeArtPath,
                new Color(0.48f, 0.72f, 0.92f, 1f));

            var fgGo = CreateFullContainer(group.transform, "HomeParallaxFx");
            _homeFgLayer = (RectTransform)fgGo.transform;

            _cloudRayRects = new RectTransform[CloudRayCount];
            _cloudRayImages = new Image[CloudRayCount];
            for (var i = 0; i < CloudRayCount; i++)
            {
                var img = CreateFxImage(_homeFgLayer, "CloudLight_" + i, _glowSprite,
                    new Color(1.00f, 0.98f, 0.90f, 0.16f));
                img.rectTransform.anchorMin = new Vector2(0.28f + i * 0.24f, 0.84f - i * 0.05f);
                img.rectTransform.anchorMax = img.rectTransform.anchorMin;
                img.rectTransform.sizeDelta = new Vector2(780f, 240f);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -16f + i * 4f);
                _cloudRayRects[i] = img.rectTransform;
                _cloudRayImages[i] = img;
            }

            var petalContainer = CreateFullContainer(_homeFgLayer, "SakuraParticles");
            _petals = new PetalState[SakuraCount];
            for (var i = 0; i < SakuraCount; i++)
            {
                var depth = (i % 5) / 4f; // 0 = far, 1 = near
                var size = Mathf.Lerp(14f, 34f, depth);
                var alpha = Mathf.Lerp(0.45f, 0.88f, depth);
                var tint = Color.Lerp(
                    new Color(1.00f, 0.84f, 0.90f, alpha),
                    new Color(1.00f, 0.68f, 0.80f, alpha),
                    (i * 37 % 100) / 100f);

                var img = CreateFxImage(petalContainer.transform, "Petal_" + i, _petalSprite, tint);
                img.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(size, size * 0.62f);

                var x = -1020f + ((i * 197) % 2040);
                var y = -580f + ((i * 131) % 1160);
                img.rectTransform.anchoredPosition = new Vector2(x, y);

                _petals[i] = new PetalState
                {
                    Rect = img.rectTransform,
                    Graphic = img,
                    Pos = new Vector2(x, y),
                    FallSpeed = Mathf.Lerp(42f, 92f, depth),
                    DriftSpeed = Mathf.Lerp(30f, 76f, depth),
                    SwayFreq = 1.1f + (i % 4) * 0.35f,
                    SwayAmp = 14f + depth * 18f,
                    Phase = i * 0.73f,
                    RotSpeed = (i % 2 == 0 ? 1f : -1f) * Mathf.Lerp(28f, 68f, depth),
                    Angle = (i * 41f) % 360f,
                };
            }

            return group;
        }

        // ---- per-frame real-time animation ------------------------------------

        private void UpdateLoginAnimation(float t)
        {
            var push = BaseOverscanScale + Mathf.Sin(t * LoginPushSpeed) * LoginPushAmplitude;
            var dx = Mathf.Sin(t * 0.17f) * LoginDriftX;
            var dy = Mathf.Cos(t * 0.13f) * LoginDriftY;

            _loginArtRect.localScale = new Vector3(push, push, 1f);
            _loginArtRect.anchoredPosition = new Vector2(dx, dy);

            _loginFgLayer.localScale = new Vector3(
                1f + (push - BaseOverscanScale) * ForegroundParallaxMultiplier,
                1f + (push - BaseOverscanScale) * ForegroundParallaxMultiplier, 1f);
            _loginFgLayer.anchoredPosition = new Vector2(
                dx * ForegroundParallaxMultiplier, dy * ForegroundParallaxMultiplier);

            for (var i = 0; i < LoginNeons.Length; i++)
            {
                var spec = LoginNeons[i];
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * spec.Speed + spec.Phase);
                var flicker = 0.92f + 0.08f * Mathf.Sin(t * (spec.Speed * 4.7f) + spec.Phase);
                var c = spec.Tint;
                c.a = Mathf.Lerp(spec.MinAlpha, spec.MaxAlpha, pulse) * flicker;
                _neonImages[i].color = c;
            }

            for (var i = 0; i < LoginReflections.Length; i++)
            {
                var spec = LoginReflections[i];
                var wave = Mathf.Sin(t * spec.Speed + spec.Phase);
                _reflectionRects[i].anchoredPosition = new Vector2(wave * spec.DriftX, Mathf.Cos(t * spec.Speed * 0.7f + spec.Phase) * 3f);
                var c = spec.Tint;
                c.a = spec.Tint.a * (0.72f + 0.28f * (0.5f + 0.5f * wave));
                _reflectionImages[i].color = c;
            }

            for (var i = 0; i < _mistRects.Length; i++)
            {
                var speed = i == 0 ? 14f : -10f;
                var span = 320f;
                var offsetX = Mathf.Repeat(t * speed + i * 160f, span * 2f) - span;
                _mistRects[i].anchoredPosition = new Vector2(offsetX, Mathf.Sin(t * 0.35f + i) * 12f);
            }
        }

        private void UpdateHomeAnimation(float t, float dt)
        {
            var push = BaseOverscanScale + Mathf.Sin(t * HomePushSpeed) * HomePushAmplitude;
            var dx = Mathf.Sin(t * 0.15f) * HomeDriftX;
            var dy = Mathf.Cos(t * 0.12f) * HomeDriftY;

            _homeArtRect.localScale = new Vector3(push, push, 1f);
            _homeArtRect.anchoredPosition = new Vector2(dx, dy);

            _homeFgLayer.anchoredPosition = new Vector2(
                dx * ForegroundParallaxMultiplier, dy * ForegroundParallaxMultiplier);

            for (var i = 0; i < _cloudRayRects.Length; i++)
            {
                var drift = Mathf.Sin(t * (0.22f + i * 0.07f) + i * 1.9f);
                _cloudRayRects[i].anchoredPosition = new Vector2(drift * 68f, Mathf.Cos(t * 0.18f + i) * 14f);
                var c = _cloudRayImages[i].color;
                c.a = 0.10f + 0.10f * (0.5f + 0.5f * drift);
                _cloudRayImages[i].color = c;
            }

            for (var i = 0; i < _petals.Length; i++)
            {
                var p = _petals[i];
                p.Pos.y -= p.FallSpeed * dt;
                p.Pos.x += (p.DriftSpeed + Mathf.Sin(t * p.SwayFreq + p.Phase) * p.SwayAmp) * dt;
                p.Angle += p.RotSpeed * dt;

                if (p.Pos.y < -620f || p.Pos.x > 1080f)
                {
                    p.Pos.y = 600f + (i % 5) * 28f;
                    p.Pos.x = -1040f + ((i * 211 + Mathf.FloorToInt(t * 37f)) % 1820);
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
            _glowSprite = Sprite.Create(_glowTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));

            _petalTex = CreateRadialTexture(32, true);
            _petalSprite = Sprite.Create(_petalTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));

            _bandTex = CreateSoftBandTexture(64, 16);
            _bandSprite = Sprite.Create(_bandTex, new Rect(0, 0, 64, 16), new Vector2(0.5f, 0.5f));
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

        private static GameObject CreateFullContainer(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            Stretch(rect);
            return go;
        }

        private static RectTransform CreateKeyArt(Transform parent, string name, string resourcePath, Color fallbackColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var raw = go.AddComponent<RawImage>();
            raw.raycastTarget = false;

            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                raw.texture = tex;
                raw.color = Color.white;
                var fitter = go.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = (float)tex.width / Mathf.Max(1, tex.height);
            }
            else
            {
                raw.color = fallbackColor;
                Debug.LogWarning($"[FrontEndBackdrop] Key art not found at Resources/{resourcePath}; using fallback color.");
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
