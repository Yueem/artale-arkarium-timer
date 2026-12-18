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
        public const int PotLidSkillsMask = (1 << TimerState.PotLidSkillCount) - 1;
        public const int AllSkillsMask = (1 << TimerState.SkillCount) - 1;

        public static int IncludeNewSkills(int legacyMask, int previousSkillsMask = LegacySkillsMask) =>
            (legacyMask & previousSkillsMask) | (AllSkillsMask & ~previousSkillsMask);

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

        public static int ToolbarRow(OverlayArrangement arrangement) => arrangement == OverlayArrangement.Vertical ? 1 : 0;

        public static float ToolbarTextScale(Size size, Size preferred)
        {
            double width = Math.Max(1, size.Width) / (double)preferred.Width;
            double height = Math.Max(1, size.Height) / (double)preferred.Height;
            return (float)Math.Max(.85, Math.Min(1.35, Math.Round(Math.Sqrt(width * height) * 20) / 20));
        }

        public static Size PreferredSize(OverlayArrangement arrangement, int count)
        {
            int columns = Columns(arrangement, count);
            int rows = Rows(columns, count);
            int width = arrangement == OverlayArrangement.Horizontal ? Math.Max(350, columns * 78 + 22) : columns == 1 ? 310 : 400;
            int height = arrangement == OverlayArrangement.Horizontal ? 208 :
                arrangement == OverlayArrangement.Vertical ? 138 + rows * 77 : 107 + rows * 77;
            return new Size(width, height);
        }

        public static Size MinimumSize(OverlayArrangement arrangement, int count)
        {
            int columns = Columns(arrangement, count);
            int rows = Rows(columns, count);
            int cardHeight = arrangement == OverlayArrangement.Horizontal ? 96 : arrangement == OverlayArrangement.Vertical ? 76 : 74;
            int cardWidth = arrangement == OverlayArrangement.Horizontal ? 75 : 154;
            // The titleless vertical footer can wrap on a narrow overlay.
            int minimumWidth = arrangement == OverlayArrangement.Vertical ? 210 : arrangement == OverlayArrangement.Horizontal ? 350 : 310;
            int chromeHeight = arrangement == OverlayArrangement.Vertical ? 138 : 108;
            return new Size(Math.Max(minimumWidth, columns * cardWidth + 26), rows * cardHeight + chromeHeight);
        }
    }
}
