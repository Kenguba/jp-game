using UnityEngine;
using UnityEngine.UI;
using JpGame.Core;

namespace JpGame.UI
{
    /// <summary>
    /// HUD + screens (V1 stubs wired to GameManager events):
    /// - top bar: current quest target (romaji big, speaker button replays
    ///   pronunciation), HP hearts, score
    /// - main menu panel, level/row clear panel with stars, game over panel
    /// Panels are plain Canvas objects assigned in the Boot scene.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("HUD")]
        public Text targetRomajiText;
        public Text targetHintText;
        public Text hpText;
        public Text scoreText;
        public Button replaySoundButton;

        [Header("Panels")]
        public GameObject mainMenuPanel;
        public GameObject rowClearPanel;
        public Text rowClearText;
        public Text starsText;
        public GameObject bossClearPanel;
        public GameObject gameOverPanel;

        private void OnEnable()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.OnTargetChanged += ShowTarget;
            gm.OnHpChanged += ShowHp;
            gm.OnScoreChanged += ShowScore;
            gm.OnRowCleared += ShowRowClear;
            gm.OnBossCleared += () => ShowPanel(bossClearPanel);
            gm.OnGameOver += () => ShowPanel(gameOverPanel);
        }

        private void OnDisable()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.OnTargetChanged -= ShowTarget;
            gm.OnHpChanged -= ShowHp;
            gm.OnScoreChanged -= ShowScore;
            gm.OnRowCleared -= ShowRowClear;
        }

        private void Start()
        {
            if (replaySoundButton != null)
                replaySoundButton.onClick.AddListener(
                    () => GameManager.Instance.ReplayPronunciation());
            ShowPanel(mainMenuPanel);
        }

        private void ShowTarget(KanaEntry entry)
        {
            if (targetRomajiText != null) targetRomajiText.text = entry.Romaji;
            if (targetHintText != null)
                targetHintText.text = GameManager.Instance.Mode == QuestMode.Boss
                    ? "Boss：打你错过的假名！"
                    : $"去打带着「{entry.Romaji}」的怪";
        }

        private void ShowHp(int hp, int maxHp)
        {
            if (hpText != null) hpText.text = $"HP {hp}/{maxHp}";
        }

        private void ShowScore(int score)
        {
            if (scoreText != null) scoreText.text = score.ToString();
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
            foreach (var p in new[] { mainMenuPanel, rowClearPanel, bossClearPanel, gameOverPanel })
                if (p != null) p.SetActive(p == panel);
        }

        // Button hooks -------------------------------------------------------

        public void OnStartButton()
        {
            ShowPanel(null);
            GameManager.Instance.ResetRun();
        }

        public void OnContinueButton() => ShowPanel(null);

        public void OnRestartButton()
        {
            ShowPanel(null);
            GameManager.Instance.ResetRun();
        }
    }
}
