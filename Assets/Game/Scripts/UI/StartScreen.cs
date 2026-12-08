using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using JpGame.Data;

namespace JpGame.UI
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
    /// v4 Front-end LOGIN and HOME screens matched 1:1 to the approved v4
    /// previews, backed by the real-time FrontEndBackdrop (art-login-dusk-v4 /
    /// art-home-day-v4) and procedural anti-aliased SDF vector sprites.
    ///
    /// Preserves all public contracts consumed by Bootstrap, WorldBootstrap
    /// and UIManager (OnStartGame, ShowLogin, ShowHome, Hide,
    /// SetHomeBackdropEnabled, GameStartSettings).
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

        private static readonly Color WordmarkTop = new Color(224f / 255f, 222f / 255f, 212f / 255f, 1f);
        private static readonly Color WordmarkSub = new Color(232f / 255f, 220f / 255f, 184f / 255f, 1f);
        private static readonly Color GoldPrimary = new Color(214f / 255f, 186f / 255f, 124f / 255f, 1f);
        private static readonly Color GoldIcon = new Color(226f / 255f, 198f / 255f, 132f / 255f, 0.98f);
        private static readonly Color GoldNavIcon = new Color(232f / 255f, 214f / 255f, 172f / 255f, 0.98f);
        private static readonly Color GoldBright = new Color(244f / 255f, 226f / 255f, 174f / 255f, 1f);
        private static readonly Color GoldHairline = new Color(172f / 255f, 148f / 255f, 98f / 255f, 0.88f);
        private static readonly Color CyanGlow = new Color(56f / 255f, 226f / 255f, 255f / 255f, 1f);
        private static readonly Color DarkBar = new Color(11f / 255f, 19f / 255f, 30f / 255f, 0.90f);
        private static readonly Color BannerBg = new Color(14f / 255f, 22f / 255f, 34f / 255f, 0.92f);
        private static readonly Color ModalOverlay = new Color(0f, 0f, 0f, 0.66f);
        private static readonly Color ModalCard = new Color(0.07f, 0.10f, 0.16f, 0.96f);
        private static readonly Color OwnedColor = new Color(0.14f, 0.34f, 0.24f, 1f);
        private static readonly Color SelectedColor = new Color(0.92f, 0.74f, 0.28f, 1f);
        private static readonly Color LockedColor = new Color(0.14f, 0.16f, 0.20f, 0.92f);
        private static readonly Color TextPrimary = new Color(248f / 255f, 250f / 255f, 1f, 1f);
        private static readonly Color TextIce = new Color(234f / 255f, 244f / 255f, 252f / 255f, 0.97f);
        private static readonly Color TextMuted = new Color(148f / 255f, 160f / 255f, 172f / 255f, 0.88f);
        private static readonly Color TextDark = new Color(0.08f, 0.09f, 0.10f, 1f);
        private static readonly Color HairlineSoft = new Color(1f, 1f, 1f, 0.12f);

        private const float BottomBarHeight = 108f;
        private const float ToastDuration = 1.8f;

        private enum IconKind
        {
            Globe, Wrench,
            Gear, Mail, Clipboard, Chat, Friends,
            Diamond, Core, Plus,
            EventChest, ModeDiamond,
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
        private Text _toastText;
        private float _toastTimer;

        private Image _playHaloImg;
        private RectTransform _playRippleA;
        private RectTransform _playRippleB;
        private Text _statusNetText;
        private RectTransform _batteryFillRect;
        private Text _selectedText;
        private string _selectedWeaponId = WeaponCatalog.StarterWeaponIds[0];
        private bool _homeBackdropEnabled = true;
        private readonly Dictionary<string, Button> _weaponButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Text> _weaponSubTexts = new Dictionary<string, Text>();

        // Runtime-owned procedural assets (disposed in OnDestroy)
        private Font _uiFont;
        private bool _ownsUiFont;
        private readonly List<UnityEngine.Object> _ownedAssets = new List<UnityEngine.Object>();
        private readonly Dictionary<IconKind, Sprite> _icons = new Dictionary<IconKind, Sprite>();

        private Sprite _circleSprite;
        private Sprite _ringSprite;
        private Sprite _glowSprite;
        private Sprite _topScrimSprite;
        private Sprite _bottomScrimSprite;
        private Sprite _bannerFadeSprite;
        private Sprite _scifiBtnPrimarySprite;
        private Sprite _scifiBtnGlassSprite;
        private Sprite _shieldSprite;
        private Sprite _modePillSprite;
        private Sprite _playFrameSprite;
        private Sprite _playCoreSprite;
        private Sprite _playCausticSprite;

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

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastObj != null) _toastObj.SetActive(false);
            }

            if (_homePanel != null && _homePanel.activeSelf)
            {
                var t = Time.unscaledTime;
                if (_playHaloImg != null)
                {
                    var pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.1f);
                    var c = new Color(60f / 255f, 185f / 255f, 235f / 255f, Mathf.Lerp(0.24f, 0.42f, pulse));
                    _playHaloImg.color = c;
                    var s = Mathf.Lerp(0.98f, 1.04f, pulse);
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

        // ---- LOGIN SCREEN (1:1 v4 approved) -----------------------------------

        private GameObject BuildLoginPage(Transform parent)
        {
            var root = CreateContainer(parent, "LoginPage");

            // Soft top & bottom atmospheric scrims
            var topScrim = MakeSpriteImage(root.transform, "TopScrim", _topScrimSprite,
                new Color(6f / 255f, 12f / 255f, 20f / 255f, 0.38f));
            topScrim.raycastTarget = false;
            topScrim.rectTransform.anchorMin = new Vector2(0f, 1f);
            topScrim.rectTransform.anchorMax = new Vector2(1f, 1f);
            topScrim.rectTransform.pivot = new Vector2(0.5f, 1f);
            topScrim.rectTransform.anchoredPosition = Vector2.zero;
            topScrim.rectTransform.sizeDelta = new Vector2(0f, 250f);

            var botScrim = MakeSpriteImage(root.transform, "BottomScrim", _bottomScrimSprite,
                new Color(5f / 255f, 10f / 255f, 18f / 255f, 0.65f));
            botScrim.raycastTarget = false;
            botScrim.rectTransform.anchorMin = new Vector2(0f, 0f);
            botScrim.rectTransform.anchorMax = new Vector2(1f, 0f);
            botScrim.rectTransform.pivot = new Vector2(0.5f, 0f);
            botScrim.rectTransform.anchoredPosition = Vector2.zero;
            botScrim.rectTransform.sizeDelta = new Vector2(0f, 340f);

            // Monumental 3-line stacked Wordmark (~1/4 top-left, no gold underline, overflow enabled)
            var tJp = MakeText(root.transform, "WordmarkJP", "JP", 96, TextAnchor.UpperLeft, FontStyle.Bold);
            tJp.color = WordmarkTop;
            PlaceTopLeft(tJp.rectTransform, 56f, 24f, 340f, 124f);
            AddTextShadow(tJp.gameObject, 3f, -4f, 0.88f);

            var tGame = MakeText(root.transform, "WordmarkGAME", "GAME", 104, TextAnchor.UpperLeft, FontStyle.Bold);
            tGame.color = WordmarkTop;
            PlaceTopLeft(tGame.rectTransform, 56f, 114f, 480f, 134f);
            AddTextShadow(tGame.gameObject, 3f, -4f, 0.88f);

            var tSub = MakeText(root.transform, "WordmarkSub", "现代都市物语", 54, TextAnchor.UpperLeft, FontStyle.Bold);
            tSub.color = WordmarkSub;
            PlaceTopLeft(tSub.rectTransform, 58f, 222f, 560f, 86f);
            AddTextShadow(tSub.gameObject, 2f, -3f, 0.88f);

            // Top-right version text
            var verText = MakeText(root.transform, "VersionText",
                "App v" + Application.version, 19, TextAnchor.UpperRight, FontStyle.Normal);
            verText.color = new Color(148f / 255f, 160f / 255f, 172f / 255f, 0.84f);
            Place(verText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-44f, -28f), new Vector2(420f, 34f));
            AddTextShadow(verText.gameObject, 1f, -1f, 0.60f);

            // Top-right 2 borderless dark translucent circles + low-key grey vector icons
            var langBtn = MakeBorderlessCircleIconButton(root.transform, "LangButton", IconKind.Globe,
                64f, 34f, new Color(12f / 255f, 20f / 255f, 28f / 255f, 0.58f),
                new Color(132f / 255f, 144f / 255f, 154f / 255f, 0.86f));
            PlaceCenterFromTopRight((RectTransform)langBtn.transform, 82f, 148f, 64f, 64f);
            langBtn.onClick.AddListener(() => ShowToast("当前语言：简体中文"));

            var repairBtn = MakeBorderlessCircleIconButton(root.transform, "RepairButton", IconKind.Wrench,
                64f, 34f, new Color(12f / 255f, 20f / 255f, 28f / 255f, 0.58f),
                new Color(132f / 255f, 144f / 255f, 154f / 255f, 0.86f));
            PlaceCenterFromTopRight((RectTransform)repairBtn.transform, 82f, 242f, 64f, 64f);
            repairBtn.onClick.AddListener(() => ShowToast("资源校验通过 · 无需修复"));

            // Bottom-center hint ABOVE Button 1
            var hint = MakeText(root.transform, "GuestHint", "游客模式 · 无需注册", 22, TextAnchor.MiddleCenter);
            hint.color = new Color(214f / 255f, 224f / 255f, 234f / 255f, 0.95f);
            PlaceCenterFromBottomCenter(hint.rectTransform, 0f, 352f, 480f, 36f);
            AddTextShadow(hint.gameObject, 2f, -2f, 0.92f);

            // Button 1: 快速开始 (Sci-Fi chamfered dark tech gradient + electric cyan neon edge)
            var quickBtn = MakeSciFiButton(root.transform, "QuickStartButton", "快速开始",
                _scifiBtnPrimarySprite, GoldBright);
            PlaceCenterFromBottomCenter((RectTransform)quickBtn.transform, 0f, 293f, 684f, 106f);
            quickBtn.onClick.AddListener(ShowHome);

            // Button 2: 进入城市 (Sci-Fi chamfered semi-transparent glass + softer cyan neon edge)
            var enterBtn = MakeSciFiButton(root.transform, "EnterCityButton", "进入城市",
                _scifiBtnGlassSprite, TextIce);
            PlaceCenterFromBottomCenter((RectTransform)enterBtn.transform, 0f, 195f, 684f, 106f);
            enterBtn.onClick.AddListener(ShowHome);

            // Bottom copyright single line
            var copy = MakeText(root.transform, "CopyrightText",
                "© 2026 JP GAME. 现代都市物语 · 健康游戏忠告：抵制不良游戏，拒绝盗版游戏，合理安排时间。",
                15, TextAnchor.MiddleCenter);
            copy.color = new Color(132f / 255f, 144f / 255f, 156f / 255f, 0.78f);
            PlaceCenterFromBottomCenter(copy.rectTransform, 0f, 76f, 1280f, 28f);
            AddTextShadow(copy.gameObject, 1f, -1f, 0.72f);

            return root;
        }

        // ---- HOME SCREEN (1:1 v4 approved) ------------------------------------

        private GameObject BuildHomePage(Transform parent)
        {
            var root = CreateContainer(parent, "HomePage");

            // Soft top gradient scrim for bare floating HUD
            var topScrim = MakeSpriteImage(root.transform, "HomeTopScrim", _topScrimSprite,
                new Color(8f / 255f, 16f / 255f, 28f / 255f, 0.49f));
            topScrim.raycastTarget = false;
            topScrim.rectTransform.anchorMin = new Vector2(0f, 1f);
            topScrim.rectTransform.anchorMax = new Vector2(1f, 1f);
            topScrim.rectTransform.pivot = new Vector2(0.5f, 1f);
            topScrim.rectTransform.anchoredPosition = Vector2.zero;
            topScrim.rectTransform.sizeDelta = new Vector2(0f, 150f);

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
            // Circular avatar (d=116, gold outer ring d=128, NO '1' badge on avatar ring)
            var avatarHolder = new GameObject("AvatarHolder");
            avatarHolder.transform.SetParent(parent, false);
            var ahRect = avatarHolder.AddComponent<RectTransform>();
            PlaceCenterFromTopLeft(ahRect, 96f, 86f, 128f, 128f);

            var dropSh = MakeSpriteImage(avatarHolder.transform, "AvatarShadow", _circleSprite, new Color(0f, 0f, 0f, 0.36f));
            dropSh.raycastTarget = false;
            dropSh.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            dropSh.rectTransform.sizeDelta = new Vector2(130f, 130f);

            var innerBg = MakeSpriteImage(avatarHolder.transform, "AvatarInnerBg", _circleSprite,
                new Color(12f / 255f, 22f / 255f, 34f / 255f, 1f));
            innerBg.raycastTarget = false;
            innerBg.rectTransform.sizeDelta = new Vector2(120f, 120f);

            // Masked hero portrait cropped directly from HomeArtTexture (zero GetPixels, ASTC-safe)
            var maskGo = new GameObject("AvatarMask");
            maskGo.transform.SetParent(avatarHolder.transform, false);
            var maskImg = maskGo.AddComponent<Image>();
            maskImg.sprite = _circleSprite;
            maskImg.color = Color.white;
            maskImg.raycastTarget = false;
            maskImg.rectTransform.sizeDelta = new Vector2(116f, 116f);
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
                var uvH = 0.24f;
                var uvW = Mathf.Clamp(uvH / Mathf.Max(0.01f, aspect), 0.01f, 1f);
                var uvX = Mathf.Clamp(0.495f - uvW * 0.5f, 0f, 1f - uvW);
                var uvY = Mathf.Clamp((1f - 0.145f) - uvH * 0.5f, 0f, 1f - uvH);
                faceRaw.texture = homeTex;
                faceRaw.color = Color.white;
                faceRaw.uvRect = new Rect(uvX, uvY, uvW, uvH);
            }
            else
            {
                faceRaw.color = new Color(0.18f, 0.30f, 0.44f, 1f);
            }

            var goldRing = MakeSpriteImage(avatarHolder.transform, "AvatarGoldRing", _ringSprite, GoldPrimary);
            goldRing.raycastTarget = true;
            goldRing.rectTransform.sizeDelta = new Vector2(128f, 128f);

            var avatarBtn = avatarHolder.AddComponent<Button>();
            avatarBtn.targetGraphic = goldRing;
            avatarBtn.onClick.AddListener(() => ShowToast("指挥官：一缕清风 · Lv.1"));

            // Bare floating Nickname
            var nameText = MakeText(parent, "PlayerName", "一缕清风", 30, TextAnchor.UpperLeft, FontStyle.Bold);
            nameText.color = TextPrimary;
            PlaceTopLeft(nameText.rectTransform, 176f, 36f, 280f, 44f);
            AddTextShadow(nameText.gameObject, 2f, -2f, 0.75f);

            // Sleek XP bar (256x14, 32% cyan fill)
            var xpBg = MakeImage(parent, "XpBarTrack", new Color(18f / 255f, 26f / 255f, 38f / 255f, 0.78f));
            xpBg.raycastTarget = false;
            PlaceTopLeft(xpBg.rectTransform, 176f, 84f, 256f, 14f);
            AddBorderOutline(xpBg.gameObject, new Color(130f / 255f, 146f / 255f, 164f / 255f, 0.70f), 1.5f);

            var xpFill = MakeImage(xpBg.transform, "XpBarFill", new Color(72f / 255f, 202f / 255f, 240f / 255f, 0.94f));
            xpFill.raycastTarget = false;
            xpFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            xpFill.rectTransform.anchorMax = new Vector2(0.32f, 1f);
            xpFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            xpFill.rectTransform.offsetMax = new Vector2(0f, -2f);

            // Single Level Shield Crest '1' hanging BELOW XP bar (ONLY ONE '1' on screen)
            var shield = MakeSpriteImage(parent, "LevelShield", _shieldSprite, Color.white);
            shield.raycastTarget = false;
            PlaceCenterFromTopLeft(shield.rectTransform, 202f, 134f, 44f, 50f);

            var lvlText = MakeText(shield.transform, "LevelNumber", "1", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            lvlText.color = new Color(246f / 255f, 240f / 255f, 214f / 255f, 1f);
            lvlText.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            lvlText.rectTransform.sizeDelta = new Vector2(40f, 36f);
            AddTextShadow(lvlText.gameObject, 1f, -2f, 0.85f);
        }

        private void BuildHomeTopCenterCurrencies(Transform parent)
        {
            // Bare gold '!' badge
            var bangGo = new GameObject("NoticeBang");
            bangGo.transform.SetParent(parent, false);
            var bangImg = bangGo.AddComponent<Image>();
            bangImg.sprite = _circleSprite;
            bangImg.color = new Color(230f / 255f, 184f / 255f, 72f / 255f, 0.96f);
            PlaceCenterFromTopLeft(bangImg.rectTransform, 646f, 56f, 34f, 34f);

            var bangText = MakeText(bangGo.transform, "BangLabel", "!", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            bangText.color = new Color(20f / 255f, 26f / 255f, 36f / 255f, 1f);
            Stretch(bangText.rectTransform);

            var bangBtn = bangGo.AddComponent<Button>();
            bangBtn.targetGraphic = bangImg;
            bangBtn.onClick.AddListener(() => ShowToast("欢迎来到现代都市物语"));

            // Bare floating currency 1: Diamond + 0
            var diaIcon = MakeSpriteImage(parent, "CurrencyDiamondIcon", _icons[IconKind.Diamond], Color.white);
            diaIcon.raycastTarget = false;
            PlaceCenterFromTopLeft(diaIcon.rectTransform, 735f, 56f, 34f, 34f);

            var diaVal = MakeText(parent, "CurrencyDiamondVal", "0", 28, TextAnchor.MiddleLeft, FontStyle.Bold);
            diaVal.color = TextPrimary;
            Place(diaVal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(758f, -56f), new Vector2(64f, 38f), new Vector2(0f, 0.5f));
            AddTextShadow(diaVal.gameObject, 2f, -2f, 0.82f);

            // Bare floating currency 2: Gold Core + 0
            var coreIcon = MakeSpriteImage(parent, "CurrencyCoreIcon", _icons[IconKind.Core], Color.white);
            coreIcon.raycastTarget = false;
            PlaceCenterFromTopLeft(coreIcon.rectTransform, 828f, 56f, 32f, 32f);

            var coreVal = MakeText(parent, "CurrencyCoreVal", "0", 28, TextAnchor.MiddleLeft, FontStyle.Bold);
            coreVal.color = TextPrimary;
            Place(coreVal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(852f, -56f), new Vector2(64f, 38f), new Vector2(0f, 0.5f));
            AddTextShadow(coreVal.gameObject, 2f, -2f, 0.82f);

            // Bare gold '+' button
            var plusBtn = MakeBareIconButton(parent, "CurrencyPlusButton", IconKind.Plus, 28f, GoldIcon);
            PlaceCenterFromTopLeft((RectTransform)plusBtn.transform, 908f, 56f, 36f, 36f);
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
                var btn = MakeBareIconButton(parent, item.Name, item.Kind, 38f, GoldIcon);
                PlaceCenterFromTopRight((RectTransform)btn.transform, xFromRight, 56f, 52f, 52f);
                var action = item.Action;
                btn.onClick.AddListener(() => action());
            }

            // Bare WiFi + battery indicator far top-right
            _statusNetText = MakeText(parent, "DeviceNetText", "WiFi", 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            _statusNetText.color = new Color(218f / 255f, 224f / 255f, 232f / 255f, 0.88f);
            PlaceCenterFromTopRight(_statusNetText.rectTransform, 78f, 42f, 76f, 28f);
            AddTextShadow(_statusNetText.gameObject, 1f, -1f, 0.72f);

            var batFrame = MakeImage(parent, "BatteryFrame", new Color(0f, 0f, 0f, 0.18f));
            batFrame.raycastTarget = false;
            PlaceCenterFromTopRight(batFrame.rectTransform, 80f, 71f, 40f, 18f);
            AddBorderOutline(batFrame.gameObject, new Color(188f / 255f, 200f / 255f, 210f / 255f, 0.84f), 2f);

            var batFill = MakeImage(batFrame.transform, "BatteryFill",
                new Color(112f / 255f, 218f / 255f, 126f / 255f, 0.92f));
            batFill.raycastTarget = false;
            batFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            batFill.rectTransform.anchorMax = new Vector2(0.78f, 1f);
            batFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            batFill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            _batteryFillRect = batFill.rectTransform;

            var batTip = MakeImage(parent, "BatteryTip", new Color(188f / 255f, 200f / 255f, 210f / 255f, 0.84f));
            batTip.raycastTarget = false;
            PlaceCenterFromTopRight(batTip.rectTransform, 58f, 71f, 4f, 8f);
        }

        private void BuildHomeLeftShortcuts(Transform parent)
        {
            // Bare floating 3D-styled activity chest emblem (NO black circle) + bare '活动' label
            var eventGo = new GameObject("ActivityButton");
            eventGo.transform.SetParent(parent, false);
            var eventRect = eventGo.AddComponent<RectTransform>();
            PlaceCenterFromTopLeft(eventRect, 105f, 326f, 104f, 128f);

            var chestImg = MakeSpriteImage(eventGo.transform, "EventChestIcon", _icons[IconKind.EventChest], Color.white);
            chestImg.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            chestImg.rectTransform.sizeDelta = new Vector2(82f, 82f);

            var eventLabel = MakeText(eventGo.transform, "ActivityLabel", "活动", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            eventLabel.color = new Color(244f / 255f, 246f / 255f, 250f / 255f, 0.98f);
            eventLabel.rectTransform.anchoredPosition = new Vector2(0f, -46f);
            eventLabel.rectTransform.sizeDelta = new Vector2(96f, 34f);
            AddTextShadow(eventLabel.gameObject, 1f, -2f, 0.80f);

            var eventBtn = eventGo.AddComponent<Button>();
            eventBtn.targetGraphic = chestImg;
            eventBtn.onClick.AddListener(() => ShowToast("都市补给活动进行中"));

            // Subtle bottom-left mini [+] bookmark button
            var bmGo = new GameObject("BookmarkButton");
            bmGo.transform.SetParent(parent, false);
            var bmBg = bmGo.AddComponent<Image>();
            bmBg.color = new Color(14f / 255f, 22f / 255f, 34f / 255f, 0.52f);
            PlaceCenterFromBottomLeft(bmBg.rectTransform, 94f, 175f, 64f, 54f);
            AddBorderOutline(bmGo, new Color(170f / 255f, 182f / 255f, 194f / 255f, 0.45f), 1f);

            var bmInner = MakeImage(bmGo.transform, "BookmarkFrame", new Color(0f, 0f, 0f, 0f));
            bmInner.raycastTarget = false;
            bmInner.rectTransform.sizeDelta = new Vector2(20f, 30f);
            AddBorderOutline(bmInner.gameObject, new Color(228f / 255f, 214f / 255f, 178f / 255f, 0.86f), 2f);

            var bmPlus = MakeText(bmGo.transform, "BookmarkPlus", "+", 18, TextAnchor.MiddleCenter, FontStyle.Bold);
            bmPlus.color = new Color(228f / 255f, 214f / 255f, 178f / 255f, 0.86f);
            Stretch(bmPlus.rectTransform);

            var bmBtn = bmGo.AddComponent<Button>();
            bmBtn.targetGraphic = bmBg;
            bmBtn.onClick.AddListener(() => ShowToast("快捷收藏已记录"));
        }

        private void BuildHomeTargetBanner(Transform parent)
        {
            // Top-right horizontal target banner (464x112): dark navy left + blended hero portrait right
            var bannerShadow = MakeImage(parent, "TargetBannerShadow", new Color(0f, 0f, 0f, 0.37f));
            bannerShadow.raycastTarget = false;
            Place(bannerShadow.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -138f), new Vector2(464f, 112f), new Vector2(1f, 1f));

            var bannerGo = new GameObject("TargetBanner");
            bannerGo.transform.SetParent(parent, false);
            var bannerBg = bannerGo.AddComponent<Image>();
            bannerBg.color = BannerBg;
            Place(bannerBg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-44f, -132f), new Vector2(464f, 112f), new Vector2(1f, 1f));
            AddBorderOutline(bannerGo, new Color(196f / 255f, 172f / 255f, 118f / 255f, 0.92f), 2f);

            // Right-side cropped hero portrait (210x112) + horizontal gradient fade overlay (ASTC-safe GPU uvRect)
            var thumbHolder = new GameObject("BannerThumb");
            thumbHolder.transform.SetParent(bannerGo.transform, false);
            var thumbRaw = thumbHolder.AddComponent<RawImage>();
            thumbRaw.raycastTarget = false;
            thumbRaw.rectTransform.anchorMin = new Vector2(1f, 0f);
            thumbRaw.rectTransform.anchorMax = new Vector2(1f, 1f);
            thumbRaw.rectTransform.pivot = new Vector2(1f, 0.5f);
            thumbRaw.rectTransform.anchoredPosition = Vector2.zero;
            thumbRaw.rectTransform.sizeDelta = new Vector2(210f, 0f);

            var homeTex = _backdrop != null ? _backdrop.HomeArtTexture : null;
            if (homeTex != null)
            {
                var aspect = (float)homeTex.width / Mathf.Max(1, homeTex.height);
                const float uvW = 0.25f;
                var uvH = Mathf.Clamp(uvW * aspect * (112f / 210f), 0.01f, 1f);
                var tx0 = Mathf.Clamp(0.495f - uvW * 0.5f, 0f, 1f - uvW);
                var ty0 = Mathf.Clamp((1f - 0.175f) - uvH * 0.5f, 0f, 1f - uvH);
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

            var sub = MakeText(bannerGo.transform, "TargetSub", "Lv.2 阶段目标", 20, TextAnchor.UpperLeft);
            sub.color = new Color(188f / 255f, 198f / 255f, 212f / 255f, 0.94f);
            PlaceTopLeft(sub.rectTransform, 20f, 18f, 260f, 30f);
            AddTextShadow(sub.gameObject, 1f, -2f, 0.80f);

            var title = MakeText(bannerGo.transform, "TargetTitle", "抵达商业街 · 解锁新区域", 24,
                TextAnchor.UpperLeft, FontStyle.Bold);
            title.color = TextPrimary;
            PlaceTopLeft(title.rectTransform, 20f, 50f, 320f, 38f);
            AddTextShadow(title.gameObject, 2f, -2f, 0.85f);

            var bannerBtn = bannerGo.AddComponent<Button>();
            bannerBtn.targetGraphic = bannerBg;
            bannerBtn.onClick.AddListener(() => ShowToast("阶段目标：进入城市并抵达商业街"));
        }

        private void BuildHomeBottomBar(Transform parent)
        {
            // Short icon-only bottom bar (108px, ZERO text labels)
            var bar = MakeImage(parent, "BottomNavBar", DarkBar);
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bar.rectTransform.anchorMax = new Vector2(1f, 0f);
            bar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(0f, BottomBarHeight);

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
                    var div = MakeImage(slotGo.transform, "NavDiv_" + i, new Color(95f / 255f, 112f / 255f, 134f / 255f, 0.30f));
                    div.raycastTarget = false;
                    Place(div.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                        Vector2.zero, new Vector2(1f, 60f), new Vector2(0.5f, 0.5f));
                }

                var btn = MakeBareIconButton(slotGo.transform, slot.Name, slot.Kind, 50f, GoldNavIcon);
                var btnRect = (RectTransform)btn.transform;
                btnRect.anchorMin = new Vector2(0.5f, 0.5f);
                btnRect.anchorMax = new Vector2(0.5f, 0.5f);
                btnRect.anchoredPosition = Vector2.zero;
                btnRect.sizeDelta = new Vector2(180f, 92f);
                var action = slot.Action;
                btn.onClick.AddListener(() => action());

                if (slot.HasDot)
                {
                    var dot = MakeSpriteImage(btn.transform, "MissionDot", _circleSprite,
                        new Color(252f / 255f, 226f / 255f, 138f / 255f, 1f));
                    dot.raycastTarget = false;
                    dot.rectTransform.anchoredPosition = new Vector2(26f, 28f);
                    dot.rectTransform.sizeDelta = new Vector2(16f, 16f);
                }
            }
        }

        private void BuildHomeModePillAndPlayOrb(Transform parent)
        {
            // Compact rounded mode pill tucked directly left of the Play orb (294x58)
            var pillGo = new GameObject("ModePillButton");
            pillGo.transform.SetParent(parent, false);
            var pillImg = pillGo.AddComponent<Image>();
            pillImg.sprite = _modePillSprite;
            pillImg.color = Color.white;
            PlaceCenterFromBottomRight(pillImg.rectTransform, 509f, 189f, 294f, 58f);

            var modeIcon = MakeSpriteImage(pillGo.transform, "ModeIcon", _icons[IconKind.ModeDiamond], Color.white);
            modeIcon.raycastTarget = false;
            modeIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            modeIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            modeIcon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            modeIcon.rectTransform.anchoredPosition = new Vector2(35f, 0f);
            modeIcon.rectTransform.sizeDelta = new Vector2(34f, 34f);

            var modeLabel = MakeText(pillGo.transform, "ModeLabel", "进入城市", 24, TextAnchor.MiddleLeft, FontStyle.Bold);
            modeLabel.color = new Color(240f / 255f, 246f / 255f, 252f / 255f, 1f);
            modeLabel.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            modeLabel.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            modeLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            modeLabel.rectTransform.anchoredPosition = new Vector2(66f, 0f);
            modeLabel.rectTransform.sizeDelta = new Vector2(210f, 40f);
            AddTextShadow(modeLabel.gameObject, 1f, -2f, 0.80f);

            var pillBtn = pillGo.AddComponent<Button>();
            pillBtn.targetGraphic = pillImg;
            pillBtn.onClick.AddListener(OpenBackpack);

            // Huge animated '开始' orb (360x360 with halo, 336 outer ring, rises halfway above bottom bar)
            var playGo = new GameObject("StartPlayOrb");
            playGo.transform.SetParent(parent, false);
            var playRect = playGo.AddComponent<RectTransform>();
            PlaceCenterFromBottomRight(playRect, 204f, 164f, 360f, 360f);

            // 1. Breathing cyan outer halo
            _playHaloImg = MakeSpriteImage(playGo.transform, "PlayHalo", _glowSprite,
                new Color(60f / 255f, 185f / 255f, 235f / 255f, 0.34f));
            _playHaloImg.raycastTarget = false;
            _playHaloImg.rectTransform.sizeDelta = new Vector2(396f, 396f);

            // 2. Deep water-blue core + real-time rotating caustic water ripples (self-masked smooth SDF alpha, zero stencil)
            var coreImg = MakeSpriteImage(playGo.transform, "PlayCore", _playCoreSprite, Color.white);
            coreImg.raycastTarget = true;
            coreImg.rectTransform.sizeDelta = new Vector2(276f, 276f);

            var rippleA = MakeSpriteImage(playGo.transform, "WaterRippleA", _playCausticSprite,
                new Color(115f / 255f, 232f / 255f, 1f, 0.34f));
            rippleA.raycastTarget = false;
            rippleA.rectTransform.sizeDelta = new Vector2(272f, 272f);
            _playRippleA = rippleA.rectTransform;

            var rippleB = MakeSpriteImage(playGo.transform, "WaterRippleB", _playCausticSprite,
                new Color(80f / 255f, 210f / 255f, 1f, 0.24f));
            rippleB.raycastTarget = false;
            rippleB.rectTransform.sizeDelta = new Vector2(268f, 268f);
            _playRippleB = rippleB.rectTransform;

            // 3. Multi-ring gold/navy/cyan metallic bezel frame
            var frameImg = MakeSpriteImage(playGo.transform, "PlayBezelFrame", _playFrameSprite, Color.white);
            frameImg.raycastTarget = false;
            Stretch(frameImg.rectTransform);

            // 4. Bold '开始' label
            var playText = MakeText(playGo.transform, "PlayLabel", "开始", 56, TextAnchor.MiddleCenter, FontStyle.Bold);
            playText.color = new Color(248f / 255f, 252f / 255f, 1f, 1f);
            Stretch(playText.rectTransform);
            AddTextShadow(playText.gameObject, 2f, -3f, 0.86f);

            var playBtn = playGo.AddComponent<Button>();
            playBtn.targetGraphic = coreImg;
            playBtn.onClick.AddListener(() => OnStartGame?.Invoke(_selectedWeaponId));
        }

        // ---- PRESERVED MODALS (Backpack + Settings + Toast) -------------------

        private GameObject BuildBackpackPanel(Transform parent)
        {
            var overlay = MakePanel(parent, "BackpackPanel", ModalOverlay);

            var card = MakeImage(overlay.transform, "BackpackCard", ModalCard);
            card.rectTransform.sizeDelta = new Vector2(980f, 580f);
            AddBorderOutline(card.gameObject, GoldHairline, 2f);

            var title = MakeText(card.transform, "BackpackTitle", "武器背包", 36, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.color = GoldBright;
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(34f, -24f), new Vector2(300f, 48f));

            var hint = MakeText(card.transform, "BackpackHint",
                "点选已拥有的武器，作为进入城市时的开局武器", 22, TextAnchor.MiddleLeft);
            hint.color = TextMuted;
            Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(34f, -72f), new Vector2(680f, 32f));

            var closeBtn = MakeFramedButton(card.transform, "CloseBackpack", "关闭",
                new Vector2(120f, 50f), LockedColor, GoldHairline, 24);
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -24f), new Vector2(120f, 50f));
            closeBtn.onClick.AddListener(() => _backpackPanel.SetActive(false));

            var gridGo = new GameObject("WeaponGrid");
            gridGo.transform.SetParent(card.transform, false);
            var gridRect = gridGo.AddComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(0.5f, 0.5f);
            gridRect.anchorMax = new Vector2(0.5f, 0.5f);
            gridRect.sizeDelta = new Vector2(912f, 396f);
            gridRect.anchoredPosition = new Vector2(0f, -22f);

            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(170f, 88f);
            grid.spacing = new Vector2(10f, 10f);
            grid.padding = new RectOffset(6, 6, 6, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            foreach (var def in WeaponCatalog.All)
            {
                var id = def.id;
                var owned = Array.IndexOf(WeaponCatalog.StarterWeaponIds, id) >= 0;
                var button = MakeButton(gridGo.transform, "Weapon_" + id,
                    def.displayName, new Vector2(170f, 88f),
                    owned ? OwnedColor : LockedColor, 30);
                var sub = MakeText(button.transform, "Sub", owned ? "" : "未解锁", 18, TextAnchor.MiddleCenter);
                sub.color = TextMuted;
                Place(sub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 6f), new Vector2(156f, 26f));
                button.interactable = owned;
                if (owned) button.onClick.AddListener(() => SelectWeapon(id));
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

            var card = MakeImage(panel.transform, "SettingsCard", ModalCard);
            card.rectTransform.sizeDelta = new Vector2(580f, 420f);
            AddBorderOutline(card.gameObject, GoldHairline, 2f);

            var title = MakeText(card.transform, "SettingsTitle", "设置", 36, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.color = GoldBright;
            title.rectTransform.anchoredPosition = new Vector2(0f, 154f);
            title.rectTransform.sizeDelta = new Vector2(300f, 50f);

            var volumeLabel = MakeText(card.transform, "VolumeLabel", "音量", 26, TextAnchor.MiddleLeft);
            Place(volumeLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(48f, 66f), new Vector2(90f, 44f));

            var slider = MakeSlider(card.transform, "VolumeSlider",
                new Vector2(54f, 66f), new Vector2(390f, 32f));
            slider.value = AudioListener.volume;
            slider.onValueChanged.AddListener(v => AudioListener.volume = v);

            var backToLogin = MakeFramedButton(card.transform, "BackToLogin", "返回登录",
                new Vector2(210f, 68f), LockedColor, GoldHairline, 26);
            ((RectTransform)backToLogin.transform).anchoredPosition = new Vector2(-118f, -132f);
            backToLogin.onClick.AddListener(ShowLogin);

            var close = MakeFramedButton(card.transform, "CloseSettings", "关闭",
                new Vector2(210f, 68f), OwnedColor, GoldBright, 26);
            ((RectTransform)close.transform).anchoredPosition = new Vector2(118f, -132f);
            close.onClick.AddListener(() => _settingsPanel.SetActive(false));

            panel.SetActive(false);
            return panel;
        }

        private void BuildToast(Transform parent)
        {
            var bg = MakeImage(parent, "FrontEndToast", DarkBar);
            bg.raycastTarget = false;
            Place(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(520f, 54f));
            AddBorderOutline(bg.gameObject, GoldHairline, 1.5f);

            _toastText = MakeText(bg.transform, "ToastText", "", 24, TextAnchor.MiddleCenter);
            _toastText.color = GoldBright;
            Stretch(_toastText.rectTransform);

            _toastObj = bg.gameObject;
            _toastObj.SetActive(false);
        }

        private void ShowToast(string message)
        {
            if (_toastObj == null || _toastText == null) return;
            _toastText.text = message;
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
                var label = pair.Value.GetComponentInChildren<Text>();
                if (pair.Key == _selectedWeaponId)
                {
                    image.color = SelectedColor;
                    label.color = TextDark;
                    _weaponSubTexts[pair.Key].text = "开局武器";
                    _weaponSubTexts[pair.Key].color = new Color(0.32f, 0.24f, 0.04f, 1f);
                }
                else if (pair.Value.interactable)
                {
                    image.color = OwnedColor;
                    label.color = TextPrimary;
                    _weaponSubTexts[pair.Key].text = "";
                }
            }

            var def = WeaponCatalog.Find(_selectedWeaponId);
            if (def != null && _selectedText != null)
                _selectedText.text = "开局武器：" + def.displayName;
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
            return TrackAsset(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect));
        }

        private void BuildUiSprites()
        {
            _circleSprite = ToSprite(CreateCircleTexture(64, false));
            _ringSprite = ToSprite(CreateCircleTexture(128, true));
            _glowSprite = ToSprite(CreateGlowTexture(64));
            _topScrimSprite = ToSprite(CreateVerticalGradientTexture(64, true));
            _bottomScrimSprite = ToSprite(CreateVerticalGradientTexture(64, false));
            _bannerFadeSprite = ToSprite(CreateBannerHorizontalFadeTexture(128));

            _scifiBtnPrimarySprite = ToSprite(CreateSciFiChamferButtonTexture(
                684, 106, 22,
                new Color(10f / 255f, 22f / 255f, 34f / 255f, 1f),
                new Color(18f / 255f, 40f / 255f, 56f / 255f, 1f),
                216f / 255f,
                new Color(56f / 255f, 226f / 255f, 255f / 255f, 1f),
                245f / 255f, 1.0f));

            _scifiBtnGlassSprite = ToSprite(CreateSciFiChamferButtonTexture(
                684, 106, 22,
                new Color(12f / 255f, 26f / 255f, 40f / 255f, 1f),
                new Color(16f / 255f, 34f / 255f, 52f / 255f, 1f),
                106f / 255f,
                new Color(96f / 255f, 208f / 255f, 245f / 255f, 1f),
                210f / 255f, 0.72f));

            _shieldSprite = ToSprite(CreateLevelShieldTexture(88, 100));
            _modePillSprite = ToSprite(CreateModePillTexture(294, 58));
            _playFrameSprite = ToSprite(CreatePlayFrameTexture(360));
            _playCoreSprite = ToSprite(CreatePlayCoreTexture(276));
            _playCausticSprite = ToSprite(CreatePlayCausticTexture(192));

            foreach (IconKind kind in Enum.GetValues(typeof(IconKind)))
            {
                var sz = kind == IconKind.EventChest ? 96 : 64;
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

        private static Texture2D CreateCircleTexture(int size, bool ringOnly)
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
                    var r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a;
                    if (ringOnly)
                    {
                        var outer = Mathf.Clamp01((1f - r) / aa);
                        var inner = Mathf.Clamp01((r - 0.91f) / aa);
                        a = outer * inner;
                    }
                    else
                    {
                        a = Mathf.Clamp01((1f - r) / aa);
                    }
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
                    var a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.9f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateVerticalGradientTexture(int height, bool opaqueAtTop)
        {
            var tex = MakeRgbaTex(2, height);
            var pixels = new Color[2 * height];
            for (var y = 0; y < height; y++)
            {
                var t = (float)y / (height - 1);
                var a = opaqueAtTop ? Mathf.Pow(t, 1.55f) : Mathf.Pow(1f - t, 1.55f);
                var c = new Color(1f, 1f, 1f, a);
                pixels[y * 2] = c;
                pixels[y * 2 + 1] = c;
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
                // Solid navy on left (0..0.06), smooth fade to transparent by 0.56
                var reveal = Mathf.Pow(Mathf.Clamp01((u - 0.06f) / 0.50f), 1.25f);
                var c = new Color(1f, 1f, 1f, 1f - reveal);
                pixels[x] = c;
                pixels[width + x] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>
        /// Renders the approved v4 sci-fi chamfered/angled neon login button:
        /// 45-deg cut corners (18px TL/BR, 7px TR/BL), soft outer neon bloom,
        /// vertical tech gradient fill with subtle bottom sheen, crisp neon outline,
        /// bright corner specular lines, and left/right slanted tech pips.
        /// </summary>
        private static Texture2D CreateSciFiChamferButtonTexture(
            int cw, int ch, int pad,
            Color fillTop, Color fillBot, float fillAlpha,
            Color neon, float borderAlpha, float glowStrength)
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
                // Unity y=0 is bottom; map to dy > 0 at top
                var dy = py - cy;
                var vTopToBot = Mathf.Clamp01((hy - dy) / bh);

                for (var px = 0; px < cw; px++)
                {
                    var dx = px - cx;

                    // Exact signed distance to asymmetric chamfered octagon
                    var dBox = Mathf.Max(Mathf.Abs(dx) - hx, Mathf.Abs(dy) - hy);
                    // TL corner: (-hx, +hy) big cut; BR corner: (+hx, -hy) big cut
                    var dTl = ((-dx + dy) - (hx + hy - cutBig)) * invSqrt2;
                    var dBr = ((dx - dy) - (hx + hy - cutBig)) * invSqrt2;
                    // TR corner: (+hx, +hy) small cut; BL corner: (-hx, -hy) small cut
                    var dTr = ((dx + dy) - (hx + hy - cutSm)) * invSqrt2;
                    var dBl = ((-dx - dy) - (hx + hy - cutSm)) * invSqrt2;

                    var sd = Mathf.Max(dBox, Mathf.Max(Mathf.Max(dTl, dBr), Mathf.Max(dTr, dBl)));

                    // 1. Outer neon glow
                    var outCol = new Color(0f, 0f, 0f, 0f);
                    var glowDist = Mathf.Abs(sd);
                    var glowA = Mathf.Exp(-(glowDist * glowDist) / 72f) * 0.52f * glowStrength;
                    if (glowA > 0.002f)
                        outCol = AlphaOver(outCol, new Color(neon.r, neon.g, neon.b, glowA));

                    // 2. Interior gradient fill + bottom neon bounce
                    var insideCov = Mathf.Clamp01(0.5f - sd);
                    if (insideCov > 0.001f)
                    {
                        var f = Color.Lerp(fillTop, fillBot, vTopToBot);
                        var nx = dx / hx;
                        var sheen = Mathf.Exp(-(nx * nx) * 3.2f) * Mathf.Pow(vTopToBot, 2.2f) * 0.24f * glowStrength;
                        f.r = Mathf.Clamp01(f.r + neon.r * sheen);
                        f.g = Mathf.Clamp01(f.g + neon.g * sheen);
                        f.b = Mathf.Clamp01(f.b + neon.b * sheen);
                        f.a = fillAlpha * insideCov;
                        outCol = AlphaOver(outCol, f);
                    }

                    // 3. Crisp 2px neon outline
                    var borderCov = Mathf.Clamp01(1.35f - Mathf.Abs(sd));
                    if (borderCov > 0.001f)
                        outCol = AlphaOver(outCol, new Color(neon.r, neon.g, neon.b, borderAlpha * borderCov));

                    // 4. Bright diagonal corner specular highlights (TL & BR)
                    var isTlHighlight = (dx < -hx + cutBig + 52f && dy > hy - cutBig - 2f && Mathf.Abs(sd) < 1.8f);
                    var isBrHighlight = (dx > hx - cutBig - 52f && dy < -hy + cutBig + 2f && Mathf.Abs(sd) < 1.8f);
                    if (isTlHighlight || isBrHighlight)
                    {
                        var hiCov = Mathf.Clamp01(1.8f - Mathf.Abs(sd));
                        outCol = AlphaOver(outCol, new Color(bright.r, bright.g, bright.b, hiCov));
                    }

                    // 5. Left & right inner slanted parallelogram tech pips
                    if (Mathf.Abs(dy) <= 7.5f)
                    {
                        var slant = dy * (5f / 14f);
                        var pipLeft = Mathf.Abs((dx + hx - 18.5f) - slant) <= 3.2f;
                        var pipRight = Mathf.Abs((dx - hx + 18.5f) - slant) <= 3.2f;
                        if (pipLeft || pipRight)
                            outCol = AlphaOver(outCol, new Color(neon.r, neon.g, neon.b, 0.82f * glowStrength));
                    }

                    pixels[py * cw + px] = outCol;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateLevelShieldTexture(int w, int h)
        {
            var tex = MakeRgbaTex(w, h);
            var pixels = new Color[w * h];
            var fillCol = new Color(36f / 255f, 62f / 255f, 92f / 255f, 0.96f);
            var borderCol = new Color(212f / 255f, 196f / 255f, 152f / 255f, 1f);

            // Shield polygon in normalized [-1, 1] space (y up)
            var poly = new[]
            {
                new Vector2(-0.78f,  0.84f),
                new Vector2( 0.78f,  0.84f),
                new Vector2( 0.78f, -0.14f),
                new Vector2( 0.00f, -0.88f),
                new Vector2(-0.78f, -0.14f),
            };

            for (var y = 0; y < h; y++)
            {
                var ny = (y / (float)(h - 1)) * 2f - 1f;
                for (var x = 0; x < w; x++)
                {
                    var nx = (x / (float)(w - 1)) * 2f - 1f;
                    var p = new Vector2(nx, ny);
                    var sd = SdPolygon(p, poly);
                    var sdSh = SdPolygon(p - new Vector2(0.06f, -0.07f), poly);
                    var c = new Color(0f, 0f, 0f, 0f);
                    var shCov = Mathf.Clamp01((-sdSh) * 18f);
                    if (shCov > 0.001f) c = AlphaOver(c, new Color(0f, 0f, 0f, 0.45f * shCov));
                    var inCov = Mathf.Clamp01((-sd) * 26f);
                    if (inCov > 0.001f) c = AlphaOver(c, new Color(fillCol.r, fillCol.g, fillCol.b, fillCol.a * inCov));
                    var bdCov = Mathf.Clamp01((0.09f - Mathf.Abs(sd)) * 26f);
                    if (bdCov > 0.001f) c = AlphaOver(c, new Color(borderCol.r, borderCol.g, borderCol.b, bdCov));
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
            var rad = hy;
            var cx = (w - 1) * 0.5f;
            var cy = (h - 1) * 0.5f;
            var fillCol = new Color(12f / 255f, 34f / 255f, 54f / 255f, 0.88f);
            var borderCol = new Color(58f / 255f, 168f / 255f, 212f / 255f, 0.92f);

            for (var y = 0; y < h; y++)
            {
                var dy = y - cy;
                for (var x = 0; x < w; x++)
                {
                    var dx = x - cx;
                    var sd = SdRoundedBox(new Vector2(dx, dy), new Vector2(hx, hy), rad);
                    var c = new Color(0f, 0f, 0f, 0f);
                    var inCov = Mathf.Clamp01(0.5f - sd);
                    if (inCov > 0.001f) c = AlphaOver(c, new Color(fillCol.r, fillCol.g, fillCol.b, fillCol.a * inCov));
                    var bdCov = Mathf.Clamp01(1.3f - Mathf.Abs(sd));
                    if (bdCov > 0.001f) c = AlphaOver(c, new Color(borderCol.r, borderCol.g, borderCol.b, borderCol.a * bdCov));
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

            var goldOuter = new Color(196f / 255f, 168f / 255f, 108f / 255f, 0.98f);
            var darkSpacer = new Color(12f / 255f, 22f / 255f, 34f / 255f, 0.96f);
            var goldInner = new Color(228f / 255f, 206f / 255f, 148f / 255f, 1f);
            var cyanRim = new Color(110f / 255f, 225f / 255f, 255f / 255f, 0.86f);

            for (var y = 0; y < d; y++)
            {
                var dy = y - half;
                for (var x = 0; x < d; x++)
                {
                    var dx = x - half;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var c = new Color(0f, 0f, 0f, 0f);

                    var spacer = BandMask(r, 148f, 164f, 1.5f);
                    if (spacer > 0.001f) c = AlphaOver(c, new Color(darkSpacer.r, darkSpacer.g, darkSpacer.b, darkSpacer.a * spacer));

                    var outer = BandMask(r, 163.5f, 168.5f, 1.5f);
                    if (outer > 0.001f) c = AlphaOver(c, new Color(goldOuter.r, goldOuter.g, goldOuter.b, goldOuter.a * outer));

                    var inner = BandMask(r, 143.5f, 149.0f, 1.5f);
                    if (inner > 0.001f) c = AlphaOver(c, new Color(goldInner.r, goldInner.g, goldInner.b, goldInner.a * inner));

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
                var dy = y - half; // +y is top
                for (var x = 0; x < d; x++)
                {
                    var dx = x - half;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);
                    var rn = Mathf.Clamp01(dist / half);
                    var rimDark = Mathf.Clamp01(1f - Mathf.Pow(rn, 2.3f));
                    // Lower-center cyan glow + upper-rim specular arc
                    var sheen = Mathf.Exp(-((dx / (half * 0.66f)) * (dx / (half * 0.66f)) +
                                            ((dy + half * 0.27f) / (half * 0.50f)) * ((dy + half * 0.27f) / (half * 0.50f))));
                    var arcGlow = Mathf.Exp(-Mathf.Pow((dist - half * 0.88f) / (half * 0.08f), 2f)) *
                                  Mathf.Clamp01(dy / (half * 0.88f));

                    var r = (10f + 48f * sheen + 22f * rimDark + 110f * arcGlow) / 255f;
                    var g = (88f + 135f * sheen + 46f * rimDark + 165f * arcGlow) / 255f;
                    var b = (158f + 92f * sheen + 42f * rimDark + 180f * arcGlow) / 255f;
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

        /// <summary>
        /// Analytic SDF vector icon rasterizer (crisp anti-aliased icons matching v4 preview).
        /// Monochrome icons output pure white so Image.color tints them cleanly;
        /// multi-tone icons (Diamond, Core, EventChest, ModeDiamond) output their full palette.
        /// </summary>
        private static Texture2D CreateVectorIconTexture(IconKind kind, int s)
        {
            var tex = MakeRgbaTex(s, s);
            var pixels = new Color[s * s];
            var aa = 2.4f / s;
            var darkCut = new Color(18f / 255f, 26f / 255f, 38f / 255f, 1f);

            for (var py = 0; py < s; py++)
            {
                // Normalized [-1, 1] with +y UP
                var ny = (py / (float)(s - 1)) * 2f - 1f;
                for (var px = 0; px < s; px++)
                {
                    var nx = (px / (float)(s - 1)) * 2f - 1f;
                    var p = new Vector2(nx, ny);
                    pixels[py * s + px] = SampleIconPixel(kind, p, aa, darkCut);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static readonly Vector2[] ChatTailPoly =
            { new Vector2(-0.36f, -0.36f), new Vector2(-0.50f, -0.74f), new Vector2(-0.06f, -0.36f) };
        private static readonly Vector2[] EventHexPoly =
        {
            new Vector2(0f, 0.84f), new Vector2(0.68f, 0.48f), new Vector2(0.60f, -0.52f),
            new Vector2(0f, -0.84f), new Vector2(-0.60f, -0.52f), new Vector2(-0.68f, 0.48f)
        };
        private static readonly Vector2[] EventLidPoly =
            { new Vector2(0f, 0.76f), new Vector2(0.56f, 0.46f), new Vector2(0f, 0.16f), new Vector2(-0.56f, 0.46f) };
        private static readonly Vector2[] ShopCoinCenters =
        {
            new Vector2(-0.28f, -0.36f), new Vector2(-0.28f, -0.08f), new Vector2(-0.28f, 0.20f),
            new Vector2( 0.30f, -0.20f), new Vector2( 0.30f,  0.08f), new Vector2( 0.30f, 0.36f),
        };
        private static readonly Vector2[] RankCrestPoly =
        {
            new Vector2(0f, 0.62f), new Vector2(0.52f, 0.34f), new Vector2(0.38f, -0.36f),
            new Vector2(0f, -0.72f), new Vector2(-0.38f, -0.36f), new Vector2(-0.52f, 0.34f)
        };
        private static readonly Vector2[] RankWingLPoly =
            { new Vector2(-0.82f, 0.44f), new Vector2(-0.52f, 0.34f), new Vector2(-0.48f, -0.06f), new Vector2(-0.74f, 0.08f) };
        private static readonly Vector2[] RankWingRPoly =
            { new Vector2(0.82f, 0.44f), new Vector2(0.52f, 0.34f), new Vector2(0.48f, -0.06f), new Vector2(0.74f, 0.08f) };
        private static readonly Vector2[] BagBodyPoly =
        {
            new Vector2(-0.60f, 0.52f), new Vector2(0.60f, 0.52f),
            new Vector2(0.52f, -0.64f), new Vector2(-0.52f, -0.64f)
        };
        private static readonly Vector2[] BagFlapPoly =
            { new Vector2(-0.36f, 0.52f), new Vector2(0f, -0.08f), new Vector2(0.36f, 0.52f) };

        private static Color SampleIconPixel(IconKind kind, Vector2 p, float aa, Color darkCut)
        {
            switch (kind)
            {
                case IconKind.Globe:
                {
                    var dOuter = Mathf.Abs(p.magnitude - 0.70f) - 0.065f;
                    var dMerid = Mathf.Abs(new Vector2(p.x / 0.48f, p.y).magnitude - 0.70f) * 0.65f - 0.05f;
                    var dEq = SdSegment(p, new Vector2(-0.70f, 0f), new Vector2(0.70f, 0f)) - 0.05f;
                    var dLat1 = p.magnitude < 0.70f ? Mathf.Abs(p.y - 0.34f) - 0.042f : 1f;
                    var dLat2 = p.magnitude < 0.70f ? Mathf.Abs(p.y + 0.34f) - 0.042f : 1f;
                    var d = Mathf.Min(Mathf.Min(dOuter, dMerid), Mathf.Min(dEq, Mathf.Min(dLat1, dLat2)));
                    return new Color(1f, 1f, 1f, SmoothAlpha(d, aa));
                }
                case IconKind.Wrench:
                {
                    // Diagonal shaft + notched head at top-left
                    var shaft = SdSegment(p, new Vector2(-0.40f, 0.40f), new Vector2(0.56f, -0.56f)) - 0.12f;
                    var head = (p - new Vector2(-0.42f, 0.42f)).magnitude - 0.30f;
                    var notch = SdRoundedBox(Rotate(p - new Vector2(-0.56f, 0.56f), 0.7854f), new Vector2(0.11f, 0.24f), 0.02f);
                    var d = Mathf.Min(shaft, Mathf.Max(head, -notch));
                    return new Color(1f, 1f, 1f, SmoothAlpha(d, aa));
                }
                case IconKind.Gear:
                {
                    var r = p.magnitude;
                    var ang = Mathf.Atan2(p.y, p.x);
                    var teeth = Mathf.Abs(Mathf.Cos(ang * 4f));
                    var outerR = 0.64f + (teeth > 0.72f ? 0.16f : 0f);
                    var d = Mathf.Max(r - outerR, 0.30f - r);
                    return new Color(1f, 1f, 1f, SmoothAlpha(d, aa * 1.4f));
                }
                case IconKind.Mail:
                {
                    var body = SdRoundedBox(p, new Vector2(0.72f, 0.52f), 0.08f);
                    var v1 = SdSegment(p, new Vector2(-0.68f, 0.46f), new Vector2(0f, -0.06f)) - 0.065f;
                    var v2 = SdSegment(p, new Vector2(0.68f, 0.46f), new Vector2(0f, -0.06f)) - 0.065f;
                    var c = new Color(1f, 1f, 1f, SmoothAlpha(body, aa));
                    var cut = SmoothAlpha(Mathf.Min(v1, v2), aa) * c.a;
                    if (cut > 0.001f) c = AlphaOver(c, new Color(darkCut.r, darkCut.g, darkCut.b, cut));
                    return c;
                }
                case IconKind.Clipboard:
                {
                    var board = SdRoundedBox(p - new Vector2(0f, -0.05f), new Vector2(0.58f, 0.68f), 0.10f);
                    var clip = SdRoundedBox(p - new Vector2(0f, 0.66f), new Vector2(0.28f, 0.14f), 0.05f);
                    var body = Mathf.Min(board, clip);
                    var chk1 = SdSegment(p, new Vector2(-0.30f, -0.06f), new Vector2(-0.06f, -0.30f)) - 0.07f;
                    var chk2 = SdSegment(p, new Vector2(-0.06f, -0.30f), new Vector2(0.36f, 0.22f)) - 0.07f;
                    var c = new Color(1f, 1f, 1f, SmoothAlpha(body, aa));
                    var cut = SmoothAlpha(Mathf.Min(chk1, chk2), aa) * c.a;
                    if (cut > 0.001f) c = AlphaOver(c, new Color(darkCut.r, darkCut.g, darkCut.b, cut));
                    return c;
                }
                case IconKind.Chat:
                {
                    var box = SdRoundedBox(p - new Vector2(0f, 0.12f), new Vector2(0.72f, 0.50f), 0.14f);
                    var tail = SdPolygon(p, ChatTailPoly);
                    var body = Mathf.Min(box, tail);
                    var d1 = (p - new Vector2(-0.32f, 0.12f)).magnitude - 0.085f;
                    var d2 = (p - new Vector2(0.00f, 0.12f)).magnitude - 0.085f;
                    var d3 = (p - new Vector2(0.32f, 0.12f)).magnitude - 0.085f;
                    var c = new Color(1f, 1f, 1f, SmoothAlpha(body, aa));
                    var cut = SmoothAlpha(Mathf.Min(d1, Mathf.Min(d2, d3)), aa) * c.a;
                    if (cut > 0.001f) c = AlphaOver(c, new Color(darkCut.r, darkCut.g, darkCut.b, cut));
                    return c;
                }
                case IconKind.Friends:
                {
                    var h1 = (p - new Vector2(-0.30f, 0.36f)).magnitude - 0.24f;
                    var b1 = Mathf.Max(new Vector2((p.x + 0.30f) / 1.15f, p.y + 0.50f).magnitude - 0.42f, -0.50f - p.y);
                    var h2 = (p - new Vector2(0.32f, 0.26f)).magnitude - 0.20f;
                    var b2 = Mathf.Max(new Vector2((p.x - 0.32f) / 1.10f, p.y + 0.52f).magnitude - 0.36f, -0.52f - p.y);
                    var d = Mathf.Min(Mathf.Min(h1, b1), Mathf.Min(h2, b2));
                    return new Color(1f, 1f, 1f, SmoothAlpha(d, aa));
                }
                case IconKind.Diamond:
                {
                    var dOuter = SdDiamond(p, 0.66f, 0.84f);
                    var dInner = SdDiamond(p, 0.34f, 0.50f);
                    var c = new Color(74f / 255f, 218f / 255f, 1f, SmoothAlpha(dOuter, aa));
                    var innerA = SmoothAlpha(dInner, aa);
                    if (innerA > 0.001f) c = AlphaOver(c, new Color(195f / 255f, 248f / 255f, 1f, innerA));
                    return c;
                }
                case IconKind.Core:
                {
                    var dRing = Mathf.Abs(p.magnitude - 0.66f) - 0.075f;
                    var dDia = Mathf.Abs(SdDiamond(p, 0.44f, 0.50f)) - 0.06f;
                    var a = SmoothAlpha(Mathf.Min(dRing, dDia), aa);
                    return new Color(230f / 255f, 202f / 255f, 136f / 255f, a);
                }
                case IconKind.Plus:
                {
                    var v = SdSegment(p, new Vector2(0f, -0.62f), new Vector2(0f, 0.62f)) - 0.11f;
                    var h = SdSegment(p, new Vector2(-0.62f, 0f), new Vector2(0.62f, 0f)) - 0.11f;
                    return new Color(1f, 1f, 1f, SmoothAlpha(Mathf.Min(v, h), aa));
                }
                case IconKind.EventChest:
                {
                    var dHex = SdPolygon(p, EventHexPoly);
                    var dLid = SdPolygon(p, EventLidPoly);
                    var dGem = SdDiamond(p - new Vector2(0f, -0.18f), 0.26f, 0.34f);

                    var c = new Color(0f, 0f, 0f, 0f);
                    var bodyA = SmoothAlpha(dHex, aa);
                    if (bodyA > 0.001f) c = AlphaOver(c, new Color(24f / 255f, 34f / 255f, 52f / 255f, 0.96f * bodyA));
                    var lidA = SmoothAlpha(dLid, aa);
                    if (lidA > 0.001f) c = AlphaOver(c, new Color(242f / 255f, 226f / 255f, 178f / 255f, lidA));
                    var gemA = SmoothAlpha(dGem, aa);
                    if (gemA > 0.001f) c = AlphaOver(c, new Color(84f / 255f, 214f / 255f, 1f, gemA));
                    var gemBd = SmoothAlpha(Mathf.Abs(dGem) - 0.035f, aa);
                    if (gemBd > 0.001f) c = AlphaOver(c, new Color(235f / 255f, 215f / 255f, 155f / 255f, gemBd));
                    var bdA = SmoothAlpha(Mathf.Abs(dHex) - 0.06f, aa);
                    if (bdA > 0.001f) c = AlphaOver(c, new Color(218f / 255f, 190f / 255f, 128f / 255f, bdA));
                    return c;
                }
                case IconKind.ModeDiamond:
                {
                    var box = SdRoundedBox(p, new Vector2(0.72f, 0.72f), 0.18f);
                    var dia = SdDiamond(p, 0.44f, 0.48f);
                    var c = new Color(0f, 0f, 0f, 0f);
                    var bgA = SmoothAlpha(box, aa);
                    if (bgA > 0.001f) c = AlphaOver(c, new Color(18f / 255f, 56f / 255f, 84f / 255f, 0.92f * bgA));
                    var bdA = SmoothAlpha(Mathf.Abs(box) - 0.06f, aa);
                    if (bdA > 0.001f) c = AlphaOver(c, new Color(105f / 255f, 205f / 255f, 245f / 255f, bdA));
                    var diaA = SmoothAlpha(dia, aa);
                    if (diaA > 0.001f) c = AlphaOver(c, new Color(130f / 255f, 225f / 255f, 1f, diaA));
                    return c;
                }
                case IconKind.NavShop:
                {
                    // Two stacked coin columns
                    var c = new Color(0f, 0f, 0f, 0f);
                    for (var i = 0; i < ShopCoinCenters.Length; i++)
                    {
                        var q = p - ShopCoinCenters[i];
                        var e = new Vector2(q.x / 0.36f, q.y / 0.16f).magnitude - 1f;
                        var a = SmoothAlpha(e * 0.22f, aa);
                        var rim = SmoothAlpha(Mathf.Abs(e * 0.22f) - 0.025f, aa);
                        if (a > 0.001f) c = AlphaOver(c, new Color(1f, 1f, 1f, a));
                        if (rim > 0.001f) c = AlphaOver(c, new Color(darkCut.r, darkCut.g, darkCut.b, rim * 0.85f));
                    }
                    return c;
                }
                case IconKind.NavCollection:
                {
                    var card = SdRoundedBox(p, new Vector2(0.56f, 0.72f), 0.10f);
                    var c = new Color(1f, 1f, 1f, SmoothAlpha(card, aa));
                    var ang = Mathf.Atan2(p.y, p.x);
                    var starR = 0.24f + 0.14f * Mathf.Cos(5f * (ang - Mathf.PI * 0.5f));
                    var cut = SmoothAlpha(p.magnitude - starR, aa) * c.a;
                    if (cut > 0.001f) c = AlphaOver(c, new Color(darkCut.r, darkCut.g, darkCut.b, cut));
                    return c;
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
                    return new Color(1f, 1f, 1f, SmoothAlpha(d, aa));
                }
                case IconKind.NavRank:
                {
                    var crest = SdPolygon(p, RankCrestPoly);
                    var wl = SdPolygon(p, RankWingLPoly);
                    var wr = SdPolygon(p, RankWingRPoly);
                    var body = Mathf.Min(crest, Mathf.Min(wl, wr));
                    var c = new Color(1f, 1f, 1f, SmoothAlpha(body, aa));
                    var hole = SmoothAlpha((p - new Vector2(0f, 0.04f)).magnitude - 0.22f, aa) * c.a;
                    if (hole > 0.001f) c = AlphaOver(c, new Color(darkCut.r, darkCut.g, darkCut.b, hole));
                    return c;
                }
                case IconKind.NavBag:
                {
                    var bag = SdPolygon(p, BagBodyPoly);
                    var flap = SdPolygon(p, BagFlapPoly);
                    var clasp = SdDiamond(p - new Vector2(0f, 0.04f), 0.18f, 0.24f);
                    var c = new Color(1f, 1f, 1f, SmoothAlpha(bag, aa));
                    var flapA = SmoothAlpha(flap, aa) * c.a;
                    if (flapA > 0.001f) c = AlphaOver(c, new Color(darkCut.r, darkCut.g, darkCut.b, flapA));
                    var clA = SmoothAlpha(clasp, aa);
                    if (clA > 0.001f) c = AlphaOver(c, new Color(1f, 1f, 1f, clA));
                    return c;
                }
                case IconKind.NavMission:
                {
                    var scroll = SdRoundedBox(p - new Vector2(0.04f, 0.02f), new Vector2(0.54f, 0.60f), 0.10f);
                    var roll = SdRoundedBox(p - new Vector2(-0.14f, -0.52f), new Vector2(0.52f, 0.16f), 0.10f);
                    var c = new Color(1f, 1f, 1f, SmoothAlpha(Mathf.Min(scroll, roll), aa));
                    var ln1 = SdSegment(p, new Vector2(-0.26f, 0.24f), new Vector2(0.34f, 0.24f)) - 0.06f;
                    var ln2 = SdSegment(p, new Vector2(-0.26f, -0.06f), new Vector2(0.22f, -0.06f)) - 0.06f;
                    var cut = SmoothAlpha(Mathf.Min(ln1, ln2), aa) * c.a;
                    if (cut > 0.001f) c = AlphaOver(c, new Color(darkCut.r, darkCut.g, darkCut.b, cut));
                    return c;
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
            // Prevent Android dynamic font vertical/horizontal clipping on large titles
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

            var label = MakeText(go.transform, "Label", text, 27, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.color = textColor;
            Stretch(label.rectTransform);
            AddTextShadow(label.gameObject, 1f, -2f, 0.88f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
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
            return btn;
        }

        private Button MakeBareIconButton(Transform parent, string name, IconKind kind, float iconSize, Color iconColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            var shadow = MakeSpriteImage(go.transform, "IconShadow", _icons[kind], new Color(0f, 0f, 0f, 0.45f));
            shadow.raycastTarget = false;
            shadow.rectTransform.anchoredPosition = new Vector2(2f, -2f);
            shadow.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);

            var ico = MakeSpriteImage(go.transform, "Icon", _icons[kind], iconColor);
            ico.raycastTarget = false;
            ico.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = ico;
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
            Vector2 size, Color bgColor, Color borderColor, int fontSize)
        {
            var btn = MakeButton(parent, name, text, size, bgColor, fontSize);
            AddBorderOutline(btn.gameObject, borderColor, 2f);
            return btn;
        }

        private static Slider MakeSlider(Transform parent, string name, Vector2 anchoredPosition, Vector2 size)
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

            var handle = MakeImage(handleArea.transform, "Handle", GoldBright);
            handle.rectTransform.sizeDelta = new Vector2(32f, 32f);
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
            if (EventSystem.current != null || FindObjectOfType<EventSystem>() != null) return;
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
