using System.Drawing;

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
        public static int Columns(OverlayArrangement arrangement)
        {
            switch (arrangement)
            {
                case OverlayArrangement.Horizontal: return 6;
                case OverlayArrangement.Vertical: return 1;
                default: return 2;
            }
        }

        public static Size PreferredSize(OverlayArrangement arrangement)
        {
            switch (arrangement)
            {
                case OverlayArrangement.Horizontal: return new Size(780, 198);
                case OverlayArrangement.Vertical: return new Size(310, 625);
                default: return new Size(400, 388);
            }
        }

        public static Size MinimumGridSize(int columns) => new Size(columns * 112, 6 / columns * 88);
    }
}
