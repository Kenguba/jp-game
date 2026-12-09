using System.Collections.Generic;
using UnityEngine;

namespace FDSGAME.Core
{
    /// <summary>
    /// Spaced-repetition mistake queue. Every kana the player hits wrongly is
    /// recorded here (persisted in PlayerPrefs). The Boss fight draws its kana
    /// ONLY from this queue. A kana leaves the queue after the player answers
    /// it correctly twice in the Boss fight.
    /// </summary>
    public class BossReview
    {
        private const string PrefsKey = "jpgame.mistakes.v1";
        private const int CorrectNeededToClear = 2;

        private readonly Dictionary<string, int> _wrongCount = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _bossCorrectStreak = new Dictionary<string, int>();

        public BossReview()
        {
            Load();
        }

        public int Count => _wrongCount.Count;
        public bool HasMistakes => _wrongCount.Count > 0;

        public void RecordMistake(string glyph)
        {
            _wrongCount[glyph] = _wrongCount.TryGetValue(glyph, out var n) ? n + 1 : 1;
            _bossCorrectStreak.Remove(glyph);
            Save();
        }

        /// <summary>Next boss target: the most-missed kana still in the queue.</summary>
        public bool TryPickTarget(out KanaEntry entry)
        {
            entry = default;
            var best = -1;
            foreach (var pair in _wrongCount)
            {
                if (pair.Value <= best) continue;
                best = pair.Value;
                entry = KanaData.FindByGlyph(pair.Key);
            }
            return best >= 0;
        }

        /// <summary>All kana currently in the queue, most-missed first.</summary>
        public List<KanaEntry> Snapshot()
        {
            var list = new List<KanaEntry>();
            foreach (var pair in _wrongCount)
                list.Add(KanaData.FindByGlyph(pair.Key));
            list.Sort((x, y) =>
                _wrongCount[y.Glyph].CompareTo(_wrongCount[x.Glyph]));
            return list;
        }

        /// <summary>Called when the player hits this kana correctly in the Boss fight.</summary>
        public void RecordBossCorrect(string glyph)
        {
            var streak = _bossCorrectStreak.TryGetValue(glyph, out var s) ? s + 1 : 1;
            if (streak >= CorrectNeededToClear)
            {
                _wrongCount.Remove(glyph);
                _bossCorrectStreak.Remove(glyph);
            }
            else
            {
                _bossCorrectStreak[glyph] = streak;
            }
            Save();
        }

        private void Save()
        {
            var glyphs = new List<string>(_wrongCount.Keys);
            PlayerPrefs.SetString(PrefsKey, string.Join(",", glyphs));
            PlayerPrefs.Save();
        }

        private void Load()
        {
            _wrongCount.Clear();
            var raw = PlayerPrefs.GetString(PrefsKey, "");
            if (string.IsNullOrEmpty(raw)) return;
            foreach (var glyph in raw.Split(','))
                if (!string.IsNullOrEmpty(glyph))
                    _wrongCount[glyph] = 1;
        }
    }
}
