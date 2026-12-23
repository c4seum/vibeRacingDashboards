using System.Windows;
using System.Windows.Media;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingDashboard
{
    // Cars are shown by number, position and class. Never by name or customer id: iRacing wants consent for that
    // (the plan of vibeRacingHub, chapter 7).

    sealed class PositionBlock : Block<PositionBlock.Data>
    {
        public sealed record Data(string Pos, string Of, string Lap, string Left);
        protected override string Title { get { return "Positie in klasse"; } }

        protected override Data Read(RaceSnapshot s)
        {
            var p = s.Player;
            if (p == null) return null;
            // outside a race a car without a lap time has no position yet
            string pos = s.IsRace || p.BestLap > 0 ? "P" + p.ClassPos : Fmt.None;
            string of = "van " + (s.PlayerClass != null ? s.PlayerClass.Cars.Count : s.Cars.Count) + (p.ClassName.Length > 0 ? "  ·  " + p.ClassName : "");
            string lap = "Ronde " + Math.Max(0, p.Lap);
            if (s.TotalLaps > 0) lap += " / " + s.TotalLaps;
            else if (s.IsRace && s.EstTotalLaps > 0) lap += " / ±" + (int)Math.Ceiling(s.EstTotalLaps);
            return new Data(pos, of, lap, s.TimeRemain >= 0 ? "nog " + Fmt.Clock(s.TimeRemain) : "");
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            var top = Painter.Part(a, 0, 0.66);
            double w = p.Text(v.Pos, new Rect(a.Left, top.Top, a.Width * 0.55, top.Height), 150 * Unit, Theme.Text, 0, true);
            double x = w + 20 * Unit;
            p.Text(v.Of, new Rect(a.Left + x, top.Top, Math.Max(1, a.Width - x), top.Height), 32 * Unit, Theme.Dim, 1);
            var low = Painter.Part(a, 0.7, 1);
            p.Text(v.Lap, new Rect(a.Left, low.Top, a.Width * 0.55, low.Height), 36 * Unit, Theme.Text, 0);
            p.Text(v.Left, new Rect(a.Left + a.Width * 0.57, low.Top, a.Width * 0.43, low.Height), 36 * Unit, Theme.Text, 1);
        }
    }

    sealed class GapsBlock : Block<GapsBlock.Data>
    {
        public sealed record Data(string AheadCar, string Ahead, string BehindCar, string Behind);
        protected override string Title { get { return "Verschil in klasse"; } }

        protected override Data Read(RaceSnapshot s)
        {
            if (!s.IsRace || s.Player == null || s.PlayerClass == null) return null;
            var cars = s.PlayerClass.Cars;
            int i = cars.IndexOf(s.Player);
            if (i < 0) return null;
            var ahead = i > 0 ? cars[i - 1] : null;
            var behind = i + 1 < cars.Count ? cars[i + 1] : null;
            return new Data(Car("Voor", ahead), ahead != null ? Gap(s.Player, "+") : Fmt.None, Car("Achter", behind), behind != null ? Gap(behind, "-") : Fmt.None);
        }

        static string Car(string side, CarInfo c) { return c != null ? side + "  #" + c.Number : side; }

        /// <summary>The gap between a car and the one ahead of it.</summary>
        static string Gap(CarInfo c, string sign)
        {
            if (c.IntervalLaps >= 1) return sign + Fmt.Laps(c.IntervalLaps);
            return c.Interval is double g ? sign + Fmt.Num(g, 1) : Fmt.None;
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            p.Row(v.AheadCar, v.Ahead, Painter.Slice(a, 0, 2), 64 * Unit, Theme.Text);
            p.Row(v.BehindCar, v.Behind, Painter.Slice(a, 1, 2), 64 * Unit, Theme.Text);
        }
    }

    sealed class DriveBlock : Block<DriveBlock.Data>
    {
        public sealed record Data(string Gear, int Speed, int Rpm, int Rev, bool High, int Throttle, int Brake, bool Abs, bool Limit);
        public override int Every { get { return 1; } }
        protected override string Title { get { return "Auto"; } }

        // Data has no redline yet, so the bar is filled against the most revs seen in this car. It only warns once the
        // limiter was seen: before that nobody knows whether those revs are high
        float maxRpm;
        bool limiterSeen;
        string car;

        protected override Data Read(RaceSnapshot s)
        {
            var c = s.Car;
            if (c == null || !s.InCar) return null;
            string now = s.Player != null ? s.Player.CarName : "";
            if (now != car) { car = now; maxRpm = 0; limiterSeen = false; }
            maxRpm = Math.Max(maxRpm, c.Rpm);
            bool limit = (c.Warnings & EngineWarnings.RevLimiter) != 0;
            limiterSeen |= limit;
            int rev = maxRpm > 0 ? (int)Math.Round(c.Rpm / maxRpm * 100) : 0;
            // rounded to what you can see, so a steady car draws nothing
            return new Data(c.Gear < 0 ? "R" : c.Gear == 0 ? "N" : c.Gear.ToString(), (int)Math.Round(Math.Abs(c.Speed) * 3.6), (int)(Math.Round(c.Rpm / 20) * 20),
                rev, limiterSeen && rev >= 95, (int)Math.Round(c.Throttle * 100), (int)Math.Round(c.Brake * 100), c.AbsActive, limit);
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            var rev = Painter.Part(a, 0, 0.1);
            p.Bar(rev, v.Rev / 100.0, v.Limit ? Theme.Bad : v.High ? Theme.Warn : Theme.Text);
            var mid = Painter.Part(a, 0.13, 0.76);
            p.Text(v.Gear, new Rect(a.Left, mid.Top, a.Width * 0.44, mid.Height), 330 * Unit, v.Limit ? Theme.Bad : Theme.Text, 0.5, true);
            var right = new Rect(a.Left + a.Width * 0.46, mid.Top, a.Width * 0.54, mid.Height);
            var speed = Painter.Part(right, 0.06, 0.62);
            p.Text(v.Speed.ToString(), new Rect(speed.Left, speed.Top, speed.Width * 0.7, speed.Height), 130 * Unit, Theme.Text, 1, true);
            p.Text("km/u", new Rect(speed.Left + speed.Width * 0.73, speed.Top, speed.Width * 0.27, speed.Height), 30 * Unit, Theme.Dim, 0);
            var rpm = Painter.Part(right, 0.66, 0.94);
            p.Text(v.Rpm.ToString(), new Rect(rpm.Left, rpm.Top, rpm.Width * 0.7, rpm.Height), 54 * Unit, Theme.Text, 1);
            p.Text("tpm", new Rect(rpm.Left + rpm.Width * 0.73, rpm.Top, rpm.Width * 0.27, rpm.Height), 30 * Unit, Theme.Dim, 0);
            Pedal(p, Painter.Part(a, 0.8, 0.89), "Gas", v.Throttle, Theme.Good);
            Pedal(p, Painter.Part(a, 0.91, 1), v.Abs ? "ABS" : "Rem", v.Brake, v.Abs ? Theme.Warn : Theme.Bad);
        }

        void Pedal(Painter p, Rect r, string label, int percent, Brush b)
        {
            double w = 62 * Unit;
            p.Text(label, new Rect(r.Left, r.Top, w, r.Height), 24 * Unit, Theme.Dim, 0);
            p.Bar(new Rect(r.Left + w, r.Top + r.Height * 0.14, Math.Max(1, r.Width - w), r.Height * 0.72), percent / 100.0, b);
        }
    }

    sealed class LapsBlock : Block<LapsBlock.Data>
    {
        public sealed record Data(string Last, bool Best, bool ClassBest, string Own, string Class);
        protected override string Title { get { return "Rondetijden"; } }

        protected override Data Read(RaceSnapshot s)
        {
            var p = s.Player;
            if (p == null) return null;
            return new Data(Fmt.Lap(p.LastLap), p.LastIsPersonalBest, p.LastIsClassBest, Fmt.Lap(p.BestLap), Fmt.Lap(s.PlayerClass != null ? s.PlayerClass.BestLap : 0));
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            p.Row("Laatste", v.Last, Painter.Part(a, 0, 0.44), 62 * Unit, v.ClassBest || v.Best ? Theme.Good : Theme.Text);
            p.Row("Beste", v.Own, Painter.Part(a, 0.46, 0.73), 44 * Unit, Theme.Text);
            p.Row("Klasse", v.Class, Painter.Part(a, 0.73, 1), 44 * Unit, Theme.Dim);
        }
    }

    sealed class DeltaBlock : Block<DeltaBlock.Data>
    {
        public sealed record Data(string Text, int Hundredths);
        public override int Every { get { return 1; } }
        protected override string Title { get { return "Verschil met je beste ronde"; } }

        protected override Data Read(RaceSnapshot s)
        {
            var d = s.DeltaSessionBest;
            if (!s.InCar || !d.Valid || !float.IsFinite(d.Seconds)) return null;
            return new Data(Fmt.Signed(d.Seconds, 2), (int)Math.Round(d.Seconds * 100));
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            var b = v.Hundredths > 0 ? Theme.Bad : v.Hundredths < 0 ? Theme.Good : Theme.Text;
            p.Text(v.Text, Painter.Part(a, 0, 0.74), 120 * Unit, b, 0.5, true);
            // from the middle: left = faster, right = slower, one second to the edge
            var bar = Painter.Part(a, 0.82, 0.96);
            p.Box(bar, Theme.Track, bar.Height / 4);
            double w = Math.Min(1, Math.Abs(v.Hundredths) / 100.0) * bar.Width / 2, mid = bar.Left + bar.Width / 2;
            p.Box(new Rect(v.Hundredths > 0 ? mid : mid - w, bar.Top, w, bar.Height), b);
        }
    }

    sealed class FuelBlock : Block<FuelBlock.Data>
    {
        public sealed record Data(string Laps, string Level, string PerLap, string Measured, string EndLabel, string End, int State);
        protected override string Title { get { return "Brandstof"; } }

        protected override Data Read(RaceSnapshot s) { return s.InCar ? From(s.Fuel) : null; }

        /// <summary>
        /// The dashboard measures by itself, so its average can differ from the overlay's when it was started later:
        /// it always says over how many laps it measured.
        /// </summary>
        internal static Data From(FuelInfo f)
        {
            string level = Fmt.Down(f.Level, 1) + " l";
            bool own = f.ValidLaps > 0 && f.AvgPerLap > 0;
            double per = own ? f.AvgPerLap : f.PreviousAvgPerLap;
            if (!(per > 0)) return new Data(Fmt.None, level, Fmt.None, "nog geen ronde gemeten", "Aan het eind", Fmt.None, 0);
            int n = own ? Math.Min(10, f.ValidLaps) : f.PreviousLaps;
            string measured = (own ? "gemeten over " : "uit de vorige sessie, ") + Fmt.Laps(n);
            string perLap = Fmt.Num(per, 2) + " l";
            string laps = Fmt.Down(f.LapsRemaining(per), 1);
            if (f.LapsToGo < 0) return new Data(laps, level, perLap, measured, "Aan het eind", Fmt.None, 0);
            double end = f.FuelAtEnd(per);
            return end >= 0 ? new Data(laps, level, perLap, measured, "Over aan het eind", Fmt.Down(end, 1) + " l", 1)
                            : new Data(laps, level, perLap, measured, "Nog te tanken", Fmt.Up(-end, 1) + " l", 2);
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            var top = Painter.Part(a, 0, 0.38);
            double w = p.Text(v.Laps, new Rect(a.Left, top.Top, a.Width * 0.5, top.Height), 84 * Unit, Theme.Text, 0, true);
            p.Text("ronden", new Rect(a.Left + w + 12 * Unit, top.Top, a.Width * 0.28, top.Height), 28 * Unit, Theme.Dim, 0);
            p.Text(v.Level, new Rect(a.Left + a.Width * 0.7, top.Top, a.Width * 0.3, top.Height), 36 * Unit, Theme.Text, 1);
            p.Row(v.EndLabel, v.End, Painter.Part(a, 0.4, 0.62), 40 * Unit, v.State == 2 ? Theme.Warn : v.State == 1 ? Theme.Good : Theme.Dim);
            p.Row("Per ronde", v.PerLap, Painter.Part(a, 0.62, 0.84), 40 * Unit, Theme.Text);
            p.Text(v.Measured, Painter.Part(a, 0.86, 1), 20 * Unit, Theme.Dim, 1);
        }
    }

    sealed record CarRow(string Pos, string Number, uint Color, string Value, int Kind, string Extra = "");

    /// <summary>A table of cars; Kind: 0 = normal, 1 = you, 2 = a lap ahead, 3 = a lap behind, 4 = in the pits, 5 = empty.</summary>
    abstract class CarTable : Block<List<CarRow>>
    {
        protected static readonly CarRow Empty = new CarRow("", "", 0, "", 5);

        protected override bool Same(List<CarRow> a, List<CarRow> b) { return a.SequenceEqual(b); }

        protected override void Draw(Painter p, Rect a, List<CarRow> rows)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var v = rows[i];
                if (v.Kind == 5) continue;
                var r = Painter.Slice(a, i, rows.Count);
                r = new Rect(r.Left, r.Top + r.Height * 0.05, r.Width, r.Height * 0.9);
                if (v.Kind == 1) p.Box(r, Theme.Own, 6 * Unit);
                double size = Math.Min(38 * Unit, r.Height * 0.82), gap = size * 0.35;
                p.Box(new Rect(r.Left, r.Top + r.Height * 0.12, size * 0.18, r.Height * 0.76), Theme.Rgb(v.Color), size * 0.05);
                var ink = v.Kind == 2 ? Theme.LapAhead : v.Kind == 3 ? Theme.LapBehind : v.Kind == 4 ? Theme.Dim : Theme.Text;
                double x = r.Left + size * 0.18 + gap, pos = Math.Min(size * 1.7, r.Width * 0.2);
                p.Text(v.Pos, new Rect(x, r.Top, pos, r.Height), size, Theme.Dim, 0);
                x += pos + gap;
                double value = Math.Min(size * 5, r.Width * 0.45), right = r.Right - gap * 0.6;
                p.Text("#" + v.Number, new Rect(x, r.Top, Math.Max(1, right - value - gap - x), r.Height), size, ink, 0, v.Kind == 1);
                // a wide table has room for one more column, and an empty middle is hard to follow with your eyes
                if (r.Width > size * 16) p.Text(v.Extra, new Rect(r.Left + r.Width * 0.35, r.Top, r.Width * 0.3, r.Height), size, Theme.Dim, 0.5);
                p.Text(v.Value, new Rect(right - value, r.Top, value, r.Height), size, ink, 1, true);
            }
        }
    }

    sealed class RelativeBlock : CarTable
    {
        const int Around = 3;
        protected override string Title { get { return "Rondom op de baan"; } }

        protected override List<CarRow> Read(RaceSnapshot s) { return From(s, Around); }

        internal static List<CarRow> From(RaceSnapshot s, int around)
        {
            int me = s.Player != null ? s.Relative.IndexOf(s.Player) : -1;
            if (me < 0) return null;
            var rows = new List<CarRow>();
            // the player always on the middle row, also with fewer cars around
            for (int i = me - around; i <= me + around; i++) rows.Add(i >= 0 && i < s.Relative.Count ? Row(s, s.Relative[i]) : Empty);
            return rows;
        }

        static CarRow Row(RaceSnapshot s, CarInfo c)
        {
            string pos = s.IsRace || c.BestLap > 0 ? "P" + c.ClassPos : "";
            int kind = c.IsPlayer ? 1 : c.OnPitRoad ? 4 : c.RelativeLap > 0 ? 2 : c.RelativeLap < 0 ? 3 : 0;
            string value = c.IsPlayer ? "" : (c.OnPitRoad ? "PIT  " : "") + Fmt.Signed(c.RelativeTime, 1);
            return new CarRow(pos, c.Number, c.ClassColor, value, kind, Fmt.Lap(c.LastLap));
        }
    }

    sealed class BestLapsBlock : CarTable
    {
        const int Count = 8;
        protected override string Title { get { return "Snelste ronden in klasse"; } }

        protected override List<CarRow> Read(RaceSnapshot s)
        {
            if (s.PlayerClass == null) return null;
            var cars = s.PlayerClass.Cars.Where(c => c.BestLap > 0).OrderBy(c => c.BestLap).ToList();
            if (cars.Count == 0) return null;
            var top = cars.Take(Count).ToList();
            // you are always in it: outside the fastest ones on the last row
            int me = s.Player != null ? cars.IndexOf(s.Player) : -1;
            if (me >= Count) top[Count - 1] = s.Player;
            var rows = top.Select(c => new CarRow("P" + (cars.IndexOf(c) + 1), c.Number, c.ClassColor, Fmt.Lap(c.BestLap), c.IsPlayer ? 1 : 0)).ToList();
            while (rows.Count < Count) rows.Add(Empty);
            return rows;
        }
    }

    sealed class FlagBlock : Block<FlagBlock.Data>
    {
        public sealed record Data(FlagKind Kind);
        const uint All = uint.MaxValue;
        const double MinSeconds = 2;
        readonly FlagPicker picker = new FlagPicker();

        protected override string Title { get { return "Vlag"; } }
        protected override Data Read(RaceSnapshot s) { return new Data(picker.Pick(s.Flag, All, MinSeconds, s.SessionTime)); }

        static (string Text, Brush Fill, Brush Ink) Look(FlagKind k)
        {
            switch (k)
            {
                case FlagKind.Disqualified: return ("Gediskwalificeerd", Theme.FlagBlack, Theme.Bad);
                case FlagKind.Black: return ("Zwart: straf", Theme.FlagBlack, Theme.Text);
                case FlagKind.Repair: return ("Schade: naar de pit", Theme.FlagBlack, Theme.Warn);
                case FlagKind.FurledBlack: return ("Waarschuwing", Theme.FlagBlack, Theme.Text);
                case FlagKind.Red: return ("Rood", Theme.Bad, Theme.OnBright);
                case FlagKind.YellowWaving: return ("Geel, gezwaaid", Theme.Warn, Theme.OnBright);
                case FlagKind.Yellow: return ("Geel", Theme.Warn, Theme.OnBright);
                case FlagKind.Debris: return ("Troep op de baan", Theme.Warn, Theme.OnBright);
                case FlagKind.Blue: return ("Blauw", Theme.FlagBlue, Theme.Text);
                case FlagKind.Checkered: return ("Finish", Theme.Text, Theme.OnBright);
                case FlagKind.White: return ("Laatste ronde", Theme.Text, Theme.OnBright);
                case FlagKind.Green: return ("Groen", Theme.Good, Theme.OnBright);
                default: return ("Geen vlag", null, Theme.Dim);
            }
        }

        protected override Brush Fill(Data v) { return Look(v.Kind).Fill; }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            var l = Look(v.Kind);
            p.Text(l.Text, a, (l.Fill != null ? 60 : 36) * Unit, l.Ink, l.Fill != null ? 0.5 : 0, l.Fill != null);
        }
    }

    sealed class WeatherBlock : Block<WeatherBlock.Data>
    {
        public sealed record Data(string Track, string Air, string Wet);
        protected override string Title { get { return "Weer"; } }

        protected override Data Read(RaceSnapshot s)
        {
            var w = s.Weather;
            if (w.TrackTemp == null && w.AirTemp == null) return null;
            string wet = Wetness(w.Wetness);
            if (w.Precipitation is float r && r >= 0.005f) wet = "regen " + Fmt.Num(r * 100, 0) + "%" + (wet.Length > 0 ? ", " + wet : "");
            return new Data("Baan " + Temp(w.TrackTemp) + Arrow(w.TrackTempTrend), "Lucht " + Temp(w.AirTemp), wet);
        }

        static string Temp(float? t) { return t is float v ? Fmt.Num(v, 1) + "°" : Fmt.None; }
        static string Arrow(WeatherTrend t) { return !t.Known || t.Change == 0 ? "" : t.Change > 0 ? " ↑" : " ↓"; }

        static string Wetness(TrackWetness w)
        {
            switch (w)
            {
                case TrackWetness.Dry: return "droog";
                case TrackWetness.MostlyDry: return "bijna droog";
                case TrackWetness.VeryLightlyWet: return "heel licht nat";
                case TrackWetness.LightlyWet: return "licht nat";
                case TrackWetness.ModeratelyWet: return "nat";
                case TrackWetness.VeryWet: return "erg nat";
                case TrackWetness.ExtremelyWet: return "extreem nat";
                default: return "";
            }
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            var top = Painter.Part(a, 0, 0.56);
            p.Text(v.Track, new Rect(a.Left, top.Top, a.Width * 0.52, top.Height), 36 * Unit, Theme.Text, 0);
            p.Text(v.Air, new Rect(a.Left + a.Width * 0.54, top.Top, a.Width * 0.46, top.Height), 36 * Unit, Theme.Text, 1);
            p.Text(v.Wet, Painter.Part(a, 0.62, 1), 28 * Unit, Theme.Dim, 0);
        }
    }

    sealed class PitSpeedBlock : Block<PitSpeedBlock.Data>
    {
        /// <summary>State: 0 = fine, 1 = slow down before the line, 2 = too fast, 3 = limiter forgotten.</summary>
        public sealed record Data(int Speed, string Limit, int State);
        public override int Every { get { return 1; } }
        protected override string Title { get { return "Snelheid in de pit"; } }

        protected override Data Read(RaceSnapshot s)
        {
            if (!s.InCar || s.Car == null) return null;
            var a = s.PitAssist;
            return new Data((int)Math.Round(Math.Abs(s.Car.Speed) * 3.6), s.PitSpeedLimit > 0 ? "limiet " + Fmt.Num(s.PitSpeedLimit * 3.6, 0) + " km/u" : "limiet onbekend",
                a.Speeding ? 2 : a.SlowDown ? 1 : a.LimiterForgotten ? 3 : 0);
        }

        protected override Brush Fill(Data v) { return v.State == 2 ? Theme.Bad : v.State == 1 ? Theme.Warn : null; }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            bool bright = v.State == 1 || v.State == 2;
            var ink = bright ? Theme.OnBright : Theme.Text;
            p.Text(v.Speed.ToString(), Painter.Part(a, 0.02, 0.68), 300 * Unit, ink, 0.5, true);
            string line = v.State == 2 ? "Te snel, " + v.Limit : v.State == 1 ? "Remmen, " + v.Limit : v.State == 3 ? "Controleer je limiter" : v.Limit;
            p.Text(line, Painter.Part(a, 0.76, 0.98), 48 * Unit, bright ? ink : v.State == 3 ? Theme.Warn : Theme.Dim, 0.5, v.State != 0);
        }
    }

    sealed class PitBoxBlock : Block<PitBoxBlock.Data>
    {
        public sealed record Data(string Text, bool Good);
        public override int Every { get { return 1; } }
        protected override string Title { get { return "Je pitbox"; } }

        protected override Data Read(RaceSnapshot s)
        {
            var a = s.PitAssist;
            if (!s.InCar || a.Phase == PitPhase.None) return null;
            if (a.InBox) return new Data("In de box", true);
            if (a.Served) return new Data("Stop klaar", true);
            if (a.Metres is not int m) return null;
            return m >= 0 ? new Data("over " + m + " m", false) : new Data(-m + " m voorbij", false);
        }

        protected override void Draw(Painter p, Rect a, Data v) { p.Text(v.Text, a, 100 * Unit, v.Good ? Theme.Good : Theme.Text, 0.5, true); }
    }

    sealed class PitServiceBlock : Block<PitServiceBlock.Data>
    {
        public sealed record Data(string Lane, string Tires, string Fuel);
        const int FuelFlag = 0x10;
        protected override string Title { get { return "Deze stop"; } }

        protected override Data Read(RaceSnapshot s)
        {
            var c = s.Car;
            if (!s.InCar || c == null || s.Player == null) return null;
            return new Data(s.Player.OnPitRoad ? Fmt.Num(s.Player.PitLaneTime, 0) + " s" : Fmt.None, Tires(c.PitServiceFlags),
                (c.PitServiceFlags & FuelFlag) != 0 ? Fmt.Num(c.PitServiceFuel, 1) + " l" : "niet");
        }

        /// <summary>The tires still ticked in iRacing's pit menu; it unticks them one by one as the crew finishes.</summary>
        internal static string Tires(int flags)
        {
            flags &= 0xF;
            if (flags == 0) return "niet";
            if (flags == 0xF) return "alle vier";
            string[] names = { "LV", "RV", "LA", "RA" };
            return string.Join(" ", names.Where((n, i) => (flags & 1 << i) != 0));
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            p.Row("In de pitstraat", v.Lane, Painter.Slice(a, 0, 3), 52 * Unit, Theme.Text);
            p.Row("Banden wisselen", v.Tires, Painter.Slice(a, 1, 3), 52 * Unit, Theme.Text);
            p.Row("Tanken", v.Fuel, Painter.Slice(a, 2, 3), 52 * Unit, Theme.Text);
        }
    }
}
