using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FDSGAME.Data;

namespace FDSGAME.UI
{
    /// <summary>
    /// Hand-off between the Boot scene's front-end screens and the World
    /// scene: the home page's chosen starting weapon, read by
    /// WorldBootstrap when it builds the player. Null = no choice made
    /// (WeaponController falls back to its first owned weapon).
    /// </summary>
    public static class GameStartSettings
    {
        public static string StartingWeaponId;

        /// <summary>Set by the in-world home button / end-of-run flow: the
        /// Boot scene then skips the login page and lands on the home page.</summary>
        public static bool ReturnToHome;
    }

    /// <summary>
    /// Smooth tactile press/release spring attached to front-end buttons so
    /// every tap responds with crisp Wild Rift-style scale feedback (zero
    /// per-frame allocations).
    /// </summary>
    public class UIButtonFeedback : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float pressedScale = 0.96f;
        public float smoothSpeed = 16f;

        private float _targetScale = 1f;

        private void OnDisable()
        {
            _targetScale = 1f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            var cur = transform.localScale.x;
            if (Mathf.Approximately(cur, _targetScale)) return;
            var next = Mathf.Lerp(cur, _targetScale, Mathf.Clamp01(Time.unscaledDeltaTime * smoothSpeed));
            if (Mathf.Abs(next - _targetScale) < 0.001f) next = _targetScale;
            transform.localScale = new Vector3(next, next, 1f);
        }

