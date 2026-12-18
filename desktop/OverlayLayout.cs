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
                case OverlayArrangement.Horizontal: return new Size(980, 184);
                case OverlayArrangement.Vertical: return new Size(310, 568);
                default: return new Size(400, 350);
            }
        }

        public static Size MinimumSize(OverlayArrangement arrangement)
        {
            int columns = Columns(arrangement);
            return new Size(System.Math.Max(310, columns * 154 + 26), 6 / columns * 74 + 106);
        }
    }
}
