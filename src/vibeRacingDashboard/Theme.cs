using System.Windows;
using System.Windows.Media;

namespace vibeRacingDashboard
{
    /// <summary>
    /// Every colour and font of the dashboard. Neutral on purpose: the final look follows from the new style of
    /// vibeRacingOverlays. Nothing outside this file names a colour.
    /// </summary>
    static class Theme
    {
        public static readonly Brush Back = Solid(0x0E1013), Panel = Solid(0x181B20), Line = Solid(0x2A2F37), Track = Solid(0x2A2F37),
            Text = Solid(0xF2F4F7), Dim = Solid(0x98A1AE), OnBright = Solid(0x101215),
            Good = Solid(0x3FC380), Bad = Solid(0xF0564A), Warn = Solid(0xF5B83D), Own = Solid(0x262C36),
            Best = Solid(0xB57BFF), Bar = Solid(0x7FA6D6), Asphalt = Solid(0x5A6370),
            LapAhead = Solid(0xF07A70), LapBehind = Solid(0x6FA8F5),
            FlagBlue = Solid(0x2F6FE4), FlagBlack = Solid(0x000000);

        public static readonly Typeface Regular = Face(FontWeights.Normal), Bold = Face(FontWeights.SemiBold);

        static Typeface Face(FontWeight w) { return new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, w, FontStretches.Normal); }

        static readonly Dictionary<uint, Brush> cache = new Dictionary<uint, Brush>();

        /// <summary>A colour from iRacing (a class), 0xRRGGBB. UI thread only.</summary>
        public static Brush Rgb(uint rgb)
        {
            if (!cache.TryGetValue(rgb, out var b)) cache[rgb] = b = Solid(rgb);
            return b;
        }

        /// <summary>Text that is readable on a class colour.</summary>
        public static Brush OnColor(uint rgb) { return 0.299 * (rgb >> 16 & 255) + 0.587 * (rgb >> 8 & 255) + 0.114 * (rgb & 255) > 125 ? OnBright : Text; }

        static Brush Solid(uint rgb)
        {
            var b = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            b.Freeze();
            return b;
        }
    }
}