        public void OnPointerDown(PointerEventData eventData) => _targetScale = pressedScale;
        public void OnPointerUp(PointerEventData eventData) => _targetScale = 1f;
        public void OnPointerExit(PointerEventData eventData) => _targetScale = 1f;
    }

    /// <summary>
    /// AAA / Wild Rift Hextech Front-end LOGIN and HOME screens, preserving 1:1
    /// approved v4 layout, content, real-time FrontEndBackdrop (art-login-dusk-v4
    /// / art-home-day-v4), and all public contracts consumed by Bootstrap,
    /// WorldBootstrap, and UIManager.
    /// </summary>
    public class StartScreen : MonoBehaviour
    {
        /// <summary>Raised by the home page's start button, with the chosen starting weapon id.</summary>
        public event Action<string> OnStartGame;

        // ---- single-point visual specs (1920x1080 reference) ------------------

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

        private static readonly Color WordmarkSub = new Color(240f / 255f, 224f / 255f, 182f / 255f, 1f);
        private static readonly Color GoldPrimary = new Color(214f / 255f, 186f / 255f, 124f / 255f, 1f);
        private static readonly Color GoldIcon = new Color(226f / 255f, 198f / 255f, 132f / 255f, 0.98f);
        private static readonly Color GoldNavIcon = new Color(232f / 255f, 214f / 255f, 172f / 255f, 0.98f);
        private static readonly Color GoldBright = new Color(244f / 255f, 226f / 255f, 174f / 255f, 1f);
        private static readonly Color GoldHairline = new Color(188f / 255f, 160f / 255f, 104f / 255f, 0.92f);
        private static readonly Color CyanGlow = new Color(56f / 255f, 226f / 255f, 255f / 255f, 1f);
        private static readonly Color DarkBar = new Color(11f / 255f, 19f / 255f, 30f / 255f, 0.92f);
        private static readonly Color BannerBg = new Color(13f / 255f, 21f / 255f, 34f / 255f, 0.93f);
        private static readonly Color ModalOverlay = new Color(2f / 255f, 6f / 255f, 14f / 255f, 0.72f);
        private static readonly Color ModalCard = new Color(11f / 255f, 18f / 255f, 30f / 255f, 0.97f);
        private static readonly Color OwnedCardBg = new Color(16f / 255f, 44f / 255f, 52f / 255f, 0.92f);
        private static readonly Color OwnedCardBorder = new Color(76f / 255f, 184f / 255f, 192f / 255f, 0.85f);
        private static readonly Color SelectedCardBg = new Color(224f / 255f, 176f / 255f, 70f / 255f, 0.96f);
        private static readonly Color LockedCardBg = new Color(22f / 255f, 28f / 255f, 38f / 255f, 0.90f);
        private static readonly Color LockedCardBorder = new Color(82f / 255f, 94f / 255f, 110f / 255f, 0.45f);
        private static readonly Color TextPrimary = new Color(248f / 255f, 250f / 255f, 1f, 1f);
        private static readonly Color TextIce = new Color(234f / 255f, 244f / 255f, 252f / 255f, 0.97f);
        private static readonly Color TextMuted = new Color(148f / 255f, 160f / 255f, 172f / 255f, 0.90f);
        private static readonly Color TextDark = new Color(16f / 255f, 20f / 255f, 26f / 255f, 1f);
        private static readonly Color HairlineSoft = new Color(1f, 1f, 1f, 0.14f);

        // Universal spacing tokens (README) & Login CTA single-point specs
        private const float Space8 = 8f;
        private const float Space12 = 12f;
        private const float Space16 = 16f;
        private const float Space24 = 24f;
        private const float Space32 = 32f;

        private const float LoginBtnWidth = 740f;
        private const float LoginBtnHeight = 124f;
        private const int LoginBtnChamfer = 26;
        private const int LoginBtnFontSize = 34;
        private const float LoginBtnEnterCenterY = 176f;
        private const float LoginBtnQuickCenterY = LoginBtnEnterCenterY + LoginBtnHeight + Space16;
        private const float LoginHintCenterY = LoginBtnQuickCenterY + LoginBtnHeight * 0.5f + Space24 + Space12;

        private const float BottomBarHeight = 108f;
        private const float ToastDuration = 1.9f;
        private const float ToastFadeDuration = 0.35f;

        private enum IconKind
        {
            Globe, Wrench,
            Gear, Mail, Clipboard, Chat, Friends,
            Diamond, Core, Plus,
            EventChest, ModeDiamond, BookmarkPlus,
            NavShop, NavCollection, NavLoadout, NavRank, NavBag, NavMission
        }

        // ---- runtime state ----------------------------------------------------

        private Canvas _canvas;
        private RectTransform _safeAreaRoot;
        private Rect _lastSafeArea;
        private FrontEndBackdrop _backdrop;
        private GameObject _loginPanel;
        private GameObject _homePanel;
        private GameObject _backpackPanel;
        private GameObject _settingsPanel;
        private GameObject _toastObj;
        private CanvasGroup _toastGroup;
        private Text _toastText;
        private float _toastTimer;

        private Image _quickBtnSheenImg;
        private Image _playHaloImg;
        private RectTransform _playRippleA;
        private RectTransform _playRippleB;
        private Text _statusNetText;
        private RectTransform _batteryFillRect;
        private Text _selectedText;
        private Text _settingsVolumeValueText;
        private string _selectedWeaponId = WeaponCatalog.StarterWeaponIds[0];
        private bool _homeBackdropEnabled = true;
        private readonly Dictionary<string, Button> _weaponButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Image> _weaponBorders = new Dictionary<string, Image>();
        private readonly Dictionary<string, Text> _weaponSubTexts = new Dictionary<string, Text>();

        // Runtime-owned procedural assets (disposed in OnDestroy)
        private Font _uiFont;
        private bool _ownsUiFont;
        private readonly List<UnityEngine.Object> _ownedAssets = new List<UnityEngine.Object>();
        private readonly Dictionary<IconKind, Sprite> _icons = new Dictionary<IconKind, Sprite>();

        private Sprite _circleSprite;
        private Sprite _glowSprite;
        private Sprite _topScrimSprite;
        private Sprite _bottomScrimSprite;
        private Sprite _bottomBarSprite;
        private Sprite _verticalDividerSprite;
        private Sprite _accentRuleSprite;
        private Sprite _bannerFadeSprite;
        private Sprite _wordmarkSprite;
        private Sprite _scifiBtnPrimarySprite;
        private Sprite _scifiBtnGlassSprite;
        private Sprite _avatarFrameSprite;
        private Sprite _xpTrackSprite;
        private Sprite _xpFillSprite;
        private Sprite _shieldSprite;
        private Sprite _modePillSprite;
        private Sprite _playFrameSprite;
        private Sprite _playCoreSprite;
        private Sprite _playCausticSprite;
        private Sprite _hexCardSprite;
        private Sprite _hexBorderSprite;

        // ---- public flow ------------------------------------------------------

        public void ShowLogin()
        {
            EnsureBuilt();
            _canvas.gameObject.SetActive(true);
            _backdrop.SetMode(FrontEndBackdrop.BackdropMode.Login);
            _loginPanel.SetActive(true);
            _homePanel.SetActive(false);
            _backpackPanel.SetActive(false);
            _settingsPanel.SetActive(false);
        }

        public void ShowHome()
        {
            EnsureBuilt();
            _canvas.gameObject.SetActive(true);
            _backdrop.SetMode(FrontEndBackdrop.BackdropMode.Home);
            _loginPanel.SetActive(false);
            _homePanel.SetActive(true);
            _backpackPanel.SetActive(false);
            _settingsPanel.SetActive(false);
            RefreshBackpack();
            RefreshDeviceStatus();
        }

        public void Hide()
        {
            if (_backdrop != null) _backdrop.SetMode(FrontEndBackdrop.BackdropMode.None);
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        /// <summary>
        /// Allows future 3D city scenes to replace the 2D Home backdrop without
        /// modifying Home HUD layout or controls.
        /// </summary>
        public void SetHomeBackdropEnabled(bool enabled)
        {
            _homeBackdropEnabled = enabled;
            if (_backdrop != null) _backdrop.SetHomeBackdropEnabled(enabled);
        }

        // ---- Unity lifecycle --------------------------------------------------

        private void Update()
        {
            if (_canvas == null || !_canvas.gameObject.activeSelf) return;

            var t = Time.unscaledTime;

            if (_toastTimer > 0f && _toastObj != null)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f)
                {
                    if (_toastGroup != null) _toastGroup.alpha = 0f;
                    _toastObj.SetActive(false);
                }
                else if (_toastGroup != null)
                {
                    _toastGroup.alpha = _toastTimer < ToastFadeDuration
                        ? Mathf.Clamp01(_toastTimer / ToastFadeDuration)
                        : 1f;
                }
            }

            if (_loginPanel != null && _loginPanel.activeSelf && _quickBtnSheenImg != null)
            {
                var p = 0.5f + 0.5f * Mathf.Sin(t * 2.0f);
                var c = CyanGlow;
                c.a = Mathf.Lerp(0.10f, 0.24f, p);
                _quickBtnSheenImg.color = c;
            }

            if (_homePanel != null && _homePanel.activeSelf)
            {
                if (_playHaloImg != null)
                {
                    var pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.1f);
                    _playHaloImg.color = new Color(60f / 255f, 185f / 255f, 235f / 255f, Mathf.Lerp(0.24f, 0.44f, pulse));
                    var s = Mathf.Lerp(0.98f, 1.05f, pulse);
                    _playHaloImg.rectTransform.localScale = new Vector3(s, s, 1f);
                }

                if (_playRippleA != null)
                {
                    _playRippleA.localRotation = Quaternion.Euler(0f, 0f, t * 18f);
                    var sa = 1.06f + 0.05f * Mathf.Sin(t * 1.9f);
                    _playRippleA.localScale = new Vector3(sa, sa, 1f);
                }

                if (_playRippleB != null)
                {
                    _playRippleB.localRotation = Quaternion.Euler(0f, 0f, -t * 13f);
                    var sb = 1.04f + 0.06f * Mathf.Cos(t * 1.5f);
                    _playRippleB.localScale = new Vector3(sb, sb, 1f);
                }
            }
        }

        private void LateUpdate()
        {
            if (_safeAreaRoot != null && Screen.safeArea != _lastSafeArea)
                ApplySafeArea();
        }

        private void OnDestroy()
        {
            if (_ownsUiFont && _uiFont != null) Destroy(_uiFont);
            for (var i = 0; i < _ownedAssets.Count; i++)
            {
                if (_ownedAssets[i] != null) Destroy(_ownedAssets[i]);
            }
            _ownedAssets.Clear();
            _icons.Clear();
        }

        // ---- construction -----------------------------------------------------

        private void EnsureBuilt()
        {
            if (_canvas != null) return;

            ResolveUiFont();
            BuildUiSprites();

            var canvasGo = new GameObject("StartCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 90; // below LoadingScreen (100)

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = RefResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            EnsureEventSystem();
            EnsureBootCamera();

            _backdrop = canvasGo.AddComponent<FrontEndBackdrop>();
            _backdrop.Initialize(canvasGo.transform);
            _backdrop.SetHomeBackdropEnabled(_homeBackdropEnabled);

            var safeGo = new GameObject("SafeAreaRoot");
            safeGo.transform.SetParent(canvasGo.transform, false);
            _safeAreaRoot = safeGo.AddComponent<RectTransform>();
            ApplySafeArea();

            _loginPanel = BuildLoginPage(_safeAreaRoot);
            _homePanel = BuildHomePage(_safeAreaRoot);
            _backpackPanel = BuildBackpackPanel(canvasGo.transform);
            _settingsPanel = BuildSettingsPanel(canvasGo.transform);
            BuildToast(canvasGo.transform);
        }

        private void ApplySafeArea()
        {
            _lastSafeArea = Screen.safeArea;
            var w = Mathf.Max(1f, Screen.width);
            var h = Mathf.Max(1f, Screen.height);
            _safeAreaRoot.anchorMin = new Vector2(_lastSafeArea.xMin / w, _lastSafeArea.yMin / h);
            _safeAreaRoot.anchorMax = new Vector2(_lastSafeArea.xMax / w, _lastSafeArea.yMax / h);
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;
        }

        // ---- LOGIN SCREEN (Riot Wild Rift Hextech + v4 approved) --------------

        private GameObject BuildLoginPage(Transform parent)
        {
            var root = CreateContainer(parent, "LoginPage");

            // Smooth top & bottom atmospheric scrims
            var topScrim = MakeSpriteImage(root.transform, "TopScrim", _topScrimSprite,
                new Color(5f / 255f, 11f / 255f, 20f / 255f, 0.44f));
            topScrim.raycastTarget = false;
            topScrim.rectTransform.anchorMin = new Vector2(0f, 1f);
            topScrim.rectTransform.anchorMax = new Vector2(1f, 1f);
            topScrim.rectTransform.pivot = new Vector2(0.5f, 1f);
            topScrim.rectTransform.anchoredPosition = Vector2.zero;
            topScrim.rectTransform.sizeDelta = new Vector2(0f, 260f);

            var botScrim = MakeSpriteImage(root.transform, "BottomScrim", _bottomScrimSprite,
                new Color(4f / 255f, 9f / 255f, 17f / 255f, 0.72f));
            botScrim.raycastTarget = false;
            botScrim.rectTransform.anchorMin = new Vector2(0f, 0f);
            botScrim.rectTransform.anchorMax = new Vector2(1f, 0f);
            botScrim.rectTransform.pivot = new Vector2(0.5f, 0f);
            botScrim.rectTransform.anchoredPosition = Vector2.zero;
            botScrim.rectTransform.sizeDelta = new Vector2(0f, 360f);

            // Soft radial atmospheric plume behind the top-left wordmark for clean separation
            var wmPlume = MakeSpriteImage(root.transform, "WordmarkPlume", _glowSprite,
                new Color(0.02f, 0.04f, 0.08f, 0.44f));
            wmPlume.raycastTarget = false;
            PlaceTopLeft(wmPlume.rectTransform, -36f, -24f, 660f, 400f);

            // Sculpted architectural metallic SDF Wordmark (JP / GAME) + subtle Hextech subtitle lockup
            var wmGraphic = MakeSpriteImage(root.transform, "WordmarkGraphic", _wordmarkSprite, Color.white);
            wmGraphic.raycastTarget = false;
            PlaceTopLeft(wmGraphic.rectTransform, 52f, 22f, 460f, 204f);

            var subPip = MakeImage(root.transform, "WordmarkSubPip", GoldBright);
            subPip.raycastTarget = false;
            PlaceCenterFromTopLeft(subPip.rectTransform, 64f, 254f, 10f, 10f);
            subPip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var tSub = MakeText(root.transform, "WordmarkSub", "现代都市物语", 48, TextAnchor.UpperLeft, FontStyle.Bold);
            tSub.color = WordmarkSub;
            PlaceTopLeft(tSub.rectTransform, 82f, 225f, 520f, 76f);
            AddTextShadow(tSub.gameObject, 2f, -3f, 0.90f);

            var subRule = MakeSpriteImage(root.transform, "WordmarkAccentRule", _accentRuleSprite, Color.white);
            subRule.raycastTarget = false;
            PlaceTopLeft(subRule.rectTransform, 58f, 286f, 240f, 2f);

            // Top-right version text
            var verText = MakeText(root.transform, "VersionText",
                "App v" + Application.version, 19, TextAnchor.UpperRight, FontStyle.Normal);
            verText.color = new Color(156f / 255f, 168f / 255f, 180f / 255f, 0.86f);
            Place(verText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-44f, -28f), new Vector2(420f, 34f));
            AddTextShadow(verText.gameObject, 1f, -1f, 0.65f);

            // Top-right 2 borderless dark translucent circles + low-key grey vector icons
            var langBtn = MakeBorderlessCircleIconButton(root.transform, "LangButton", IconKind.Globe,
                64f, 34f, new Color(12f / 255f, 20f / 255f, 28f / 255f, 0.58f),
                new Color(140f / 255f, 152f / 255f, 162f / 255f, 0.88f));
            PlaceCenterFromTopRight((RectTransform)langBtn.transform, 82f, 148f, 64f, 64f);
            langBtn.onClick.AddListener(() => ShowToast("当前语言：简体中文"));

            var repairBtn = MakeBorderlessCircleIconButton(root.transform, "RepairButton", IconKind.Wrench,
                64f, 34f, new Color(12f / 255f, 20f / 255f, 28f / 255f, 0.58f),
                new Color(140f / 255f, 152f / 255f, 162f / 255f, 0.88f));
            PlaceCenterFromTopRight((RectTransform)repairBtn.transform, 82f, 242f, 64f, 64f);
            repairBtn.onClick.AddListener(() => ShowToast("资源校验通过 · 无需修复"));

            // Whisper-soft elliptical dark feather behind GuestHint + hint ABOVE Button 1
            var hintFeather = MakeSpriteImage(root.transform, "GuestHintFeather", _glowSprite,
                new Color(0.01f, 0.02f, 0.05f, 0.44f));
            hintFeather.raycastTarget = false;
            PlaceCenterFromBottomCenter(hintFeather.rectTransform, 0f, LoginHintCenterY, 440f, 52f);

            var hint = MakeText(root.transform, "GuestHint", "游客模式 · 无需注册", 24, TextAnchor.MiddleCenter);
            hint.color = new Color(220f / 255f, 230f / 255f, 240f / 255f, 0.96f);
            PlaceCenterFromBottomCenter(hint.rectTransform, 0f, LoginHintCenterY, 480f, 36f);
            AddTextShadow(hint.gameObject, 2f, -2f, 0.94f);

            // Button 1: 快速开始 (Dark tech gradient + electric cyan/gold micro-detail + breathing sheen)
            var quickSheen = MakeSpriteImage(root.transform, "QuickStartSheen", _glowSprite,
                new Color(CyanGlow.r, CyanGlow.g, CyanGlow.b, 0.16f));
            quickSheen.raycastTarget = false;
            PlaceCenterFromBottomCenter(quickSheen.rectTransform, 0f, LoginBtnQuickCenterY,
                LoginBtnWidth + Space32 * 2f, LoginBtnHeight + Space32);
            _quickBtnSheenImg = quickSheen;

            var quickBtn = MakeSciFiButton(root.transform, "QuickStartButton", "快速开始",
                _scifiBtnPrimarySprite, GoldBright);
            PlaceCenterFromBottomCenter((RectTransform)quickBtn.transform, 0f, LoginBtnQuickCenterY,
                LoginBtnWidth, LoginBtnHeight);
            quickBtn.onClick.AddListener(ShowHome);

            // Button 2: 进入城市 (Semi-transparent smoked glass letting wet road/boots show through)
            var enterBtn = MakeSciFiButton(root.transform, "EnterCityButton", "进入城市",
                _scifiBtnGlassSprite, TextIce);
            PlaceCenterFromBottomCenter((RectTransform)enterBtn.transform, 0f, LoginBtnEnterCenterY,
                LoginBtnWidth, LoginBtnHeight);
            enterBtn.onClick.AddListener(ShowHome);

            // Bottom copyright single line
            var copy = MakeText(root.transform, "CopyrightText",
                "© 2026 JP GAME. 现代都市物语 · 健康游戏忠告：抵制不良游戏，拒绝盗版游戏，合理安排时间。",
                15, TextAnchor.MiddleCenter);
            copy.color = new Color(142f / 255f, 154f / 255f, 166f / 255f, 0.80f);
            PlaceCenterFromBottomCenter(copy.rectTransform, 0f, 76f, 1280f, 28f);
            AddTextShadow(copy.gameObject, 1f, -1f, 0.75f);

            return root;
        }

        // ---- HOME SCREEN (Riot Wild Rift Hextech + v4 approved) ---------------

        private GameObject BuildHomePage(Transform parent)
        {
            var root = CreateContainer(parent, "HomePage");

            // Smooth cubic top scrim for crisp bare floating HUD over daylight sky/sakura
            var topScrim = MakeSpriteImage(root.transform, "HomeTopScrim", _topScrimSprite,
                new Color(6f / 255f, 13f / 255f, 24f / 255f, 0.68f));
            topScrim.raycastTarget = false;
            topScrim.rectTransform.anchorMin = new Vector2(0f, 1f);
            topScrim.rectTransform.anchorMax = new Vector2(1f, 1f);
            topScrim.rectTransform.pivot = new Vector2(0.5f, 1f);
            topScrim.rectTransform.anchoredPosition = Vector2.zero;
            topScrim.rectTransform.sizeDelta = new Vector2(0f, 176f);

            BuildHomeTopLeftIdentity(root.transform);
            BuildHomeTopCenterCurrencies(root.transform);
            BuildHomeTopRightActions(root.transform);
            BuildHomeLeftShortcuts(root.transform);
            BuildHomeTargetBanner(root.transform);
            BuildHomeBottomBar(root.transform);
            BuildHomeModePillAndPlayOrb(root.transform);

            return root;
        }

        private void BuildHomeTopLeftIdentity(Transform parent)
        {
            // Circular avatar with anisotropic brushed gold bezel + cyan Hextech inner filament (NO '1' on ring)
            var avatarHolder = new GameObject("AvatarHolder");
            avatarHolder.transform.SetParent(parent, false);
            var ahRect = avatarHolder.AddComponent<RectTransform>();
            PlaceCenterFromTopLeft(ahRect, 96f, 86f, 136f, 136f);

            var dropSh = MakeSpriteImage(avatarHolder.transform, "AvatarShadow", _glowSprite, new Color(0f, 0f, 0f, 0.44f));
            dropSh.raycastTarget = false;
            dropSh.rectTransform.anchoredPosition = new Vector2(0f, -3f);
            dropSh.rectTransform.sizeDelta = new Vector2(146f, 146f);

            var innerBg = MakeSpriteImage(avatarHolder.transform, "AvatarInnerBg", _circleSprite,
                new Color(12f / 255f, 22f / 255f, 34f / 255f, 1f));
            innerBg.raycastTarget = false;
            innerBg.rectTransform.sizeDelta = new Vector2(118f, 118f);

            // Masked hero portrait cropped directly from HomeArtTexture (zero GetPixels, ASTC-safe)
            var maskGo = new GameObject("AvatarMask");
            maskGo.transform.SetParent(avatarHolder.transform, false);
            var maskImg = maskGo.AddComponent<Image>();
            maskImg.sprite = _circleSprite;
            maskImg.color = Color.white;
            maskImg.raycastTarget = false;
            maskImg.rectTransform.sizeDelta = new Vector2(114f, 114f);
            var mask = maskGo.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var faceGo = new GameObject("AvatarFace");
            faceGo.transform.SetParent(maskGo.transform, false);
            var faceRaw = faceGo.AddComponent<RawImage>();
            faceRaw.raycastTarget = false;
            Stretch(faceRaw.rectTransform);
            var homeTex = _backdrop != null ? _backdrop.HomeArtTexture : null;
            if (homeTex != null)
            {
                var aspect = (float)homeTex.width / Mathf.Max(1, homeTex.height);
                var uvH = 0.22f;
                var uvW = Mathf.Clamp(uvH / Mathf.Max(0.01f, aspect), 0.01f, 1f);
                var uvX = Mathf.Clamp(0.500f - uvW * 0.5f, 0f, 1f - uvW);
                var uvY = Mathf.Clamp((1f - 0.165f) - uvH * 0.5f, 0f, 1f - uvH);
                faceRaw.texture = homeTex;
                faceRaw.color = Color.white;
                faceRaw.uvRect = new Rect(uvX, uvY, uvW, uvH);
            }
            else
            {
                faceRaw.color = new Color(0.18f, 0.30f, 0.44f, 1f);
            }

            var frameImg = MakeSpriteImage(avatarHolder.transform, "AvatarHextechFrame", _avatarFrameSprite, Color.white);
            frameImg.raycastTarget = true;
            frameImg.rectTransform.sizeDelta = new Vector2(136f, 136f);

            var avatarBtn = avatarHolder.AddComponent<Button>();
            avatarBtn.targetGraphic = frameImg;
            avatarBtn.onClick.AddListener(() => ShowToast("指挥官：一缕清风 · Lv.1"));
            AttachFeedback(avatarBtn, 0.95f);

            // Bare floating Nickname
            var nameText = MakeText(parent, "PlayerName", "一缕清风", 30, TextAnchor.UpperLeft, FontStyle.Bold);
            nameText.color = TextPrimary;
            PlaceTopLeft(nameText.rectTransform, 178f, 34f, 280f, 44f);
            AddTextShadow(nameText.gameObject, 2f, -2f, 0.84f);

            // Chamfered Hextech XP Bar (260x16 track + glowing cyan gradient fill 32%)
            var xpBg = MakeSpriteImage(parent, "XpBarTrack", _xpTrackSprite, Color.white);
            xpBg.raycastTarget = false;
            PlaceTopLeft(xpBg.rectTransform, 178f, 82f, 260f, 16f);

            var xpFill = MakeSpriteImage(xpBg.transform, "XpBarFill", _xpFillSprite, Color.white);
            xpFill.raycastTarget = false;
            xpFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            xpFill.rectTransform.anchorMax = new Vector2(0.32f, 1f);
            xpFill.rectTransform.offsetMin = new Vector2(3f, 3f);
            xpFill.rectTransform.offsetMax = new Vector2(0f, -3f);

            // Single faceted metallic Level Shield Crest '1' hanging BELOW XP bar
            var shield = MakeSpriteImage(parent, "LevelShield", _shieldSprite, Color.white);
            shield.raycastTarget = false;
            PlaceCenterFromTopLeft(shield.rectTransform, 204f, 134f, 48f, 54f);

            var lvlText = MakeText(shield.transform, "LevelNumber", "1", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            lvlText.color = new Color(248f / 255f, 242f / 255f, 218f / 255f, 1f);
            lvlText.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            lvlText.rectTransform.sizeDelta = new Vector2(40f, 36f);
            AddTextShadow(lvlText.gameObject, 1f, -2f, 0.88f);
        }

        private void BuildHomeTopCenterCurrencies(Transform parent)
        {
            // Shifted 52px left so '+' sits cleanly in blue sky clear of the hero's hair
            var bangGo = new GameObject("NoticeBang");
            bangGo.transform.SetParent(parent, false);
            var bangImg = bangGo.AddComponent<Image>();
            bangImg.sprite = _circleSprite;
            bangImg.color = new Color(230f / 255f, 184f / 255f, 72f / 255f, 0.96f);
            PlaceCenterFromTopLeft(bangImg.rectTransform, 594f, 56f, 34f, 34f);

            var bangText = MakeText(bangGo.transform, "BangLabel", "!", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            bangText.color = new Color(20f / 255f, 26f / 255f, 36f / 255f, 1f);
            Stretch(bangText.rectTransform);

            var bangBtn = bangGo.AddComponent<Button>();
            bangBtn.targetGraphic = bangImg;
            bangBtn.onClick.AddListener(() => ShowToast("欢迎来到现代都市物语"));
            AttachFeedback(bangBtn, 0.92f);

            // Bare floating currency 1: Diamond + 0
            var diaIcon = MakeSpriteImage(parent, "CurrencyDiamondIcon", _icons[IconKind.Diamond], Color.white);
            diaIcon.raycastTarget = false;
            PlaceCenterFromTopLeft(diaIcon.rectTransform, 678f, 56f, 36f, 36f);

            var diaVal = MakeText(parent, "CurrencyDiamondVal", "0", 28, TextAnchor.MiddleLeft, FontStyle.Bold);
            diaVal.color = TextPrimary;
            Place(diaVal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(702f, -56f), new Vector2(64f, 38f), new Vector2(0f, 0.5f));
            AddTextShadow(diaVal.gameObject, 2f, -2f, 0.84f);

            // Bare floating currency 2: Gold Core + 0
            var coreIcon = MakeSpriteImage(parent, "CurrencyCoreIcon", _icons[IconKind.Core], Color.white);
            coreIcon.raycastTarget = false;
            PlaceCenterFromTopLeft(coreIcon.rectTransform, 776f, 56f, 36f, 36f);

            var coreVal = MakeText(parent, "CurrencyCoreVal", "0", 28, TextAnchor.MiddleLeft, FontStyle.Bold);
            coreVal.color = TextPrimary;
            Place(coreVal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(800f, -56f), new Vector2(64f, 38f), new Vector2(0f, 0.5f));
            AddTextShadow(coreVal.gameObject, 2f, -2f, 0.84f);

            // Bare gold '+' button
            var plusBtn = MakeBareIconButton(parent, "CurrencyPlusButton", IconKind.Plus, 28f, GoldIcon);
            PlaceCenterFromTopLeft((RectTransform)plusBtn.transform, 854f, 56f, 36f, 36f);
            plusBtn.onClick.AddListener(() => ShowToast("补给商店即将开放"));
        }

        private void BuildHomeTopRightActions(Transform parent)
        {
            var topKinds = new[]
            {
                (Kind: IconKind.Gear, Name: "TopSettings", Action: (Action)(() => _settingsPanel.SetActive(true))),
                (Kind: IconKind.Mail, Name: "TopMail", Action: (Action)(() => ShowToast("暂无新邮件"))),
                (Kind: IconKind.Clipboard, Name: "TopNotice", Action: (Action)(() => ShowToast("都市公告：商业街区域已开放"))),
                (Kind: IconKind.Chat, Name: "TopChat", Action: (Action)(() => ShowToast("频道聊天暂未开启"))),
                (Kind: IconKind.Friends, Name: "TopFriends", Action: (Action)(() => ShowToast("好友列表暂无在线成员"))),
            };

            for (var i = 0; i < topKinds.Length; i++)
            {
                var item = topKinds[i];
                var xFromRight = 1920f - (1280f + i * 102f);
                var btn = MakeBareIconButton(parent, item.Name, item.Kind, 40f, GoldIcon);
                PlaceCenterFromTopRight((RectTransform)btn.transform, xFromRight, 56f, 54f, 54f);
                var action = item.Action;
                btn.onClick.AddListener(() => action());
            }

            // Bare WiFi + battery indicator far top-right
            _statusNetText = MakeText(parent, "DeviceNetText", "WiFi", 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            _statusNetText.color = new Color(224f / 255f, 230f / 255f, 238f / 255f, 0.90f);
            PlaceCenterFromTopRight(_statusNetText.rectTransform, 78f, 42f, 76f, 28f);
            AddTextShadow(_statusNetText.gameObject, 1f, -1f, 0.78f);

            var batFrame = MakeImage(parent, "BatteryFrame", new Color(0f, 0f, 0f, 0.22f));
            batFrame.raycastTarget = false;
            PlaceCenterFromTopRight(batFrame.rectTransform, 80f, 71f, 40f, 18f);
            AddBorderOutline(batFrame.gameObject, new Color(196f / 255f, 208f / 255f, 218f / 255f, 0.88f), 2f);

            var batFill = MakeImage(batFrame.transform, "BatteryFill",
                new Color(112f / 255f, 218f / 255f, 126f / 255f, 0.94f));
            batFill.raycastTarget = false;
            batFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            batFill.rectTransform.anchorMax = new Vector2(0.78f, 1f);
            batFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            batFill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            _batteryFillRect = batFill.rectTransform;

            var batTip = MakeImage(parent, "BatteryTip", new Color(196f / 255f, 208f / 255f, 218f / 255f, 0.88f));
            batTip.raycastTarget = false;
            PlaceCenterFromTopRight(batTip.rectTransform, 58f, 71f, 4f, 8f);
        }

        private void BuildHomeLeftShortcuts(Transform parent)
        {
            // Bare floating 3D isometric Hextech EventChest emblem (NO circle) + bare '活动' label
            var eventGo = new GameObject("ActivityButton");
            eventGo.transform.SetParent(parent, false);
            var eventRect = eventGo.AddComponent<RectTransform>();
            PlaceCenterFromTopLeft(eventRect, 105f, 326f, 114f, 136f);

            var chestImg = MakeSpriteImage(eventGo.transform, "EventChestIcon", _icons[IconKind.EventChest], Color.white);
            chestImg.rectTransform.anchoredPosition = new Vector2(0f, 15f);
            chestImg.rectTransform.sizeDelta = new Vector2(92f, 92f);

            var eventLabel = MakeText(eventGo.transform, "ActivityLabel", "活动", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            eventLabel.color = new Color(246f / 255f, 248f / 255f, 252f / 255f, 0.98f);
            eventLabel.rectTransform.anchoredPosition = new Vector2(0f, -48f);
            eventLabel.rectTransform.sizeDelta = new Vector2(96f, 34f);
            AddTextShadow(eventLabel.gameObject, 1f, -2f, 0.84f);

            var eventBtn = eventGo.AddComponent<Button>();
            eventBtn.targetGraphic = chestImg;
            eventBtn.onClick.AddListener(() => ShowToast("都市补给活动进行中"));
            AttachFeedback(eventBtn, 0.94f);

            // H5 dictionary entrance, same slot language as the activity
            // shortcut above (bare glyph + bare label): opens ken's H5 word
            // site in the in-game WebView (WebViewOpener).
            var dictGo = new GameObject("DictionaryButton");
            dictGo.transform.SetParent(parent, false);
            var dictRect = dictGo.AddComponent<RectTransform>();
            PlaceCenterFromTopLeft(dictRect, 105f, 496f, 114f, 136f);

            var dictIcon = MakeSpriteImage(dictGo.transform, "DictionaryIcon", _icons[IconKind.Globe],
                new Color(238f / 255f, 244f / 255f, 252f / 255f, 0.98f));
            dictIcon.rectTransform.anchoredPosition = new Vector2(0f, 15f);
            dictIcon.rectTransform.sizeDelta = new Vector2(92f, 92f);

            var dictLabel = MakeText(dictGo.transform, "DictionaryLabel", "词典", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            dictLabel.color = new Color(246f / 255f, 248f / 255f, 252f / 255f, 0.98f);
            dictLabel.rectTransform.anchoredPosition = new Vector2(0f, -48f);
            dictLabel.rectTransform.sizeDelta = new Vector2(96f, 34f);
            AddTextShadow(dictLabel.gameObject, 1f, -2f, 0.84f);

            var dictBtn = dictGo.AddComponent<Button>();
            dictBtn.targetGraphic = dictIcon;
            dictBtn.onClick.AddListener(() => WebViewOpener.Open(WebViewOpener.DictionaryUrl));
            AttachFeedback(dictBtn, 0.94f);

            // Chamfered Wild-Rift mini bookmark button bottom-left
            var bmGo = new GameObject("BookmarkButton");
            bmGo.transform.SetParent(parent, false);
            var bmBg = bmGo.AddComponent<Image>();
            bmBg.sprite = _hexCardSprite;
            bmBg.type = Image.Type.Sliced;
            bmBg.color = new Color(1f, 1f, 1f, 0.82f);
            PlaceCenterFromBottomLeft(bmBg.rectTransform, 94f, 175f, 64f, 54f);

            var bmIcon = MakeSpriteImage(bmGo.transform, "BookmarkIcon", _icons[IconKind.BookmarkPlus],
                new Color(236f / 255f, 220f / 255f, 178f / 255f, 0.94f));
            bmIcon.raycastTarget = false;
            bmIcon.rectTransform.sizeDelta = new Vector2(32f, 32f);

            var bmBtn = bmGo.AddComponent<Button>();
            bmBtn.targetGraphic = bmBg;
            bmBtn.onClick.AddListener(() => ShowToast("快捷收藏已记录"));
            AttachFeedback(bmBtn, 0.93f);
        }

        private void BuildHomeTargetBanner(Transform parent)
        {
            // Top-right horizontal Stage Goal banner (468x114) framed with 9-sliced Hextech border
            var bannerShadow = MakeImage(parent, "TargetBannerShadow", new Color(0f, 0f, 0f, 0.42f));
            bannerShadow.raycastTarget = false;
            Place(bannerShadow.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -138f), new Vector2(468f, 114f), new Vector2(1f, 1f));

            var bannerGo = new GameObject("TargetBanner");
            bannerGo.transform.SetParent(parent, false);
            var bannerBg = bannerGo.AddComponent<Image>();
            bannerBg.color = BannerBg;
            Place(bannerBg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-44f, -132f), new Vector2(468f, 114f), new Vector2(1f, 1f));

            // Right-side cropped hero portrait (216x114, shifted so face centers clearly in right third)
            var thumbHolder = new GameObject("BannerThumb");
            thumbHolder.transform.SetParent(bannerGo.transform, false);
            var thumbRaw = thumbHolder.AddComponent<RawImage>();
            thumbRaw.raycastTarget = false;
            thumbRaw.rectTransform.anchorMin = new Vector2(1f, 0f);
            thumbRaw.rectTransform.anchorMax = new Vector2(1f, 1f);
            thumbRaw.rectTransform.pivot = new Vector2(1f, 0.5f);
            thumbRaw.rectTransform.anchoredPosition = Vector2.zero;
            thumbRaw.rectTransform.sizeDelta = new Vector2(216f, 0f);

            var homeTex = _backdrop != null ? _backdrop.HomeArtTexture : null;
            if (homeTex != null)
            {
                var aspect = (float)homeTex.width / Mathf.Max(1, homeTex.height);
                const float uvW = 0.20f;
                var uvH = Mathf.Clamp(uvW * aspect * (114f / 216f), 0.01f, 1f);
                var tx0 = Mathf.Clamp(0.500f - uvW * 0.58f, 0f, 1f - uvW);
                var ty0 = Mathf.Clamp((1f - 0.195f) - uvH * 0.5f, 0f, 1f - uvH);
                thumbRaw.texture = homeTex;
                thumbRaw.color = Color.white;
                thumbRaw.uvRect = new Rect(tx0, ty0, uvW, uvH);
            }
            else
            {
                thumbRaw.color = new Color(0.14f, 0.24f, 0.36f, 0.9f);
            }

            var fadeOverlay = MakeSpriteImage(thumbHolder.transform, "ThumbFade", _bannerFadeSprite, BannerBg);
            fadeOverlay.raycastTarget = false;
            Stretch(fadeOverlay.rectTransform);

            // 9-sliced Hextech gold metallic border overlay around the full banner
            var borderFrame = MakeSpriteImage(bannerGo.transform, "BannerHextechBorder", _hexBorderSprite, Color.white);
            borderFrame.type = Image.Type.Sliced;
            borderFrame.raycastTarget = false;
            Stretch(borderFrame.rectTransform);

            var pip = MakeImage(bannerGo.transform, "TargetPip", GoldBright);
            pip.raycastTarget = false;
            PlaceCenterFromTopLeft(pip.rectTransform, 25f, 32f, 8f, 8f);
            pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var sub = MakeText(bannerGo.transform, "TargetSub", "Lv.2 阶段目标", 20, TextAnchor.UpperLeft, FontStyle.Bold);
            sub.color = new Color(226f / 255f, 199f / 255f, 136f / 255f, 0.96f);
            PlaceTopLeft(sub.rectTransform, 38f, 19f, 250f, 30f);
            AddTextShadow(sub.gameObject, 1f, -2f, 0.85f);

            var title = MakeText(bannerGo.transform, "TargetTitle", "抵达商业街 · 解锁新区域", 24,
                TextAnchor.UpperLeft, FontStyle.Bold);
            title.color = TextPrimary;
            PlaceTopLeft(title.rectTransform, 20f, 52f, 320f, 38f);
            AddTextShadow(title.gameObject, 2f, -2f, 0.88f);

            var bannerBtn = bannerGo.AddComponent<Button>();
            bannerBtn.targetGraphic = bannerBg;
            bannerBtn.onClick.AddListener(() => ShowToast("阶段目标：进入城市并抵达商业街"));
            AttachFeedback(bannerBtn, 0.97f);
        }

        private void BuildHomeBottomBar(Transform parent)
        {
            // Short icon-only Hextech gradient bottom bar (108px, ZERO text labels)
            var bar = MakeSpriteImage(parent, "BottomNavBar", _bottomBarSprite, Color.white);
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bar.rectTransform.anchorMax = new Vector2(1f, 0f);
            bar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(0f, BottomBarHeight);

            var topGlow = MakeSpriteImage(bar.transform, "BottomBarTopGlow", _topScrimSprite,
                new Color(GoldBright.r, GoldBright.g, GoldBright.b, 0.10f));
            topGlow.raycastTarget = false;
            topGlow.rectTransform.anchorMin = new Vector2(0f, 1f);
            topGlow.rectTransform.anchorMax = new Vector2(1f, 1f);
            topGlow.rectTransform.pivot = new Vector2(0.5f, 1f);
            topGlow.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            topGlow.rectTransform.sizeDelta = new Vector2(0f, 10f);

            var hairline = MakeImage(bar.transform, "BottomBarHairline", GoldHairline);
            hairline.raycastTarget = false;
            hairline.rectTransform.anchorMin = new Vector2(0f, 1f);
            hairline.rectTransform.anchorMax = new Vector2(1f, 1f);
            hairline.rectTransform.pivot = new Vector2(0.5f, 1f);
            hairline.rectTransform.anchoredPosition = Vector2.zero;
            hairline.rectTransform.sizeDelta = new Vector2(0f, 2f);

            var navSlots = new[]
            {
                (Kind: IconKind.NavShop, Name: "NavShop", HasDot: false, Action: (Action)(() => ShowToast("商城即将开放"))),
                (Kind: IconKind.NavCollection, Name: "NavCollection", HasDot: false, Action: (Action)(() => ShowToast("藏品图鉴暂未解锁"))),
                (Kind: IconKind.NavLoadout, Name: "NavLoadout", HasDot: false, Action: (Action)OpenBackpack),
                (Kind: IconKind.NavRank, Name: "NavRank", HasDot: false, Action: (Action)(() => ShowToast("城市排行榜筹备中"))),
                (Kind: IconKind.NavBag, Name: "NavBag", HasDot: false, Action: (Action)OpenBackpack),
                (Kind: IconKind.NavMission, Name: "NavMission", HasDot: true, Action: (Action)(() => ShowToast("日常任务：探索商业街"))),
            };

            var slotSpan = 0.76f / navSlots.Length;
            for (var i = 0; i < navSlots.Length; i++)
            {
                var slot = navSlots[i];
                var slotGo = new GameObject(slot.Name + "_Slot");
                slotGo.transform.SetParent(bar.transform, false);
                var slotRect = slotGo.AddComponent<RectTransform>();
                slotRect.anchorMin = new Vector2(i * slotSpan, 0f);
                slotRect.anchorMax = new Vector2((i + 1) * slotSpan, 1f);
                slotRect.offsetMin = Vector2.zero;
                slotRect.offsetMax = Vector2.zero;

                if (i > 0)
                {
                    var div = MakeSpriteImage(slotGo.transform, "NavDiv_" + i, _verticalDividerSprite,
                        new Color(142f / 255f, 162f / 255f, 188f / 255f, 0.34f));
                    div.raycastTarget = false;
                    Place(div.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                        Vector2.zero, new Vector2(1.5f, 62f), new Vector2(0.5f, 0.5f));
                }

                var btn = MakeBareIconButton(slotGo.transform, slot.Name, slot.Kind, 52f, GoldNavIcon);
                var btnRect = (RectTransform)btn.transform;
                btnRect.anchorMin = new Vector2(0.5f, 0.5f);
                btnRect.anchorMax = new Vector2(0.5f, 0.5f);
                btnRect.anchoredPosition = Vector2.zero;
                btnRect.sizeDelta = new Vector2(180f, 92f);
                var action = slot.Action;
                btn.onClick.AddListener(() => action());

                if (slot.HasDot)
                {
                    var dotHalo = MakeSpriteImage(btn.transform, "MissionDotHalo", _glowSprite,
                        new Color(252f / 255f, 220f / 255f, 120f / 255f, 0.45f));
                    dotHalo.raycastTarget = false;
                    dotHalo.rectTransform.anchoredPosition = new Vector2(26f, 28f);
                    dotHalo.rectTransform.sizeDelta = new Vector2(28f, 28f);

                    var dot = MakeSpriteImage(btn.transform, "MissionDot", _circleSprite,
                        new Color(252f / 255f, 226f / 255f, 138f / 255f, 1f));
                    dot.raycastTarget = false;
                    dot.rectTransform.anchoredPosition = new Vector2(26f, 28f);
                    dot.rectTransform.sizeDelta = new Vector2(14f, 14f);
                }
            }
        }

        private void BuildHomeModePillAndPlayOrb(Transform parent)
        {
            // Compact Hextech mode pill tucked directly into left flank of StartPlayOrb
            var pillGo = new GameObject("ModePillButton");
            pillGo.transform.SetParent(parent, false);
            var pillImg = pillGo.AddComponent<Image>();
            pillImg.sprite = _modePillSprite;
            pillImg.color = Color.white;
            PlaceCenterFromBottomRight(pillImg.rectTransform, 482f, 176f, 288f, 56f);

            var modeIcon = MakeSpriteImage(pillGo.transform, "ModeIcon", _icons[IconKind.ModeDiamond], Color.white);
            modeIcon.raycastTarget = false;
            modeIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            modeIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            modeIcon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            modeIcon.rectTransform.anchoredPosition = new Vector2(38f, 0f);
            modeIcon.rectTransform.sizeDelta = new Vector2(32f, 32f);

            var modeLabel = MakeText(pillGo.transform, "ModeLabel", "进入城市", 24, TextAnchor.MiddleLeft, FontStyle.Bold);
            modeLabel.color = new Color(242f / 255f, 248f / 255f, 1f, 1f);
            modeLabel.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            modeLabel.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            modeLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            modeLabel.rectTransform.anchoredPosition = new Vector2(68f, 0f);
            modeLabel.rectTransform.sizeDelta = new Vector2(160f, 40f);
            AddTextShadow(modeLabel.gameObject, 1f, -2f, 0.85f);

            var chevron = MakeText(pillGo.transform, "ModeChevron", "›", 28, TextAnchor.MiddleCenter, FontStyle.Bold);
            chevron.color = GoldIcon;
            chevron.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            chevron.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            chevron.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            chevron.rectTransform.anchoredPosition = new Vector2(-68f, 1f);
            chevron.rectTransform.sizeDelta = new Vector2(28f, 36f);

            var pillBtn = pillGo.AddComponent<Button>();
            pillBtn.targetGraphic = pillImg;
            pillBtn.onClick.AddListener(OpenBackpack);
            AttachFeedback(pillBtn, 0.96f);

            // Huge animated '开始' orb (360x360 with halo, 336 anisotropic gold bezel, rises halfway above bottom bar)
            var playGo = new GameObject("StartPlayOrb");
            playGo.transform.SetParent(parent, false);
            var playRect = playGo.AddComponent<RectTransform>();
            PlaceCenterFromBottomRight(playRect, 204f, 164f, 360f, 360f);

            // 1. Breathing cyan outer halo
            _playHaloImg = MakeSpriteImage(playGo.transform, "PlayHalo", _glowSprite,
                new Color(60f / 255f, 185f / 255f, 235f / 255f, 0.34f));
            _playHaloImg.raycastTarget = false;
            _playHaloImg.rectTransform.sizeDelta = new Vector2(404f, 404f);

            // 2. Deep water-blue core + real-time rotating caustic water ripples (self-masked smooth SDF alpha)
            var coreImg = MakeSpriteImage(playGo.transform, "PlayCore", _playCoreSprite, Color.white);
            coreImg.raycastTarget = true;
            coreImg.rectTransform.sizeDelta = new Vector2(276f, 276f);

            var rippleA = MakeSpriteImage(playGo.transform, "WaterRippleA", _playCausticSprite,
                new Color(115f / 255f, 232f / 255f, 1f, 0.36f));
            rippleA.raycastTarget = false;
            rippleA.rectTransform.sizeDelta = new Vector2(272f, 272f);
            _playRippleA = rippleA.rectTransform;

            var rippleB = MakeSpriteImage(playGo.transform, "WaterRippleB", _playCausticSprite,
                new Color(80f / 255f, 210f / 255f, 1f, 0.25f));
            rippleB.raycastTarget = false;
            rippleB.rectTransform.sizeDelta = new Vector2(268f, 268f);
            _playRippleB = rippleB.rectTransform;

            // 3. Multi-ring anisotropic brushed gold/navy/cyan Hextech bezel frame with 8 compass ticks
            var frameImg = MakeSpriteImage(playGo.transform, "PlayBezelFrame", _playFrameSprite, Color.white);
            frameImg.raycastTarget = false;
            Stretch(frameImg.rectTransform);

            // 4. Bold '开始' label
            var playText = MakeText(playGo.transform, "PlayLabel", "开始", 56, TextAnchor.MiddleCenter, FontStyle.Bold);
            playText.color = new Color(248f / 255f, 252f / 255f, 1f, 1f);
            Stretch(playText.rectTransform);
            AddTextShadow(playText.gameObject, 2f, -3f, 0.88f);

            var playBtn = playGo.AddComponent<Button>();
            playBtn.targetGraphic = coreImg;
            playBtn.onClick.AddListener(() => OnStartGame?.Invoke(_selectedWeaponId));
            AttachFeedback(playBtn, 0.94f);
        }

        // ---- 9-SLICED HEXTECH MODALS (Backpack + Settings + Toast) ------------

        private GameObject BuildBackpackPanel(Transform parent)
        {
            var overlay = MakePanel(parent, "BackpackPanel", ModalOverlay);

            var card = MakeSpriteImage(overlay.transform, "BackpackCard", _hexCardSprite, Color.white);
            card.type = Image.Type.Sliced;
            card.rectTransform.sizeDelta = new Vector2(980f, 590f);

            var title = MakeText(card.transform, "BackpackTitle", "武器背包", 34, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.color = GoldBright;
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(38f, -24f), new Vector2(300f, 44f));
            AddTextShadow(title.gameObject, 1f, -2f, 0.85f);

            var hint = MakeText(card.transform, "BackpackHint",
                "点选已拥有的武器，作为进入城市时的开局武器", 21, TextAnchor.MiddleLeft);
            hint.color = TextMuted;
            Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(38f, -68f), new Vector2(680f, 30f));

            var divider = MakeSpriteImage(card.transform, "BackpackDivider", _accentRuleSprite, Color.white);
            divider.raycastTarget = false;
            Place(divider.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -106f), new Vector2(-76f, 2f), new Vector2(0.5f, 0.5f));

            var closeBtn = MakeFramedButton(card.transform, "CloseBackpack", "关闭",
                new Vector2(124f, 50f), LockedCardBg, TextPrimary, 23);
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-34f, -24f), new Vector2(124f, 50f));
            closeBtn.onClick.AddListener(() => _backpackPanel.SetActive(false));

            var gridGo = new GameObject("WeaponGrid");
            gridGo.transform.SetParent(card.transform, false);
            var gridRect = gridGo.AddComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(0.5f, 0.5f);
            gridRect.anchorMax = new Vector2(0.5f, 0.5f);
            gridRect.sizeDelta = new Vector2(912f, 396f);
            gridRect.anchoredPosition = new Vector2(0f, -26f);

            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(172f, 88f);
            grid.spacing = new Vector2(10f, 10f);
            grid.padding = new RectOffset(6, 6, 6, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            foreach (var def in WeaponCatalog.All)
            {
                var id = def.id;
                var owned = Array.IndexOf(WeaponCatalog.StarterWeaponIds, id) >= 0;
                var button = MakeButton(gridGo.transform, "Weapon_" + id,
                    def.displayName, new Vector2(172f, 88f),
                    owned ? OwnedCardBg : LockedCardBg, 28);
                var bgImg = button.GetComponent<Image>();
                bgImg.sprite = _hexCardSprite;
                bgImg.type = Image.Type.Sliced;

                var borderImg = MakeSpriteImage(button.transform, "HextechBorder", _hexBorderSprite,
                    owned ? OwnedCardBorder : LockedCardBorder);
                borderImg.type = Image.Type.Sliced;
                borderImg.raycastTarget = false;
                Stretch(borderImg.rectTransform);
                _weaponBorders[id] = borderImg;

                var label = button.transform.Find("Label")?.GetComponent<Text>();
                if (label != null) label.rectTransform.anchoredPosition = new Vector2(0f, 8f);

                var archLabel = def.archetype == WeaponArchetype.Gun ? "火枪"
                    : def.archetype == WeaponArchetype.Bow ? "弓箭" : "近战";
                var sub = MakeText(button.transform, "Sub", owned ? archLabel : "未解锁", 17, TextAnchor.MiddleCenter);
                sub.color = owned ? new Color(156f / 255f, 224f / 255f, 232f / 255f, 0.90f) : TextMuted;
                Place(sub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 7f), new Vector2(156f, 24f));

                button.interactable = owned;
                if (owned)
                {
                    button.onClick.AddListener(() => SelectWeapon(id));
                    AttachFeedback(button, 0.95f);
                }
                _weaponButtons[id] = button;
                _weaponSubTexts[id] = sub;
            }

            _selectedText = MakeText(card.transform, "SelectedWeapon", "", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            _selectedText.color = GoldBright;
            Place(_selectedText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 20f), new Vector2(600f, 36f));

            overlay.SetActive(false);
            return overlay;
        }

        private GameObject BuildSettingsPanel(Transform parent)
        {
            var panel = MakePanel(parent, "SettingsPanel", ModalOverlay);

            var card = MakeSpriteImage(panel.transform, "SettingsCard", _hexCardSprite, Color.white);
            card.type = Image.Type.Sliced;
            card.rectTransform.sizeDelta = new Vector2(600f, 420f);

            var title = MakeText(card.transform, "SettingsTitle", "设置", 34, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.color = GoldBright;
            title.rectTransform.anchoredPosition = new Vector2(0f, 152f);
            title.rectTransform.sizeDelta = new Vector2(300f, 48f);
            AddTextShadow(title.gameObject, 1f, -2f, 0.85f);

            var divider = MakeSpriteImage(card.transform, "SettingsDivider", _accentRuleSprite, Color.white);
            divider.raycastTarget = false;
            Place(divider.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -92f), new Vector2(-96f, 2f), new Vector2(0.5f, 0.5f));

            var volumeLabel = MakeText(card.transform, "VolumeLabel", "音量", 25, TextAnchor.MiddleLeft, FontStyle.Bold);
            volumeLabel.color = TextIce;
            Place(volumeLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(52f, 34f), new Vector2(90f, 44f));

            var pctText = MakeText(card.transform, "VolumePercent",
                Mathf.RoundToInt(AudioListener.volume * 100f) + "%", 23, TextAnchor.MiddleRight, FontStyle.Bold);
            pctText.color = GoldBright;
            Place(pctText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-52f, 34f), new Vector2(76f, 44f));
            _settingsVolumeValueText = pctText;

            var slider = MakeSlider(card.transform, "VolumeSlider",
                new Vector2(18f, 34f), new Vector2(336f, 32f));
            slider.value = AudioListener.volume;
            slider.onValueChanged.AddListener(v =>
            {
                AudioListener.volume = v;
                if (_settingsVolumeValueText != null)
                    _settingsVolumeValueText.text = Mathf.RoundToInt(v * 100f) + "%";
            });

            var backToLogin = MakeFramedButton(card.transform, "BackToLogin", "返回登录",
                new Vector2(216f, 68f), LockedCardBg, TextIce, 25);
            ((RectTransform)backToLogin.transform).anchoredPosition = new Vector2(-122f, -130f);
            backToLogin.onClick.AddListener(ShowLogin);

            var close = MakeFramedButton(card.transform, "CloseSettings", "关闭",
                new Vector2(216f, 68f), OwnedCardBg, GoldBright, 25);
            ((RectTransform)close.transform).anchoredPosition = new Vector2(122f, -130f);
            close.onClick.AddListener(() => _settingsPanel.SetActive(false));

            panel.SetActive(false);
            return panel;
        }

        private void BuildToast(Transform parent)
        {
            var bg = MakeSpriteImage(parent, "FrontEndToast", _hexCardSprite, Color.white);
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;
            Place(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(540f, 56f));

            _toastGroup = bg.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.blocksRaycasts = false;

            _toastText = MakeText(bg.transform, "ToastText", "", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            _toastText.color = GoldBright;
            Stretch(_toastText.rectTransform);
            AddTextShadow(_toastText.gameObject, 1f, -2f, 0.85f);

            _toastObj = bg.gameObject;
            _toastObj.SetActive(false);
        }

        private void ShowToast(string message)
        {
            if (_toastObj == null || _toastText == null) return;
            _toastText.text = message;
            if (_toastGroup != null) _toastGroup.alpha = 1f;
            _toastObj.SetActive(true);
            _toastTimer = ToastDuration;
        }

        private void OpenBackpack()
        {
            RefreshBackpack();
            if (_backpackPanel != null) _backpackPanel.SetActive(true);
        }

        private void RefreshDeviceStatus()
        {
            if (_statusNetText != null)
            {
                _statusNetText.text = Application.internetReachability == NetworkReachability.ReachableViaLocalAreaNetwork
                    ? "WiFi"
                    : Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork
                        ? "5G"
                        : "离线";
            }

            if (_batteryFillRect != null)
            {
                var level = SystemInfo.batteryLevel >= 0f ? Mathf.Clamp(SystemInfo.batteryLevel, 0.18f, 1f) : 0.78f;
                _batteryFillRect.anchorMax = new Vector2(level, 1f);
            }
        }

        // ---- backpack state ---------------------------------------------------

        private void SelectWeapon(string weaponId)
        {
            _selectedWeaponId = weaponId;
            RefreshBackpack();
        }

        private void RefreshBackpack()
        {
            foreach (var pair in _weaponButtons)
            {
                var image = pair.Value.GetComponent<Image>();
                var label = pair.Value.transform.Find("Label")?.GetComponent<Text>();
                _weaponBorders.TryGetValue(pair.Key, out var border);

                if (pair.Key == _selectedWeaponId)
                {
                    image.color = SelectedCardBg;
                    if (border != null) border.color = GoldBright;
                    if (label != null) label.color = TextDark;
                    _weaponSubTexts[pair.Key].text = "★ 开局武器";
                    _weaponSubTexts[pair.Key].color = new Color(0.28f, 0.19f, 0.02f, 1f);
                }
                else if (pair.Value.interactable)
                {
                    image.color = OwnedCardBg;
                    if (border != null) border.color = OwnedCardBorder;
                    if (label != null) label.color = TextPrimary;
                    var defItem = WeaponCatalog.Find(pair.Key);
                    _weaponSubTexts[pair.Key].text = defItem != null
                        ? (defItem.archetype == WeaponArchetype.Gun ? "火枪"
                           : defItem.archetype == WeaponArchetype.Bow ? "弓箭" : "近战")
                        : "";
                    _weaponSubTexts[pair.Key].color = new Color(156f / 255f, 224f / 255f, 232f / 255f, 0.90f);
                }
            }

            var def = WeaponCatalog.Find(_selectedWeaponId);
            if (def != null && _selectedText != null)
                _selectedText.text = "当前开局武器：" + def.displayName;
        }

        // ---- font & procedural UI sprites (0 extra disk assets) ---------------

        private void ResolveUiFont()
        {
            try
            {
                var dynamicFont = Font.CreateDynamicFontFromOSFont(PreferredOsFonts, 32);
                if (dynamicFont != null)
                {
                    _uiFont = dynamicFont;
                    _ownsUiFont = true;
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[StartScreen] OS CJK font creation failed ({e.Message}); falling back to LegacyRuntime.");
            }

            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _ownsUiFont = false;
        }

        private T TrackAsset<T>(T asset) where T : UnityEngine.Object
        {
            if (asset != null) _ownedAssets.Add(asset);
            return asset;
        }

        private Sprite ToSprite(Texture2D tex)
        {
            TrackAsset(tex);
            return TrackAsset(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect));
        }

        private Sprite ToSlicedSprite(Texture2D tex, Vector4 border)
        {
            TrackAsset(tex);
            return TrackAsset(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, border));
        }

        private void BuildUiSprites()
        {
            _circleSprite = ToSprite(CreateCircleTexture(64));
            _glowSprite = ToSprite(CreateGlowTexture(64));
            _topScrimSprite = ToSprite(CreateCubicGradientTexture(64, true));
            _bottomScrimSprite = ToSprite(CreateCubicGradientTexture(64, false));
            _bottomBarSprite = ToSprite(CreateBottomBarGradientTexture(108));
            _verticalDividerSprite = ToSprite(CreateVerticalFadeLineTexture(64));
            _accentRuleSprite = ToSprite(CreateAccentRuleTexture(128));
            _bannerFadeSprite = ToSprite(CreateBannerHorizontalFadeTexture(128));
            _wordmarkSprite = ToSprite(CreateWordmarkTexture(460, 204));

            _scifiBtnPrimarySprite = ToSprite(CreateSciFiChamferButtonTexture(
                (int)LoginBtnWidth, (int)LoginBtnHeight, LoginBtnChamfer,
                new Color(10f / 255f, 22f / 255f, 36f / 255f, 1f),
                new Color(18f / 255f, 44f / 255f, 64f / 255f, 1f),
                222f / 255f,
                new Color(56f / 255f, 226f / 255f, 255f / 255f, 1f),
                245f / 255f, 1.0f, true));

            _scifiBtnGlassSprite = ToSprite(CreateSciFiChamferButtonTexture(
                (int)LoginBtnWidth, (int)LoginBtnHeight, LoginBtnChamfer,
                new Color(10f / 255f, 24f / 255f, 38f / 255f, 1f),
                new Color(14f / 255f, 30f / 255f, 46f / 255f, 1f),
                97f / 255f,
                new Color(96f / 255f, 208f / 255f, 245f / 255f, 1f),
                210f / 255f, 0.72f, false));

            _avatarFrameSprite = ToSprite(CreateAvatarFrameTexture(136));
            _xpTrackSprite = ToSprite(CreateXpTrackTexture(260, 16));
            _xpFillSprite = ToSprite(CreateXpFillTexture(254, 10));
            _shieldSprite = ToSprite(CreateLevelShieldTexture(96, 108));
            _modePillSprite = ToSprite(CreateModePillTexture(288, 56));
            _playFrameSprite = ToSprite(CreatePlayFrameTexture(360));
            _playCoreSprite = ToSprite(CreatePlayCoreTexture(276));
            _playCausticSprite = ToSprite(CreatePlayCausticTexture(192));

            var hexBorder = new Vector4(24f, 24f, 24f, 24f);
            _hexCardSprite = ToSlicedSprite(CreateHexFrameTexture(96, false), hexBorder);
            _hexBorderSprite = ToSlicedSprite(CreateHexFrameTexture(96, true), hexBorder);

            foreach (IconKind kind in Enum.GetValues(typeof(IconKind)))
            {
                var sz = kind == IconKind.EventChest ? 112 : 96;
                _icons[kind] = ToSprite(CreateVectorIconTexture(kind, sz));
            }
        }

        // ---- procedural texture generators ------------------------------------

        private static Texture2D MakeRgbaTex(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }

        private static Texture2D CreateCircleTexture(int size)
        {
            var tex = MakeRgbaTex(size, size);
            var pixels = new Color[size * size];
            var half = (size - 1) * 0.5f;
            var aa = 2.4f / size;

            for (var y = 0; y < size; y++)
            {
                var ny = (y - half) / half;
                for (var x = 0; x < size; x++)
                {
                    var nx = (x - half) / half;
                    var a = Mathf.Clamp01((1f - Mathf.Sqrt(nx * nx + ny * ny)) / aa);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateGlowTexture(int size)
        {
            var tex = MakeRgbaTex(size, size);
            var pixels = new Color[size * size];
            var half = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                var ny = (y - half) / half;
                for (var x = 0; x < size; x++)
                {
                    var nx = (x - half) / half;
                    var d = Mathf.Sqrt(nx * nx + ny * ny);
                    var a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.0f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateCubicGradientTexture(int height, bool opaqueAtTop)
        {
            var tex = MakeRgbaTex(2, height);
            var pixels = new Color[2 * height];
            for (var y = 0; y < height; y++)
            {
                var t = (float)y / (height - 1);
                var s = opaqueAtTop ? t : (1f - t);
                var a = s * s * (3f - 2f * s);
                a *= a;
                var c = new Color(1f, 1f, 1f, a);
                pixels[y * 2] = c;
                pixels[y * 2 + 1] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateBottomBarGradientTexture(int height)
        {
            var tex = MakeRgbaTex(2, height);
            var pixels = new Color[2 * height];
            var topCol = new Color(14f / 255f, 24f / 255f, 38f / 255f, 0.90f);
            var botCol = new Color(7f / 255f, 12f / 255f, 21f / 255f, 0.96f);
            for (var y = 0; y < height; y++)
            {
                var t = (float)y / (height - 1);
                var c = Color.Lerp(botCol, topCol, t);
                pixels[y * 2] = c;
                pixels[y * 2 + 1] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateVerticalFadeLineTexture(int height)
        {
            var tex = MakeRgbaTex(2, height);
            var pixels = new Color[2 * height];
            for (var y = 0; y < height; y++)
            {
                var a = Mathf.Sin((y + 0.5f) / height * Mathf.PI);
                var c = new Color(1f, 1f, 1f, a * a);
                pixels[y * 2] = c;
                pixels[y * 2 + 1] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateAccentRuleTexture(int width)
        {
            var tex = MakeRgbaTex(width, 2);
            var pixels = new Color[width * 2];
            for (var x = 0; x < width; x++)
            {
                var u = (float)x / (width - 1);
                var a = Mathf.Pow(1f - u, 1.35f) * Mathf.Clamp01(u * 14f);
                var col = Color.Lerp(GoldBright, CyanGlow, u * 0.45f);
                col.a = a * 0.85f;
                pixels[x] = col;
                pixels[width + x] = col;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateBannerHorizontalFadeTexture(int width)
        {
            var tex = MakeRgbaTex(width, 2);
            var pixels = new Color[width * 2];
            for (var x = 0; x < width; x++)
            {
                var u = (float)x / (width - 1);
                var reveal = Mathf.Pow(Mathf.Clamp01((u - 0.06f) / 0.50f), 1.25f);
                var c = new Color(1f, 1f, 1f, 1f - reveal);
                pixels[x] = c;
                pixels[width + x] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // ---- Sculpted Chiseled Architectural Wordmark ("JP" / "GAME") --------

        private static readonly Vector2[] WmJHook =
        {
            new Vector2(10f, 60f), new Vector2(28f, 60f), new Vector2(34f, 72f), new Vector2(56f, 72f),
            new Vector2(68f, 72f), new Vector2(56f, 90f), new Vector2(22f, 90f), new Vector2(10f, 76f)
        };
        private static readonly Vector2[] WmPSpur =
        {
            new Vector2(88f, 10f), new Vector2(114f, 10f), new Vector2(114f, 90f),
            new Vector2(94f, 90f), new Vector2(94f, 20f)
        };
        private static readonly Vector2[] WmALegL =
        {
            new Vector2(154f, 106f), new Vector2(174f, 106f), new Vector2(142f, 190f), new Vector2(118f, 190f)
        };
        private static readonly Vector2[] WmALegR =
        {
            new Vector2(158f, 106f), new Vector2(178f, 106f), new Vector2(214f, 190f), new Vector2(190f, 190f)
        };
        private static readonly Vector2[] WmMSpur =
        {
            new Vector2(224f, 106f), new Vector2(252f, 106f), new Vector2(252f, 190f),
            new Vector2(230f, 190f), new Vector2(230f, 118f)
        };
        private static readonly Vector2[] WmMArmL =
        {
            new Vector2(238f, 106f), new Vector2(258f, 106f), new Vector2(290f, 162f), new Vector2(278f, 174f)
        };
        private static readonly Vector2[] WmMArmR =
        {
            new Vector2(310f, 106f), new Vector2(330f, 106f), new Vector2(290f, 174f), new Vector2(278f, 162f)
        };
        private static readonly Vector2[] WmESpur =
        {
            new Vector2(352f, 106f), new Vector2(380f, 106f), new Vector2(380f, 190f),
            new Vector2(358f, 190f), new Vector2(358f, 118f)
        };
        private static readonly Vector2[] WmETop =
        {
            new Vector2(372f, 106f), new Vector2(444f, 106f), new Vector2(436f, 124f), new Vector2(372f, 124f)
        };
        private static readonly Vector2[] WmEMid =
        {
            new Vector2(372f, 140f), new Vector2(428f, 140f), new Vector2(420f, 157f), new Vector2(372f, 157f)
        };

        private static float SampleWordmarkSd(float x, float yTop)
        {
            var p = new Vector2(x, yTop);

            // Row 1: "J P" (yTop 10..90)
            var dJTop = SdChamferBox(p - new Vector2(42f, 18f), new Vector2(28f, 8f), 2f);
            var dJStem = SdChamferBox(p - new Vector2(60f, 44f), new Vector2(10f, 34f), 2f);
            var dJHook = SdPolygon(p, WmJHook);
            var dJ = Mathf.Min(dJTop, Mathf.Min(dJStem, dJHook));

            var dPStem = SdPolygon(p, WmPSpur);
            var dPBowl = Mathf.Max(
                SdChamferBox(p - new Vector2(130f, 36f), new Vector2(34f, 26f), 11f),
                -SdChamferBox(p - new Vector2(128f, 36f), new Vector2(18f, 10f), 3f));
            var dP = Mathf.Min(dPStem, dPBowl);

            // Row 2: "G A M E" (yTop 106..190)
            var dGOuter = SdChamferBox(p - new Vector2(56f, 148f), new Vector2(46f, 42f), 14f);
            var dGInner = -SdChamferBox(p - new Vector2(60f, 148f), new Vector2(30f, 24f), 5f);
            var dGGap = -SdChamferBox(p - new Vector2(90f, 137f), new Vector2(22f, 10f), 0f);
            var dGFrame = Mathf.Max(Mathf.Max(dGOuter, dGInner), dGGap);
            var dGBar = SdChamferBox(p - new Vector2(80f, 155f), new Vector2(22f, 8f), 2f);
            var dGLeg = SdChamferBox(p - new Vector2(92f, 169f), new Vector2(10f, 21f), 2f);
            var dG = Mathf.Min(dGFrame, Mathf.Min(dGBar, dGLeg));

            var dABar = SdChamferBox(p - new Vector2(166f, 160f), new Vector2(24f, 8f), 0f);
            var dA = Mathf.Min(Mathf.Min(SdPolygon(p, WmALegL), SdPolygon(p, WmALegR)), dABar);

            var dMLegR = SdChamferBox(p - new Vector2(327f, 148f), new Vector2(11f, 42f), 2f);
            var dM = Mathf.Min(
                Mathf.Min(SdPolygon(p, WmMSpur), dMLegR),
                Mathf.Min(SdPolygon(p, WmMArmL), SdPolygon(p, WmMArmR)));

            var dEBot = SdChamferBox(p - new Vector2(408f, 181f), new Vector2(36f, 9f), 2f);
            var dE = Mathf.Min(
                Mathf.Min(SdPolygon(p, WmESpur), dEBot),
                Mathf.Min(SdPolygon(p, WmETop), SdPolygon(p, WmEMid)));

            return Mathf.Min(Mathf.Min(dJ, dP), Mathf.Min(Mathf.Min(dG, dA), Mathf.Min(dM, dE)));
        }

        private static Texture2D CreateWordmarkTexture(int w, int h)
        {
            var tex = MakeRgbaTex(w, h);
            var pixels = new Color[w * h];

            var platTop = new Color(247f / 255f, 243f / 255f, 232f / 255f, 1f);
            var champMid = new Color(227f / 255f, 204f / 255f, 160f / 255f, 1f);
            var creaseMid = new Color(178f / 255f, 145f / 255f, 86f / 255f, 1f);
            var warmBounce = new Color(222f / 255f, 195f / 255f, 140f / 255f, 1f);
            var bronzeBot = new Color(157f / 255f, 127f / 255f, 73f / 255f, 1f);
            var contourCol = new Color(8f / 255f, 16f / 255f, 26f / 255f, 1f);

            for (var py = 0; py < h; py++)
            {
                var yTop = (h - 1) - py;
                var rowGrad = yTop < 98
                    ? Mathf.Clamp01((yTop - 10f) / 80f)
                    : Mathf.Clamp01((yTop - 106f) / 84f);

                Color metalBase;
                if (rowGrad < 0.48f)
                    metalBase = Color.Lerp(platTop, champMid, rowGrad / 0.48f);
                else if (rowGrad < 0.56f)
                    metalBase = Color.Lerp(champMid, creaseMid, (rowGrad - 0.48f) / 0.08f);
                else if (rowGrad < 0.78f)
                    metalBase = Color.Lerp(warmBounce, champMid, (rowGrad - 0.56f) / 0.22f);
                else
                    metalBase = Color.Lerp(champMid, bronzeBot, (rowGrad - 0.78f) / 0.22f);

                for (var px = 0; px < w; px++)
                {
                    var sd = SampleWordmarkSd(px, yTop);
                    var sdShadow = SampleWordmarkSd(px - 3.5f, yTop - 4.5f);
                    var outCol = Color.clear;

                    // Soft drop shadow
                    var shCov = Mathf.Clamp01((2.2f - sdShadow) * 0.28f);
                    if (shCov > 0.002f)
                        outCol = AlphaOver(outCol, new Color(0f, 0f, 0f, 0.78f * shCov));

                    // Crisp dark obsidian outer contour (1.5px outside glyph edge)
                    var outerCov = Mathf.Clamp01(1.9f - sd);
                    if (outerCov > 0.001f)
                        outCol = AlphaOver(outCol, new Color(contourCol.r, contourCol.g, contourCol.b, outerCov));

                    // Brushed metallic fill + directional 3D chiseled bevel lighting
                    var fillCov = Mathf.Clamp01(0.6f - sd);
                    if (fillCov > 0.001f)
                    {
                        var sdLight = SampleWordmarkSd(px - 1.2f, yTop - 1.2f);
                        var bevel = Mathf.Clamp((sdLight - sd) * 0.45f, -0.28f, 0.34f);
                        var c = metalBase;
                        c.r = Mathf.Clamp01(c.r + bevel * 0.75f);
                        c.g = Mathf.Clamp01(c.g + bevel * 0.72f);
                        c.b = Mathf.Clamp01(c.b + bevel * 0.62f);
                        c.a = fillCov;
                        outCol = AlphaOver(outCol, c);
                    }

                    pixels[py * w + px] = outCol;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>
        /// Renders the v4 sci-fi chamfered/angled neon login button (exact 640x62 body
        /// inside 684x106): outer neon bloom, gradient fill with subtle tactical
        /// micro-scanlines, 4.5px inner Hextech micro-hairline, crisp neon outline,
        /// bright corner speculars, optional gold accent ticks, and side slanted pips.
        /// </summary>
        private static Texture2D CreateSciFiChamferButtonTexture(
            int cw, int ch, int pad,
            Color fillTop, Color fillBot, float fillAlpha,
            Color neon, float borderAlpha, float glowStrength, bool isPrimary)
        {
            var tex = MakeRgbaTex(cw, ch);
            var pixels = new Color[cw * ch];

            var bw = cw - pad * 2f;
            var bh = ch - pad * 2f;
            var hx = bw * 0.5f;
            var hy = bh * 0.5f;
            var cx = (cw - 1) * 0.5f;
            var cy = (ch - 1) * 0.5f;
            const float cutBig = 18f;
            const float cutSm = 7f;
            const float invSqrt2 = 0.70710678f;

            var bright = new Color(
                Mathf.Min(1f, neon.r + 0.35f),
                Mathf.Min(1f, neon.g + 0.29f),
                Mathf.Min(1f, neon.b + 0.22f), 1f);

            for (var py = 0; py < ch; py++)
            {
                var dy = py - cy;
                var vTopToBot = Mathf.Clamp01((hy - dy) / bh);

                for (var px = 0; px < cw; px++)
                {
                    var dx = px - cx;

                    var dBox = Mathf.Max(Mathf.Abs(dx) - hx, Mathf.Abs(dy) - hy);
                    var dTl = ((-dx + dy) - (hx + hy - cutBig)) * invSqrt2;
                    var dBr = ((dx - dy) - (hx + hy - cutBig)) * invSqrt2;
                    var dTr = ((dx + dy) - (hx + hy - cutSm)) * invSqrt2;
                    var dBl = ((-dx - dy) - (hx + hy - cutSm)) * invSqrt2;

                    var sd = Mathf.Max(dBox, Mathf.Max(Mathf.Max(dTl, dBr), Mathf.Max(dTr, dBl)));

                    // 1. Outer neon glow
                    var outCol = Color.clear;
                    var glowDist = Mathf.Abs(sd);
                    var glowA = Mathf.Exp(-(glowDist * glowDist) / 72f) * 0.54f * glowStrength;
                    if (glowA > 0.002f)
                        outCol = AlphaOver(outCol, new Color(neon.r, neon.g, neon.b, glowA));

                    // 2. Interior gradient fill + bottom neon bounce + tactical scanlines on primary
                    var insideCov = Mathf.Clamp01(0.5f - sd);
                    if (insideCov > 0.001f)
                    {
                        var f = Color.Lerp(fillTop, fillBot, vTopToBot);
                        var nx = dx / hx;
                        var sheen = Mathf.Exp(-(nx * nx) * 3.0f) * Mathf.Pow(vTopToBot, 2.1f) * 0.26f * glowStrength;
                        var scan = isPrimary && ((px + py) & 3) == 0 ? 0.035f : 0f;
                        f.r = Mathf.Clamp01(f.r + neon.r * sheen + scan);
                        f.g = Mathf.Clamp01(f.g + neon.g * sheen + scan);
                        f.b = Mathf.Clamp01(f.b + neon.b * sheen + scan);
                        f.a = fillAlpha * insideCov;
                        outCol = AlphaOver(outCol, f);

                        // 2b. Subtle 4.5px inner Hextech hairline (masked away near side pips)
                        var pipClear = Mathf.Abs(Mathf.Abs(dx) - (hx - 18.5f)) > 9f;
                        if (pipClear)
                        {
                            var innerHair = Mathf.Clamp01(0.95f - Mathf.Abs(sd + 4.5f));
                            if (innerHair > 0.001f)
                                outCol = AlphaOver(outCol, new Color(neon.r, neon.g, neon.b, innerHair * 0.30f * glowStrength));
                        }
                    }

                    // 3. Crisp 2px neon outline
                    var borderCov = Mathf.Clamp01(1.35f - Mathf.Abs(sd));
                    if (borderCov > 0.001f)
                        outCol = AlphaOver(outCol, new Color(neon.r, neon.g, neon.b, borderAlpha * borderCov));

                    // 4. Bright diagonal corner speculars (+ subtle gold accent ticks on Primary)
                    var isTlHighlight = (dx < -hx + cutBig + 52f && dy > hy - cutBig - 2f && Mathf.Abs(sd) < 1.8f);
                    var isBrHighlight = (dx > hx - cutBig - 52f && dy < -hy + cutBig + 2f && Mathf.Abs(sd) < 1.8f);
                    if (isTlHighlight || isBrHighlight)
                    {
                        var hiCov = Mathf.Clamp01(1.8f - Mathf.Abs(sd));
                        var hiCol = isPrimary ? Color.Lerp(bright, GoldBright, 0.35f) : bright;
                        outCol = AlphaOver(outCol, new Color(hiCol.r, hiCol.g, hiCol.b, hiCov));
                    }

                    // 5. Left & right inner slanted parallelogram tech pips
                    if (Mathf.Abs(dy) <= 7.5f)
                    {
                        var slant = dy * (5f / 14f);
                        var pipLeft = Mathf.Abs((dx + hx - 18.5f) - slant) <= 3.2f;
                        var pipRight = Mathf.Abs((dx - hx + 18.5f) - slant) <= 3.2f;
                        if (pipLeft || pipRight)
                            outCol = AlphaOver(outCol, new Color(neon.r, neon.g, neon.b, 0.86f * glowStrength));
                    }

                    pixels[py * cw + px] = outCol;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateAvatarFrameTexture(int d)
        {
            var tex = MakeRgbaTex(d, d);
            var pixels = new Color[d * d];
            var half = (d - 1) * 0.5f;
            var darkChannel = new Color(10f / 255f, 18f / 255f, 28f / 255f, 0.96f);

            for (var py = 0; py < d; py++)
            {
                var dy = py - half;
                for (var px = 0; px < d; px++)
                {
                    var dx = px - half;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var dirLight = (-dx + dy) / Mathf.Max(1f, r * 1.414f);
                    var goldTint = AnisotropicGold(dirLight);
                    var c = Color.clear;

                    var chCov = BandMask(r, 56f, 65f, 1.5f);
                    if (chCov > 0.001f) c = AlphaOver(c, new Color(darkChannel.r, darkChannel.g, darkChannel.b, darkChannel.a * chCov));

                    var outerCov = BandMask(r, 60.5f, 65.5f, 1.5f);
                    if (outerCov > 0.001f) c = AlphaOver(c, new Color(goldTint.r, goldTint.g, goldTint.b, outerCov));

                    var cyanCov = BandMask(r, 55.2f, 57.6f, 1.4f);
                    if (cyanCov > 0.001f) c = AlphaOver(c, new Color(CyanGlow.r, CyanGlow.g, CyanGlow.b, 0.85f * cyanCov));

                    pixels[py * d + px] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateXpTrackTexture(int w, int h)
        {
            var tex = MakeRgbaTex(w, h);
            var pixels = new Color[w * h];
            var cx = (w - 1) * 0.5f;
            var cy = (h - 1) * 0.5f;
            var hx = w * 0.5f - 1.5f;
            var hy = h * 0.5f - 1.5f;
            var fillCol = new Color(14f / 255f, 22f / 255f, 34f / 255f, 0.84f);
            var rimCol = new Color(168f / 255f, 154f / 255f, 118f / 255f, 0.82f);

            for (var py = 0; py < h; py++)
            {
                var dy = py - cy;
                for (var px = 0; px < w; px++)
                {
                    var dx = px - cx;
                    var sd = SdChamferBox(new Vector2(dx, dy), new Vector2(hx, hy), 4.5f);
                    var c = Color.clear;
                    var inCov = Mathf.Clamp01(0.5f - sd);
                    if (inCov > 0.001f) c = AlphaOver(c, new Color(fillCol.r, fillCol.g, fillCol.b, fillCol.a * inCov));
                    var bdCov = Mathf.Clamp01(1.3f - Mathf.Abs(sd));
                    if (bdCov > 0.001f) c = AlphaOver(c, new Color(rimCol.r, rimCol.g, rimCol.b, rimCol.a * bdCov));
                    pixels[py * w + px] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateXpFillTexture(int w, int h)
        {
            var tex = MakeRgbaTex(w, h);
            var pixels = new Color[w * h];
            var cx = (w - 1) * 0.5f;
            var cy = (h - 1) * 0.5f;
            var hx = w * 0.5f - 1f;
            var hy = h * 0.5f - 1f;
            var leftCol = new Color(46f / 255f, 174f / 255f, 224f / 255f, 0.96f);
            var rightCol = new Color(118f / 255f, 234f / 255f, 255f / 255f, 1f);

            for (var py = 0; py < h; py++)
            {
                var dy = py - cy;
                var topHi = py > cy ? 0.12f : 0f;
                for (var px = 0; px < w; px++)
                {
                    var dx = px - cx;
                    var sd = SdChamferBox(new Vector2(dx, dy), new Vector2(hx, hy), 3f);
                    var cov = Mathf.Clamp01(0.5f - sd);
                    var c = Color.Lerp(leftCol, rightCol, (float)px / Mathf.Max(1, w - 1));
                    c.r = Mathf.Clamp01(c.r + topHi);
                    c.g = Mathf.Clamp01(c.g + topHi);
                    c.b = Mathf.Clamp01(c.b + topHi);
                    c.a *= cov;
                    pixels[py * w + px] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static readonly Vector2[] ShieldPoly =
        {
            new Vector2(-0.78f,  0.84f),
            new Vector2( 0.78f,  0.84f),
            new Vector2( 0.78f, -0.14f),
            new Vector2( 0.00f, -0.88f),
            new Vector2(-0.78f, -0.14f),
        };

        private static Texture2D CreateLevelShieldTexture(int w, int h)
        {
            var tex = MakeRgbaTex(w, h);
            var pixels = new Color[w * h];
            var fillTop = new Color(48f / 255f, 82f / 255f, 120f / 255f, 0.98f);
            var fillBot = new Color(22f / 255f, 40f / 255f, 64f / 255f, 0.98f);

            for (var y = 0; y < h; y++)
            {
                var ny = (y / (float)(h - 1)) * 2f - 1f;
                var v = Mathf.Clamp01((ny + 0.88f) / 1.72f);
                var fillBase = Color.Lerp(fillBot, fillTop, v);
                for (var x = 0; x < w; x++)
                {
                    var nx = (x / (float)(w - 1)) * 2f - 1f;
                    var p = new Vector2(nx, ny);
                    var sd = SdPolygon(p, ShieldPoly);
                    var sdSh = SdPolygon(p - new Vector2(0.06f, -0.07f), ShieldPoly);
                    var c = Color.clear;

                    var shCov = Mathf.Clamp01((-sdSh) * 18f);
                    if (shCov > 0.001f) c = AlphaOver(c, new Color(0f, 0f, 0f, 0.50f * shCov));

                    var inCov = Mathf.Clamp01((-sd) * 26f);
                    if (inCov > 0.001f)
                    {
                        // Subtle left/right metallic facet lighting across center ridge
                        var facet = nx < 0f ? 0.05f : -0.04f;
                        var fc = new Color(
                            Mathf.Clamp01(fillBase.r + facet),
                            Mathf.Clamp01(fillBase.g + facet),
                            Mathf.Clamp01(fillBase.b + facet),
                            fillBase.a * inCov);
                        c = AlphaOver(c, fc);
                    }

                    var bdCov = Mathf.Clamp01((0.095f - Mathf.Abs(sd)) * 26f);
                    if (bdCov > 0.001f)
                    {
                        var goldBd = AnisotropicGold(Mathf.Clamp(-nx * 0.7f + ny * 0.7f, -1f, 1f));
                        c = AlphaOver(c, new Color(goldBd.r, goldBd.g, goldBd.b, bdCov));
                    }

                    pixels[y * w + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateModePillTexture(int w, int h)
        {
            var tex = MakeRgbaTex(w, h);
            var pixels = new Color[w * h];
            var hx = w * 0.5f - 2f;
            var hy = h * 0.5f - 2f;
            var cx = (w - 1) * 0.5f;
            var cy = (h - 1) * 0.5f;
            var topCol = new Color(16f / 255f, 44f / 255f, 68f / 255f, 0.92f);
            var botCol = new Color(9f / 255f, 26f / 255f, 42f / 255f, 0.92f);
            var rimCyan = new Color(64f / 255f, 182f / 255f, 224f / 255f, 0.92f);

            for (var y = 0; y < h; y++)
            {
                var dy = y - cy;
                var v = (float)y / Mathf.Max(1, h - 1);
                var fillCol = Color.Lerp(botCol, topCol, v);
                for (var x = 0; x < w; x++)
                {
                    var dx = x - cx;
                    var sd = SdChamferBox(new Vector2(dx, dy), new Vector2(hx, hy), 14f);
                    var c = Color.clear;
                    var inCov = Mathf.Clamp01(0.5f - sd);
                    if (inCov > 0.001f) c = AlphaOver(c, new Color(fillCol.r, fillCol.g, fillCol.b, fillCol.a * inCov));
                    var bdCov = Mathf.Clamp01(1.3f - Mathf.Abs(sd));
                    if (bdCov > 0.001f)
                    {
                        var rim = Color.Lerp(rimCyan, GoldBright, 0.24f * Mathf.Clamp01(v));
                        c = AlphaOver(c, new Color(rim.r, rim.g, rim.b, rim.a * bdCov));
                    }
                    pixels[y * w + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreatePlayFrameTexture(int d)
        {
            var tex = MakeRgbaTex(d, d);
            var pixels = new Color[d * d];
            var half = (d - 1) * 0.5f;
            var darkSpacer = new Color(10f / 255f, 20f / 255f, 32f / 255f, 0.97f);
            var cyanRim = new Color(110f / 255f, 228f / 255f, 255f / 255f, 0.90f);

            for (var y = 0; y < d; y++)
            {
                var dy = y - half;
                for (var x = 0; x < d; x++)
                {
                    var dx = x - half;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var dirLight = (-dx + dy) / Mathf.Max(1f, r * 1.414f);
                    var goldTone = AnisotropicGold(dirLight);
                    var c = Color.clear;

                    var spacer = BandMask(r, 148f, 164f, 1.5f);
                    if (spacer > 0.001f)
                    {
                        var tickCos = Mathf.Abs(Mathf.Cos(Mathf.Atan2(dy, dx) * 4f));
                        var isTick = tickCos > 0.985f && r > 151.5f && r < 160.5f;
                        var sc = isTick ? Color.Lerp(darkSpacer, goldTone, 0.55f) : darkSpacer;
                        c = AlphaOver(c, new Color(sc.r, sc.g, sc.b, darkSpacer.a * spacer));
                    }

                    var outer = BandMask(r, 163.5f, 168.5f, 1.5f);
                    if (outer > 0.001f) c = AlphaOver(c, new Color(goldTone.r, goldTone.g, goldTone.b, 0.98f * outer));

                    var inner = BandMask(r, 143.5f, 149.0f, 1.5f);
                    if (inner > 0.001f) c = AlphaOver(c, new Color(goldTone.r, goldTone.g, goldTone.b, inner));

                    var cyan = BandMask(r, 137.0f, 140.5f, 1.5f);
                    if (cyan > 0.001f) c = AlphaOver(c, new Color(cyanRim.r, cyanRim.g, cyanRim.b, cyanRim.a * cyan));

                    pixels[y * d + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreatePlayCoreTexture(int d)
        {
            var tex = MakeRgbaTex(d, d);
            var pixels = new Color[d * d];
            var half = (d - 1) * 0.5f;

            for (var y = 0; y < d; y++)
            {
                var dy = y - half;
                for (var x = 0; x < d; x++)
                {
                    var dx = x - half;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);
                    var rn = Mathf.Clamp01(dist / half);
                    var rimDark = Mathf.Clamp01(1f - Mathf.Pow(rn, 2.3f));
                    var sheen = Mathf.Exp(-((dx / (half * 0.66f)) * (dx / (half * 0.66f)) +
                                            ((dy + half * 0.27f) / (half * 0.50f)) * ((dy + half * 0.27f) / (half * 0.50f))));
                    var arcGlow = Mathf.Exp(-Mathf.Pow((dist - half * 0.88f) / (half * 0.08f), 2f)) *
                                  Mathf.Clamp01(dy / (half * 0.88f));
                    // Subtle recessed bezel vignette near inner edge (r = 126..138)
                    var bezelShadow = Mathf.Lerp(1f, 0.62f, Mathf.SmoothStep(124f, 138f, dist));

                    var r = (10f + 48f * sheen + 22f * rimDark + 115f * arcGlow) / 255f * bezelShadow;
                    var g = (90f + 138f * sheen + 48f * rimDark + 170f * arcGlow) / 255f * bezelShadow;
                    var b = (162f + 92f * sheen + 44f * rimDark + 185f * arcGlow) / 255f * bezelShadow;
                    var a = Mathf.Clamp01((half - dist) / 1.5f);
                    pixels[y * d + x] = new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreatePlayCausticTexture(int d)
        {
            var tex = MakeRgbaTex(d, d);
            var pixels = new Color[d * d];
            var half = (d - 1) * 0.5f;

            for (var y = 0; y < d; y++)
            {
                var dy = y - half;
                for (var x = 0; x < d; x++)
                {
                    var dx = x - half;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);
                    var rn = Mathf.Clamp01(dist / half);
                    var ang = Mathf.Atan2(dy, dx);
                    var w1 = Mathf.Sin(rn * 12.5f + Mathf.Cos(ang * 3f));
                    var w2 = Mathf.Cos(dx * 0.075f + dy * 0.055f) * Mathf.Sin(dx * 0.05f - dy * 0.08f);
                    var wave = Mathf.Clamp01(0.45f + 0.35f * w1 + 0.28f * w2);
                    var fade = Mathf.Clamp01(1f - Mathf.Pow(rn, 2.2f));
                    pixels[y * d + x] = new Color(1f, 1f, 1f, Mathf.Pow(wave, 1.5f) * fade);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateHexFrameTexture(int d, bool borderOnly)
        {
            var tex = MakeRgbaTex(d, d);
            var pixels = new Color[d * d];
            var half = (d - 1) * 0.5f;
            var h = half - 2f;
            const float cut = 14f;

            var topFill = new Color(16f / 255f, 26f / 255f, 42f / 255f, 0.96f);
            var botFill = new Color(8f / 255f, 14f / 255f, 24f / 255f, 0.98f);

            for (var y = 0; y < d; y++)
            {
                var dy = y - half;
                var v = (float)y / Mathf.Max(1, d - 1);
                var fill = Color.Lerp(botFill, topFill, v);

                for (var x = 0; x < d; x++)
                {
                    var dx = x - half;
                    var sd = SdChamferBox(new Vector2(dx, dy), new Vector2(h, h), cut);
                    var c = Color.clear;

                    if (!borderOnly)
                    {
                        var inCov = Mathf.Clamp01(0.5f - sd);
                        if (inCov > 0.001f)
                            c = AlphaOver(c, new Color(fill.r, fill.g, fill.b, fill.a * inCov));

                        var innerLine = Mathf.Clamp01(0.85f - Mathf.Abs(sd + 5.5f));
                        if (innerLine > 0.001f)
                        {
                            var hair = Color.Lerp(GoldHairline, CyanGlow, 0.28f);
                            c = AlphaOver(c, new Color(hair.r, hair.g, hair.b, 0.24f * innerLine));
                        }
                    }

                    var rimCov = Mathf.Clamp01(1.35f - Mathf.Abs(sd));
                    if (rimCov > 0.001f)
                    {
                        var goldTone = borderOnly
                            ? Color.white
                            : AnisotropicGold(Mathf.Clamp((-dx + dy) / Mathf.Max(1f, d * 0.7f), -1f, 1f));
                        c = AlphaOver(c, new Color(goldTone.r, goldTone.g, goldTone.b, rimCov * 0.96f));
                    }

                    pixels[y * d + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Color AnisotropicGold(float lightDir)
        {
            var bright = new Color(246f / 255f, 229f / 255f, 182f / 255f, 1f);
            var mid = new Color(214f / 255f, 184f / 255f, 118f / 255f, 1f);
            var dark = new Color(156f / 255f, 126f / 255f, 70f / 255f, 1f);
            return lightDir >= 0f
                ? Color.Lerp(mid, bright, Mathf.Clamp01(lightDir))
                : Color.Lerp(mid, dark, Mathf.Clamp01(-lightDir));
        }

        // ---- Crisp SDF vector icon rasterizer (96x96, true alpha cutouts) ----

        private static Texture2D CreateVectorIconTexture(IconKind kind, int s)
        {
            var tex = MakeRgbaTex(s, s);
            var pixels = new Color[s * s];
            var aa = 2.4f / s;

            for (var py = 0; py < s; py++)
            {
                var ny = (py / (float)(s - 1)) * 2f - 1f;
                var luster = Mathf.Lerp(0.88f, 1.0f, (ny + 1f) * 0.5f);
                for (var px = 0; px < s; px++)
                {
                    var nx = (px / (float)(s - 1)) * 2f - 1f;
                    pixels[py * s + px] = SampleIconPixel(kind, new Vector2(nx, ny), aa, luster);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static readonly Vector2[] ChatTailPoly =
            { new Vector2(-0.36f, -0.36f), new Vector2(-0.50f, -0.74f), new Vector2(-0.06f, -0.36f) };
        private static readonly Vector2[] EventLidPoly =
            { new Vector2(0f, 0.80f), new Vector2(0.64f, 0.44f), new Vector2(0f, 0.10f), new Vector2(-0.64f, 0.44f) };
        private static readonly Vector2[] EventLeftPoly =
            { new Vector2(-0.64f, 0.44f), new Vector2(0f, 0.10f), new Vector2(0f, -0.82f), new Vector2(-0.58f, -0.44f) };
        private static readonly Vector2[] EventRightPoly =
            { new Vector2(0.64f, 0.44f), new Vector2(0f, 0.10f), new Vector2(0f, -0.82f), new Vector2(0.58f, -0.44f) };
        private static readonly Vector2[] BookmarkRibbonPoly =
        {
            new Vector2(-0.52f, 0.72f), new Vector2(0.52f, 0.72f),
            new Vector2(0.52f, -0.76f), new Vector2(0f, -0.38f), new Vector2(-0.52f, -0.76f)
        };
        private static readonly Vector2[] ShopCoinCenters =
        {
            new Vector2(-0.30f, -0.42f), new Vector2(-0.30f, -0.10f), new Vector2(-0.30f, 0.22f),
            new Vector2( 0.30f, -0.26f), new Vector2( 0.30f,  0.06f), new Vector2( 0.30f, 0.38f),
        };
        private static readonly Vector2[] RankCrestPoly =
        {
            new Vector2(0f, 0.64f), new Vector2(0.54f, 0.36f), new Vector2(0.40f, -0.36f),
            new Vector2(0f, -0.74f), new Vector2(-0.40f, -0.36f), new Vector2(-0.54f, 0.36f)
        };
        private static readonly Vector2[] RankWingLPoly =
            { new Vector2(-0.84f, 0.46f), new Vector2(-0.54f, 0.36f), new Vector2(-0.48f, -0.06f), new Vector2(-0.76f, 0.08f) };
        private static readonly Vector2[] RankWingRPoly =
            { new Vector2(0.84f, 0.46f), new Vector2(0.54f, 0.36f), new Vector2(0.48f, -0.06f), new Vector2(0.76f, 0.08f) };
        private static readonly Vector2[] BagBodyPoly =
        {
            new Vector2(-0.62f, 0.54f), new Vector2(0.62f, 0.54f),
            new Vector2(0.54f, -0.66f), new Vector2(-0.54f, -0.66f)
        };
        private static readonly Vector2[] BagFlapPoly =
            { new Vector2(-0.38f, 0.54f), new Vector2(0f, -0.10f), new Vector2(0.38f, 0.54f) };

        private static Color SampleIconPixel(IconKind kind, Vector2 p, float aa, float luster)
        {
            switch (kind)
            {
                case IconKind.Globe:
                {
                    var dOuter = Mathf.Abs(p.magnitude - 0.70f) - 0.062f;
                    var dMerid = Mathf.Abs(new Vector2(p.x / 0.48f, p.y).magnitude - 0.70f) * 0.65f - 0.048f;
                    var dEq = SdSegment(p, new Vector2(-0.70f, 0f), new Vector2(0.70f, 0f)) - 0.048f;
                    var dLat1 = p.magnitude < 0.70f ? Mathf.Abs(p.y - 0.34f) - 0.040f : 1f;
                    var dLat2 = p.magnitude < 0.70f ? Mathf.Abs(p.y + 0.34f) - 0.040f : 1f;
                    var d = Mathf.Min(Mathf.Min(dOuter, dMerid), Mathf.Min(dEq, Mathf.Min(dLat1, dLat2)));
                    return new Color(luster, luster, luster, SmoothAlpha(d, aa));
                }
                case IconKind.Wrench:
                {
                    var shaft = SdSegment(p, new Vector2(-0.40f, 0.40f), new Vector2(0.56f, -0.56f)) - 0.115f;
                    var head = (p - new Vector2(-0.42f, 0.42f)).magnitude - 0.30f;
                    var notch = SdRoundedBox(Rotate(p - new Vector2(-0.56f, 0.56f), 0.7854f), new Vector2(0.11f, 0.24f), 0.02f);
                    var d = Mathf.Min(shaft, Mathf.Max(head, -notch));
                    return new Color(luster, luster, luster, SmoothAlpha(d, aa));
                }
                case IconKind.Gear:
                {
                    var r = p.magnitude;
                    var ang = Mathf.Atan2(p.y, p.x);
                    var teeth = Mathf.Abs(Mathf.Cos(ang * 4f));
                    var outerR = 0.64f + (teeth > 0.72f ? 0.16f : 0f);
                    var d = Mathf.Max(r - outerR, 0.30f - r);
                    return new Color(luster, luster, luster, SmoothAlpha(d, aa * 1.4f));
                }
                case IconKind.Mail:
                {
                    var body = SdRoundedBox(p, new Vector2(0.74f, 0.52f), 0.08f);
                    var v1 = SdSegment(p, new Vector2(-0.68f, 0.46f), new Vector2(0f, -0.06f)) - 0.065f;
                    var v2 = SdSegment(p, new Vector2(0.68f, 0.46f), new Vector2(0f, -0.06f)) - 0.065f;
                    var cut = SmoothAlpha(Mathf.Min(v1, v2), aa);
                    return new Color(luster, luster, luster, SmoothAlpha(body, aa) * (1f - cut));
                }
                case IconKind.Clipboard:
                {
                    var board = SdRoundedBox(p - new Vector2(0f, -0.05f), new Vector2(0.58f, 0.68f), 0.10f);
                    var clip = SdRoundedBox(p - new Vector2(0f, 0.66f), new Vector2(0.28f, 0.14f), 0.05f);
                    var body = Mathf.Min(board, clip);
                    var chk1 = SdSegment(p, new Vector2(-0.30f, -0.06f), new Vector2(-0.06f, -0.30f)) - 0.068f;
                    var chk2 = SdSegment(p, new Vector2(-0.06f, -0.30f), new Vector2(0.36f, 0.22f)) - 0.068f;
                    var cut = SmoothAlpha(Mathf.Min(chk1, chk2), aa);
                    return new Color(luster, luster, luster, SmoothAlpha(body, aa) * (1f - cut));
                }
                case IconKind.Chat:
                {
                    var box = SdRoundedBox(p - new Vector2(0f, 0.12f), new Vector2(0.72f, 0.50f), 0.14f);
                    var tail = SdPolygon(p, ChatTailPoly);
                    var body = Mathf.Min(box, tail);
                    var d1 = (p - new Vector2(-0.32f, 0.12f)).magnitude - 0.085f;
                    var d2 = (p - new Vector2(0.00f, 0.12f)).magnitude - 0.085f;
                    var d3 = (p - new Vector2(0.32f, 0.12f)).magnitude - 0.085f;
                    var cut = SmoothAlpha(Mathf.Min(d1, Mathf.Min(d2, d3)), aa);
                    return new Color(luster, luster, luster, SmoothAlpha(body, aa) * (1f - cut));
                }
                case IconKind.Friends:
                {
                    var h1 = (p - new Vector2(-0.30f, 0.36f)).magnitude - 0.24f;
                    var b1 = Mathf.Max(new Vector2((p.x + 0.30f) / 1.15f, p.y + 0.50f).magnitude - 0.42f, -0.50f - p.y);
                    var h2 = (p - new Vector2(0.32f, 0.26f)).magnitude - 0.20f;
                    var b2 = Mathf.Max(new Vector2((p.x - 0.32f) / 1.10f, p.y + 0.52f).magnitude - 0.36f, -0.52f - p.y);
                    var d = Mathf.Min(Mathf.Min(h1, b1), Mathf.Min(h2, b2));
                    return new Color(luster, luster, luster, SmoothAlpha(d, aa));
                }
                case IconKind.Diamond:
                {
                    // 3D faceted Wild-Rift Blue Mote crystal
                    var dOuter = SdDiamond(p, 0.68f, 0.86f);
                    var dInner = SdDiamond(p, 0.34f, 0.50f);
                    var outerA = SmoothAlpha(dOuter, aa);
                    if (outerA <= 0.001f) return Color.clear;
                    var leftFacet = new Color(115f / 255f, 232f / 255f, 1f, outerA);
                    var rightFacet = new Color(36f / 255f, 146f / 255f, 230f / 255f, outerA);
                    var c = p.x < 0f ? leftFacet : rightFacet;
                    if (p.y > 0f && p.x < 0f) c = Color.Lerp(c, Color.white, 0.26f);
                    var innerA = SmoothAlpha(dInner, aa);
                    if (innerA > 0.001f)
                        c = AlphaOver(c, new Color(205f / 255f, 248f / 255f, 1f, innerA * 0.92f));
                    return c;
                }
                case IconKind.Core:
                {
                    // Riot-style faceted gold Hextech coin-emblem
                    var dRing = Mathf.Abs(p.magnitude - 0.68f) - 0.085f;
                    var dDia = Mathf.Abs(SdDiamond(p, 0.44f, 0.52f)) - 0.055f;
                    var dCenter = SdDiamond(p, 0.20f, 0.24f);
                    var frameA = SmoothAlpha(Mathf.Min(dRing, dDia), aa);
                    var baseCol = AnisotropicGold(Mathf.Clamp((-p.x + p.y) * 0.7f, -1f, 1f));
                    var c = new Color(baseCol.r, baseCol.g, baseCol.b, frameA);
                    var gemA = SmoothAlpha(dCenter, aa);
                    if (gemA > 0.001f)
                        c = AlphaOver(c, new Color(115f / 255f, 232f / 255f, 1f, gemA));
                    return c;
                }
                case IconKind.Plus:
                {
                    var v = SdSegment(p, new Vector2(0f, -0.62f), new Vector2(0f, 0.62f)) - 0.11f;
                    var h = SdSegment(p, new Vector2(-0.62f, 0f), new Vector2(0.62f, 0f)) - 0.11f;
                    return new Color(luster, luster, luster, SmoothAlpha(Mathf.Min(v, h), aa));
                }
                case IconKind.EventChest:
                {
                    // 3D isometric Hextech chest: lit champagne lid, medium left face, deep right face, cyan crystal
                    var dLid = SdPolygon(p, EventLidPoly);
                    var dLeft = SdPolygon(p, EventLeftPoly);
                    var dRight = SdPolygon(p, EventRightPoly);
                    var dBody = Mathf.Min(dLid, Mathf.Min(dLeft, dRight));
                    var dGem = SdDiamond(p - new Vector2(0f, -0.24f), 0.22f, 0.30f);

                    var c = Color.clear;
                    // Soft cyan ambient aura behind gem
                    var aura = Mathf.Exp(-Vector2.Dot(p - new Vector2(0f, -0.18f), p - new Vector2(0f, -0.18f)) * 4.5f) * 0.28f;
                    if (aura > 0.002f) c = AlphaOver(c, new Color(70f / 255f, 220f / 255f, 1f, aura));

                    var leftA = SmoothAlpha(dLeft, aa);
                    if (leftA > 0.001f) c = AlphaOver(c, new Color(36f / 255f, 54f / 255f, 82f / 255f, leftA));
                    var rightA = SmoothAlpha(dRight, aa);
                    if (rightA > 0.001f) c = AlphaOver(c, new Color(18f / 255f, 28f / 255f, 44f / 255f, rightA));
                    var lidA = SmoothAlpha(dLid, aa);
                    if (lidA > 0.001f) c = AlphaOver(c, new Color(244f / 255f, 226f / 255f, 174f / 255f, lidA));

                    var rim = SmoothAlpha(Mathf.Min(Mathf.Abs(dBody) - 0.045f, Mathf.Abs(dLid) - 0.032f), aa);
                    if (rim > 0.001f) c = AlphaOver(c, new Color(216f / 255f, 186f / 255f, 118f / 255f, rim));

                    var gemA = SmoothAlpha(dGem, aa);
                    if (gemA > 0.001f) c = AlphaOver(c, new Color(92f / 255f, 226f / 255f, 1f, gemA));
                    var gemBd = SmoothAlpha(Mathf.Abs(dGem) - 0.03f, aa);
                    if (gemBd > 0.001f) c = AlphaOver(c, new Color(244f / 255f, 226f / 255f, 174f / 255f, gemBd));
                    return c;
                }
                case IconKind.ModeDiamond:
                {
                    var box = SdRoundedBox(p, new Vector2(0.72f, 0.72f), 0.18f);
                    var dia = SdDiamond(p, 0.44f, 0.48f);
                    var c = Color.clear;
                    var bgA = SmoothAlpha(box, aa);
                    if (bgA > 0.001f) c = AlphaOver(c, new Color(18f / 255f, 56f / 255f, 84f / 255f, 0.94f * bgA));
                    var bdA = SmoothAlpha(Mathf.Abs(box) - 0.06f, aa);
                    if (bdA > 0.001f) c = AlphaOver(c, new Color(105f / 255f, 205f / 255f, 245f / 255f, bdA));
                    var diaA = SmoothAlpha(dia, aa);
                    if (diaA > 0.001f) c = AlphaOver(c, new Color(145f / 255f, 232f / 255f, 1f, diaA));
                    return c;
                }
                case IconKind.BookmarkPlus:
                {
                    var rib = SdPolygon(p, BookmarkRibbonPoly);
                    var v = SdSegment(p - new Vector2(0f, 0.12f), new Vector2(0f, -0.22f), new Vector2(0f, 0.22f)) - 0.07f;
                    var h = SdSegment(p - new Vector2(0f, 0.12f), new Vector2(-0.22f, 0f), new Vector2(0.22f, 0f)) - 0.07f;
                    var cut = SmoothAlpha(Mathf.Min(v, h), aa);
                    return new Color(luster, luster, luster, SmoothAlpha(rib, aa) * (1f - cut));
                }
                case IconKind.NavShop:
                {
                    // Two stacked coin columns with true transparent separation gaps
                    var aOut = 0f;
                    for (var i = 0; i < ShopCoinCenters.Length; i++)
                    {
                        var q = p - ShopCoinCenters[i];
                        var d = (new Vector2(q.x / 0.35f, q.y / 0.145f).magnitude - 1f) * 0.20f;
                        var coinA = SmoothAlpha(d, aa);
                        var isTopInCol = i == 2 || i == 5;
                        if (!isTopInCol)
                        {
                            var qNext = p - ShopCoinCenters[i + 1];
                            var gapD = (new Vector2(qNext.x / 0.37f, qNext.y / 0.175f).magnitude - 1f) * 0.20f;
                            coinA *= (1f - SmoothAlpha(gapD, aa));
                        }
                        aOut = Mathf.Max(aOut, coinA);
                    }
                    return new Color(luster, luster, luster, aOut);
                }
                case IconKind.NavCollection:
                {
                    var card = SdRoundedBox(p, new Vector2(0.56f, 0.72f), 0.10f);
                    var ang = Mathf.Atan2(p.y, p.x);
                    var starR = 0.24f + 0.14f * Mathf.Cos(5f * (ang - Mathf.PI * 0.5f));
                    var cut = SmoothAlpha(p.magnitude - starR, aa);
                    return new Color(luster, luster, luster, SmoothAlpha(card, aa) * (1f - cut));
                }
                case IconKind.NavLoadout:
                {
                    var blade = SdSegment(p, new Vector2(0f, 0.76f), new Vector2(0f, -0.46f)) - 0.095f;
                    var guard = SdSegment(p, new Vector2(-0.34f, -0.32f), new Vector2(0.34f, -0.32f)) - 0.075f;
                    var hilt = SdSegment(p, new Vector2(0f, -0.32f), new Vector2(0f, -0.74f)) - 0.075f;
                    var l1 = SdSegment(p, new Vector2(-0.56f, 0.44f), new Vector2(-0.56f, -0.26f)) - 0.07f;
                    var l2 = SdSegment(p, new Vector2(-0.56f, -0.26f), new Vector2(-0.28f, -0.56f)) - 0.07f;
                    var r1 = SdSegment(p, new Vector2(0.56f, 0.44f), new Vector2(0.56f, -0.26f)) - 0.07f;
                    var r2 = SdSegment(p, new Vector2(0.56f, -0.26f), new Vector2(0.28f, -0.56f)) - 0.07f;
                    var d = Mathf.Min(Mathf.Min(blade, Mathf.Min(guard, hilt)), Mathf.Min(Mathf.Min(l1, l2), Mathf.Min(r1, r2)));
                    return new Color(luster, luster, luster, SmoothAlpha(d, aa));
                }
                case IconKind.NavRank:
                {
                    var crest = SdPolygon(p, RankCrestPoly);
                    var wl = SdPolygon(p, RankWingLPoly);
                    var wr = SdPolygon(p, RankWingRPoly);
                    var body = Mathf.Min(crest, Mathf.Min(wl, wr));
                    var cut = SmoothAlpha((p - new Vector2(0f, 0.04f)).magnitude - 0.22f, aa);
                    return new Color(luster, luster, luster, SmoothAlpha(body, aa) * (1f - cut));
                }
                case IconKind.NavBag:
                {
                    var bag = SdPolygon(p, BagBodyPoly);
                    var handleOuter = Mathf.Abs(new Vector2(p.x / 0.30f, (p.y - 0.54f) / 0.24f).magnitude - 1f) * 0.24f - 0.055f;
                    var handle = p.y >= 0.50f ? handleOuter : 1f;
                    var flap = SdPolygon(p, BagFlapPoly);
                    var clasp = SdDiamond(p - new Vector2(0f, -0.08f), 0.17f, 0.22f);
                    var claspGap = clasp - 0.065f;
                    var flapGap = Mathf.Abs(flap) - 0.045f;
                    var a = SmoothAlpha(Mathf.Min(bag, handle), aa) * (1f - SmoothAlpha(Mathf.Min(flapGap, claspGap), aa));
                    a = Mathf.Max(a, SmoothAlpha(clasp, aa));
                    return new Color(luster, luster, luster, a);
                }
                case IconKind.NavMission:
                {
                    var scroll = SdRoundedBox(p - new Vector2(0.04f, 0.02f), new Vector2(0.54f, 0.60f), 0.10f);
                    var roll = SdRoundedBox(p - new Vector2(-0.14f, -0.52f), new Vector2(0.52f, 0.16f), 0.10f);
                    var ln1 = SdSegment(p, new Vector2(-0.26f, 0.24f), new Vector2(0.34f, 0.24f)) - 0.06f;
                    var ln2 = SdSegment(p, new Vector2(-0.26f, -0.06f), new Vector2(0.22f, -0.06f)) - 0.06f;
                    var cut = SmoothAlpha(Mathf.Min(ln1, ln2), aa);
                    return new Color(luster, luster, luster, SmoothAlpha(Mathf.Min(scroll, roll), aa) * (1f - cut));
                }
                default:
                    return Color.clear;
            }
        }

        // ---- SDF math helpers -------------------------------------------------

        private static float SmoothAlpha(float sd, float aa) => Mathf.Clamp01(0.5f - sd / aa);

        private static float BandMask(float r, float rMin, float rMax, float aa)
        {
            return Mathf.Clamp01((r - rMin) / aa) * Mathf.Clamp01((rMax - r) / aa);
        }

        private static Vector2 Rotate(Vector2 p, float rad)
        {
            var c = Mathf.Cos(rad);
            var s = Mathf.Sin(rad);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }

        private static float SdChamferBox(Vector2 p, Vector2 b, float cut)
        {
            var dBox = Mathf.Max(Mathf.Abs(p.x) - b.x, Mathf.Abs(p.y) - b.y);
            if (cut <= 0f) return dBox;
            const float invSqrt2 = 0.70710678f;
            var dCut = (Mathf.Abs(p.x) + Mathf.Abs(p.y) - (b.x + b.y - cut)) * invSqrt2;
            return Mathf.Max(dBox, dCut);
        }

        private static float SdRoundedBox(Vector2 p, Vector2 b, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x) - b.x + r, Mathf.Abs(p.y) - b.y + r);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) +
                   new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - r;
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            var h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float SdDiamond(Vector2 p, float rx, float ry)
        {
            var ax = Mathf.Abs(p.x) / rx;
            var ay = Mathf.Abs(p.y) / ry;
            return (ax + ay - 1f) * Mathf.Min(rx, ry) * 0.70710678f;
        }

        private static float SdPolygon(Vector2 p, Vector2[] v)
        {
            var d = Vector2.Dot(p - v[0], p - v[0]);
            var s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                var e = v[j] - v[i];
                var w = p - v[i];
                var b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(1e-6f, Vector2.Dot(e, e)));
                d = Mathf.Min(d, Vector2.Dot(b, b));

                var c1 = p.y >= v[i].y;
                var c2 = p.y < v[j].y;
                var c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        private static Color AlphaOver(Color dst, Color src)
        {
            var outA = src.a + dst.a * (1f - src.a);
            if (outA <= 1e-5f) return Color.clear;
            var r = (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA;
            var g = (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA;
            var b = (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA;
            return new Color(r, g, b, outA);
        }

        // ---- UI element builders ----------------------------------------------

        private static void AttachFeedback(Button btn, float pressedScale = 0.96f)
        {
            if (btn == null) return;
            var fb = btn.gameObject.AddComponent<UIButtonFeedback>();
            fb.pressedScale = pressedScale;
        }

        private static GameObject CreateContainer(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            Stretch(rect);
            return go;
        }

        private static GameObject MakePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            Stretch(image.rectTransform);
            return go;
        }

        private static Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            return image;
        }

        private static Image MakeSpriteImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var img = MakeImage(parent, name, color);
            img.sprite = sprite;
            return img;
        }

        private Text MakeText(Transform parent, string name, string text, int size,
            TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = alignment;
            label.color = TextPrimary;
            label.font = _uiFont;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(400f, 60f);
            return label;
        }

        private Button MakeSciFiButton(Transform parent, string name, string text, Sprite bgSprite, Color textColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = bgSprite;
            img.color = Color.white;

            var label = MakeText(go.transform, "Label", text, LoginBtnFontSize, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.color = textColor;
            Stretch(label.rectTransform);
            AddTextShadow(label.gameObject, 1f, -2f, 0.90f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            AttachFeedback(btn, 0.97f);
            return btn;
        }

        private Button MakeBorderlessCircleIconButton(Transform parent, string name, IconKind kind,
            float diameter, float iconSize, Color bgColor, Color iconColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var bg = go.AddComponent<Image>();
            bg.sprite = _circleSprite;
            bg.color = bgColor;
            bg.rectTransform.sizeDelta = new Vector2(diameter, diameter);

            var ico = MakeSpriteImage(go.transform, "Icon", _icons[kind], iconColor);
            ico.raycastTarget = false;
            ico.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            AttachFeedback(btn, 0.92f);
            return btn;
        }

        private Button MakeBareIconButton(Transform parent, string name, IconKind kind, float iconSize, Color iconColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            var shadow = MakeSpriteImage(go.transform, "IconShadow", _icons[kind], new Color(0f, 0f, 0f, 0.48f));
            shadow.raycastTarget = false;
            shadow.rectTransform.anchoredPosition = new Vector2(2f, -2f);
            shadow.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);

            var ico = MakeSpriteImage(go.transform, "Icon", _icons[kind], iconColor);
            ico.raycastTarget = false;
            ico.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = ico;
            AttachFeedback(btn, 0.90f);
            return btn;
        }

        private Button MakeButton(Transform parent, string name, string text,
            Vector2 size, Color color, int fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            if (!string.IsNullOrEmpty(text))
            {
                var label = MakeText(go.transform, "Label", text, fontSize, TextAnchor.MiddleCenter, FontStyle.Bold);
                Stretch(label.rectTransform);
            }
            return button;
        }

        private Button MakeFramedButton(Transform parent, string name, string text,
            Vector2 size, Color bgColor, Color textColor, int fontSize)
        {
            var btn = MakeButton(parent, name, text, size, bgColor, fontSize);
            var bgImg = btn.GetComponent<Image>();
            bgImg.sprite = _hexCardSprite;
            bgImg.type = Image.Type.Sliced;

            var borderImg = MakeSpriteImage(btn.transform, "HextechBorder", _hexBorderSprite, GoldHairline);
            borderImg.type = Image.Type.Sliced;
            borderImg.raycastTarget = false;
            Stretch(borderImg.rectTransform);

            var label = btn.transform.Find("Label")?.GetComponent<Text>();
            if (label != null) label.color = textColor;

            AttachFeedback(btn, 0.95f);
            return btn;
        }

        private Slider MakeSlider(Transform parent, string name, Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var slider = go.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;

            var bg = MakeImage(go.transform, "Background", HairlineSoft);
            Stretch(bg.rectTransform);

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRect.offsetMin = Vector2.zero;
            fillAreaRect.offsetMax = Vector2.zero;

            var fill = MakeImage(fillArea.transform, "Fill", CyanGlow);
            Stretch(fill.rectTransform);
            slider.fillRect = fill.rectTransform;

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            var handleAreaRect = handleArea.AddComponent<RectTransform>();
            Stretch(handleAreaRect);

            var handle = MakeSpriteImage(handleArea.transform, "Handle", _circleSprite, GoldBright);
            handle.rectTransform.sizeDelta = new Vector2(30f, 30f);

            var handleCore = MakeSpriteImage(handle.transform, "HandleCore", _circleSprite,
                new Color(14f / 255f, 24f / 255f, 38f / 255f, 1f));
            handleCore.raycastTarget = false;
            handleCore.rectTransform.sizeDelta = new Vector2(16f, 16f);

            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            return slider;
        }

        private static void AddBorderOutline(GameObject go, Color color, float thickness)
        {
            MakeEdgeStrip(go.transform, "BorderTop", color,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, thickness));
            MakeEdgeStrip(go.transform, "BorderBottom", color,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, thickness));
            MakeEdgeStrip(go.transform, "BorderLeft", color,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(thickness, -thickness * 2f));
            MakeEdgeStrip(go.transform, "BorderRight", color,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(thickness, -thickness * 2f));
        }

        private static void MakeEdgeStrip(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 sizeDelta)
        {
            var img = MakeImage(parent, name, color);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = sizeDelta;
        }

        private static void AddTextShadow(GameObject go, float x = 2f, float y = -2f, float alpha = 0.80f)
        {
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(x, y);
        }

        private static void Place(RectTransform rect, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, Vector2? pivotOverride = null)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            if (pivotOverride.HasValue) rect.pivot = pivotOverride.Value;
            else if (anchorMin == anchorMax) rect.pivot = anchorMin;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        private static void PlaceTopLeft(RectTransform rect, float x, float yFromTop, float w, float h)
        {
            Place(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -yFromTop), new Vector2(w, h), new Vector2(0f, 1f));
        }

        private static void PlaceCenterFromTopLeft(RectTransform rect, float cx, float cyFromTop, float w, float h)
        {
            Place(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(cx, -cyFromTop), new Vector2(w, h), new Vector2(0.5f, 0.5f));
        }

        private static void PlaceCenterFromTopRight(RectTransform rect, float xFromRight, float cyFromTop, float w, float h)
        {
            Place(rect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-xFromRight, -cyFromTop), new Vector2(w, h), new Vector2(0.5f, 0.5f));
        }

        private static void PlaceCenterFromBottomCenter(RectTransform rect, float dx, float yFromBottom, float w, float h)
        {
            Place(rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(dx, yFromBottom), new Vector2(w, h), new Vector2(0.5f, 0.5f));
        }

        private static void PlaceCenterFromBottomLeft(RectTransform rect, float cx, float yFromBottom, float w, float h)
        {
            Place(rect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(cx, yFromBottom), new Vector2(w, h), new Vector2(0.5f, 0.5f));
        }

        private static void PlaceCenterFromBottomRight(RectTransform rect, float xFromRight, float yFromBottom, float w, float h)
        {
            Place(rect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-xFromRight, yFromBottom), new Vector2(w, h), new Vector2(0.5f, 0.5f));
        }

        private static void EnsureBootCamera()
        {
            if (Camera.allCamerasCount > 0) return;
            var camGo = new GameObject("BootClearCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.cullingMask = 0;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.depth = -100f;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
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
