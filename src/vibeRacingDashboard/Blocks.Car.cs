using System.Windows;
using System.Windows.Media;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboard
{
    /// <summary>Throttle and brake of the last seconds.</summary>
    sealed class InputsBlock : Block<InputsBlock.Data>
    {
        /// <summary>Always the same array with the newest samples: only the time says whether it changed.</summary>
        public sealed class Data { public InputSample[] Samples; public int Count; public double Time; }
        const double Seconds = 10;
        const int MaxPoints = 200;
        protected override string Title { get { return "Gas en rem"; } }
        protected override bool Same(Data a, Data b) { return a.Time == b.Time; }
        InputSample[] buffer;

        protected override Data Read(RaceSnapshot s)
        {
            int n = s.InCar ? s.Inputs.Read(ref buffer, Seconds) : 0;
            return n < 2 ? null : new Data { Samples = buffer, Count = n, Time = buffer[n - 1].Time };
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            for (int i = 0; i <= 2; i++) p.Box(new Rect(a.Left, a.Top + (a.Height - Unit) * i / 2, a.Width, Math.Max(0.5, Unit)), Theme.Line);
            p.Path(Line(a, v, s => s.Throttle), Theme.Good, 3 * Unit);
            p.Path(Line(a, v, s => s.Brake), Theme.Bad, 3 * Unit);
        }

        static Geometry Line(Rect a, Data v, Func<InputSample, float> value)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                int step = Math.Max(1, v.Count / MaxPoints);
                Point At(int i) { var s = v.Samples[i]; return new Point(Math.Max(a.Left, a.Right - (v.Time - s.Time) / Seconds * a.Width), a.Bottom - Math.Clamp(value(s), 0, 1) * a.Height); }
                c.BeginFigure(At(0), false, false);
                // counted back from the newest, so the points stay on the same samples while the line moves
                for (int i = (v.Count - 1) % step; i < v.Count; i += step) c.LineTo(At(i), true, true);
            }
            g.Freeze();
            return g;
        }
    }

    sealed class TiresBlock : Block<TiresBlock.Data>
    {
        public sealed record Tire(int? Wear, int? Temp, int Laps, bool Old);
        public sealed record Data(Tire LF, Tire RF, Tire LR, Tire RR, int Lap);
        protected override string Title { get { return "Banden"; } }
        public override int Every { get { return 10; } }

        protected override Data Read(RaceSnapshot s)
        {
            if (!s.InCar) return null;
            var t = s.Tires.Tires.Select(x => new Tire(x.Wear != null ? (int)Math.Round(x.Wear.Min() * 100) : null, x.Temp != null ? (int)Math.Round(x.Temp.Average()) : null, x.Laps, x.Previous)).ToArray();
            return new Data(t[0], t[1], t[2], t[3], s.Tires.MeasuredLap);
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            var cars = Painter.Part(a, 0, 0.82);
            int i = 0;
            foreach (var t in new[] { v.LF, v.RF, v.LR, v.RR })
            {
                var half = Painter.Column(Painter.Slice(cars, i / 2, 2), i % 2, 2);
                var r = new Rect(half.Left + (i % 2 == 1 ? 8 * Unit : 0), half.Top, Math.Max(1, half.Width - 8 * Unit), half.Height * 0.9);
                var ink = t.Old ? Theme.Dim : Theme.Text;
                p.Text(t.Wear != null ? t.Wear + "%" : Fmt.None, new Rect(r.Left, r.Top, r.Width * 0.5, r.Height), 44 * Unit, ink, 0, true);
                p.Text(t.Temp != null ? t.Temp + "°" : "", new Rect(r.Left + r.Width * 0.5, r.Top, r.Width * 0.5, r.Height * 0.52), 26 * Unit, ink, 1);
                p.Text(t.Laps >= 0 ? Fmt.Laps(t.Laps) : "", new Rect(r.Left + r.Width * 0.5, r.Top + r.Height * 0.52, r.Width * 0.5, r.Height * 0.48), 21 * Unit, Theme.Dim, 1);
                i++;
            }
            // iRacing only measures them in the pits; say how old the numbers are
            string when = v.Lap < 0 ? "iRacing meet banden pas in de pit" : "gemeten in ronde " + v.Lap + (new[] { v.LF, v.RF, v.LR, v.RR }.Any(t => t.Old) ? ", van de vorige set" : "");
            p.Text(when, Painter.Part(a, 0.85, 1), 20 * Unit, Theme.Dim, 0);
        }
    }

    sealed class SectorsBlock : Block<List<SectorsBlock.Line>>
    {
        public sealed record Line(string Name, string Time, string Diff, int Sign, bool Old, bool Best);
        protected override string Title { get { return "Sectoren, met verschil met je beste ronde"; } }
        public override string Label { get { return "Sectoren"; } }
        protected override bool Same(List<Line> a, List<Line> b) { return a.SequenceEqual(b); }

        protected override List<Line> Read(RaceSnapshot s)
        {
            if (s.Sectors.Sectors.Length == 0) return null;
            var list = s.Sectors.Sectors.Select((x, i) => From("S" + (i + 1), x)).ToList();
            list.Add(From("Ronde", s.Sectors.Lap));
            return list;
        }

        internal static Line From(string name, SectorTime t)
        {
            if (t.State == SectorState.Empty) return new Line(name, Fmt.None, "", 0, false, false);
            bool running = t.State == SectorState.Running;
            // tenths while it runs: thousandths nobody can read would draw all the time
            string time = running ? Fmt.Num(Math.Floor(t.Seconds * 10) / 10, 1) : Fmt.Lap(t.Seconds);
            return new Line(name, time, t.VsBestLap is double d ? Fmt.Signed(d, running ? 2 : 3) : "", t.VsBestLap is double x ? Math.Sign(Math.Round(x, 3)) : 0, t.State == SectorState.Previous, t.IsBest);
        }

        protected override void Draw(Painter p, Rect a, List<Line> v)
        {
            // many sectors (Le Mans, Nordschleife) go in two columns
            int cols = a.Height / v.Count < 30 * Unit ? 2 : 1, rows = (v.Count + cols - 1) / cols;
            for (int i = 0; i < v.Count; i++)
            {
                var c = Painter.Column(a, i / rows, cols);
                var r = Painter.Slice(new Rect(c.Left, c.Top, Math.Max(1, c.Width - (cols > 1 ? 14 * Unit : 0)), c.Height), i % rows, rows);
                double size = Math.Min(34 * Unit, r.Height * 0.85);
                var ink = v[i].Old ? Theme.Dim : v[i].Best ? Theme.Best : Theme.Text;
                p.Text(v[i].Name, new Rect(r.Left, r.Top, r.Width * 0.24, r.Height), size * 0.8, Theme.Dim, 0);
                p.Text(v[i].Time, new Rect(r.Left + r.Width * 0.24, r.Top, r.Width * 0.4, r.Height), size, ink, 1, true);
                p.Text(v[i].Diff, new Rect(r.Left + r.Width * 0.67, r.Top, r.Width * 0.33, r.Height), size, v[i].Old ? Theme.Dim : v[i].Sign < 0 ? Theme.Good : v[i].Sign > 0 ? Theme.Bad : Theme.Text, 1);
            }
        }
    }

    sealed class CarSettingsBlock : Block<List<CarSettingsBlock.Item>>
    {
        public sealed record Item(string Name, string Value, int Changed);
        const double ShowChange = 4;
        protected override string Title { get { return "Instellingen van de auto"; } }
        protected override bool Same(List<Item> a, List<Item> b) { return a.SequenceEqual(b); }

        static readonly (CarSetting Setting, string Name, int Decimals)[] All =
        {
            (CarSetting.BrakeBias, "Rembalans", 1), (CarSetting.TractionControl, "TC", 0), (CarSetting.TractionControl2, "TC 2", 0), (CarSetting.Abs, "ABS", 0), (CarSetting.EngineMap, "Motor", 0),
            (CarSetting.FuelMixture, "Mengsel", 0), (CarSetting.ThrottleShape, "Gaspedaal", 0), (CarSetting.AntiRollFront, "Stabi voor", 0), (CarSetting.AntiRollRear, "Stabi achter", 0),
        };

        protected override List<Item> Read(RaceSnapshot s)
        {
            if (!s.InCar) return null;
            var list = new List<Item>();
            foreach (var (c, name, decimals) in All)
                if (s.CarSettings.Value(c) is float v)
                    list.Add(new Item(name, Fmt.Num(v, decimals), s.CarSettings.Step(c) != 0 && s.SessionTime - s.CarSettings.ChangedAt(c) is >= 0 and < ShowChange ? s.CarSettings.Step(c) : 0));
            return list.Count > 0 ? list : null;
        }

        protected override void Draw(Painter p, Rect a, List<Item> v)
        {
            int cols = Math.Max(1, Math.Min(v.Count, (int)(a.Width / (125 * Unit)))), rows = (v.Count + cols - 1) / cols;
            for (int i = 0; i < v.Count; i++)
            {
                var c = Painter.Column(Painter.Slice(a, i / cols, rows), i % cols, cols);
                double high = Math.Min(c.Height * 0.94, 110 * Unit);   // name and value stay together in a high block
                c = new Rect(c.Left, c.Top, Math.Max(1, c.Width - 12 * Unit), high);
                p.Text(v[i].Name, Painter.Part(c, 0, 0.36), 19 * Unit, Theme.Dim, 0);
                p.Text(v[i].Value + (v[i].Changed > 0 ? " ▲" : v[i].Changed < 0 ? " ▼" : ""), Painter.Part(c, 0.4, 1), 42 * Unit, v[i].Changed != 0 ? Theme.Warn : Theme.Text, 0, true);
            }
        }
    }

    /// <summary>What every lap used, against what you may use to reach the end without another stop.</summary>
    sealed class FuelLapsBlock : Block<FuelLapsBlock.Data>
    {
        public sealed class Data
        {
            public int[] Laps; public int Target; public string Text; public bool Short;
            public override bool Equals(object o) { return o is Data d && d.Target == Target && d.Text == Text && d.Short == Short && d.Laps.SequenceEqual(Laps); }
            public override int GetHashCode() { return HashCode.Combine(Target, Text, Laps.Length); }
        }
        const int Shown = 12;
        protected override string Title { get { return "Verbruik per ronde"; } }
        public override int Every { get { return 10; } }

        protected override Data Read(RaceSnapshot s) { return s.InCar ? From(s.Fuel) : null; }

        /// <summary>In hundredths of a litre, so a changing tank only draws when you can see it.</summary>
        internal static Data From(FuelInfo f)
        {
            var laps = f.Laps.Skip(Math.Max(0, f.Laps.Length - Shown)).Select(x => (int)Math.Round(x * 100)).ToArray();
            if (laps.Length == 0) return null;
            var line = f.AtLine ?? f;   // once a lap instead of all the time
            if (line.LapsToGo <= 0) return new Data { Laps = laps, Text = "raceafstand nog niet bekend" };
            double may = line.Level / line.LapsToGo;
            bool reach = may >= f.AvgPerLap;
            double save = f.AvgPerLap - may;
            string text = reach ? "genoeg zonder stop" : save / f.AvgPerLap <= 0.1 ? Fmt.Up(save, 2) + " l per ronde sparen voor geen stop" : line.StopsNeeded(f.AvgPerLap, 0) + "x tanken nodig";
            return new Data { Laps = laps, Target = (int)Math.Floor(may * 100), Text = text, Short = !reach };
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            var bars = Painter.Part(a, 0, 0.78);
            // room for the line only when it is near: far away it would make every bar tiny
            double max = v.Laps.Max() * 1.1;
            bool line = v.Target > 0 && v.Target <= max * 1.25;
            if (line) max = Math.Max(max, v.Target * 1.05);
            double w = bars.Width / Shown;
            for (int i = 0; i < v.Laps.Length; i++)
            {
                double h = bars.Height * v.Laps[i] / max;
                var r = new Rect(bars.Left + i * w, bars.Bottom - h, w * 0.86, h);
                p.Box(r, line && v.Laps[i] > v.Target ? Theme.Warn : Theme.Bar, 4 * Unit);
                p.Text(Fmt.Num(v.Laps[i] / 100.0, 2), new Rect(r.Left + 2 * Unit, r.Bottom - 34 * Unit, Math.Max(1, r.Width - 4 * Unit), 30 * Unit), 20 * Unit, Theme.OnBright, 0.5, true);
            }
            if (line)
            {
                double y = bars.Bottom - bars.Height * v.Target / max;
                p.Box(new Rect(bars.Left, y - 1.5 * Unit, bars.Width, 3 * Unit), Theme.Text);
                p.Text("doel " + Fmt.Num(v.Target / 100.0, 2), new Rect(bars.Left, y - 30 * Unit, bars.Width, 26 * Unit), 20 * Unit, Theme.Text, 1);
            }
            p.Text(v.Text, Painter.Part(a, 0.83, 1), 28 * Unit, v.Short ? Theme.Warn : Theme.Dim, 0);
        }
    }

    /// <summary>Where you come back on the track when you stop now.</summary>
    sealed class RejoinBlock : Block<RejoinBlock.Data>
    {
        public sealed record Data(string Pos, string Loss, string Ahead, uint AheadColor, string Behind, uint BehindColor, string Note);
        protected override string Title { get { return "Als je nu stopt"; } }
        public override int Every { get { return 10; } }

        // the same starting points as the overlay's widget; the pit lane itself is measured as soon as someone drove through it
        static readonly PitPlan Plan = new PitPlan { LaneLoss = 25, UseMeasured = true, Refuel = true, FillRate = 2.5, Tires = true, TireTime = 20, Together = true };

        protected override Data Read(RaceSnapshot s)
        {
            var f = s.PitRejoin.Forecast(Plan);
            if (!f.Valid) return new Data(Fmt.None, Why(f.Missing), "", 0, "", 0, "");
            string Car(RejoinCar c) { return c == null ? "niemand" : "#" + c.Number + "  " + Fmt.Num(Math.Abs(c.Gap), 0) + " s"; }
            return new Data(f.Position > 0 ? "P" + f.Position : Fmt.None, "verlies " + Fmt.Num(f.Loss, 0) + " s", Car(f.Ahead), f.Ahead?.ClassColor ?? 0, Car(f.Behind), f.Behind?.ClassColor ?? 0,
                f.Source == LossSource.Setting ? "pitverlies geschat, nog niet gemeten" : "pitverlies gemeten");
        }

        static string Why(NoForecast n)
        {
            return n switch
            {
                NoForecast.NotRacing => "alleen tijdens het rijden",
                NoForecast.Caution => "niet te voorspellen bij geel",
                NoForecast.NoFuelUse => "eerst een ronde verbruik meten",
                NoForecast.NoPitLane => "pitstraat nog niet bekend",
                _ => "nog geen gegevens",
            };
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            var top = Painter.Part(a, 0, 0.42);
            double w = p.Text(v.Pos, new Rect(a.Left, top.Top, a.Width * 0.45, top.Height), 110 * Unit, Theme.Text, 0, true);
            p.Text(v.Loss, new Rect(a.Left + w + 16 * Unit, top.Top, Math.Max(1, a.Width - w - 16 * Unit), top.Height), 34 * Unit, Theme.Dim, 1);
            if (v.Ahead.Length == 0) return;
            Car(p, Painter.Part(a, 0.46, 0.64), "Voor je", v.Ahead, v.AheadColor);
            Car(p, Painter.Part(a, 0.66, 0.84), "Achter je", v.Behind, v.BehindColor);
            p.Text(v.Note, Painter.Part(a, 0.87, 1), 20 * Unit, Theme.Dim, 0);
        }

        void Car(Painter p, Rect r, string label, string car, uint color)
        {
            if (color != 0) p.Box(new Rect(r.Left, r.Top + r.Height * 0.15, 6 * Unit, r.Height * 0.7), Theme.Rgb(color));
            p.Row(label, car, new Rect(r.Left + 16 * Unit, r.Top, Math.Max(1, r.Width - 16 * Unit), r.Height), 40 * Unit, Theme.Text);
        }
    }
}
