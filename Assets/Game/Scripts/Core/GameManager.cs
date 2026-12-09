using System;
using System.Collections.Generic;
using UnityEngine;
using FDSGAME.World;

namespace FDSGAME.Core
{
    public enum QuestMode { Explore, Boss }

    /// <summary>
    /// Central game state for the open-world exploration loop:
    /// - The player roams the island freely. Each unlocked zone belongs to one
    ///   gojuon row and holds monsters carrying that row's kana.
    /// - A quest target is always active: pronunciation plays, romaji is shown,
    ///   and the player must hunt and hit the monster carrying that kana.
    /// - Clearing every kana of a row opens the next zone gate.
    /// - Wrong hits are recorded in BossReview; the island-center Boss fight
    ///   uses ONLY those mistake kana.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Player")]
        public int maxHp = 5;
        public int Hp { get; private set; }
        public int Score { get; private set; }

        public QuestMode Mode { get; private set; } = QuestMode.Explore;
        public KanaEntry CurrentTarget { get; private set; }
        public bool HasTarget { get; private set; }

        public BossReview Review { get; private set; }
        public IPronunciationPlayer Pronunciation { get; set; } = new PlaceholderPronunciation();

        /// <summary>Highest row whose zone gate is open (0 = あ zone).</summary>
        public int UnlockedRow { get; private set; }
        public int ClearedInCurrentRow => _clearedThisRow.Count;
        public int TotalInCurrentRow => KanaData.Row(UnlockedRow).Count;

        private readonly HashSet<string> _clearedThisRow = new HashSet<string>();
        private readonly System.Random _rng = new System.Random();

        public event Action<KanaEntry> OnTargetChanged;
        public event Action<int, int> OnHpChanged;      // hp, maxHp
        public event Action<int> OnScoreChanged;
        public event Action<int> OnRowCleared;           // row index
        public event Action OnBossCleared;
        public event Action OnGameOver;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Review = new BossReview();
            Hp = maxHp;
            // Development mode (00007R, ken's order): every row — and
            // with it every zone and the Boss area — is open from a
            // fresh start, so no unlock progress is read or required.
            UnlockedRow = KanaData.RowCount - 1;
        }

        private void Start()
        {
            PickNextTarget();
        }

        // ---- quest target -------------------------------------------------

        public void PickNextTarget()
        {
            if (Mode == QuestMode.Boss)
            {
                if (Review.TryPickTarget(out var bossTarget))
                {
                    SetTarget(bossTarget);
                    return;
                }
                // Boss queue empty: boss cleared.
                Mode = QuestMode.Explore;
                OnBossCleared?.Invoke();
            }

            var row = KanaData.Row(UnlockedRow);
            var remaining = new List<KanaEntry>();
            foreach (var entry in row)
                if (!_clearedThisRow.Contains(entry.Glyph))
                    remaining.Add(entry);

            if (remaining.Count == 0)
            {
                CompleteRow();
                return;
            }
            SetTarget(remaining[_rng.Next(remaining.Count)]);
        }

        private void SetTarget(KanaEntry entry)
        {
            CurrentTarget = entry;
            HasTarget = true;
            Pronunciation.Play(entry);
            OnTargetChanged?.Invoke(entry);
        }

        public void ReplayPronunciation()
        {
            if (HasTarget) Pronunciation.Play(CurrentTarget);
        }

        // ---- combat results (called by PlayerAttack) ----------------------

        /// <summary>Returns true when the hit monster carried the target kana.</summary>
        public bool ResolveHit(KanaEntry hitKana)
        {
            if (!HasTarget) return false;

            if (hitKana.Glyph == CurrentTarget.Glyph)
            {
                Score += Mode == QuestMode.Boss ? 200 : 100;
                OnScoreChanged?.Invoke(Score);

                if (Mode == QuestMode.Boss)
                    Review.RecordBossCorrect(hitKana.Glyph);
                else
                    _clearedThisRow.Add(hitKana.Glyph);

                PickNextTarget();
                return true;
            }

            // Wrong monster: record the TARGET as a mistake (that is the kana
            // the player failed to find) and take damage.
            Review.RecordMistake(CurrentTarget.Glyph);
            TakeDamage(1);
            return false;
        }

        public void TakeDamage(int amount)
        {
            Hp = Mathf.Max(0, Hp - amount);
            OnHpChanged?.Invoke(Hp, maxHp);
            if (Hp <= 0) OnGameOver?.Invoke();
        }

        public void ResetRun()
        {
            Hp = maxHp;
            Score = 0;
            _clearedThisRow.Clear();
            Mode = QuestMode.Explore;
            OnHpChanged?.Invoke(Hp, maxHp);
            OnScoreChanged?.Invoke(Score);
            PickNextTarget();
        }

        // ---- progression --------------------------------------------------

        private void CompleteRow()
        {
            var clearedRow = UnlockedRow;
            OnRowCleared?.Invoke(clearedRow);
            _clearedThisRow.Clear();

            if (UnlockedRow < KanaData.RowCount - 1)
            {
                UnlockedRow++;
                ZoneGate.OpenRow(UnlockedRow);
            }
            PickNextTarget();
        }

        public bool EnterBossArea()
        {
            if (!Review.HasMistakes) return false;
            Mode = QuestMode.Boss;
            PickNextTarget();
            return true;
        }

        public void ExitBossArea()
        {
            if (Mode != QuestMode.Boss) return;
            Mode = QuestMode.Explore;
            PickNextTarget();
        }

        /// <summary>Stars for a finished row: 3 = no damage, 2 = 1-2 hits, else 1.</summary>
        public int StarsForRun()
        {
            if (Hp >= maxHp) return 3;
            if (Hp >= maxHp - 2) return 2;
            return 1;
        }
    }
}
