using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FDSGAME.Core;
using FDSGAME.Data;
using FDSGAME.Player;
using FDSGAME.Weapons;
using FDSGAME.World;

namespace FDSGAME.UI
{
    /// <summary>
    /// In-game HUD + result panels wired to GameManager and WeaponController:
    /// - top-left: HP, score, current gojuon row progress
    /// - top-center: quest target romaji + hint + replay pronunciation button
    /// - boss review banner (mistake count / active Boss review) + transient notice
    /// - top-right: return-to-home button + minimap (tap opens full map)
    /// - bottom-left: joystick (fixed home base by default; a
    ///   follow-the-thumb floating mode lives in the settings panel)
    /// - bottom-right: MOBA fan cluster — big attack button, skill and
    ///   dash buttons with radial cooldown sweeps, weapon switch, and
    ///   the three universal extra-skill buttons; the weapon
    ///   name/status sit in a compact card above the fan
    /// - center modals: row clear (with stars), boss clear, game over
    /// All cards and modals wear the chamfered neon-rim panel language
    /// of the login/Home screens. Built procedurally in code (same
    /// palette & font as LoadingScreen / StartScreen).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        public static bool IsAnyModalOpen => Instance != null &&
            (Instance._anyModalOpen ||
             (Instance._map != null && Instance._map.IsOpen) ||
             (Instance._devPanel != null && Instance._devPanel.activeSelf) ||
             (Instance._settingsPanel != null && Instance._settingsPanel.activeSelf));

        private static readonly Color CardColor = new Color(0.08f, 0.09f, 0.12f, 0.72f);
        private static readonly Color ModalBgColor = new Color(0.08f, 0.09f, 0.12f, 0.94f);
        private static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color AccentColor = new Color(0.35f, 0.85f, 0.45f, 1f);
        private static readonly Color SakuraColor = new Color(0.98f, 0.65f, 0.75f, 1f);
        private static readonly Color OwnedColor = new Color(0.16f, 0.35f, 0.22f, 1f);
        private static readonly Color SelectedColor = new Color(0.95f, 0.75f, 0.25f, 1f);
        private static readonly Color LockedColor = new Color(0.15f, 0.15f, 0.17f, 0.92f);
        private static readonly Color GreyText = new Color(0.62f, 0.64f, 0.68f, 1f);
        private static readonly Color DangerColor = new Color(0.92f, 0.32f, 0.32f, 1f);
        private static readonly Color GunAccentColor = new Color(1.00f, 0.62f, 0.18f, 1f);
        private static readonly Color MeleeAccentColor = new Color(0.96f, 0.34f, 0.30f, 1f);
        private static readonly Color BowAccentColor = new Color(0.30f, 0.88f, 0.56f, 1f);
        private static readonly Color DashAccentColor = new Color(0.24f, 0.72f, 1.00f, 0.96f);
        private static readonly Color SkillAccentColor = new Color(0.72f, 0.52f, 1.00f, 0.96f);
        private static readonly Color SwapAccentColor = new Color(0.32f, 0.82f, 0.56f, 0.96f);
        private static readonly Color DiscCoreDark = new Color(0.06f, 0.09f, 0.14f, 0.76f);
        /// <summary>Neon edge colour of the tech panel language shared
        /// with the login/Home screens (chamfered rims below).</summary>
        private static readonly Color TechCyan = new Color(0.30f, 0.88f, 1.00f, 0.95f);

        private enum HudIconKind
        {
            FireGun, AttackMelee, AttackBow, Dash, Skill, SwapWeapon,
            Lightning, Burst, Shockwave
        }

        [Header("HUD")]
        public Text targetRomajiText;
        public Text targetHintText;
        public Text hpText;
        public Text scoreText;
        public Text progressText;
        public Text bossBannerText;
        public Button replaySoundButton;
        public Button returnHomeButton;

        [Header("Weapon bar")]
        public Text weaponNameText;
        public Text weaponStatusText;
        public Button nextWeaponButton;

        public VirtualJoystick Joystick { get; private set; }

        private WeaponController _weapons;
        private PlayerAttack _attack;
        private SkillController _skills;
        private MapView _map;
        private CameraDragZone _cameraDragZone;
        private Transform _playerTransform;
        private GameObject _devPanel;
        private GameObject _settingsPanel;
        private Button _fixedModeButton;
        private Button _floatModeButton;

        /// <summary>Joystick mode setting: 0 = 固定摇杆 (default),
        /// 1 = 跟随摇杆. Persisted across runs.</summary>
        private const string JoystickModeKey = "JoystickFloating";
        private GameObject _crosshair;
        private Image _attackIconImage;
        private Image _attackRimImage;
        private Image _attackHaloImage;
        private Image _skillCooldownImage;
        private Text _skillCooldownText;
        private Text _skillNameText;
        private string _lastSkillName;
        private Image _dashCooldownImage;
        private Text _dashCooldownText;
        private readonly Image[] _extraCooldownImages =
            new Image[SkillController.ExtraSkillCount];
        private readonly Text[] _extraCooldownTexts =
            new Text[SkillController.ExtraSkillCount];
        private Canvas _canvas;
        private RectTransform _safeAreaRoot;
        private Rect _lastSafeArea;
        private GameObject _bossBannerObj;
        private GameObject _noticeObj;
        private Text _noticeText;
        private float _noticeTimer;
        private string _lastWeaponStatus;
        private bool _anyModalOpen;

        // Runtime-owned procedural HUD sprites (disposed in OnDestroy)
        private readonly List<Object> _ownedAssets = new List<Object>();
        private Sprite _discSprite;
        private Sprite _joystickBaseSprite;
        private Sprite _joystickArcSprite;
        private Sprite _joystickKnobSprite;
        private Sprite _buttonGlowSprite;
        private Sprite _buttonDiscSprite;
        private Sprite _panelFillSprite;
        private Sprite _panelRimSprite;
        /// <summary>Chamfered fill shared with the static MakeButton
        /// (assigned in BuildHudSprites before any button is built).</summary>
        private static Sprite _sButtonSprite;
        private readonly Dictionary<HudIconKind, Sprite> _hudIcons = new Dictionary<HudIconKind, Sprite>();

        [Header("Panels")]
        public GameObject mainMenuPanel;
        public GameObject rowClearPanel;
        public Text rowClearText;
        public Text starsText;
        public GameObject bossClearPanel;
        public GameObject gameOverPanel;

        private void Awake()
        {
            Instance = this;
            EnsureBuilt();
        }

