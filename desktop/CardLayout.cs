using System;
using System.Drawing;

namespace Artale.Desktop
{
    internal sealed class CardLayout
    {
        public readonly bool Narrow;
        public readonly bool Stacked;
        public readonly float TextScale;
        public readonly Rectangle Symbol;
        public readonly Rectangle Title;
        public readonly Rectangle Number;
        public readonly Rectangle Shortcut;
        public readonly Rectangle Status;
        public readonly Rectangle Track;

        public CardLayout(Size size, int dpi, bool compact, OverlayArrangement arrangement = OverlayArrangement.Grid)
        {
            int Scale(int pixels) => Math.Max(1, (pixels * dpi + 48) / 96);
            TextScale = compact ? OverlayTextScale(size, dpi, arrangement) : 1;
            int ScaleText(int pixels) => Math.Max(1, (int)Math.Round(pixels * TextScale * dpi / 96));
            bool horizontal = compact && arrangement == OverlayArrangement.Horizontal;
            bool vertical = compact && arrangement == OverlayArrangement.Vertical;
            Narrow = compact && !vertical && size.Width < Scale(105);
            Stacked = horizontal || Narrow;
            if (Stacked)
            {
                int padding = Scale(5);
                int gutter = Scale(2);
                int width = Math.Max(0, size.Width - 2 * padding);
                int header = Math.Min(ScaleText(horizontal ? 26 : 18), size.Height / 3);
                int trackY = Math.Max(header + padding, size.Height - Scale(7));
                int valueSpace = Math.Max(0, trackY - header - padding);
                int keyHeight = horizontal ? valueSpace / 4 : Math.Min(Scale(17), valueSpace / 2);
                int keyY = trackY - gutter - keyHeight;
                int numberY = padding + header + gutter;
                int iconLimit = horizontal ? (Narrow ? 19 : 24) : 15;
                int icon = width >= Scale(49) ? Math.Min(header, ScaleText(iconLimit)) : 0;
                int titleX = padding + (icon > 0 ? icon + gutter : 0);
                Symbol = new Rectangle(padding, padding + (header - icon) / 2, icon, icon);
                Title = new Rectangle(titleX, padding, padding + width - titleX, header);
                Number = new Rectangle(padding, numberY, width, Math.Max(0, keyY - numberY));
                Shortcut = new Rectangle(padding, keyY, width, keyHeight);
                Track = new Rectangle(padding, trackY, width, Scale(3));
                Status = Rectangle.Empty;
                return;
            }

            int inset = Scale(vertical ? 6 : compact ? 7 : 13);
            int gap = Scale(compact ? 3 : 5);
            int contentWidth = Math.Max(0, size.Width - 2 * inset);
            int titleHeight = Math.Min(ScaleText(compact ? 19 : 29), Math.Max(0, size.Height / 3));
            int trackTop = Math.Max(inset + titleHeight + gap, size.Height - Scale(8));
            bool sideArtwork = !vertical && size.Height >= Scale(82) && contentWidth >= Scale(compact ? 148 : 172);
            int iconSize = sideArtwork ? Scale(compact ? 38 : 54) : titleHeight;
            if (contentWidth < iconSize + gap + Scale(compact ? 52 : 65)) iconSize = 0;
            int iconWidth = iconSize == 0 ? 0 : iconSize + gap;
            int artworkTop = sideArtwork ? Math.Max(inset, (inset + trackTop - iconSize) / 2) : inset;
            Symbol = new Rectangle(inset, artworkTop, iconSize, iconSize);
            Title = new Rectangle(inset + iconWidth, inset, contentWidth - iconWidth, titleHeight);
            Track = new Rectangle(inset, trackTop, contentWidth, Scale(4));
            int valueTop = Title.Bottom + gap;
            int valueHeight = Math.Max(0, trackTop - gap - valueTop);
            if (vertical)
            {
                int readoutWidth = contentWidth / 2;
                int divider = inset + contentWidth - readoutWidth;
                int leftWidth = Math.Max(0, divider - gap - inset);
                Title = new Rectangle(Title.Left, Title.Top,
                    Math.Max(0, divider - gap - Title.Left), titleHeight);
                int keyHeight = Math.Min(ScaleText(22), valueHeight);
                Shortcut = new Rectangle(inset, valueTop + (valueHeight - keyHeight) / 2, leftWidth, keyHeight);
                Number = new Rectangle(divider, inset, readoutWidth, Math.Max(0, trackTop - gap - inset));
                Status = Rectangle.Empty;
                return;
            }

            int numberLeft = sideArtwork ? Title.Left : inset;
            int valueWidth = inset + contentWidth - numberLeft;
            int numberWidth = Math.Min(ScaleText(compact ? 58 : 82), valueWidth / 2);
            Number = new Rectangle(numberLeft, valueTop, numberWidth, valueHeight);

            int detailLeft = Math.Min(Number.Right + gap, inset + contentWidth);
            int detailWidth = inset + contentWidth - detailLeft;
            int shortcutHeight = Math.Min(ScaleText(compact ? 22 : 20), compact ? valueHeight : valueHeight / 2);
            int statusHeight = compact ? 0 : Math.Min(Scale(18), valueHeight - shortcutHeight);
            int detailTop = valueTop + (valueHeight - shortcutHeight - statusHeight) / 2;
            Shortcut = new Rectangle(detailLeft, detailTop, detailWidth, shortcutHeight);
            Status = new Rectangle(detailLeft, Shortcut.Bottom, detailWidth, statusHeight);
        }
        public static float OverlayTextScale(Size size, int dpi, OverlayArrangement arrangement)
        {
            int referenceWidth = arrangement == OverlayArrangement.Horizontal ? 70 : 176;
            int referenceHeight = arrangement == OverlayArrangement.Horizontal ? 132 : 76;
            double width = Math.Max(1, size.Width) * 96.0 / (dpi * referenceWidth);
            double height = Math.Max(1, size.Height) * 96.0 / (dpi * referenceHeight);
            double scale = Math.Sqrt(width * height);
            return (float)Math.Max(.75, Math.Min(2, Math.Round(scale * 10) / 10));
        }

