using System.Globalization;

namespace vibeRacingDashboard
{
    /// <summary>Numbers as text, with a decimal point like iRacing and the overlay.</summary>
    static class Fmt
    {
        public const string None = "–";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>1:27.412, or 58.120 under a minute.</summary>
        public static string Lap(double seconds)
        {
            if (!(seconds > 0) || double.IsInfinity(seconds)) return None;
            long ms = (long)Math.Round(seconds * 1000);
            long min = ms / 60000;
            string sec = (ms % 60000 / 1000.0).ToString(min > 0 ? "00.000" : "0.000", Inv);
            return min > 0 ? min.ToString(Inv) + ":" + sec : sec;
        }

        /// <summary>+1.3 / -0.4 / 0.0.</summary>
        public static string Signed(double v, int decimals)
        {
            double r = Math.Round(v, decimals);
            string s = Math.Abs(r).ToString("F" + decimals, Inv);
            return r > 0 ? "+" + s : r < 0 ? "-" + s : s;
        }

        /// <summary>1:06:40 or 6:40; whole seconds, cut.</summary>
        public static string Clock(double seconds)
        {
            if (!(seconds >= 0) || seconds > 1e8) return None;
            long t = (long)seconds;
            string mmss = (t / 60 % 60).ToString(t >= 3600 ? "00" : "0", Inv) + ":" + (t % 60).ToString("00", Inv);
            return t >= 3600 ? (t / 3600).ToString(Inv) + ":" + mmss : mmss;
        }

        public static string Num(double v, int decimals) { return v.ToString("F" + decimals, Inv); }

        // rounded to the safe side, so the dashboard never promises more fuel than there is
        public static string Down(double v, int decimals) { double p = Math.Pow(10, decimals); return Num(Math.Floor(v * p + 1e-6) / p, decimals); }
        public static string Up(double v, int decimals) { double p = Math.Pow(10, decimals); return Num(Math.Ceiling(v * p - 1e-6) / p, decimals); }

        public static string Laps(int n) { return n == 1 ? "1 ronde" : n.ToString(Inv) + " ronden"; }
    }
}
