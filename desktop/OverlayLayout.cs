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
            var visible = VisibleIndices(mask, order);
            int from = Array.IndexOf(visible, source);
            int to = Array.IndexOf(visible, target);
            if (from < 0 || to < 0 || from == to) return order;

            int next = 0;
            return order.Select(index => IsVisible(mask, index) ? visible[CardIndexAtSlot(next++, from, to)] : index).ToArray();
        }

        public static int CardIndexAtSlot(int slot, int source, int destination)
        {
            if (slot == destination) return source;
            if (source <= slot && slot < destination) return slot + 1;
            if (destination < slot && slot <= source) return slot - 1;
            return slot;
        }

        public static int HitCardSlot(Size size, OverlayArrangement arrangement, int count, Point pointer)
        {
            int columns = Columns(arrangement, count);
            for (int slot = 0; slot < count; slot++)
            {
                if (CardBounds(size, count, columns, slot).Contains(pointer)) return slot;
            }
            return -1;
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

        public static (Rectangle Cards, Rectangle Forecast) ForecastBounds(Rectangle cards, Size extra, int gap)
        {
            if (extra.Width > 0)
            {
                int width = Math.Min(extra.Width, cards.Width);
                cards.Width -= width;
                return (cards, new Rectangle(cards.Right + gap, cards.Top, Math.Max(0, width - gap), cards.Height));
            }
            if (extra.Height > 0)
            {
                int height = Math.Min(extra.Height, cards.Height);
                cards.Height -= height;
                return (cards, new Rectangle(cards.Left, cards.Bottom + gap, cards.Width, Math.Max(0, height - gap)));
            }
            return (cards, Rectangle.Empty);
        }

        public static (Rectangle Mode, Rectangle Opacity, Rectangle Edit, Rectangle Forecast, Rectangle Drag, Rectangle Close, int Height)
            ToolbarBounds(int width, Size mode, Size opacity, Size edit, Size drag, Size close, int gap, int minSliderWidth, Size forecast = default)
        {
            int forecastWidth = forecast.Width > 0 ? forecast.Width + gap : 0;
            int editRight = Math.Max(0, width - close.Width - drag.Width - 2 * gap - forecastWidth);
            int sliderSpace = editRight - mode.Width - edit.Width - 2 * gap;
            bool wrapEdit = mode.Width + edit.Width + gap > editRight;
            bool wrapSlider = wrapEdit || sliderSpace < minSliderWidth;
            int firstHeight = Math.Max(Math.Max(mode.Height, forecast.Height), Math.Max(drag.Height, close.Height));
            if (!wrapEdit) firstHeight = Math.Max(firstHeight, edit.Height);
            if (!wrapSlider) firstHeight = Math.Max(firstHeight, opacity.Height);

            Rectangle FirstRow(int x, Size size) => new Rectangle(x, (firstHeight - size.Height) / 2, size.Width, size.Height);
            int secondRowX = wrapEdit ? edit.Width + gap : 0;
            int secondHeight = Math.Max(opacity.Height, wrapEdit ? edit.Height : 0);
            int secondTop = firstHeight + gap;
            int opacityWidth = Math.Min(opacity.Width, Math.Max(0, wrapSlider ? width - secondRowX : sliderSpace));
            int editX = mode.Width + gap + (wrapSlider ? 0 : opacityWidth + gap);
            var slider = wrapSlider ? new Rectangle(secondRowX, secondTop + (secondHeight - opacity.Height) / 2, opacityWidth, opacity.Height)
                : FirstRow(mode.Width + gap, new Size(opacityWidth, opacity.Height));
            var editBounds = wrapEdit ? new Rectangle(0, secondTop + (secondHeight - edit.Height) / 2, edit.Width, edit.Height)
                : FirstRow(editX, edit);
            int dragX = width - close.Width - gap - drag.Width;
            return (FirstRow(0, mode), slider, editBounds,
                forecastWidth == 0 ? Rectangle.Empty : FirstRow(dragX - forecastWidth, forecast),
                FirstRow(dragX, drag), FirstRow(width - close.Width, close),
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
