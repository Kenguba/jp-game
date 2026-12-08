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
    /// Front-end LOGIN and HOME screens modelled on the Wild Rift v6.3
    /// layout references (ref-wr-login / ref-wr-home), backed by the
    /// real-time FrontEndBackdrop (art-login-dusk / art-home-day).
    ///
    /// Preserves the public contract consumed by Bootstrap, WorldBootstrap
    /// and UIManager (OnStartGame, ShowLogin, ShowHome, Hide, GameStartSettings).
    /// </summary>
    public class StartScreen : MonoBehaviour
    {
        /// <summary>Raised by the home page's start button, with the chosen starting weapon id.</summary>
        public event Action<string> OnStartGame;

        // ---- single-point visual specs ----------------------------------------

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

        private static readonly Color GoldPrimary = new Color(0.84f, 0.72f, 0.44f, 1f);
        private static readonly Color GoldBright = new Color(0.96f, 0.85f, 0.56f, 1f);
        private static readonly Color GoldHairline = new Color(0.84f, 0.72f, 0.44f, 0.65f);
        private static readonly Color CyanGlow = new Color(0.14f, 0.78f, 0.96f, 1f);
        private static readonly Color CyanCore = new Color(0.08f, 0.48f, 0.74f, 0.96f);
        private static readonly Color DarkPanel = new Color(0.05f, 0.08f, 0.13f, 0.82f);
        private static readonly Color DarkBar = new Color(0.04f, 0.07f, 0.12f, 0.90f);
        private static readonly Color LoginBtnTop = new Color(0.06f, 0.08f, 0.11f, 0.80f);
        private static readonly Color LoginBtnBottom = new Color(0.09f, 0.16f, 0.25f, 0.84f);
        private static readonly Color ModalOverlay = new Color(0f, 0f, 0f, 0.66f);
        private static readonly Color ModalCard = new Color(0.07f, 0.10f, 0.16f, 0.96f);
        private static readonly Color OwnedColor = new Color(0.14f, 0.34f, 0.24f, 1f);
        private static readonly Color SelectedColor = new Color(0.92f, 0.74f, 0.28f, 1f);
        private static readonly Color LockedColor = new Color(0.14f, 0.16f, 0.20f, 0.92f);
        private static readonly Color TextPrimary = new Color(0.97f, 0.97f, 0.98f, 1f);
        private static readonly Color TextMuted = new Color(0.72f, 0.76f, 0.82f, 0.92f);
        private static readonly Color TextDark = new Color(0.08f, 0.09f, 0.10f, 1f);
        private static readonly Color HairlineSoft = new Color(1f, 1f, 1f, 0.12f);

        private const float BottomBarHeight = 104f;
        private const float ToastDuration = 1.8f;

        private static readonly (string Glyph, string Label, bool HasDot, bool OpensBackpack)[] HomeNavItems =
        {
            ("商", "商城", false, false),
            ("藏", "藏品", false, false),
            ("战", "备战", false, false),
            ("榜", "排行", false, false),
            ("包", "背包", false, true),
            ("任", "任务", true, false),
        };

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

        private Image _playGlowRing;
        private Text _statusNetText;
        private Text _modeSubText;
        private Text _selectedText;
        private string _selectedWeaponId = WeaponCatalog.StarterWeaponIds[0];
        private readonly Dictionary<string, Button> _weaponButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Text> _weaponSubTexts = new Dictionary<string, Text>();

        // Procedural UI assets (disposed in OnDestroy)
        private Font _uiFont;
        private bool _ownsUiFont;
        private Texture2D _circleTex;
        private Sprite _circleSprite;
        private Texture2D _ringTex;
        private Sprite _ringSprite;
        private Texture2D _glowTex;
        private Sprite _glowSprite;
        private Texture2D _topScrimTex;
        private Sprite _topScrimSprite;
        private Texture2D _bottomScrimTex;
        private Sprite _bottomScrimSprite;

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

            if (_homePanel != null && _homePanel.activeSelf && _playGlowRing != null)
            {
                var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
                var c = CyanGlow;
                c.a = Mathf.Lerp(0.32f, 0.72f, pulse);
                _playGlowRing.color = c;
                var scale = Mathf.Lerp(0.98f, 1.07f, pulse);
                _playGlowRing.rectTransform.localScale = new Vector3(scale, scale, 1f);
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
            if (_circleSprite != null) Destroy(_circleSprite);
            if (_circleTex != null) Destroy(_circleTex);
            if (_ringSprite != null) Destroy(_ringSprite);
            if (_ringTex != null) Destroy(_ringTex);
            if (_glowSprite != null) Destroy(_glowSprite);
            if (_glowTex != null) Destroy(_glowTex);
            if (_topScrimSprite != null) Destroy(_topScrimSprite);
            if (_topScrimTex != null) Destroy(_topScrimTex);
            if (_bottomScrimSprite != null) Destroy(_bottomScrimSprite);
            if (_bottomScrimTex != null) Destroy(_bottomScrimTex);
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

            // Full-bleed animated backdrop behind safe-area HUD
            _backdrop = canvasGo.AddComponent<FrontEndBackdrop>();
            _backdrop.Initialize(canvasGo.transform);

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

        // ---- LOGIN PAGE (ref-wr-login.png) ------------------------------------

        private GameObject BuildLoginPage(Transform parent)
        {
            var page = CreateContainer(parent, "LoginPage");

            // Subtle top & bottom gradient scrims for readability over dusk art
            var topScrim = MakeSpriteImage(page.transform, "TopScrim", _topScrimSprite, new Color(0f, 0f, 0f, 0.58f));
            topScrim.raycastTarget = false;
            topScrim.rectTransform.anchorMin = new Vector2(0f, 1f);
            topScrim.rectTransform.anchorMax = new Vector2(1f, 1f);
            topScrim.rectTransform.pivot = new Vector2(0.5f, 1f);
            topScrim.rectTransform.anchoredPosition = Vector2.zero;
            topScrim.rectTransform.sizeDelta = new Vector2(0f, 220f);

            var botScrim = MakeSpriteImage(page.transform, "BottomScrim", _bottomScrimSprite, new Color(0f, 0f, 0f, 0.78f));
            botScrim.raycastTarget = false;
            botScrim.rectTransform.anchorMin = new Vector2(0f, 0f);
            botScrim.rectTransform.anchorMax = new Vector2(1f, 0f);
            botScrim.rectTransform.pivot = new Vector2(0.5f, 0f);
            botScrim.rectTransform.anchoredPosition = Vector2.zero;
            botScrim.rectTransform.sizeDelta = new Vector2(0f, 340f);

            // Top-left wordmark: JP GAME + 现代都市物语
            var logo = MakeText(page.transform, "Wordmark", "JP GAME", 68, TextAnchor.MiddleLeft, FontStyle.Bold);
            logo.color = TextPrimary;
            Place(logo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(44f, -34f), new Vector2(520f, 78f));
            AddTextShadow(logo.gameObject);

            var accentRule = MakeImage(page.transform, "WordmarkRule", GoldPrimary);
            accentRule.raycastTarget = false;
            Place(accentRule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(46f, -118f), new Vector2(180f, 3f));

            var sub = MakeText(page.transform, "Subtitle", "现代都市物语", 30, TextAnchor.MiddleLeft, FontStyle.Bold);
            sub.color = GoldBright;
            Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(46f, -128f), new Vector2(420f, 44f));
            AddTextShadow(sub.gameObject);

            // Top-right version text
            var ver = MakeText(page.transform, "VersionText", "App v" + Application.version, 22, TextAnchor.MiddleRight);
            ver.color = TextMuted;
            Place(ver.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-36f, -26f), new Vector2(420f, 34f));

            // Right-side circular utility buttons (language & repair, matching ref)
            var langBtn = MakeCircleIconButton(page.transform, "LangButton", "语", 60f, DarkPanel, GoldHairline);
            Place(langBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -112f), new Vector2(60f, 60f));
            langBtn.onClick.AddListener(() => ShowToast("当前语言：简体中文"));

            var repairBtn = MakeCircleIconButton(page.transform, "RepairButton", "修", 60f, DarkPanel, GoldHairline);
            Place(repairBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -192f), new Vector2(60f, 60f));
            repairBtn.onClick.AddListener(() => ShowToast("本地资源校验正常"));

            // Bottom-center dual action bars (matching ref-wr-login.png)
            var guestHint = MakeText(page.transform, "GuestHint", "游客模式 · 无需注册", 24, TextAnchor.MiddleCenter);
            guestHint.color = new Color(0.92f, 0.93f, 0.96f, 1f);
            Place(guestHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 258f), new Vector2(560f, 32f));

            var quickStart = MakeFramedButton(page.transform, "QuickStartButton", "快速开始",
                new Vector2(560f, 70f), LoginBtnTop, GoldHairline, 30);
            Place(quickStart.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 174f), new Vector2(560f, 70f));
            quickStart.onClick.AddListener(ShowHome);

            var enterCity = MakeFramedButton(page.transform, "EnterCityButton", "进入城市",
                new Vector2(560f, 70f), LoginBtnBottom, GoldBright, 30);
            Place(enterCity.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 84f), new Vector2(560f, 70f));
            enterCity.onClick.AddListener(ShowHome);

            // Bottom legal/info single line
            var foot = MakeText(page.transform, "FooterNotice",
                "© 2026 JP GAME · 现代都市物语 · 游客体验版", 19, TextAnchor.MiddleCenter);
            foot.color = new Color(0.70f, 0.74f, 0.80f, 0.72f);
            Place(foot.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(1280f, 30f));

            return page;
        }

        // ---- HOME PAGE (ref-wr-home.jpg) --------------------------------------

        private GameObject BuildHomePage(Transform parent)
        {
            var page = CreateContainer(parent, "HomePage");

            // Subtle top scrim for HUD legibility against bright sky
            var topScrim = MakeSpriteImage(page.transform, "HomeTopScrim", _topScrimSprite, new Color(0.03f, 0.06f, 0.12f, 0.62f));
            topScrim.raycastTarget = false;
            topScrim.rectTransform.anchorMin = new Vector2(0f, 1f);
            topScrim.rectTransform.anchorMax = new Vector2(1f, 1f);
            topScrim.rectTransform.pivot = new Vector2(0.5f, 1f);
            topScrim.rectTransform.anchoredPosition = Vector2.zero;
            topScrim.rectTransform.sizeDelta = new Vector2(0f, 148f);

            BuildHomeTopLeftProfile(page.transform);
            BuildHomeTopCenterCurrencies(page.transform);
            BuildHomeTopRightTools(page.transform);
            BuildHomeLeftAndRightWidgets(page.transform);
            BuildHomeBottomNavigation(page.transform);
            BuildHomePlayCluster(page.transform);

            return page;
        }

        private void BuildHomeTopLeftProfile(Transform parent)
        {
            // Avatar circle + gold ring + level badge
            var avatarRoot = CreateContainer(parent, "ProfileCluster");
            Place((RectTransform)avatarRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -18f), new Vector2(460f, 120f));

            var avatarBg = MakeSpriteImage(avatarRoot.transform, "AvatarBg", _circleSprite, new Color(0.09f, 0.20f, 0.34f, 0.96f));
            Place(avatarBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(4f, -4f), new Vector2(104f, 104f));

            var avatarRing = MakeSpriteImage(avatarBg.transform, "AvatarRing", _ringSprite, GoldBright);
            avatarRing.raycastTarget = false;
            Stretch(avatarRing.rectTransform);

            var avatarChar = MakeText(avatarBg.transform, "AvatarInitial", "清", 44, TextAnchor.MiddleCenter, FontStyle.Bold);
            avatarChar.color = TextPrimary;
            Stretch(avatarChar.rectTransform);

            var lvBadge = MakeSpriteImage(avatarBg.transform, "LevelBadge", _circleSprite, DarkBar);
            Place(lvBadge.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -6f), new Vector2(36f, 36f));
            var lvRing = MakeSpriteImage(lvBadge.transform, "LevelRing", _ringSprite, GoldPrimary);
            lvRing.raycastTarget = false;
            Stretch(lvRing.rectTransform);
            var lvNum = MakeText(lvBadge.transform, "LevelNum", "1", 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            lvNum.color = GoldBright;
            Stretch(lvNum.rectTransform);

            // Nickname + EXP bar + Lv.1 tag
            var nick = MakeText(avatarRoot.transform, "Nickname", "一缕清风", 32, TextAnchor.MiddleLeft, FontStyle.Bold);
            nick.color = TextPrimary;
            Place(nick.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(124f, -14f), new Vector2(320f, 40f));
            AddTextShadow(nick.gameObject);

            var expBg = MakeImage(avatarRoot.transform, "ExpBarBg", new Color(0.04f, 0.06f, 0.10f, 0.85f));
            Place(expBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(124f, -60f), new Vector2(246f, 12f));
            AddBorderOutline(expBg.gameObject, GoldHairline, 1f);

            var expFill = MakeImage(expBg.transform, "ExpBarFill", CyanGlow);
            expFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            expFill.rectTransform.anchorMax = new Vector2(0.28f, 1f);
            expFill.rectTransform.offsetMin = Vector2.zero;
            expFill.rectTransform.offsetMax = Vector2.zero;

            var lvLabel = MakeText(avatarRoot.transform, "LevelTag", "Lv.1 · 都市见习", 20, TextAnchor.MiddleLeft);
            lvLabel.color = GoldBright;
            Place(lvLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(124f, -78f), new Vector2(260f, 28f));
            AddTextShadow(lvLabel.gameObject);
        }

        private void BuildHomeTopCenterCurrencies(Transform parent)
        {
            var bar = CreateContainer(parent, "TopCurrencies");
            Place((RectTransform)bar.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-40f, -24f), new Vector2(460f, 48f));

            var alertBtn = MakeCircleIconButton(bar.transform, "NoticeIcon", "!", 36f, GoldPrimary, GoldBright);
            alertBtn.GetComponentInChildren<Text>().color = TextDark;
            Place(alertBtn.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(20f, 0f), new Vector2(36f, 36f));
            alertBtn.onClick.AddListener(() => ShowToast("今日探索目标：前往城市清除假名怪"));

            BuildCurrencyPill(bar.transform, "CrystalPill", "◆", "0", CyanGlow, 112f, false);
            BuildCurrencyPill(bar.transform, "CoinPill", "●", "0", GoldBright, 278f, true);
        }

        private void BuildCurrencyPill(Transform parent, string name, string symbol, string amount, Color accent, float xPos, bool showPlus)
        {
            var pill = MakeImage(parent, name, new Color(0.05f, 0.08f, 0.14f, 0.58f));
            Place(pill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(xPos, 0f), new Vector2(148f, 40f));
            AddBorderOutline(pill.gameObject, HairlineSoft, 1f);

            var icon = MakeText(pill.transform, "Icon", symbol, 22, TextAnchor.MiddleCenter, FontStyle.Bold);
            icon.color = accent;
            Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(10f, 0f), new Vector2(28f, 36f));

            var val = MakeText(pill.transform, "Value", amount, 24, TextAnchor.MiddleLeft, FontStyle.Bold);
            val.color = TextPrimary;
            Place(val.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(42f, 0f), new Vector2(70f, 36f));

            if (showPlus)
            {
                var plus = MakeButton(pill.transform, "PlusBtn", "+", new Vector2(32f, 32f), Color.clear, 26);
                plus.GetComponentInChildren<Text>().color = GoldBright;
                Place(plus.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-6f, 0f), new Vector2(32f, 32f));
                plus.onClick.AddListener(() => ShowToast("商店功能建设中"));
            }
        }

        private void BuildHomeTopRightTools(Transform parent)
        {
            var row = CreateContainer(parent, "TopRightTools");
            Place((RectTransform)row.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -22f), new Vector2(540f, 52f));

            var icons = new (string Label, string Tip, Action OnClick)[]
            {
                ("设", null, () => _settingsPanel.SetActive(true)),
                ("邮", "暂无新邮件", null),
                ("录", "任务日志建设中", null),
                ("聊", "频道聊天建设中", null),
                ("友", "好友列表建设中", null),
            };

            for (var i = 0; i < icons.Length; i++)
            {
                var item = icons[i];
                var btn = MakeCircleIconButton(row.transform, "TopTool_" + i, item.Label, 46f,
                    new Color(0.05f, 0.08f, 0.14f, 0.62f), GoldHairline);
                btn.GetComponentInChildren<Text>().color = GoldBright;
                Place(btn.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(i * 80f, 0f), new Vector2(46f, 46f));
                if (item.OnClick != null)
                    btn.onClick.AddListener(() => item.OnClick());
                else
                    btn.onClick.AddListener(() => ShowToast(item.Tip));
            }

            _statusNetText = MakeText(row.transform, "DeviceStatus", "WiFi\n100%", 17, TextAnchor.MiddleCenter, FontStyle.Bold);
            _statusNetText.color = TextMuted;
            Place(_statusNetText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-12f, 0f), new Vector2(90f, 48f));
        }

        private void BuildHomeLeftAndRightWidgets(Transform parent)
        {
            // Left activity entry (matching EVENTS badge)
            var eventBtn = MakeCircleIconButton(parent, "EventsButton", "活", 82f,
                new Color(0.08f, 0.14f, 0.24f, 0.86f), GoldBright);
            eventBtn.GetComponentInChildren<Text>().color = GoldBright;
            eventBtn.GetComponentInChildren<Text>().fontSize = 34;
            Place(eventBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(42f, -182f), new Vector2(82f, 82f));
            eventBtn.onClick.AddListener(() => ShowToast("都市活动筹备中"));

            var eventLabel = MakeText(eventBtn.transform, "EventsLabel", "活动", 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            eventLabel.color = TextPrimary;
            Place(eventLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -26f), new Vector2(100f, 26f));
            AddTextShadow(eventLabel.gameObject);

            // Upper-right compact milestone card (matching Level 5 Reward card)
            var rewardCard = MakeImage(parent, "MilestoneCard", DarkPanel);
            Place(rewardCard.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -108f), new Vector2(336f, 86f));
            AddBorderOutline(rewardCard.gameObject, GoldHairline, 1.5f);

            var accentStrip = MakeImage(rewardCard.transform, "Strip", GoldPrimary);
            accentStrip.raycastTarget = false;
            Place(accentStrip.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(5f, 86f));

            var rewardSub = MakeText(rewardCard.transform, "Sub", "Lv.2 阶段目标", 19, TextAnchor.MiddleLeft);
            rewardSub.color = TextMuted;
            Place(rewardSub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -12f), new Vector2(290f, 26f));

            var rewardMain = MakeText(rewardCard.transform, "Main", "抵达商业街 · 解锁新区域", 24, TextAnchor.MiddleLeft, FontStyle.Bold);
            rewardMain.color = TextPrimary;
            Place(rewardMain.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(20f, 14f), new Vector2(300f, 34f));

            // Bottom-left quick weapon button (matching [+] button above nav bar)
            var quickWeapon = MakeFramedButton(parent, "QuickWeaponBtn", "+",
                new Vector2(54f, 54f), DarkPanel, GoldHairline, 30);
            Place(quickWeapon.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(36f, BottomBarHeight + 26f), new Vector2(54f, 54f));
            quickWeapon.onClick.AddListener(OpenBackpack);
        }

        private void BuildHomeBottomNavigation(Transform parent)
        {
            var bar = MakeImage(parent, "BottomNavBar", DarkBar);
            bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bar.rectTransform.anchorMax = new Vector2(1f, 0f);
            bar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(0f, BottomBarHeight);

            var topLine = MakeImage(bar.transform, "GoldTopLine", GoldHairline);
            topLine.raycastTarget = false;
            topLine.rectTransform.anchorMin = new Vector2(0f, 1f);
            topLine.rectTransform.anchorMax = new Vector2(1f, 1f);
            topLine.rectTransform.pivot = new Vector2(0.5f, 1f);
            topLine.rectTransform.anchoredPosition = Vector2.zero;
            topLine.rectTransform.sizeDelta = new Vector2(0f, 2f);

            // 6 nav tabs occupy left 70% of the bar, leaving clean space for the PLAY circle on the right
            var slotSpan = 0.70f / HomeNavItems.Length;
            for (var i = 0; i < HomeNavItems.Length; i++)
            {
                var item = HomeNavItems[i];
                var slotGo = new GameObject("Nav_" + item.Label);
                slotGo.transform.SetParent(bar.transform, false);
                var slotRect = slotGo.AddComponent<RectTransform>();
                slotRect.anchorMin = new Vector2(i * slotSpan, 0f);
                slotRect.anchorMax = new Vector2((i + 1) * slotSpan, 1f);
                slotRect.offsetMin = Vector2.zero;
                slotRect.offsetMax = Vector2.zero;

                var hitImg = slotGo.AddComponent<Image>();
                hitImg.color = Color.clear;
                var btn = slotGo.AddComponent<Button>();
                btn.targetGraphic = hitImg;

                if (item.OpensBackpack)
                    btn.onClick.AddListener(OpenBackpack);
                else
                    btn.onClick.AddListener(() => ShowToast($"「{item.Label}」功能建设中"));

                var icon = MakeText(slotGo.transform, "Icon", item.Glyph, 30, TextAnchor.MiddleCenter, FontStyle.Bold);
                icon.color = GoldBright;
                icon.rectTransform.anchoredPosition = new Vector2(0f, 14f);
                icon.rectTransform.sizeDelta = new Vector2(80f, 40f);

                var label = MakeText(slotGo.transform, "Label", item.Label, 21, TextAnchor.MiddleCenter);
                label.color = TextPrimary;
                label.rectTransform.anchoredPosition = new Vector2(0f, -24f);
                label.rectTransform.sizeDelta = new Vector2(140f, 30f);

                if (item.HasDot)
                {
                    var dot = MakeSpriteImage(slotGo.transform, "Dot", _circleSprite, GoldBright);
                    dot.raycastTarget = false;
                    dot.rectTransform.anchoredPosition = new Vector2(26f, 30f);
                    dot.rectTransform.sizeDelta = new Vector2(12f, 12f);
                }

                if (i > 0)
                {
                    var sep = MakeImage(slotGo.transform, "Divider", HairlineSoft);
                    sep.raycastTarget = false;
                    Place(sep.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                        new Vector2(0f, 0f), new Vector2(1.5f, 52f));
                }
            }
        }

        private void BuildHomePlayCluster(Transform parent)
        {
            // Mode tag pill to the left/above the big PLAY circle ("进入城市")
            var pill = MakeFramedButton(parent, "ModePill", "",
                new Vector2(308f, 66f), new Color(0.06f, 0.22f, 0.34f, 0.90f), CyanGlow, 24);
            Place(pill.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-248f, BottomBarHeight + 18f), new Vector2(308f, 66f));
            pill.onClick.AddListener(OpenBackpack);

            var pillTitle = MakeText(pill.transform, "ModeTitle", "进入城市", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            pillTitle.color = TextPrimary;
            pillTitle.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            pillTitle.rectTransform.sizeDelta = new Vector2(280f, 30f);

            _modeSubText = MakeText(pill.transform, "ModeWeapon", "开局武器：刀", 17, TextAnchor.MiddleCenter);
            _modeSubText.color = GoldBright;
            _modeSubText.rectTransform.anchoredPosition = new Vector2(0f, -15f);
            _modeSubText.rectTransform.sizeDelta = new Vector2(280f, 24f);

            // Large glowing circular START button overlapping bottom-right corner
            var playGo = new GameObject("PlayCircleButton");
            playGo.transform.SetParent(parent, false);
            var playRect = playGo.AddComponent<RectTransform>();
            Place(playRect, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-30f, 16f), new Vector2(224f, 224f));

            // Pulsing outer cyan glow halo
            _playGlowRing = MakeSpriteImage(playGo.transform, "PlayGlowHalo", _glowSprite, new Color(0.14f, 0.78f, 0.96f, 0.52f));
            _playGlowRing.raycastTarget = false;
            _playGlowRing.rectTransform.sizeDelta = new Vector2(268f, 268f);

            // Dark metallic base + outer gold ring
            var baseDisc = playGo.AddComponent<Image>();
            baseDisc.sprite = _circleSprite;
            baseDisc.color = DarkBar;

            var outerRing = MakeSpriteImage(playGo.transform, "OuterGoldRing", _ringSprite, GoldBright);
            outerRing.raycastTarget = false;
            Stretch(outerRing.rectTransform);

            // Inner glowing cyan core + inner gold ring
            var core = MakeSpriteImage(playGo.transform, "PlayCore", _circleSprite, CyanCore);
            core.raycastTarget = false;
            core.rectTransform.sizeDelta = new Vector2(182f, 182f);

            var coreHighlight = MakeSpriteImage(core.transform, "CoreHighlight", _glowSprite, new Color(0.45f, 0.92f, 1f, 0.45f));
            coreHighlight.raycastTarget = false;
            coreHighlight.rectTransform.sizeDelta = new Vector2(168f, 168f);

            var innerRing = MakeSpriteImage(core.transform, "InnerGoldRing", _ringSprite, GoldPrimary);
            innerRing.raycastTarget = false;
            Stretch(innerRing.rectTransform);

            var playText = MakeText(playGo.transform, "PlayLabel", "开始", 48, TextAnchor.MiddleCenter, FontStyle.Bold);
            playText.color = TextPrimary;
            Stretch(playText.rectTransform);
            AddTextShadow(playText.gameObject);

            var playBtn = playGo.AddComponent<Button>();
            playBtn.targetGraphic = core;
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
            if (_statusNetText == null) return;
            var net = Application.internetReachability == NetworkReachability.ReachableViaLocalAreaNetwork
                ? "WiFi"
                : Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork
                    ? "4G/5G"
                    : "离线";
            var bat = SystemInfo.batteryLevel >= 0f
                ? Mathf.RoundToInt(SystemInfo.batteryLevel * 100f) + "%"
                : "--";
            _statusNetText.text = net + "\n" + bat;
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
            if (def != null)
            {
                var text = "开局武器：" + def.displayName;
                if (_selectedText != null) _selectedText.text = text;
                if (_modeSubText != null) _modeSubText.text = text;
            }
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

        private void BuildUiSprites()
        {
            _circleTex = CreateCircleTexture(64, false);
            _circleSprite = Sprite.Create(_circleTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));

            _ringTex = CreateCircleTexture(128, true);
            _ringSprite = Sprite.Create(_ringTex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f));

            _glowTex = CreateGlowTexture(64);
            _glowSprite = Sprite.Create(_glowTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));

            _topScrimTex = CreateVerticalGradientTexture(64, true);
            _topScrimSprite = Sprite.Create(_topScrimTex, new Rect(0, 0, 2, 64), new Vector2(0.5f, 0.5f));

            _bottomScrimTex = CreateVerticalGradientTexture(64, false);
            _bottomScrimSprite = Sprite.Create(_bottomScrimTex, new Rect(0, 0, 2, 64), new Vector2(0.5f, 0.5f));
        }

        private static Texture2D CreateCircleTexture(int size, bool ringOnly)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[size * size];
            var half = (size - 1) * 0.5f;
            var aa = 2.2f / size;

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
                        var inner = Mathf.Clamp01((r - 0.90f) / aa);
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
                    var a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateVerticalGradientTexture(int height, bool opaqueAtTop)
        {
            var tex = new Texture2D(2, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[2 * height];
            for (var y = 0; y < height; y++)
            {
                var t = (float)y / (height - 1);
                var a = opaqueAtTop ? t * t : (1f - t) * (1f - t);
                var c = new Color(1f, 1f, 1f, a);
                pixels[y * 2] = c;
                pixels[y * 2 + 1] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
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
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(400f, 60f);
            return label;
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

        private Button MakeCircleIconButton(Transform parent, string name, string glyph,
            float diameter, Color bgColor, Color ringColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var bg = go.AddComponent<Image>();
            bg.sprite = _circleSprite;
            bg.color = bgColor;
            bg.rectTransform.sizeDelta = new Vector2(diameter, diameter);

            var ring = MakeSpriteImage(go.transform, "Ring", _ringSprite, ringColor);
            ring.raycastTarget = false;
            Stretch(ring.rectTransform);

            var label = MakeText(go.transform, "Glyph", glyph, Mathf.RoundToInt(diameter * 0.44f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            label.color = TextPrimary;
            Stretch(label.rectTransform);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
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
            var outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
        }

        private static void AddTextShadow(GameObject go)
        {
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
            shadow.effectDistance = new Vector2(2f, -2f);
        }

        private static void Place(RectTransform rect, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            if (anchorMin == anchorMax) rect.pivot = anchorMin;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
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
