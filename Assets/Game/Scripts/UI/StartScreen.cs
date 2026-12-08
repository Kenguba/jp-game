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
    /// The front-end flow after loading, modelled on the big mobile
    /// titles: LOGIN page (title treatment, notice board, one big enter
    /// button, version in the corner) → HOME page (player info bar,
    /// weapon backpack, start button, settings). Built in code with the
    /// same conventions as LoadingScreen (same font, same palette) — no
    /// hand-authored UI assets. V1 scope: guest entry only, no account
    /// system behind the login page yet.
    /// </summary>
    public class StartScreen : MonoBehaviour
    {
        /// <summary>Raised by the home page's start button, with the chosen starting weapon id.</summary>
        public event Action<string> OnStartGame;

        private static readonly Color BgColor = new Color(0.08f, 0.09f, 0.12f, 1f);
        private static readonly Color PanelColor = new Color(1f, 1f, 1f, 0.08f);
        private static readonly Color AccentColor = new Color(0.35f, 0.85f, 0.45f, 1f);
        private static readonly Color SakuraColor = new Color(0.98f, 0.65f, 0.75f, 1f);
        private static readonly Color OwnedColor = new Color(0.16f, 0.35f, 0.22f, 1f);
        private static readonly Color SelectedColor = new Color(0.95f, 0.75f, 0.25f, 1f);
        private static readonly Color LockedColor = new Color(0.15f, 0.15f, 0.17f, 1f);
        private static readonly Color GreyText = new Color(0.62f, 0.64f, 0.68f, 1f);

        private Canvas _canvas;
        private GameObject _loginPanel;
        private GameObject _homePanel;
        private GameObject _settingsPanel;
        private Text _selectedText;
        private string _selectedWeaponId = WeaponCatalog.StarterWeaponIds[0];
        private readonly Dictionary<string, Button> _weaponButtons =
            new Dictionary<string, Button>();
        private readonly Dictionary<string, Text> _weaponSubTexts =
            new Dictionary<string, Text>();

        // ---- public flow ---------------------------------------------------

        public void ShowLogin()
        {
            EnsureBuilt();
            _canvas.gameObject.SetActive(true);
            _loginPanel.SetActive(true);
            _homePanel.SetActive(false);
            _settingsPanel.SetActive(false);
        }

        public void ShowHome()
        {
            EnsureBuilt();
            _canvas.gameObject.SetActive(true);
            _loginPanel.SetActive(false);
            _homePanel.SetActive(true);
            _settingsPanel.SetActive(false);
            RefreshBackpack();
        }

        public void Hide()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        // ---- construction ----------------------------------------------------

        private void EnsureBuilt()
        {
            if (_canvas != null) return;

            var canvasGo = new GameObject("StartCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 90; // below LoadingScreen (100)
            // Scale with screen size against a 1920x1080 reference: at
            // constant pixel size the login button (y -330, 100 tall)
            // would hang 20px off the bottom of a 720p landscape screen.
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // uGUI input: nothing in the project ever created an
            // EventSystem (the loading screen has no buttons, so the
            // gap stayed invisible until these interactive pages).
            // Without one, no Button receives a touch on device.
            EnsureEventSystem();

            _loginPanel = BuildLoginPage(canvasGo.transform);
            _homePanel = BuildHomePage(canvasGo.transform);
            _settingsPanel = BuildSettingsPanel(canvasGo.transform);
        }

        private GameObject BuildLoginPage(Transform parent)
        {
            var panel = MakePanel(parent, "LoginPage", BgColor);

            // Sakura band + petals: simple code-drawn decoration in the
            // LoadingScreen palette's pink accent.
            var band = MakeImage(panel.transform, "SakuraBand", SakuraColor);
            band.rectTransform.anchorMin = new Vector2(0f, 1f);
            band.rectTransform.anchorMax = new Vector2(1f, 1f);
            band.rectTransform.offsetMin = new Vector2(0f, -14f);
            band.rectTransform.offsetMax = new Vector2(0f, 0f);
            var petalSpots = new[]
            {
                new Vector2(-330f, 150f), new Vector2(290f, 190f),
                new Vector2(390f, 60f), new Vector2(-420f, 30f),
                new Vector2(-240f, 230f),
            };
            for (var i = 0; i < petalSpots.Length; i++)
            {
                var petal = MakeImage(panel.transform, "Petal" + i,
                    new Color(0.98f, 0.65f, 0.75f, 0.55f));
                petal.rectTransform.sizeDelta = new Vector2(34f, 34f);
                petal.rectTransform.anchoredPosition = petalSpots[i];
                petal.rectTransform.rotation = Quaternion.Euler(0f, 0f, 25f + 35f * i);
            }

            var title = MakeText(panel.transform, "Title", "jp-game", 96);
            title.rectTransform.anchoredPosition = new Vector2(0f, 120f);
            var subtitle = MakeText(panel.transform, "Subtitle", "日语大冒险", 52);
            subtitle.color = SakuraColor;
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, 38f);

            var notice = MakeImage(panel.transform, "NoticeBoard", PanelColor);
            notice.rectTransform.sizeDelta = new Vector2(760f, 190f);
            notice.rectTransform.anchoredPosition = new Vector2(0f, -140f);
            var noticeTitle = MakeText(notice.transform, "NoticeTitle", "公告", 30);
            noticeTitle.rectTransform.anchoredPosition = new Vector2(0f, 62f);
            var noticeBody = MakeText(notice.transform, "NoticeBody",
                "欢迎来到日语大冒险\n听发音、认假名，打对怪就能通关\n" +
                "あ行 → か行 → さ行，逐行解锁新区域\n打错的假名会进 Boss 复习区，答对两次才放行", 25);
            noticeBody.rectTransform.sizeDelta = new Vector2(720f, 130f);
            noticeBody.rectTransform.anchoredPosition = new Vector2(0f, -18f);

            var enter = MakeButton(panel.transform, "EnterButton", "进入游戏",
                new Vector2(440f, 100f), AccentColor, 42);
            ((RectTransform)enter.transform).anchoredPosition = new Vector2(0f, -330f);
            enter.onClick.AddListener(ShowHome);

            var guest = MakeText(panel.transform, "GuestNote", "游客模式 · 无需注册", 22);
            guest.color = GreyText;
            Place(guest.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 16f), new Vector2(340f, 40f));
            guest.alignment = TextAnchor.MiddleLeft;

            var version = MakeText(panel.transform, "Version",
                "版本 " + Application.version, 22);
            version.color = GreyText;
            Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 16f), new Vector2(340f, 40f));
            version.alignment = TextAnchor.MiddleRight;

            return panel;
        }

        private GameObject BuildHomePage(Transform parent)
        {
            var panel = MakePanel(parent, "HomePage", BgColor);

            // Top player-info bar
            var bar = MakeImage(panel.transform, "InfoBar", PanelColor);
            bar.rectTransform.anchorMin = new Vector2(0f, 1f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.offsetMin = new Vector2(0f, -112f);
            bar.rectTransform.offsetMax = Vector2.zero;

            var avatar = MakeImage(bar.transform, "Avatar", SakuraColor);
            Place(avatar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(66f, 0f), new Vector2(84f, 84f));
            var avatarText = MakeText(avatar.transform, "AvatarText", "清", 44);
            Stretch(avatarText.rectTransform);

            var nickname = MakeText(bar.transform, "Nickname", "一缕清风", 36);
            Place(nickname.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(168f, 16f), new Vector2(420f, 52f));
            nickname.alignment = TextAnchor.MiddleLeft;
            var level = MakeText(bar.transform, "Level", "Lv.1 · 冒险者", 23);
            level.color = GreyText;
            Place(level.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(168f, -26f), new Vector2(420f, 40f));
            level.alignment = TextAnchor.MiddleLeft;

            var settings = MakeButton(bar.transform, "SettingsButton", "设置",
                new Vector2(132f, 64f), LockedColor, 28);
            Place(settings.GetComponent<RectTransform>(),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-86f, 0f), new Vector2(132f, 64f));
            settings.onClick.AddListener(() => _settingsPanel.SetActive(true));

            // Weapon backpack
            var pack = MakeImage(panel.transform, "Backpack", PanelColor);
            pack.rectTransform.sizeDelta = new Vector2(940f, 520f);
            pack.rectTransform.anchoredPosition = new Vector2(0f, 36f);
            var packTitle = MakeText(pack.transform, "BackpackTitle", "武器背包", 36);
            Place(packTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -36f), new Vector2(300f, 54f));
            packTitle.alignment = TextAnchor.MiddleLeft;
            var packHint = MakeText(pack.transform, "BackpackHint",
                "点选已拥有的武器，作为进入小岛时的开局武器", 22);
            packHint.color = GreyText;
            Place(packHint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -76f), new Vector2(700f, 36f));
            packHint.alignment = TextAnchor.MiddleLeft;

            var gridGo = new GameObject("WeaponGrid");
            gridGo.transform.SetParent(pack.transform, false);
            var gridRect = gridGo.AddComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(0.5f, 0.5f);
            gridRect.anchorMax = new Vector2(0.5f, 0.5f);
            gridRect.sizeDelta = new Vector2(884f, 394f);
            gridRect.anchoredPosition = new Vector2(0f, -50f);
            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(164f, 88f);
            grid.spacing = new Vector2(10f, 10f);
            grid.padding = new RectOffset(6, 6, 6, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            foreach (var def in WeaponCatalog.All)
            {
                var id = def.id;
                var owned = Array.IndexOf(WeaponCatalog.StarterWeaponIds, id) >= 0;
                var button = MakeButton(gridGo.transform, "Weapon_" + id,
                    def.displayName, new Vector2(164f, 88f),
                    owned ? OwnedColor : LockedColor, 32);
                var sub = MakeText(button.transform, "Sub",
                    owned ? "" : "未解锁", 19);
                sub.color = GreyText;
                Place(sub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 20f), new Vector2(150f, 30f));
                button.interactable = owned;
                if (owned) button.onClick.AddListener(() => SelectWeapon(id));
                _weaponButtons[id] = button;
                _weaponSubTexts[id] = sub;
            }

            _selectedText = MakeText(pack.transform, "SelectedWeapon", "", 26);
            Place(_selectedText.rectTransform, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(600f, 44f));

            var exit = MakeButton(panel.transform, "ExitButton", "退出",
                new Vector2(180f, 72f), LockedColor, 28);
            Place(exit.GetComponent<RectTransform>(), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(106f, 46f), new Vector2(180f, 72f));
            exit.onClick.AddListener(ShowLogin);

            var start = MakeButton(panel.transform, "StartButton", "开始游戏",
                new Vector2(400f, 96f), AccentColor, 40);
            Place(start.GetComponent<RectTransform>(), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(150f, 58f), new Vector2(400f, 96f));
            start.onClick.AddListener(() => OnStartGame?.Invoke(_selectedWeaponId));

            return panel;
        }

        private GameObject BuildSettingsPanel(Transform parent)
        {
            var panel = MakePanel(parent, "SettingsPanel",
                new Color(0f, 0f, 0f, 0.6f));

            var card = MakeImage(panel.transform, "SettingsCard",
                new Color(0.13f, 0.14f, 0.18f, 1f));
            card.rectTransform.sizeDelta = new Vector2(580f, 440f);

            var title = MakeText(card.transform, "SettingsTitle", "设置", 38);
            title.rectTransform.anchoredPosition = new Vector2(0f, 168f);

            var volumeLabel = MakeText(card.transform, "VolumeLabel", "音量", 27);
            Place(volumeLabel.rectTransform, new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(46f, 78f), new Vector2(90f, 44f));
            volumeLabel.alignment = TextAnchor.MiddleLeft;

            var slider = MakeSlider(card.transform, "VolumeSlider",
                new Vector2(56f, 78f), new Vector2(400f, 34f));
            slider.value = AudioListener.volume;
            slider.onValueChanged.AddListener(v => AudioListener.volume = v);

            var backToLogin = MakeButton(card.transform, "BackToLogin", "返回登录",
                new Vector2(210f, 74f), LockedColor, 28);
            ((RectTransform)backToLogin.transform).anchoredPosition = new Vector2(-118f, -140f);
            backToLogin.onClick.AddListener(ShowLogin);

            var close = MakeButton(card.transform, "CloseSettings", "关闭",
                new Vector2(210f, 74f), OwnedColor, 28);
            ((RectTransform)close.transform).anchoredPosition = new Vector2(118f, -140f);
            close.onClick.AddListener(() => _settingsPanel.SetActive(false));

            panel.SetActive(false);
            return panel;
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
                    label.color = new Color(0.12f, 0.10f, 0.02f, 1f);
                    _weaponSubTexts[pair.Key].text = "开局武器";
                    _weaponSubTexts[pair.Key].color = new Color(0.35f, 0.28f, 0.05f, 1f);
                }
                else if (pair.Value.interactable)
                {
                    image.color = OwnedColor;
                    label.color = Color.white;
                    _weaponSubTexts[pair.Key].text = "";
                }
            }
            var def = WeaponCatalog.Find(_selectedWeaponId);
            if (_selectedText != null && def != null)
                _selectedText.text = "开局武器：" + def.displayName;
        }

        // ---- small builders (same conventions as LoadingScreen) ---------------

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

        private static Text MakeText(Transform parent, string name, string text, int size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(900f, 90f);
            return label;
        }

        private static Button MakeButton(Transform parent, string name, string text,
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

            var label = MakeText(go.transform, "Label", text, fontSize);
            Stretch(label.rectTransform);
            return button;
        }

        private static Slider MakeSlider(Transform parent, string name,
            Vector2 anchoredPosition, Vector2 size)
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

            var bg = MakeImage(go.transform, "Background",
                new Color(1f, 1f, 1f, 0.18f));
            Stretch(bg.rectTransform);

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRect.offsetMin = Vector2.zero;
            fillAreaRect.offsetMax = Vector2.zero;
            var fill = MakeImage(fillArea.transform, "Fill", AccentColor);
            Stretch(fill.rectTransform);
            slider.fillRect = fill.rectTransform;

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            var handleAreaRect = handleArea.AddComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = Vector2.zero;
            handleAreaRect.offsetMax = Vector2.zero;
            var handle = MakeImage(handleArea.transform, "Handle", Color.white);
            handle.rectTransform.sizeDelta = new Vector2(36f, 36f);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            return slider;
        }

        private static void Place(RectTransform rect, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            // Point-anchored elements pivot on that same point, so the
            // position reads as "the box's anchored corner/edge point"
            // instead of its centre — corner items stay on screen.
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
