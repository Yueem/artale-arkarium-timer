using System;
using System.Drawing;
using System.Linq;

namespace Artale.Desktop
{
    internal enum OverlayArrangement
    {
        Grid,
        Horizontal,
        Vertical
    }

    internal static class OverlayLayout
    {
        public const int LegacySkillsMask = (1 << TimerState.BossSkillCount) - 1;
        public const int AllSkillsMask = (1 << TimerState.SkillCount) - 1;

        public static int IncludeNewSkills(int legacyMask) =>
            (legacyMask & LegacySkillsMask) | (AllSkillsMask & ~LegacySkillsMask);

        public static bool IsVisible(int mask, int index) => (mask & (1 << index)) != 0;

        public static int[] VisibleIndices(int mask) =>
            Enumerable.Range(0, TimerState.SkillCount).Where(index => IsVisible(mask, index)).ToArray();

        public static int Columns(OverlayArrangement arrangement, int count)
        {
            switch (arrangement)
            {
                case OverlayArrangement.Horizontal: return Math.Max(1, count);
                case OverlayArrangement.Vertical: return 1;
                default: return Math.Max(1, Math.Min(2, count));
            }
        }

        public static int Rows(int columns, int count) => Math.Max(1, (count + columns - 1) / columns);

        public static int ColumnWidth(int availableWidth, int columns, int index)
        {
            int width = Math.Max(0, availableWidth);
            return width / columns + (index < width % columns ? 1 : 0);
        }

        public static Size PreferredSize(OverlayArrangement arrangement, int count)
        {
            int columns = Columns(arrangement, count);
            int rows = Rows(columns, count);
            int width = arrangement == OverlayArrangement.Horizontal ? Math.Max(310, columns * 78 + 22) : columns == 1 ? 310 : 400;
            int height = arrangement == OverlayArrangement.Horizontal ? 208 :
                arrangement == OverlayArrangement.Vertical ? 142 + rows * 77 : 107 + rows * 77;
            return new Size(width, height);
        }

        public static Size MinimumSize(OverlayArrangement arrangement, int count)
        {
            int columns = Columns(arrangement, count);
            int rows = Rows(columns, count);
            int cardHeight = arrangement == OverlayArrangement.Horizontal ? 96 : arrangement == OverlayArrangement.Vertical ? 76 : 74;
            int cardWidth = arrangement == OverlayArrangement.Horizontal ? 75 : 154;
            // The vertical toolbar and overview can both wrap at the narrowest width.
            int minimumWidth = arrangement == OverlayArrangement.Vertical ? 210 : 310;
            int chromeHeight = arrangement == OverlayArrangement.Vertical ? 162 : 108;
            return new Size(Math.Max(minimumWidth, columns * cardWidth + 26), rows * cardHeight + chromeHeight);
        }
    }
}
