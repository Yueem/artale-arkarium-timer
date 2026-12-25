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
        public const int SmokeBombSkillsMask = (1 << TimerState.PoisonMistIndex) - 1;
        public const int PoisonMistSkillsMask = (1 << TimerState.FlameInfernoIndex) - 1;
        public const int AllSkillsMask = (1 << TimerState.SkillCount) - 1;

        public static int IncludeNewSkills(int legacyMask, int previousSkillsMask = LegacySkillsMask) =>
            (legacyMask & previousSkillsMask) | (AllSkillsMask & ~previousSkillsMask);

        public static bool IsVisible(int mask, int index) => (mask & (1 << index)) != 0;

        private static readonly int[] DefaultOrder = Enumerable.Range(0, TimerState.SkillCount)
            .OrderBy(index => index == TimerState.PoisonMistIndex ? TimerState.SkillCount : index).ToArray();

        public static int[] VisibleIndices(int mask, int[] order = null) =>
            (order ?? DefaultOrder).Where(index => IsVisible(mask, index)).ToArray();

        public static int[] RestoreOrder(string[] stored) => (stored ?? Array.Empty<string>())
            .Select(value => int.TryParse(value, out int index) ? index : -1)
            .Where(index => index >= 0 && index < TimerState.SkillCount)
            .Concat(DefaultOrder).Distinct().ToArray();

        public static int[] MoveVisibleSkill(int[] order, int mask, int source, int target)
        {
            var visible = VisibleIndices(mask, order).ToList();
            int from = visible.IndexOf(source);
            int to = visible.IndexOf(target);
            if (from < 0 || to < 0 || from == to) return order;

            visible.RemoveAt(from);
            visible.Insert(to, source);
            int next = 0;
            return order.Select(index => IsVisible(mask, index) ? visible[next++] : index).ToArray();
        }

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

        public static int CellLength(int availableLength, int count, int index)
        {
            return availableLength / count + (index < availableLength % count ? 1 : 0);
        }

        public static Rectangle CardBounds(Size area, int count, int columns, int index)
        {
            int rows = Rows(columns, count);
            int row = index / columns;
            int column = index % columns;
            int Offset(int length, int parts, int position) => position * (length / parts) + Math.Min(position, length % parts);
            int width = columns == 2 && column == 0 && index == count - 1
                ? area.Width : CellLength(area.Width, columns, column);
            return new Rectangle(Offset(area.Width, columns, column), Offset(area.Height, rows, row), width,
                CellLength(area.Height, rows, row));
        }

        public static (Rectangle Toolbar, Rectangle Cards) ContentBounds(Rectangle content, OverlayArrangement arrangement,
            int toolbarHeight, int gap)
        {
            bool toolbarOnTop = arrangement != OverlayArrangement.Vertical;
            int cardsHeight = Math.Max(0, content.Height - toolbarHeight - gap);
            int toolbarTop = toolbarOnTop ? content.Top : content.Top + cardsHeight + gap;
            int cardsTop = toolbarOnTop ? content.Top + toolbarHeight + gap : content.Top;
            return (new Rectangle(content.Left, toolbarTop, content.Width, toolbarHeight),
                new Rectangle(content.Left, cardsTop, content.Width, cardsHeight));
        }

        public static (Rectangle Mode, Rectangle Opacity, Rectangle Actions, Rectangle Drag, Rectangle Close, int Height)
            ToolbarBounds(int width, Size mode, Size opacity, Size actions, Size drag, Size close, int gap, int minSliderWidth)
        {
            int actionsRight = Math.Max(0, width - close.Width - drag.Width - 2 * gap);
            int sliderSpace = actionsRight - mode.Width - actions.Width - 2 * gap;
            bool wrapActions = mode.Width + actions.Width + gap > actionsRight;
            bool wrapSlider = wrapActions || sliderSpace < minSliderWidth;
            int firstHeight = Math.Max(mode.Height, Math.Max(drag.Height, close.Height));
            if (!wrapActions) firstHeight = Math.Max(firstHeight, actions.Height);
            if (!wrapSlider) firstHeight = Math.Max(firstHeight, opacity.Height);

            Rectangle FirstRow(int x, Size size) => new Rectangle(x, (firstHeight - size.Height) / 2, size.Width, size.Height);
            int secondRowX = wrapActions ? actions.Width + gap : 0;
            int secondHeight = Math.Max(opacity.Height, wrapActions ? actions.Height : 0);
            int secondTop = firstHeight + gap;
            int opacityWidth = Math.Min(opacity.Width, Math.Max(0, wrapSlider ? width - secondRowX : sliderSpace));
            int actionsX = mode.Width + gap + (wrapSlider ? 0 : opacityWidth + gap);
            var slider = wrapSlider ? new Rectangle(secondRowX, secondTop + (secondHeight - opacity.Height) / 2, opacityWidth, opacity.Height)
                : FirstRow(mode.Width + gap, new Size(opacityWidth, opacity.Height));
            var actionsBounds = wrapActions ? new Rectangle(0, secondTop + (secondHeight - actions.Height) / 2, actions.Width, actions.Height)
                : FirstRow(actionsX, actions);
            return (FirstRow(0, mode), slider, actionsBounds,
                FirstRow(width - close.Width - gap - drag.Width, drag), FirstRow(width - close.Width, close),
                wrapSlider ? secondTop + secondHeight : firstHeight);
        }

        public static float ToolbarTextScale(Size size, Size preferred)
        {
            double width = Math.Max(1, size.Width) / (double)preferred.Width;
            double height = Math.Max(1, size.Height) / (double)preferred.Height;
            double scale = .88 * Math.Sqrt(width * height);
            return (float)Math.Max(.8, Math.Min(1.1, Math.Round(scale * 20) / 20));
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