        private void OnEnable()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.OnTargetChanged += ShowTarget;
            gm.OnHpChanged += ShowHp;
            gm.OnScoreChanged += ShowScore;
            gm.OnRowCleared += ShowRowClear;
            gm.OnBossCleared += HandleBossCleared;
            gm.OnGameOver += HandleGameOver;
        }

        private void OnDisable()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnTargetChanged -= ShowTarget;
                gm.OnHpChanged -= ShowHp;
                gm.OnScoreChanged -= ShowScore;
                gm.OnRowCleared -= ShowRowClear;
                gm.OnBossCleared -= HandleBossCleared;
                gm.OnGameOver -= HandleGameOver;
            }
            if (_weapons != null)
            {
                _weapons.OnWeaponChanged -= ShowWeapon;
                _weapons.OnStatusChanged -= ShowWeaponStatus;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            for (var i = 0; i < _ownedAssets.Count; i++)
            {
                if (_ownedAssets[i] != null) Destroy(_ownedAssets[i]);
            }
            _ownedAssets.Clear();
            _hudIcons.Clear();
        }

        private void Start()
        {
            ShowPanel(null);
            SyncFromGameManager();
        }

        private void LateUpdate()
        {
            if (_safeAreaRoot != null && Screen.safeArea != _lastSafeArea)
                ApplySafeArea();

            if (_noticeTimer > 0f)
            {
                _noticeTimer -= Time.unscaledDeltaTime;
                if (_noticeTimer <= 0f && _noticeObj != null)
                    _noticeObj.SetActive(false);
            }

            RefreshCooldowns();
        }

        private void RefreshCooldowns()
        {
            if (_skills == null) return;
            if (_skillCooldownImage != null)
            {
                var left = _skills.WeaponSkillCooldown01;
                _skillCooldownImage.fillAmount = left;
                if (_skillCooldownText != null)
                    _skillCooldownText.text = left > 0f
                        ? Mathf.CeilToInt(_skills.WeaponSkillSecondsLeft).ToString()
                        : "";
                var name = _skills.WeaponSkillName;
                if (name != _lastSkillName)
                {
                    _lastSkillName = name;
                    if (_skillNameText != null) _skillNameText.text = name;
                }
            }
            if (_dashCooldownImage != null)
            {
                var left = _skills.DashCooldown01;
                _dashCooldownImage.fillAmount = left;
                if (_dashCooldownText != null)
                    _dashCooldownText.text = left > 0f
                        ? Mathf.CeilToInt(_skills.DashSecondsLeft).ToString()
                        : "";
            }
            for (var i = 0; i < _extraCooldownImages.Length; i++)
            {
                if (_extraCooldownImages[i] == null) continue;
                var left = _skills.ExtraSkillCooldown01(i);
                _extraCooldownImages[i].fillAmount = left;
                if (_extraCooldownTexts[i] != null)
                    _extraCooldownTexts[i].text = left > 0f
                        ? Mathf.CeilToInt(_skills.ExtraSkillSecondsLeft(i)).ToString()
                        : "";
            }
        }

        private void SyncFromGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            ShowHp(gm.Hp, gm.maxHp);
            ShowScore(gm.Score);
            if (gm.HasTarget) ShowTarget(gm.CurrentTarget);
            else RefreshProgressAndBoss(gm);
        }

        private void HandleBossCleared() => ShowPanel(bossClearPanel);
        private void HandleGameOver() => ShowPanel(gameOverPanel);

        private void ShowTarget(KanaEntry entry)
        {
            var gm = GameManager.Instance;
            if (targetRomajiText != null) targetRomajiText.text = entry.Romaji;
            if (targetHintText != null)
                targetHintText.text = gm != null && gm.Mode == QuestMode.Boss
                    ? "Boss 错题复习：打你错过的假名！"
                    : $"去打带着「{entry.Romaji}」的怪";
            RefreshProgressAndBoss(gm);
        }

        private void ShowHp(int hp, int maxHp)
        {
            if (hpText == null) return;
            hpText.text = $"HP {hp}/{maxHp}";
            hpText.color = hp <= 2 ? DangerColor : Color.white;
            RefreshProgressAndBoss(GameManager.Instance);
        }

        private void ShowScore(int score)
        {
            if (scoreText != null) scoreText.text = $"得分 {score}";
        }

        private void RefreshProgressAndBoss(GameManager gm)
        {
            if (gm == null) return;
            if (progressText != null)
            {
                if (gm.Mode == QuestMode.Boss)
                {
                    progressText.text = $"Boss 复习 · 剩 {gm.Review.Count} 题";
                    progressText.color = SakuraColor;
                }
                else
                {
                    var rowName = KanaData.RowNames[Mathf.Clamp(gm.UnlockedRow, 0, KanaData.RowCount - 1)];
                    progressText.text = $"{rowName} {gm.ClearedInCurrentRow}/{gm.TotalInCurrentRow} · 区 {gm.UnlockedRow + 1}/{KanaData.RowCount}";
                    progressText.color = AccentColor;
                }
            }

            if (_bossBannerObj == null || bossBannerText == null) return;
            var mistakes = gm.Review != null ? gm.Review.Count : 0;
            if (gm.Mode == QuestMode.Boss)
            {
                _bossBannerObj.SetActive(true);
                bossBannerText.text = $"Boss 错题复习中 · 剩余 {mistakes} 个（连续答对 2 次出队）";
                bossBannerText.color = SelectedColor;
            }
            else if (mistakes > 0)
            {
                _bossBannerObj.SetActive(true);
                bossBannerText.text = $"错题待复习 {mistakes} 个 · 可前往北方鸟居挑战 Boss";
                bossBannerText.color = SakuraColor;
            }
            else
            {
                _bossBannerObj.SetActive(false);
            }
        }

        public void ShowBossNotice(string message, float duration = 2.2f)
        {
            if (_noticeObj == null || _noticeText == null) return;
            _noticeText.text = message;
            _noticeObj.SetActive(true);
            _noticeTimer = duration;
        }

        private void ShowRowClear(int row)
        {
            if (rowClearText != null)
                rowClearText.text = $"{KanaData.RowNames[row]} 通关！";
            if (starsText != null)
                starsText.text = new string('★', GameManager.Instance.StarsForRun());
            ShowPanel(rowClearPanel);
        }

        private void ShowPanel(GameObject panel)
        {
            _anyModalOpen = panel != null;
            foreach (var p in new[] { mainMenuPanel, rowClearPanel, bossClearPanel, gameOverPanel })
                if (p != null) p.SetActive(p == panel);
        }

        // Weapon bar ---------------------------------------------------------

        /// <summary>Called once by WorldBootstrap after the player is built.</summary>
        public void BindWeapons(WeaponController controller)
        {
            EnsureBuilt();
            if (_weapons != null)
            {
                _weapons.OnWeaponChanged -= ShowWeapon;
                _weapons.OnStatusChanged -= ShowWeaponStatus;
            }
            _weapons = controller;
            if (_weapons == null) return;

            _weapons.OnWeaponChanged += ShowWeapon;
            _weapons.OnStatusChanged += ShowWeaponStatus;
            if (nextWeaponButton != null)
            {
                nextWeaponButton.onClick.RemoveListener(OnNextWeaponButton);
                nextWeaponButton.onClick.AddListener(OnNextWeaponButton);
            }
            if (_weapons.CurrentDefinition != null)
                ShowWeapon(_weapons.CurrentDefinition);
            if (_weapons.Current != null)
                ShowWeaponStatus(_weapons.Current.StatusText);
        }

        private void ShowWeapon(WeaponDefinition definition)
        {
            if (weaponNameText != null && definition != null)
                weaponNameText.text = definition.displayName;
            // Tactical-shooter dressing (00007R): the centre crosshair
            // is shown only while a firearm is equipped.
            var isGun = definition != null && definition.archetype == WeaponArchetype.Gun;
            if (_crosshair != null) _crosshair.SetActive(isGun);

            if (definition == null) return;
            var kind = isGun ? HudIconKind.FireGun
                : definition.archetype == WeaponArchetype.Bow ? HudIconKind.AttackBow
                : HudIconKind.AttackMelee;
            var accent = isGun ? GunAccentColor
                : definition.archetype == WeaponArchetype.Bow ? BowAccentColor
                : MeleeAccentColor;
            if (_attackIconImage != null && _hudIcons.TryGetValue(kind, out var iconSprite))
                _attackIconImage.sprite = iconSprite;
            if (_attackRimImage != null) _attackRimImage.color = accent;
            if (_attackHaloImage != null)
                _attackHaloImage.color = new Color(accent.r, accent.g, accent.b, 0.36f);
        }

        /// <summary>Peacekeeper/CS:GO open-centre four-tick crosshair + center dot.</summary>
        private void BuildCrosshair(Transform parent)
        {
            var root = new GameObject("Crosshair");
            root.transform.SetParent(parent, false);
            var rootRect = root.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(52f, 52f);

            var color = new Color(1f, 1f, 1f, 0.92f);
            AddCrosshairTick(root.transform, "CrossLeft", new Vector2(-14f, 0f), new Vector2(14f, 3f), color);
            AddCrosshairTick(root.transform, "CrossRight", new Vector2(14f, 0f), new Vector2(14f, 3f), color);
            AddCrosshairTick(root.transform, "CrossTop", new Vector2(0f, 14f), new Vector2(3f, 14f), color);
            AddCrosshairTick(root.transform, "CrossBottom", new Vector2(0f, -14f), new Vector2(3f, 14f), color);
            AddCrosshairTick(root.transform, "CrossDot", Vector2.zero, new Vector2(4f, 4f), color);

            _crosshair = root;
            _crosshair.SetActive(false);
        }

        private static void AddCrosshairTick(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var tick = MakeImage(parent, name, color);
            tick.raycastTarget = false;
            Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var sh = tick.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.72f);
            sh.effectDistance = new Vector2(1f, -1f);
        }

        private void ShowWeaponStatus(string status)
        {
            var next = status ?? "";
            if (next == _lastWeaponStatus) return;
            _lastWeaponStatus = next;
            if (weaponStatusText != null) weaponStatusText.text = next;
        }

        public void OnNextWeaponButton() => _weapons?.SwitchNext();

        // Fan cluster bindings (called once by WorldBootstrap) --------------

        /// <summary>Wires the big fan attack button to PlayerAttack's
        /// press/release path (facing-direction aim, bow draw works).</summary>
        public void BindAttack(PlayerAttack attack)
        {
            EnsureBuilt();
            _attack = attack;
        }

        /// <summary>Wires the skill/dash fan buttons + cooldown sweeps.</summary>
        public void BindSkills(SkillController skills)
        {
            EnsureBuilt();
            _skills = skills;
            _lastSkillName = null;
        }

        /// <summary>Feeds the player transform to the minimap/full map
        /// (and keeps it for the dev-mode teleport panel).</summary>
        public void BindMap(Transform player)
        {
            EnsureBuilt();
            _playerTransform = player;
            _map?.Bind(player);
        }

        /// <summary>Wires the right-side multi-touch drag zone to the orbit camera.</summary>
        public void BindCamera(CameraFollow cameraFollow)
        {
            EnsureBuilt();
            _cameraDragZone?.Bind(cameraFollow);
        }

        private void OnAttackButtonDown() => _attack?.PressAttack();
        private void OnAttackButtonUp() => _attack?.ReleaseAttack();
        private void OnSkillButtonDown() => _skills?.CastWeaponSkill();
        private void OnDashButtonDown() => _skills?.CastDash();

        // Button hooks -------------------------------------------------------

        public void OnStartButton()
        {
            ShowPanel(null);
            GameManager.Instance?.ResetRun();
        }

        public void OnContinueButton() => ShowPanel(null);

        public void OnRestartButton()
        {
            ShowPanel(null);
            GameManager.Instance?.ResetRun();
        }

        public void OnReturnHomeButton()
        {
            GameStartSettings.ReturnToHome = true;
            SceneManager.LoadScene("Boot");
        }

        // Procedural HUD construction ----------------------------------------

        private void EnsureBuilt()
        {
            if (_canvas != null) return;
            BuildHudSprites();

            var canvasGo = new GameObject("HudCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeAreaRoot");
            safeGo.transform.SetParent(canvasGo.transform, false);
            _safeAreaRoot = safeGo.AddComponent<RectTransform>();
            ApplySafeArea();

            // Right-side camera drag zone goes in FIRST so every HUD card,
            // button & minimap built afterwards sits above it.
            BuildCameraDragZone(_safeAreaRoot);
            BuildTopLeftStats(_safeAreaRoot);
            BuildTopCenterTarget(_safeAreaRoot);
            BuildTopRightHome(_safeAreaRoot);
            BuildJoystick(_safeAreaRoot);
            BuildActionCluster(_safeAreaRoot);
            BuildCrosshair(_safeAreaRoot);
            _map = MapView.Build(_safeAreaRoot, null, _panelRimSprite);
            BuildNoticeBar(_safeAreaRoot);
            BuildModals(canvasGo.transform);
            BuildDevPanel(canvasGo.transform);
            BuildSettingsPanel(canvasGo.transform);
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

        private void BuildTopLeftStats(Transform parent)
        {
            var card = MakePanel(parent, "StatsCard", CardColor, TechCyan);
            Place(card.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -24f), new Vector2(400f, 132f));

            hpText = MakeText(card.transform, "HpText", "HP 5/5", 32, TextAnchor.MiddleLeft);
            Place(hpText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -14f), new Vector2(170f, 44f));

            scoreText = MakeText(card.transform, "ScoreText", "得分 0", 30, TextAnchor.MiddleRight);
            scoreText.color = SelectedColor;
            Place(scoreText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-22f, -14f), new Vector2(180f, 44f));

            progressText = MakeText(card.transform, "ProgressText", "あ行 0/5 · 区 1/3", 26, TextAnchor.MiddleLeft);
            progressText.color = AccentColor;
            Place(progressText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(22f, 16f), new Vector2(356f, 44f));
        }

        private void BuildTopCenterTarget(Transform parent)
        {
            var card = MakePanel(parent, "TargetCard", CardColor, TechCyan);
            Place(card.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(620f, 132f));

            targetRomajiText = MakeText(card.transform, "TargetRomaji", "...", 58, TextAnchor.MiddleCenter);
            Place(targetRomajiText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-56f, -8f), new Vector2(440f, 70f));

            targetHintText = MakeText(card.transform, "TargetHint", "听发音并打对假名怪", 24, TextAnchor.MiddleCenter);
            targetHintText.color = GreyText;
            Place(targetHintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-56f, 12f), new Vector2(460f, 40f));

            replaySoundButton = MakeButton(card.transform, "ReplaySoundButton", "重播",
                new Vector2(124f, 84f), OwnedColor, 28);
            Place(replaySoundButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-20f, 0f), new Vector2(124f, 84f));
            replaySoundButton.onClick.AddListener(() => GameManager.Instance?.ReplayPronunciation());
            replaySoundButton.gameObject.AddComponent<DragBlocker>();

            var banner = MakePanel(parent, "BossReviewBanner", CardColor, SelectedColor);
            Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -168f), new Vector2(680f, 48f));
            bossBannerText = MakeText(banner.transform, "BossBannerText", "", 24, TextAnchor.MiddleCenter);
            Stretch(bossBannerText.rectTransform);
            _bossBannerObj = banner.gameObject;
            _bossBannerObj.SetActive(false);
        }

        private void BuildTopRightHome(Transform parent)
        {
            returnHomeButton = MakeButton(parent, "ReturnHomeButton", "主页",
                new Vector2(132f, 60f), LockedColor, 26);
            Place(returnHomeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -24f), new Vector2(132f, 60f));
            returnHomeButton.onClick.AddListener(OnReturnHomeButton);
            returnHomeButton.gameObject.AddComponent<DragBlocker>();

            // Development mode (00008R): every level and map is directly
            // selectable — this entry opens the destination panel. It
            // sits left of the home button (below it is the minimap).
            var devButton = MakeButton(parent, "DevModeButton", "开发模式",
                new Vector2(132f, 60f), LockedColor, 24);
            Place(devButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-172f, -24f), new Vector2(132f, 60f));
            devButton.onClick.AddListener(() =>
            {
                if (_devPanel != null) _devPanel.SetActive(true);
            });
            devButton.gameObject.AddComponent<DragBlocker>();

            // Settings entry (joystick mode lives here — the world
            // HUD has no pause menu, and this row is its top bar).
            var settingsButton = MakeButton(parent, "SettingsButton", "设置",
                new Vector2(132f, 60f), LockedColor, 26);
            Place(settingsButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-316f, -24f), new Vector2(132f, 60f));
            settingsButton.onClick.AddListener(() =>
            {
                if (_settingsPanel != null) _settingsPanel.SetActive(true);
            });
            settingsButton.gameObject.AddComponent<DragBlocker>();
        }

        /// <summary>
        /// The settings panel: currently the one player-facing
        /// preference — joystick mode （固定 / 跟随）, persisted in
        /// PlayerPrefs and applied to the live joystick at once.
        /// </summary>
        private void BuildSettingsPanel(Transform parent)
        {
            var overlay = MakeImage(parent, "SettingsPanel", OverlayColor);
            Stretch(overlay.rectTransform);

            var card = MakePanel(overlay.transform, "Card", ModalBgColor, TechCyan);
            card.rectTransform.sizeDelta = new Vector2(640f, 400f);

            var title = MakeText(card.transform, "Title", "设置", 36,
                TextAnchor.MiddleCenter);
            title.color = SelectedColor;
            title.rectTransform.anchoredPosition = new Vector2(0f, 140f);
            title.rectTransform.sizeDelta = new Vector2(560f, 56f);

            var label = MakeText(card.transform, "JoystickModeLabel", "摇杆模式", 28,
                TextAnchor.MiddleCenter);
            label.color = GreyText;
            label.rectTransform.anchoredPosition = new Vector2(0f, 74f);
            label.rectTransform.sizeDelta = new Vector2(560f, 44f);

            _fixedModeButton = MakeButton(card.transform, "FixedModeButton", "固定摇杆",
                new Vector2(216f, 84f), OwnedColor, 28);
            _fixedModeButton.GetComponent<RectTransform>().anchoredPosition =
                new Vector2(-124f, -8f);
            _fixedModeButton.onClick.AddListener(() => SetJoystickMode(false));

            _floatModeButton = MakeButton(card.transform, "FloatModeButton", "跟随摇杆",
                new Vector2(216f, 84f), LockedColor, 28);
            _floatModeButton.GetComponent<RectTransform>().anchoredPosition =
                new Vector2(124f, -8f);
            _floatModeButton.onClick.AddListener(() => SetJoystickMode(true));

            var close = MakeButton(card.transform, "CloseButton", "关闭",
                new Vector2(216f, 72f), LockedColor, 28);
            close.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -132f);
            close.onClick.AddListener(() => _settingsPanel.SetActive(false));

            overlay.gameObject.SetActive(false);
            _settingsPanel = overlay.gameObject;
            RefreshJoystickModeButtons();
        }

        private void SetJoystickMode(bool floating)
        {
            PlayerPrefs.SetInt(JoystickModeKey, floating ? 1 : 0);
            PlayerPrefs.Save();
            if (Joystick != null) Joystick.FloatingMode = floating;
            RefreshJoystickModeButtons();
        }

        private void RefreshJoystickModeButtons()
        {
            var floating = PlayerPrefs.GetInt(JoystickModeKey, 0) == 1;
            if (_fixedModeButton != null)
                _fixedModeButton.targetGraphic.color = floating ? LockedColor : OwnedColor;
            if (_floatModeButton != null)
                _floatModeButton.targetGraphic.color = floating ? OwnedColor : LockedColor;
        }

        /// <summary>
        /// The dev-mode destination panel: one button per destination —
        /// the three island rows, the Boss area and the five city
        /// districts — tapping one teleports the player straight there
        /// (PlayerController.TeleportTo) and closes the panel.
        /// </summary>
        private void BuildDevPanel(Transform parent)
        {
            var overlay = MakeImage(parent, "DevPanel", OverlayColor);
            Stretch(overlay.rectTransform);

            var card = MakePanel(overlay.transform, "Card", ModalBgColor, TechCyan);
            card.rectTransform.sizeDelta = new Vector2(760f, 560f);

            var title = MakeText(card.transform, "Title", "开发模式 · 选择目的地", 36,
                TextAnchor.MiddleCenter);
            title.color = SelectedColor;
            title.rectTransform.anchoredPosition = new Vector2(0f, 224f);
            title.rectTransform.sizeDelta = new Vector2(700f, 56f);

            var destinations = new List<(string, Vector3)>
            {
                ("あ行区", WorldBuilder.ZoneCenters[0]),
                ("か行区", WorldBuilder.ZoneCenters[1]),
                ("さ行区", WorldBuilder.ZoneCenters[2]),
                ("Boss 区", WorldBuilder.BossCenter),
            };
            foreach (var landmark in CityBuilder.Landmarks)
                destinations.Add((landmark.Name, landmark.Position));

            for (var i = 0; i < destinations.Count; i++)
            {
                var (label, point) = destinations[i];
                var column = i % 3;
                var row = i / 3;
                var button = MakeButton(card.transform, "Dest_" + label, label,
                    new Vector2(216f, 84f), OwnedColor, 28);
                button.GetComponent<RectTransform>().anchoredPosition =
                    new Vector2((column - 1) * 236f, 130f - row * 108f);
                var target = point + Vector3.up;
                button.onClick.AddListener(() => TeleportPlayerTo(target));
            }

            var close = MakeButton(card.transform, "CloseButton", "关闭",
                new Vector2(216f, 72f), LockedColor, 28);
            close.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -224f);
            close.onClick.AddListener(() => _devPanel.SetActive(false));

            overlay.gameObject.SetActive(false);
            _devPanel = overlay.gameObject;
        }

        private void TeleportPlayerTo(Vector3 position)
        {
            if (_devPanel != null) _devPanel.SetActive(false);
            var controller = _playerTransform != null
                ? _playerTransform.GetComponent<PlayerController>()
                : null;
            if (controller != null) controller.TeleportTo(position);
        }

        private void BuildJoystick(Transform parent)
        {
            // Floating WR/HoK layered wheel joystick covering the left touch zone
            var zone = MakeImage(parent, "JoystickZone", new Color(1f, 1f, 1f, 0f));
            var zoneRect = zone.rectTransform;
            zoneRect.anchorMin = new Vector2(0f, 0f);
            zoneRect.anchorMax = new Vector2(0.48f, 0.72f);
            zoneRect.pivot = new Vector2(0f, 0f);
            zoneRect.offsetMin = Vector2.zero;
            zoneRect.offsetMax = Vector2.zero;

            var baseImg = MakeImage(zone.transform, "JoystickBase", Color.white);
            baseImg.sprite = _joystickBaseSprite;
            baseImg.raycastTarget = false;
            Place(baseImg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(196f, 196f), new Vector2(248f, 248f));
            baseImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var visualGroup = baseImg.gameObject.AddComponent<CanvasGroup>();
            visualGroup.blocksRaycasts = false;

            var arcImg = MakeImage(baseImg.transform, "DirectionArc", Color.white);
            arcImg.sprite = _joystickArcSprite;
            arcImg.raycastTarget = false;
            Stretch(arcImg.rectTransform);
            arcImg.gameObject.SetActive(false);

            var knobImg = MakeImage(baseImg.transform, "Knob", Color.white);
            knobImg.sprite = _joystickKnobSprite;
            knobImg.raycastTarget = false;
            knobImg.rectTransform.sizeDelta = new Vector2(104f, 104f);

            var joy = zone.gameObject.AddComponent<VirtualJoystick>();
            joy.baseRect = baseImg.rectTransform;
            joy.knobRect = knobImg.rectTransform;
            joy.directionIndicator = arcImg.rectTransform;
            joy.visualGroup = visualGroup;
            joy.idleAlpha = 0.70f;
            joy.radius = 104f;
            joy.FloatingMode = PlayerPrefs.GetInt(JoystickModeKey, 0) == 1;
            Joystick = joy;
        }

        private void BuildCameraDragZone(Transform parent)
        {
            var zone = MakeImage(parent, "CameraDragZone", Color.clear);
            var rect = zone.rectTransform;
            rect.anchorMin = new Vector2(0.48f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _cameraDragZone = zone.gameObject.AddComponent<CameraDragZone>();
        }

        /// <summary>
        /// WR / Honor of Kings / Peacekeeper layered circular fan cluster (bottom-right):
        /// glowing multi-ring discs + crisp SDF vector icons + circular cooldown sweeps.
        /// </summary>
        private void BuildActionCluster(Transform parent)
        {
            var card = MakePanel(parent, "WeaponCard", CardColor, TechCyan);
            card.raycastTarget = false;
            Place(card.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-28f, 360f), new Vector2(300f, 84f));

            weaponNameText = MakeText(card.transform, "WeaponName", "武器", 30, TextAnchor.MiddleLeft);
            Place(weaponNameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -10f), new Vector2(264f, 40f));

            weaponStatusText = MakeText(card.transform, "WeaponStatus", "", 22, TextAnchor.MiddleLeft);
            weaponStatusText.color = GreyText;
            Place(weaponStatusText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 10f), new Vector2(264f, 34f));

            var attack = MakeFanButton(parent, "AttackButton", "", _hudIcons[HudIconKind.AttackMelee],
                176f, new Vector2(-42f, 40f), MeleeAccentColor, 86f, 0f,
                out _attackHaloImage, out _attackRimImage, out _attackIconImage,
                out _, out _);
            attack.onDown.AddListener(OnAttackButtonDown);
            attack.onUp.AddListener(OnAttackButtonUp);

            var dash = MakeFanButton(parent, "DashButton", "", _hudIcons[HudIconKind.Dash],
                112f, new Vector2(-244f, 46f), DashAccentColor, 56f, 0f,
                out _, out _, out _,
                out _dashCooldownImage, out _dashCooldownText);
            dash.onDown.AddListener(OnDashButtonDown);

            var skill = MakeFanButton(parent, "SkillButton", "技能", _hudIcons[HudIconKind.Skill],
                124f, new Vector2(-202f, 174f), SkillAccentColor, 54f, 10f,
                out _, out _, out _,
                out _skillCooldownImage, out _skillCooldownText);
            skill.onDown.AddListener(OnSkillButtonDown);
            _skillNameText = skill.transform.Find("Label")?.GetComponent<Text>();

            // Universal extra skills (00009R follow-up): a vertical
            // trio left of the fan, each with its own icon, label and
            // radial cooldown sweep, wired to SkillController's
            // extra-skill slots.
            var extraIcons = new[]
            {
                HudIconKind.Lightning, HudIconKind.Burst, HudIconKind.Shockwave
            };
            var extraLabels = new[] { "雷霆", "连珠", "震荡" };
            var extraAccents = new[]
            {
                new Color(0.45f, 0.80f, 1.00f, 0.96f),
                new Color(1.00f, 0.72f, 0.30f, 0.96f),
                new Color(0.55f, 0.95f, 0.85f, 0.96f),
            };
            for (var i = 0; i < SkillController.ExtraSkillCount; i++)
            {
                var index = i;
                var extra = MakeFanButton(parent, "ExtraSkillButton" + i,
                    extraLabels[i], _hudIcons[extraIcons[i]],
                    104f, new Vector2(-392f, 46f + i * 118f), extraAccents[i], 50f, 10f,
                    out _, out _, out _,
                    out _extraCooldownImages[i], out _extraCooldownTexts[i]);
                extra.onDown.AddListener(() => _skills?.CastExtraSkill(index));
            }

            // Circular WR/HoK weapon swap button (icon-only, drag-blocked so drags don't rotate camera)
            var swapGo = new GameObject("NextWeaponButton");
            swapGo.transform.SetParent(parent, false);
            var swapHit = swapGo.AddComponent<Image>();
            swapHit.sprite = _discSprite;
            swapHit.color = DiscCoreDark;
            var swapRect = swapHit.rectTransform;
            swapRect.anchorMin = swapRect.anchorMax = new Vector2(1f, 0f);
            swapRect.pivot = new Vector2(1f, 0f);
            swapRect.anchoredPosition = new Vector2(-76f, 248f);
            swapRect.sizeDelta = new Vector2(96f, 96f);

            var swapGlow = MakeImage(swapGo.transform, "Glow", new Color(SwapAccentColor.r, SwapAccentColor.g, SwapAccentColor.b, 0.30f));
            swapGlow.sprite = _buttonGlowSprite;
            swapGlow.raycastTarget = false;
            swapGlow.rectTransform.sizeDelta = new Vector2(124f, 124f);

            var swapDisc = MakeImage(swapGo.transform, "Rim", SwapAccentColor);
            swapDisc.sprite = _buttonDiscSprite;
            swapDisc.raycastTarget = false;
            Stretch(swapDisc.rectTransform);

            var swapIcon = MakeImage(swapGo.transform, "Icon", Color.white);
            swapIcon.sprite = _hudIcons[HudIconKind.SwapWeapon];
            swapIcon.raycastTarget = false;
            swapIcon.rectTransform.sizeDelta = new Vector2(52f, 52f);

            nextWeaponButton = swapGo.AddComponent<Button>();
            nextWeaponButton.targetGraphic = swapHit;
            swapGo.AddComponent<DragBlocker>();
        }

        /// <summary>Builds one WR/HoK layered circular action button with outer glow,
        /// bevelled rim, real SDF vector icon, and circular radial cooldown sweep.</summary>
        private PressButton MakeFanButton(Transform parent, string name, string subLabel, Sprite iconSprite,
            float size, Vector2 position, Color accentColor, float iconSize, float iconOffsetY,
            out Image haloImage, out Image rimImage, out Image iconImage,
            out Image cooldownImage, out Text cooldownText)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var core = go.AddComponent<Image>();
            core.sprite = _discSprite;
            core.color = DiscCoreDark;
            var rect = core.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);

            haloImage = MakeImage(go.transform, "Halo", new Color(accentColor.r, accentColor.g, accentColor.b, 0.34f));
            haloImage.sprite = _buttonGlowSprite;
            haloImage.raycastTarget = false;
            haloImage.rectTransform.sizeDelta = new Vector2(size * 1.28f, size * 1.28f);

            rimImage = MakeImage(go.transform, "RimDisc", accentColor);
            rimImage.sprite = _buttonDiscSprite;
            rimImage.raycastTarget = false;
            Stretch(rimImage.rectTransform);

            iconImage = MakeImage(go.transform, "Icon", Color.white);
            iconImage.sprite = iconSprite;
            iconImage.raycastTarget = false;
            iconImage.rectTransform.anchoredPosition = new Vector2(0f, iconOffsetY);
            iconImage.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);

            var press = go.AddComponent<PressButton>();
            press.feedbackTarget = rect;

            if (!string.IsNullOrEmpty(subLabel))
            {
                var labelText = MakeText(go.transform, "Label", subLabel, 19, TextAnchor.MiddleCenter);
                labelText.fontStyle = FontStyle.Bold;
                labelText.rectTransform.anchoredPosition = new Vector2(0f, -size * 0.27f);
                labelText.rectTransform.sizeDelta = new Vector2(size * 0.92f, 26f);
                var sh = labelText.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
                sh.effectDistance = new Vector2(1f, -1f);
            }

            var cdGo = new GameObject("CooldownSweep");
            cdGo.transform.SetParent(go.transform, false);
            cooldownImage = cdGo.AddComponent<Image>();
            cooldownImage.sprite = _discSprite;
            cooldownImage.color = new Color(0f, 0f, 0f, 0.62f);
            cooldownImage.type = Image.Type.Filled;
            cooldownImage.fillMethod = Image.FillMethod.Radial360;
            cooldownImage.fillOrigin = (int)Image.Origin360.Top;
            cooldownImage.fillClockwise = false;
            cooldownImage.fillAmount = 0f;
            cooldownImage.raycastTarget = false;
            Stretch(cooldownImage.rectTransform);

            cooldownText = MakeText(go.transform, "CooldownText", "", 34, TextAnchor.MiddleCenter);
            cooldownText.fontStyle = FontStyle.Bold;
            cooldownText.color = SelectedColor;
            Stretch(cooldownText.rectTransform);
            return press;
        }

        private void BuildNoticeBar(Transform parent)
        {
            var bg = MakePanel(parent, "BossNotice", ModalBgColor, SelectedColor);
            Place(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 120f), new Vector2(620f, 72f));
            _noticeText = MakeText(bg.transform, "NoticeText", "", 28, TextAnchor.MiddleCenter);
            _noticeText.color = SelectedColor;
            Stretch(_noticeText.rectTransform);
            _noticeObj = bg.gameObject;
            _noticeObj.SetActive(false);
        }

        private void BuildModals(Transform parent)
        {
            rowClearPanel = BuildModal(parent, "RowClearPanel", "通关！",
                out rowClearText, out starsText, "继续探索", OnContinueButton, AccentColor);

            bossClearPanel = BuildModal(parent, "BossClearPanel", "Boss 错题全部通关！",
                out _, out var bossSub, "继续探索", OnContinueButton, SelectedColor);
            bossSub.text = "所有错题假名已掌握";

            gameOverPanel = BuildModal(parent, "GameOverPanel", "本局结束",
                out _, out var overSub, "再来一局", OnRestartButton, DangerColor);
            overSub.text = "HP 已归零，整备后再战";
        }

        private GameObject BuildModal(Transform parent, string name, string titleText,
            out Text titleLabel, out Text subLabel, string primaryText,
            UnityEngine.Events.UnityAction primaryAction, Color accent)
        {
            var overlay = MakeImage(parent, name, OverlayColor);
            Stretch(overlay.rectTransform);

            var card = MakePanel(overlay.transform, "Card", ModalBgColor, accent);
            card.rectTransform.sizeDelta = new Vector2(680f, 380f);

            titleLabel = MakeText(card.transform, "Title", titleText, 48, TextAnchor.MiddleCenter);
            titleLabel.color = accent;
            titleLabel.rectTransform.anchoredPosition = new Vector2(0f, 96f);
            titleLabel.rectTransform.sizeDelta = new Vector2(620f, 76f);

            subLabel = MakeText(card.transform, "Sub", "", 36, TextAnchor.MiddleCenter);
            subLabel.color = SelectedColor;
            subLabel.rectTransform.anchoredPosition = new Vector2(0f, 18f);
            subLabel.rectTransform.sizeDelta = new Vector2(620f, 64f);

            var primary = MakeButton(card.transform, "PrimaryButton", primaryText,
                new Vector2(240f, 80f), OwnedColor, 30);
            primary.GetComponent<RectTransform>().anchoredPosition = new Vector2(-140f, -96f);
            primary.onClick.AddListener(primaryAction);

            var home = MakeButton(card.transform, "HomeButton", "返回主页",
                new Vector2(240f, 80f), LockedColor, 30);
            home.GetComponent<RectTransform>().anchoredPosition = new Vector2(140f, -96f);
            home.onClick.AddListener(OnReturnHomeButton);

            overlay.gameObject.SetActive(false);
            return overlay.gameObject;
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

        /// <summary>
        /// A HUD panel in the login/Home tech language: a chamfered
        /// dark fill plus a thin neon rim, both 9-sliced procedural
        /// sprites so any panel size keeps its cut corners. Geometry,
        /// text and wiring stay with the caller — this is style only.
        /// </summary>
        private Image MakePanel(Transform parent, string name, Color fillColor, Color rimColor)
        {
            var image = MakeImage(parent, name, fillColor);
            image.sprite = _panelFillSprite;
            image.type = Image.Type.Sliced;
            var rim = MakeImage(image.transform, "Rim", rimColor);
            rim.sprite = _panelRimSprite;
            rim.type = Image.Type.Sliced;
            rim.raycastTarget = false;
            Stretch(rim.rectTransform);
            return image;
        }

        private static Text MakeText(Transform parent, string name, string text,
            int size, TextAnchor alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.text = text;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = Color.white;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            return label;
        }

        private static Button MakeButton(Transform parent, string name, string text,
            Vector2 size, Color color, int fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            if (_sButtonSprite != null)
            {
                image.sprite = _sButtonSprite;
                image.type = Image.Type.Sliced;
            }
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            var label = MakeText(go.transform, "Label", text, fontSize, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            return button;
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

        // Procedural HUD sprites & SDF vector icons (0 extra disk assets) ---

        private Sprite TrackSprite(Texture2D tex)
        {
            _ownedAssets.Add(tex);
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
            _ownedAssets.Add(sp);
            return sp;
        }

        private Sprite TrackSlicedSprite(Texture2D tex, float border)
        {
            _ownedAssets.Add(tex);
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            _ownedAssets.Add(sp);
            return sp;
        }

        private void BuildHudSprites()
        {
            _discSprite = TrackSprite(CreateCircleTexture(64));
            _buttonGlowSprite = TrackSprite(CreateGlowTexture(128));
            _joystickBaseSprite = TrackSprite(CreateJoystickBaseTexture(256));
            _joystickArcSprite = TrackSprite(CreateJoystickArcTexture(256));
            _joystickKnobSprite = TrackSprite(CreateJoystickKnobTexture(128));
            _buttonDiscSprite = TrackSprite(CreateActionDiscTexture(192));
            _panelFillSprite = TrackSlicedSprite(CreateChamferTexture(96, false), 30f);
            _panelRimSprite = TrackSlicedSprite(CreateChamferTexture(96, true), 30f);
            _sButtonSprite = _panelFillSprite;

            foreach (HudIconKind kind in System.Enum.GetValues(typeof(HudIconKind)))
                _hudIcons[kind] = TrackSprite(CreateHudIconTexture(kind, 96));
        }

        /// <summary>
        /// Chamfered-rectangle SDF texture for the tech panels: the
        /// fill variant is a white silhouette (Image.color supplies
        /// the panel colour), the rim variant is only the bright edge
        /// band. The 45° corner cuts live inside the 9-slice border,
        /// so stretched panels keep exact corners at any size.
        /// </summary>
        private static Texture2D CreateChamferTexture(int s, bool rimOnly)
        {
            var tex = MakeTex(s, s);
            var px = new Color[s * s];
            var c = (s - 1) * 0.5f;
            var half = s * 0.5f - 1.5f;
            var chamfer = s * 0.26f;
            var aa = 1.6f;
            for (var y = 0; y < s; y++)
            {
                for (var x = 0; x < s; x++)
                {
                    var dx = Mathf.Abs(x - c);
                    var dy = Mathf.Abs(y - c);
                    var d = Mathf.Max(Mathf.Max(dx - half, dy - half),
                        (dx + dy - (2f * half - chamfer)) * 0.7071f);
                    var a = rimOnly
                        ? Mathf.Clamp01(1f - Mathf.Abs(d) / (aa * 1.5f))
                        : Mathf.Clamp01(0.5f - d / aa);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D MakeTex(int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

        private static Texture2D CreateCircleTexture(int d)
        {
            var tex = MakeTex(d, d);
            var px = new Color[d * d];
            var half = (d - 1) * 0.5f;
            var aa = 2.4f / d;
            for (var y = 0; y < d; y++)
            {
                var ny = (y - half) / half;
                for (var x = 0; x < d; x++)
                {
                    var nx = (x - half) / half;
                    var a = Mathf.Clamp01((1f - Mathf.Sqrt(nx * nx + ny * ny)) / aa);
                    px[y * d + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateGlowTexture(int d)
        {
            var tex = MakeTex(d, d);
            var px = new Color[d * d];
            var half = (d - 1) * 0.5f;
            for (var y = 0; y < d; y++)
            {
                var ny = (y - half) / half;
                for (var x = 0; x < d; x++)
                {
                    var nx = (x - half) / half;
                    var dist = Mathf.Sqrt(nx * nx + ny * ny);
                    var a = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.1f);
                    px[y * d + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateJoystickBaseTexture(int d)
        {
            var tex = MakeTex(d, d);
            var px = new Color[d * d];
            var half = (d - 1) * 0.5f;
            var aa = 2.6f / d;
            var cyanRim = new Color(0.26f, 0.84f, 1.00f, 0.88f);
            var goldTick = new Color(0.95f, 0.82f, 0.52f, 0.86f);
            var innerRing = new Color(1f, 1f, 1f, 0.24f);

            for (var y = 0; y < d; y++)
            {
                var ny = (y - half) / half;
                for (var x = 0; x < d; x++)
                {
                    var nx = (x - half) / half;
                    var r = Mathf.Sqrt(nx * nx + ny * ny);
                    var c = Color.clear;

                    var body = Mathf.Clamp01((0.97f - r) / aa);
                    if (body > 0.001f)
                    {
                        var shade = Mathf.Lerp(0.34f, 0.52f, r);
                        c = new Color(0.05f, 0.09f, 0.14f, shade * body);
                    }

                    // Soft cyan glow welling up toward the rim, a gold
                    // hairline inside it, then the existing rings.
                    var glow = RingAlpha(r, 0.66f, 0.97f, aa) * 0.30f;
                    if (glow > 0.001f) c = AlphaOver(c, new Color(0.26f, 0.84f, 1.00f, glow));

                    var hairline = RingAlpha(r, 0.775f, 0.80f, aa) * 0.55f;
                    if (hairline > 0.001f) c = AlphaOver(c, new Color(goldTick.r, goldTick.g, goldTick.b, hairline));

                    var mid = RingAlpha(r, 0.60f, 0.625f, aa);
                    if (mid > 0.001f) c = AlphaOver(c, new Color(innerRing.r, innerRing.g, innerRing.b, innerRing.a * mid));

                    var outer = RingAlpha(r, 0.91f, 0.965f, aa);
                    if (outer > 0.001f) c = AlphaOver(c, new Color(cyanRim.r, cyanRim.g, cyanRim.b, cyanRim.a * outer));

                    // 4 subtle cardinal directional ticks
                    var tick = Mathf.Min(
                        Mathf.Min(Mathf.Max(Mathf.Abs(nx) - 0.035f, Mathf.Abs(Mathf.Abs(ny) - 0.80f) - 0.055f),
                                  Mathf.Max(Mathf.Abs(ny) - 0.035f, Mathf.Abs(Mathf.Abs(nx) - 0.80f) - 0.055f)),
                        1f);
                    var tickA = Mathf.Clamp01(-tick / aa);
                    if (tickA > 0.001f) c = AlphaOver(c, new Color(goldTick.r, goldTick.g, goldTick.b, goldTick.a * tickA));

                    px[y * d + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateJoystickArcTexture(int d)
        {
            var tex = MakeTex(d, d);
            var px = new Color[d * d];
            var half = (d - 1) * 0.5f;
            var aa = 2.6f / d;
            for (var y = 0; y < d; y++)
            {
                var ny = (y - half) / half;
                for (var x = 0; x < d; x++)
                {
                    var nx = (x - half) / half;
                    var r = Mathf.Sqrt(nx * nx + ny * ny);
                    var ang = Mathf.Atan2(ny, nx) - Mathf.PI * 0.5f;
                    while (ang > Mathf.PI) ang -= Mathf.PI * 2f;
                    while (ang < -Mathf.PI) ang += Mathf.PI * 2f;
                    var arcSpan = Mathf.Clamp01(1f - Mathf.Abs(ang) / 0.82f);
                    var ring = RingAlpha(r, 0.85f, 0.97f, aa);
                    var a = Mathf.Pow(arcSpan, 1.3f) * ring * 0.92f;
                    px[y * d + x] = new Color(0.28f, 0.88f, 1.00f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateJoystickKnobTexture(int d)
        {
            var tex = MakeTex(d, d);
            var px = new Color[d * d];
            var half = (d - 1) * 0.5f;
            var aa = 3.0f / d;
            for (var y = 0; y < d; y++)
            {
                var ny = (y - half) / half;
                for (var x = 0; x < d; x++)
                {
                    var nx = (x - half) / half;
                    var r = Mathf.Sqrt(nx * nx + ny * ny);
                    var c = Color.clear;
                    var cov = Mathf.Clamp01((0.96f - r) / aa);
                    if (cov > 0.001f)
                    {
                        var spec = Mathf.Clamp01(1f - Mathf.Sqrt((nx + 0.18f) * (nx + 0.18f) + (ny - 0.24f) * (ny - 0.24f)));
                        var baseCol = Color.Lerp(new Color(0.16f, 0.36f, 0.56f, 0.94f),
                            new Color(0.42f, 0.86f, 1.00f, 0.98f), spec * 0.72f);
                        baseCol.a *= cov;
                        c = baseCol;
                        // Bright core so the knob reads as lit glass,
                        // matching the base's cyan glow language.
                        var core = Mathf.Clamp01((0.36f - r) / aa);
                        if (core > 0.001f)
                            c = AlphaOver(c, new Color(0.78f, 0.97f, 1.00f, 0.38f * core));
                    }
                    var rim = RingAlpha(r, 0.85f, 0.95f, aa);
                    if (rim > 0.001f) c = AlphaOver(c, new Color(0.95f, 0.85f, 0.58f, 0.92f * rim));
                    px[y * d + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateActionDiscTexture(int d)
        {
            // White outer & inner bevel rings so Image.color tints the accent cleanly
            var tex = MakeTex(d, d);
            var px = new Color[d * d];
            var half = (d - 1) * 0.5f;
            var aa = 2.6f / d;
            for (var y = 0; y < d; y++)
            {
                var ny = (y - half) / half;
                for (var x = 0; x < d; x++)
                {
                    var nx = (x - half) / half;
                    var r = Mathf.Sqrt(nx * nx + ny * ny);
                    var outer = RingAlpha(r, 0.895f, 0.98f, aa);
                    var inner = RingAlpha(r, 0.78f, 0.82f, aa) * 0.45f;
                    var sheen = r < 0.88f ? Mathf.Pow(Mathf.Clamp01((ny + 0.3f) * 0.75f), 2.0f) * 0.16f : 0f;
                    var a = Mathf.Clamp01(outer + inner + sheen);
                    px[y * d + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateHudIconTexture(HudIconKind kind, int s)
        {
            var tex = MakeTex(s, s);
            var px = new Color[s * s];
            var aa = 2.4f / s;
            for (var py = 0; py < s; py++)
            {
                var ny = (py / (float)(s - 1)) * 2f - 1f;
                for (var pxX = 0; pxX < s; pxX++)
                {
                    var nx = (pxX / (float)(s - 1)) * 2f - 1f;
                    px[py * s + pxX] = SampleHudIconPixel(kind, new Vector2(nx, ny), aa);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Color SampleHudIconPixel(HudIconKind kind, Vector2 p, float aa)
        {
            switch (kind)
            {
                case HudIconKind.FireGun:
                {
                    // Peacekeeper tactical crosshair ring + 4 ticks + slanted bullet silhouette
                    var ring = Mathf.Abs(p.magnitude - 0.62f) - 0.055f;
                    var t1 = SdSegment(p, new Vector2(-0.78f, 0f), new Vector2(-0.46f, 0f)) - 0.055f;
                    var t2 = SdSegment(p, new Vector2(0.46f, 0f), new Vector2(0.78f, 0f)) - 0.055f;
                    var t3 = SdSegment(p, new Vector2(0f, -0.78f), new Vector2(0f, -0.46f)) - 0.055f;
                    var t4 = SdSegment(p, new Vector2(0f, 0.46f), new Vector2(0f, 0.78f)) - 0.055f;
                    var dReticle = Mathf.Min(ring, Mathf.Min(Mathf.Min(t1, t2), Mathf.Min(t3, t4)));

                    // Diagonal bullet centered
                    var q = Rotate(p, -0.7854f);
                    var casing = SdRoundedBox(q - new Vector2(-0.14f, 0f), new Vector2(0.24f, 0.12f), 0.03f);
                    var tip = Mathf.Max(q.x - 0.36f, Mathf.Abs(q.y) - 0.12f * Mathf.Clamp01((0.36f - q.x) / 0.28f));
                    var dBullet = q.x > 0.06f ? tip : casing;

                    var c = new Color(1f, 0.92f, 0.72f, SmoothAlpha(dReticle, aa));
                    var bulA = SmoothAlpha(dBullet, aa);
                    if (bulA > 0.001f) c = AlphaOver(c, new Color(1f, 0.72f, 0.24f, bulA));
                    return c;
                }
                case HudIconKind.AttackMelee:
                {
                    var blade = SdSegment(p, new Vector2(-0.56f, -0.56f), new Vector2(0.58f, 0.58f)) - 0.10f;
                    var guard = SdSegment(p, new Vector2(-0.44f, -0.02f), new Vector2(-0.02f, -0.44f)) - 0.07f;
                    var slash = Mathf.Abs(p.magnitude - 0.68f) - 0.05f;
                    var slashCut = p.x + p.y > 0.15f ? slash : 1f;
                    var d = Mathf.Min(Mathf.Min(blade, guard), slashCut);
                    return new Color(1f, 0.95f, 0.85f, SmoothAlpha(d, aa));
                }
                case HudIconKind.AttackBow:
                {
                    var arc = Mathf.Abs((p - new Vector2(-0.22f, 0f)).magnitude - 0.64f) - 0.065f;
                    var bow = p.x > -0.22f ? arc : 1f;
                    var str = SdSegment(p, new Vector2(-0.22f, 0.64f), new Vector2(-0.22f, -0.64f)) - 0.035f;
                    var shaft = SdSegment(p, new Vector2(-0.54f, 0f), new Vector2(0.66f, 0f)) - 0.055f;
                    var head1 = SdSegment(p, new Vector2(0.68f, 0f), new Vector2(0.42f, 0.20f)) - 0.05f;
                    var head2 = SdSegment(p, new Vector2(0.68f, 0f), new Vector2(0.42f, -0.20f)) - 0.05f;
                    var d = Mathf.Min(Mathf.Min(bow, str), Mathf.Min(shaft, Mathf.Min(head1, head2)));
                    return new Color(0.92f, 1f, 0.94f, SmoothAlpha(d, aa));
                }
                case HudIconKind.Dash:
                {
                    var w1 = SdSegment(p, new Vector2(-0.58f, 0.34f), new Vector2(0.48f, 0.34f)) - 0.085f;
                    var w2 = SdSegment(p, new Vector2(-0.32f, 0.00f), new Vector2(0.66f, 0.00f)) - 0.095f;
                    var w3 = SdSegment(p, new Vector2(-0.58f, -0.34f), new Vector2(0.38f, -0.34f)) - 0.085f;
                    var tip1 = SdSegment(p, new Vector2(0.66f, 0f), new Vector2(0.32f, 0.28f)) - 0.075f;
                    var tip2 = SdSegment(p, new Vector2(0.66f, 0f), new Vector2(0.32f, -0.28f)) - 0.075f;
                    var d = Mathf.Min(Mathf.Min(w1, w2), Mathf.Min(w3, Mathf.Min(tip1, tip2)));
                    return new Color(0.84f, 0.96f, 1f, SmoothAlpha(d, aa));
                }
                case HudIconKind.Skill:
                {
                    var ang = Mathf.Atan2(p.y, p.x);
                    var starR = 0.28f + 0.42f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2f)), 3f);
                    var dStar = p.magnitude - starR;
                    var dRing = Mathf.Abs(p.magnitude - 0.62f) - 0.045f;
                    var d = Mathf.Min(dStar, dRing);
                    return new Color(0.96f, 0.88f, 1f, SmoothAlpha(d, aa));
                }
                case HudIconKind.SwapWeapon:
                {
                    var ring = Mathf.Abs(p.magnitude - 0.56f) - 0.08f;
                    var gap = Mathf.Abs(p.y) > 0.18f ? ring : 1f;
                    var a1 = SdSegment(p, new Vector2(0.56f, 0.18f), new Vector2(0.34f, 0.38f)) - 0.065f;
                    var a2 = SdSegment(p, new Vector2(0.56f, 0.18f), new Vector2(0.76f, 0.38f)) - 0.065f;
                    var b1 = SdSegment(p, new Vector2(-0.56f, -0.18f), new Vector2(-0.34f, -0.38f)) - 0.065f;
                    var b2 = SdSegment(p, new Vector2(-0.56f, -0.18f), new Vector2(-0.76f, -0.38f)) - 0.065f;
                    var d = Mathf.Min(gap, Mathf.Min(Mathf.Min(a1, a2), Mathf.Min(b1, b2)));
                    return new Color(0.92f, 1f, 0.92f, SmoothAlpha(d, aa));
                }
                case HudIconKind.Lightning:
                {
                    // Zigzag bolt from three thick segments.
                    var s1 = SdSegment(p, new Vector2(0.24f, 0.80f), new Vector2(-0.20f, 0.10f)) - 0.13f;
                    var s2 = SdSegment(p, new Vector2(-0.20f, 0.10f), new Vector2(0.12f, 0.02f)) - 0.12f;
                    var s3 = SdSegment(p, new Vector2(0.12f, 0.02f), new Vector2(-0.16f, -0.80f)) - 0.13f;
                    var d = Mathf.Min(s1, Mathf.Min(s2, s3));
                    return new Color(1f, 0.95f, 0.72f, SmoothAlpha(d, aa));
                }
                case HudIconKind.Burst:
                {
                    // Three staggered rounds with speed trails.
                    var d = 1f;
                    var ys = new[] { 0.42f, 0f, -0.42f };
                    var xs = new[] { 0.30f, 0.52f, 0.30f };
                    for (var i = 0; i < 3; i++)
                    {
                        var dot = (p - new Vector2(xs[i], ys[i])).magnitude - 0.13f;
                        var trail = SdSegment(p, new Vector2(-0.72f, ys[i]),
                            new Vector2(xs[i] - 0.22f, ys[i])) - 0.055f;
                        d = Mathf.Min(d, Mathf.Min(dot, trail));
                    }
                    return new Color(1f, 0.90f, 0.80f, SmoothAlpha(d, aa));
                }
                case HudIconKind.Shockwave:
                {
                    // Concentric shock rings around a core dot.
                    var r = p.magnitude;
                    var d = Mathf.Min(Mathf.Abs(r - 0.32f) - 0.06f,
                        Mathf.Min(Mathf.Abs(r - 0.58f) - 0.06f,
                            Mathf.Min(Mathf.Abs(r - 0.82f) - 0.05f, r - 0.11f)));
                    return new Color(0.90f, 1f, 0.96f, SmoothAlpha(d, aa));
                }
                default:
                    return Color.clear;
            }
        }

        private static float SmoothAlpha(float sd, float aa) => Mathf.Clamp01(0.5f - sd / aa);

        private static float RingAlpha(float r, float rMin, float rMax, float aa) =>
            Mathf.Clamp01((r - rMin) / aa) * Mathf.Clamp01((rMax - r) / aa);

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

        private static Color AlphaOver(Color dst, Color src)
        {
            var outA = src.a + dst.a * (1f - src.a);
            if (outA <= 1e-5f) return Color.clear;
            var r = (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA;
            var g = (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA;
            var b = (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA;
            return new Color(r, g, b, outA);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Press-and-hold button for the fan cluster: exposes pointer
    /// down/up as UnityEvents (Button only reports clicks, which is too
    /// late for a bow draw) and shrinks its target slightly while
    /// pressed as tactile feedback. Implements IDragHandler so drags
    /// starting on a button never bubble into CameraDragZone.
    /// </summary>
    public class PressButton : MonoBehaviour, IPointerDownHandler,
        IDragHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform feedbackTarget;
        public UnityEvent onDown = new UnityEvent();
        public UnityEvent onUp = new UnityEvent();

        private bool _pressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
            SetScale(0.92f);
            onDown.Invoke();
        }

        public void OnDrag(PointerEventData eventData) { }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            SetScale(1f);
            onUp.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            SetScale(1f);
            onUp.Invoke();
        }

        private void SetScale(float scale)
        {
            if (feedbackTarget != null)
                feedbackTarget.localScale = new Vector3(scale, scale, 1f);
        }
    }

    /// <summary>Consumes drag events on non-PressButton right-side UI controls
    /// so finger slides starting on buttons never leak into CameraDragZone.</summary>
    public class DragBlocker : MonoBehaviour, IDragHandler
    {
        public void OnDrag(PointerEventData eventData) { }
    }

    /// <summary>Right-half screen drag zone for Peacekeeper-style multi-touch
    /// camera orbit. Placed below all right-side buttons in sibling order so
    /// touches on buttons never trigger camera rotation.</summary>
    public class CameraDragZone : MonoBehaviour, IPointerDownHandler,
        IDragHandler, IPointerUpHandler, IEndDragHandler
    {
        private CameraFollow _camera;
        private int _activePointer = -1;

        public void Bind(CameraFollow cameraFollow) => _camera = cameraFollow;

        private void OnDisable() => ReleasePointer();

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ReleasePointer();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_camera == null || UIManager.IsAnyModalOpen || _activePointer != -1) return;
            _activePointer = eventData.pointerId;
            _camera.SetDragging(true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_camera == null || UIManager.IsAnyModalOpen || eventData.pointerId != _activePointer) return;
            _camera.RotateBy(eventData.delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointer) return;
            ReleasePointer();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointer) return;
            ReleasePointer();
        }

        private void ReleasePointer()
        {
            _activePointer = -1;
            if (_camera != null) _camera.SetDragging(false);
        }
    }
}
