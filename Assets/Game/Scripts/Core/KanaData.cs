using System.Collections.Generic;

namespace FDSGAME.Core
{
    /// <summary>One kana: glyph, romaji reading, and its gojuon row index.</summary>
    public readonly struct KanaEntry
    {
        public readonly string Glyph;
        public readonly string Romaji;
        public readonly int Row;

        public KanaEntry(string glyph, string romaji, int row)
        {
            Glyph = glyph;
            Romaji = romaji;
            Row = row;
        }
    }

    /// <summary>
    /// V1 kana content: the あ / か / さ rows (15 kana).
    /// Later rows are added by appending to Rows; nothing else changes.
    /// </summary>
    public static class KanaData
    {
        public static readonly string[] RowNames = { "あ行", "か行", "さ行" };

        public static readonly KanaEntry[][] Rows =
        {
            new[]
            {
                new KanaEntry("あ", "a", 0), new KanaEntry("い", "i", 0),
                new KanaEntry("う", "u", 0), new KanaEntry("え", "e", 0),
                new KanaEntry("お", "o", 0),
            },
            new[]
            {
                new KanaEntry("か", "ka", 1), new KanaEntry("き", "ki", 1),
                new KanaEntry("く", "ku", 1), new KanaEntry("け", "ke", 1),
                new KanaEntry("こ", "ko", 1),
            },
            new[]
            {
                new KanaEntry("さ", "sa", 2), new KanaEntry("し", "shi", 2),
                new KanaEntry("す", "su", 2), new KanaEntry("せ", "se", 2),
                new KanaEntry("そ", "so", 2),
            },
        };

        public static int RowCount => Rows.Length;

        public static IReadOnlyList<KanaEntry> Row(int row) => Rows[row];

        /// <summary>All kana of one row plus distractors drawn from the same row.</summary>
        public static List<KanaEntry> PoolForRow(int row)
        {
            var pool = new List<KanaEntry>(Rows[row]);
            return pool;
        }

        public static KanaEntry FindByGlyph(string glyph)
        {
            foreach (var row in Rows)
                foreach (var entry in row)
                    if (entry.Glyph == glyph)
                        return entry;
            return default;
        }
    }
}