        // Put the status immediately after the text while using only the title row.
        public static (Rectangle Name, Rectangle Description) SplitHeading(Rectangle bounds, int nameWidth,
            int descriptionWidth, int gap)
        {
            if (descriptionWidth <= 0 || bounds.Width <= gap)
                return (bounds, Rectangle.Empty);

            int usableWidth = bounds.Width - gap;
            int totalWidth = nameWidth + descriptionWidth;
            int statusWidth = totalWidth > usableWidth ? usableWidth * descriptionWidth / totalWidth : descriptionWidth;
            int displayedNameWidth = Math.Min(nameWidth, usableWidth - statusWidth);
            var name = new Rectangle(bounds.Left, bounds.Top, displayedNameWidth, bounds.Height);
            var description = new Rectangle(name.Right + gap, bounds.Top, statusWidth, bounds.Height);
            return (name, description);
        }
    }

    internal static class ResizeEdges
    {
        private static readonly int[,] HitCodes = { { 13, 12, 14 }, { 10, 1, 11 }, { 16, 15, 17 } };

        public static int HitTest(Point point, Size size, int edge, int corner)
        {
            int Side(int offset, int length, int threshold) =>
                offset < threshold ? -1 : offset >= length - threshold ? 1 : 0;

            int horizontal = Side(point.X, size.Width, edge);
            int vertical = Side(point.Y, size.Height, edge);
            if (horizontal == 0 && vertical == 0) return 1;
            // A rounded corner clips the point where both thin edge strips intersect.
            // Extend diagonals along each straight edge next to the corner.
            horizontal = Side(point.X, size.Width, corner);
            vertical = Side(point.Y, size.Height, corner);
            return HitCodes[vertical + 1, horizontal + 1];
        }
    }
}
