using System;

namespace BlockBuddies.Core
{
    public static class Scoring
    {
        public const int LinesPerLevel = 10;
        public const int MaxLevel = 20;

        static readonly int[] LineScores = { 0, 100, 300, 500, 800 };

        public static int ForLines(int lines, int level)
        {
            if (lines < 0) lines = 0;
            if (lines > 4) lines = 4;
            return LineScores[lines] * level;
        }

        public const int SoftDropPerCell = 1;
        public const int HardDropPerCell = 2;

        public static int LevelForLines(int totalLines, int startLevel = 1)
        {
            int level = startLevel + totalLines / LinesPerLevel;
            return Math.Min(level, MaxLevel);
        }

        /// <summary>Seconds a piece takes to fall one row at the given level (standard curve).</summary>
        public static float SecondsPerRow(int level)
        {
            if (level < 1) level = 1;
            int l = Math.Min(level, MaxLevel);
            double s = Math.Pow(0.8 - (l - 1) * 0.007, l - 1);
            return (float)Math.Max(s, 0.01);
        }
    }
}
