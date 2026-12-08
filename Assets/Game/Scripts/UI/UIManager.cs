using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using JpGame.Core;
using JpGame.Data;
using JpGame.Player;
using JpGame.Weapons;

namespace JpGame.UI
{
    /// <summary>
    /// In-game HUD + result panels wired to GameManager and WeaponController:
    /// - top-left: HP, score, current gojuon row progress
    /// - top-center: quest target romaji + hint + replay pronunciation button
    /// - boss review banner (mistake count / active Boss review) + transient notice
    /// - top-right: return-to-home button + minimap (tap opens full map)
    /// - bottom-left: floating joystick (origin follows the thumb)
    /// - bottom-right: MOBA fan cluster — big attack button, skill and
    ///   dash buttons with radial cooldown sweeps, weapon switch; the
    ///   weapon name/status sit in a compact card above the fan
    /// - center modals: row clear (with stars), boss clear, game over
    /// Built procedurally in code (same palette & font as LoadingScreen / StartScreen).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        public static bool IsAnyModalOpen => Instance != null &&
            (Instance._anyModalOpen ||
             (Instance._map != null && Instance._map.IsOpen));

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
        private GameObject _crosshair;
        private Image _skillCooldownImage;
        private Text _skillCooldownText;
        private Text _skillNameText;
        private string _lastSkillName;
        private Image _dashCooldownImage;
        private Text _dashCooldownText;
        private Canvas _canvas;
        private RectTransform _safeAreaRoot;
        private Rect _lastSafeArea;
        private GameObject _bossBannerObj;
        private GameObject _noticeObj;
        private Text _noticeText;
        private float _noticeTimer;
        private string _lastWeaponStatus;
        private bool _anyModalOpen;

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
            if (_crosshair != null)
                _crosshair.SetActive(definition != null &&
                    definition.archetype == WeaponArchetype.Gun);
        }

        /// <summary>A minimal centre crosshair (two thin bars + dot),
        /// built once and toggled by ShowWeapon.</summary>
        private void BuildCrosshair(Transform parent)
        {
            var root = new GameObject("Crosshair");
            root.transform.SetParent(parent, false);
            var rootRect = root.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(48f, 48f);

            var color = new Color(1f, 1f, 1f, 0.85f);
            var h = MakeImage(root.transform, "CrossH", color);
            Place(h.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(48f, 3f));
            var v = MakeImage(root.transform, "CrossV", color);
            Place(v.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(3f, 48f));
            var dot = MakeImage(root.transform, "CrossDot", color);
            Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(5f, 5f));
            foreach (var image in root.GetComponentsInChildren<Image>())
                image.raycastTarget = false;

            _crosshair = root;
            _crosshair.SetActive(false);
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

        /// <summary>Feeds the player transform to the minimap/full map.</summary>
        public void BindMap(Transform player)
        {
            EnsureBuilt();
            _map?.Bind(player);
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

            BuildTopLeftStats(_safeAreaRoot);
            BuildTopCenterTarget(_safeAreaRoot);
            BuildTopRightHome(_safeAreaRoot);
            BuildJoystick(_safeAreaRoot);
            BuildActionCluster(_safeAreaRoot);
            BuildCrosshair(_safeAreaRoot);
            _map = MapView.Build(_safeAreaRoot, null);
            BuildNoticeBar(_safeAreaRoot);
            BuildModals(canvasGo.transform);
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
            var card = MakeImage(parent, "StatsCard", CardColor);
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
            var card = MakeImage(parent, "TargetCard", CardColor);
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

            var banner = MakeImage(parent, "BossReviewBanner", CardColor);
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
        }

        private void BuildJoystick(Transform parent)
        {
            // Floating joystick: an invisible touch zone over the screen's
            // lower-left; the base disc materialises under the thumb.
            var zone = MakeImage(parent, "JoystickZone", new Color(1f, 1f, 1f, 0f));
            var zoneRect = zone.rectTransform;
            zoneRect.anchorMin = new Vector2(0f, 0f);
            zoneRect.anchorMax = new Vector2(0.45f, 0.62f);
            zoneRect.pivot = new Vector2(0f, 0f);
            zoneRect.offsetMin = Vector2.zero;
            zoneRect.offsetMax = Vector2.zero;

            var baseImg = MakeImage(zone.transform, "JoystickBase", new Color(1f, 1f, 1f, 0.14f));
            baseImg.raycastTarget = false;
            Place(baseImg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(190f, 190f), new Vector2(240f, 240f));
            baseImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var knobImg = MakeImage(baseImg.transform, "Knob", new Color(1f, 1f, 1f, 0.5f));
            knobImg.raycastTarget = false;
            knobImg.rectTransform.sizeDelta = new Vector2(96f, 96f);

            var joy = zone.gameObject.AddComponent<VirtualJoystick>();
            joy.baseRect = baseImg.rectTransform;
            joy.knobRect = knobImg.rectTransform;
            joy.radius = 110f;
            Joystick = joy;
        }

        /// <summary>
        /// The MOBA fan cluster (bottom-right): one large attack button
        /// with the dash, weapon-skill and weapon-switch buttons arcing
        /// up-left of it, all thumb-sized and semi-transparent with press
        /// feedback. Skill/dash carry a radial cooldown sweep + seconds.
        /// The weapon name/status card floats above the fan.
        /// </summary>
        private void BuildActionCluster(Transform parent)
        {
            var card = MakeImage(parent, "WeaponCard", CardColor);
            Place(card.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-28f, 348f), new Vector2(300f, 84f));

            weaponNameText = MakeText(card.transform, "WeaponName", "武器", 30, TextAnchor.MiddleLeft);
            Place(weaponNameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -10f), new Vector2(264f, 40f));

            weaponStatusText = MakeText(card.transform, "WeaponStatus", "", 22, TextAnchor.MiddleLeft);
            weaponStatusText.color = GreyText;
            Place(weaponStatusText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 10f), new Vector2(264f, 34f));

            var attack = MakeFanButton(parent, "AttackButton", "攻击", 168f,
                new Vector2(-40f, 40f), new Color(0.85f, 0.3f, 0.3f, 0.78f), 42,
                out _, out _);
            attack.onDown.AddListener(OnAttackButtonDown);
            attack.onUp.AddListener(OnAttackButtonUp);

            var dash = MakeFanButton(parent, "DashButton", "疾风", 104f,
                new Vector2(-238f, 44f), new Color(0.25f, 0.55f, 0.85f, 0.72f), 26,
                out _dashCooldownImage, out _dashCooldownText);
            dash.onDown.AddListener(OnDashButtonDown);

            var skill = MakeFanButton(parent, "SkillButton", "技能", 118f,
                new Vector2(-196f, 168f), new Color(0.55f, 0.4f, 0.85f, 0.72f), 25,
                out _skillCooldownImage, out _skillCooldownText);
            skill.onDown.AddListener(OnSkillButtonDown);
            _skillNameText = skill.GetComponentInChildren<Text>();

            nextWeaponButton = MakeButton(parent, "NextWeaponButton", "换武器",
                new Vector2(88f, 88f), new Color(0.16f, 0.35f, 0.22f, 0.72f), 22);
            Place(nextWeaponButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-84f, 252f), new Vector2(88f, 88f));
        }

        /// <summary>Builds one round fan button with a radial cooldown
        /// sweep overlay and a seconds label (both raycast-transparent).</summary>
        private PressButton MakeFanButton(Transform parent, string name, string label,
            float size, Vector2 position, Color color, int fontSize,
            out Image cooldownImage, out Text cooldownText)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);

            var press = go.AddComponent<PressButton>();
            press.feedbackTarget = rect;

            var labelText = MakeText(go.transform, "Label", label, fontSize,
                TextAnchor.MiddleCenter);
            Stretch(labelText.rectTransform);

            var cdGo = new GameObject("CooldownSweep");
            cdGo.transform.SetParent(go.transform, false);
            cooldownImage = cdGo.AddComponent<Image>();
            cooldownImage.color = new Color(0f, 0f, 0f, 0.55f);
            cooldownImage.type = Image.Type.Filled;
            cooldownImage.fillMethod = Image.FillMethod.Radial360;
            cooldownImage.fillOrigin = (int)Image.Origin360.Top;
            cooldownImage.fillClockwise = false;
            cooldownImage.fillAmount = 0f;
            cooldownImage.raycastTarget = false;
            Stretch(cooldownImage.rectTransform);

            cooldownText = MakeText(go.transform, "CooldownText", "", 34,
                TextAnchor.MiddleCenter);
            cooldownText.color = SelectedColor;
            Stretch(cooldownText.rectTransform);
            return press;
        }

        private void BuildNoticeBar(Transform parent)
        {
            var bg = MakeImage(parent, "BossNotice", ModalBgColor);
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

            var card = MakeImage(overlay.transform, "Card", ModalBgColor);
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
    /// pressed as tactile feedback.
    /// </summary>
    public class PressButton : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IPointerExitHandler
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
}
