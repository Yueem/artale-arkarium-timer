using System;
using System.Drawing;

namespace Artale.Desktop
{
    internal sealed class CardLayout
    {
        public readonly Rectangle Symbol;
        public readonly Rectangle Title;
        public readonly Rectangle Number;
        public readonly Rectangle Shortcut;
        public readonly Rectangle Status;
        public readonly Rectangle Track;

        public CardLayout(Size size, int dpi, bool compact)
        {
            int Scale(int pixels) => Math.Max(1, (pixels * dpi + 48) / 96);
            int inset = Scale(compact ? 7 : 13);
            int gap = Scale(compact ? 3 : 5);
            int contentWidth = Math.Max(0, size.Width - 2 * inset);
            int titleHeight = Math.Min(Scale(compact ? 19 : 29), Math.Max(0, size.Height / 3));
            int trackTop = Math.Max(inset + titleHeight + gap, size.Height - Scale(8));
            bool sideArtwork = size.Height >= Scale(82) && contentWidth >= Scale(compact ? 148 : 172);
            int iconSize = sideArtwork ? Scale(compact ? 38 : 54) : titleHeight;
            if (contentWidth < iconSize + gap + Scale(compact ? 52 : 65)) iconSize = 0;
            int iconWidth = iconSize == 0 ? 0 : iconSize + gap;
            int artworkTop = sideArtwork ? Math.Max(inset, (inset + trackTop - iconSize) / 2) : inset;
            Symbol = new Rectangle(inset, artworkTop, iconSize, iconSize);
            Title = new Rectangle(inset + iconWidth, inset, contentWidth - iconWidth, titleHeight);
            Track = new Rectangle(inset, trackTop, contentWidth, Scale(4));
            int valueTop = Title.Bottom + gap;
            int valueHeight = Math.Max(0, trackTop - gap - valueTop);
            int numberLeft = sideArtwork ? Title.Left : inset;
            int valueWidth = inset + contentWidth - numberLeft;
            int numberWidth = Math.Min(Scale(compact ? 58 : 82), valueWidth / 2);
            Number = new Rectangle(numberLeft, valueTop, numberWidth, valueHeight);

            int detailLeft = Math.Min(Number.Right + gap, inset + contentWidth);
            int detailWidth = inset + contentWidth - detailLeft;
            int shortcutHeight = Math.Min(Scale(compact ? 22 : 20), compact ? valueHeight : valueHeight / 2);
            int statusHeight = Math.Min(Scale(18), valueHeight - shortcutHeight);
            if (compact && statusHeight < Scale(16)) statusHeight = 0;
            int detailTop = valueTop + (valueHeight - shortcutHeight - statusHeight) / 2;
            Shortcut = new Rectangle(detailLeft, detailTop, detailWidth, shortcutHeight);
            Status = new Rectangle(detailLeft, Shortcut.Bottom, detailWidth, statusHeight);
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
