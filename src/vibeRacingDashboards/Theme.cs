using System.Windows.Media;

namespace vibeRacingDashboards
{
    /// <summary>The colours around the tiles. Everything in a tile has the colours of the widgets (StyleTokens of the overlays).</summary>
    static class Theme
    {
        public const uint Back = 0xFF050607;
        public static readonly Brush BackBrush = Solid(Back);

        static Brush Solid(uint rgb)
        {
            var b = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            b.Freeze();
            return b;
        }
    }
}
