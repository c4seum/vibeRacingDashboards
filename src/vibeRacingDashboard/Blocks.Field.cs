using System.Windows;
using System.Windows.Media;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboard
{
    // Cars are shown by number, position and class, never by name (see Blocks.cs).

    /// <summary>The line on top of the dashboards for beside you.</summary>
    sealed class SessionBlock : Block<SessionBlock.Data>
    {
        public sealed record Data(string Session, string Left, string Lap, string Pos, string Incidents, string Clock);
        protected override string Title { get { return ""; } }
        public override string Label { get { return "Sessie, tijd, ronde, positie"; } }
        public override int Every { get { return 5; } }

        protected override Data Read(RaceSnapshot s)
        {
            var p = s.Player;
            string lap = p == null ? Fmt.None : Math.Max(0, p.Lap) + (s.TotalLaps > 0 ? " / " + s.TotalLaps : s.IsRace && s.EstTotalLaps > 0 ? " / ±" + (int)Math.Ceiling(s.EstTotalLaps) : "");
            string pos = p == null || !s.IsRace && !(p.BestLap > 0) ? Fmt.None : "P" + p.ClassPos + " van " + (s.PlayerClass != null ? s.PlayerClass.Cars.Count : s.Cars.Count);
            int next = s.NextIncidentPenalty > 0 ? s.NextIncidentPenalty : s.IncidentLimit;
            return new Data(Session(s), s.TimeRemain >= 0 ? Fmt.Clock(s.TimeRemain) : Fmt.None, lap, pos, s.Incidents + "x" + (next > 0 ? " van " + next : ""),
                TimeSpan.FromSeconds(Math.Max(0, s.TimeOfDay) % 86400).ToString(@"hh\:mm"));
        }

        static string Session(RaceSnapshot s)
        {
            if (s.IsRace) return "Race";
            string t = (s.SessionType ?? "").ToLowerInvariant();
            return t.Contains("qual") ? "Kwalificatie" : t.Contains("practice") ? "Training" : t.Contains("warm") ? "Warm-up" : s.SessionName;
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            (string Label, string Value)[] all = { ("Sessie", v.Session), ("Resterend", v.Left), ("Ronde", v.Lap), ("Positie in klasse", v.Pos), ("Incidenten", v.Incidents), ("Tijd op de baan", v.Clock) };
            // without a title the block has room for a label of its own above every value
            a = new Rect(a.Left, a.Top - 26 * Unit, a.Width, a.Height + 26 * Unit);
            for (int i = 0; i < all.Length; i++)
            {
                var c = Painter.Column(a, i, all.Length);
                c = new Rect(c.Left, c.Top, Math.Max(1, c.Width - 14 * Unit), c.Height);
                p.Text(all[i].Label, Painter.Part(c, 0, 0.32), 21 * Unit, Theme.Dim, 0);
                p.Text(all[i].Value, Painter.Part(c, 0.38, 1), 50 * Unit, Theme.Text, 0, true);
            }
        }
    }

    /// <summary>Kind as in <see cref="CarRow"/>, 9 = the heading of a class. Last: 1 = own best, 2 = best of the class.</summary>
    sealed record FieldRow(int Kind, uint Color, string Pos, string Number, string Gained, string Gap, string Interval, string LastLap, int Last, string Best, string Stint, string Stops, string State);

    /// <summary>Every class with its cars. With more cars than rows: the first ones, and the ones around you.</summary>
    sealed class StandingsBlock : Block<List<FieldRow>>
    {
        protected override string Title { get { return "Stand"; } }
        // a big table where something always changes: twice a second is enough to follow
        public override int Every { get { return 10; } }
        protected override bool Same(List<FieldRow> a, List<FieldRow> b) { return a.SequenceEqual(b); }

        const double RowHeight = 38;

        protected override List<FieldRow> Read(RaceSnapshot s)
        {
            if (s.Classes.Count == 0) return null;
            int rows = Math.Clamp((int)((ActualHeight - 90 * Unit) / (RowHeight * Unit)), 4, 70);
            return From(s, rows);
        }

        internal static List<FieldRow> From(RaceSnapshot s, int rows)
        {
            var list = new List<FieldRow>();
            foreach (var (c, cars) in Pick(s.Classes, s.PlayerClass, s.Player, rows))
            {
                string best = Fmt.Lap(c.BestLap);
                list.Add(new FieldRow(9, c.Color, c.Name.Length > 0 ? c.Name : "Klasse", c.Cars.Count + " auto's", "", "", "", "", 0, best, "", "", c.Sof > 0 ? "SOF " + c.Sof : ""));
                foreach (var x in cars) list.Add(Row(s, x, x == c.Cars[0]));
            }
            return list;
        }

        static FieldRow Row(RaceSnapshot s, CarInfo c, bool leader)
        {
            string gap = leader ? "" : c.LapsDown > 0 ? "+" + c.LapsDown + " r" : c.GapToClassLeader is double g ? Fmt.Num(g, 1) : Fmt.None;
            string interval = leader ? "" : c.IntervalLaps > 0 ? "+" + c.IntervalLaps + " r" : c.Interval is double i ? Fmt.Num(i, 1) : Fmt.None;
            string gained = !s.IsRace || c.PositionsGained is not int n || n == 0 ? "" : (n > 0 ? "▲" : "▼") + Math.Abs(n);
            string state = c.Towing && s.IsRace ? "SLEEP" : c.OnPitRoad || c.InPitStall ? "PIT" : c.OutLap ? "UIT" : "";
            return new FieldRow(c.IsPlayer ? 1 : c.OnPitRoad ? 4 : 0, c.ClassColor, s.IsRace || c.BestLap > 0 ? c.ClassPos.ToString() : "", "#" + c.Number, gained, gap, interval,
                Fmt.Lap(c.LastLap), c.LastIsClassBest ? 2 : c.LastIsPersonalBest ? 1 : 0, Fmt.Lap(c.BestLap), c.StintLaps > 0 ? c.StintLaps.ToString() : "", s.IsRace && c.PitCount > 0 ? c.PitCount.ToString() : "", state);
        }

        /// <summary>Divides the rows: a heading per class, at most three cars of the other classes, the rest for your own.</summary>
        internal static List<(ClassStandings Class, List<CarInfo> Cars)> Pick(List<ClassStandings> classes, ClassStandings own, CarInfo me, int rows)
        {
            own ??= classes[0];
            int room = rows - classes.Count;
            if (room < classes.Count) return new List<(ClassStandings, List<CarInfo>)> { (own, Around(own.Cars, me, Math.Max(1, rows - 1))) };
            var count = classes.ToDictionary(c => c, c => 0);
            if (classes.Sum(c => c.Cars.Count) <= room) foreach (var c in classes) count[c] = c.Cars.Count;
            else
            {
                int others = classes.Count - 1, each = others == 0 ? 0 : Math.Clamp(room / 2 / others, 1, 3);
                foreach (var c in classes) if (c != own) { count[c] = Math.Min(each, c.Cars.Count); room -= count[c]; }
                count[own] = Math.Min(room, own.Cars.Count);
                room -= count[own];
                // your own class fits: what is left goes to the others, one car at a time
                for (bool more = true; room > 0 && more;)
                {
                    more = false;
                    foreach (var c in classes) if (room > 0 && count[c] < c.Cars.Count) { count[c]++; room--; more = true; }
                }
            }
            return classes.Select(c => (c, c == own ? Around(c.Cars, me, count[c]) : c.Cars.Take(count[c]).ToList())).ToList();
        }

        /// <summary>The first cars and the ones around you, n together.</summary>
        internal static List<CarInfo> Around(List<CarInfo> cars, CarInfo me, int n)
        {
            if (cars.Count <= n) return cars.ToList();
            int i = me != null ? cars.IndexOf(me) : -1, top = n >= 8 ? 3 : n >= 4 ? 1 : 0, window = n - top;
            if (i < top + window / 2) return cars.Take(n).ToList();
            int from = Math.Min(i - window / 2, cars.Count - window);
            return cars.Take(top).Concat(cars.Skip(from).Take(window)).ToList();
        }

        /// <summary>Width in text sizes. The highest Drop goes first when it gets narrow.</summary>
        static readonly (string Title, double Width, int Drop, double Align, Func<FieldRow, string> Text)[] Columns =
        {
            ("", 1.7, 0, 1, r => r.Pos),
            ("Auto", 3.0, 0, 0, r => r.Number),
            ("+/-", 2.2, 5, 0, r => r.Gained),
            ("Leider", 3.6, 3, 1, r => r.Gap),
            ("Interval", 3.6, 0, 1, r => r.Interval),
            ("Laatste", 5.0, 0, 1, r => r.LastLap),
            ("Beste", 5.0, 1, 1, r => r.Best),
            ("Stint", 2.6, 6, 1, r => r.Stint),
            ("Stops", 2.6, 4, 1, r => r.Stops),
            ("", 3.2, 2, 0.5, r => r.State),
        };

        protected override void Draw(Painter p, Rect a, List<FieldRow> rows)
        {
            double size = 25 * Unit, head = 24 * Unit, bar = 6 * Unit, gap = 0.7;
            var cols = Columns.ToList();
            while (cols.Sum(c => c.Width + gap) * size > a.Width - bar && cols.Any(c => c.Drop > 0)) cols.Remove(cols.MaxBy(c => c.Drop));
            double stretch = (a.Width - bar) / cols.Sum(c => c.Width + gap), h = Math.Min(RowHeight * Unit * 1.25, (a.Height - head) / rows.Count);
            var place = new List<(double Left, double Width)>();
            double x = a.Left + bar;
            foreach (var c in cols) { place.Add((x, c.Width * stretch)); x += (c.Width + gap) * stretch; }
            for (int i = 0; i < cols.Count; i++) p.Text(cols[i].Title, new Rect(place[i].Left, a.Top, place[i].Width, head), 18 * Unit, Theme.Dim, cols[i].Align);
            for (int n = 0; n < rows.Count; n++)
            {
                var r = rows[n];
                var line = new Rect(a.Left, a.Top + head + n * h, a.Width, h);
                if (r.Kind == 9)
                {
                    var low = new Rect(line.Left, line.Top + h * 0.12, line.Width, h * 0.84);
                    p.Box(new Rect(low.Left, low.Bottom - 2 * Unit, low.Width, 2 * Unit), Theme.Rgb(r.Color));
                    double w = p.Text(r.Pos, new Rect(low.Left, low.Top, low.Width * 0.3, low.Height), size, Theme.Text, 0, true);
                    p.Text(r.Number + (r.State.Length > 0 ? "  ·  " + r.State : ""), new Rect(low.Left + w + size * 0.7, low.Top, low.Width * 0.5, low.Height), size * 0.8, Theme.Dim, 0);
                    continue;
                }
                if (r.Kind == 1) p.Box(new Rect(line.Left, line.Top + h * 0.05, line.Width, h * 0.9), Theme.Own, 5 * Unit);
                p.Box(new Rect(line.Left, line.Top + h * 0.16, bar * 0.6, h * 0.68), Theme.Rgb(r.Color));
                for (int i = 0; i < cols.Count; i++)
                {
                    var ink = r.Kind == 4 ? Theme.Dim : Theme.Text;
                    if (cols[i].Title == "Laatste" && r.Last > 0) ink = r.Last == 2 ? Theme.Best : Theme.Good;
                    if (cols[i].Title == "+/-") ink = r.Gained.StartsWith('▲') ? Theme.Good : Theme.Bad;
                    if (i == cols.Count - 1 && r.State.Length > 0) ink = Theme.Warn;
                    p.Text(cols[i].Text(r), new Rect(place[i].Left, line.Top, place[i].Width, h), size, ink, cols[i].Align, i < 2 || r.Kind == 1);
                }
            }
        }
    }

    /// <summary>The track with every car on it, from the shape the engine measured in an own lap.</summary>
    sealed class TrackMapBlock : Block<TrackMapBlock.Data>
    {
        public sealed record Dot(int At, uint Color, string Text, int Kind);
        public sealed class Data { public TrackShape Shape; public List<Dot> Dots; public string Leader; }
        protected override string Title { get { return "Baan"; } }
        protected override bool Same(Data a, Data b) { return a.Shape == b.Shape && a.Dots.SequenceEqual(b.Dots); }

        const int Steps = 3000;   // a car draws again after about 2 metres

        protected override Data Read(RaceSnapshot s)
        {
            var d = new Data { Shape = s.TrackMap.Shape, Dots = new List<Dot>() };
            foreach (var c in s.Cars)
                if (c.InWorld && !(c.InPitStall && !c.IsPlayer))
                    d.Dots.Add(new Dot((int)(c.LapDistPct * Steps), c.ClassColor, c.ClassPos > 0 ? c.ClassPos.ToString() : "", c.IsPlayer ? 2 : c.OnPitRoad ? 0 : 1));
            // you on top, cars in the pit lane below everybody
            d.Dots.Sort((x, y) => x.Kind != y.Kind ? x.Kind - y.Kind : x.At - y.At);
            return d;
        }

        TrackShape drawn;
        Rect drawnIn;
        StreamGeometry path;
        Func<double, Point> place;

        void Shape(TrackShape t, Rect a, double margin)
        {
            if (t == drawn && a == drawnIn) return;
            drawn = t; drawnIn = a;
            // a quarter turn when the track then fills the block better
            double w = t.X.Max() - t.X.Min(), h = t.Y.Max() - t.Y.Min();
            var room = new Size(Math.Max(1, a.Width - 2 * margin), Math.Max(1, a.Height - 2 * margin));
            double flat = Math.Min(room.Width / w, room.Height / h), turned = Math.Min(room.Width / h, room.Height / w);
            bool turn = turned > flat * 1.05;
            double k = turn ? turned : flat, cx = (t.X.Max() + t.X.Min()) / 2, cy = (t.Y.Max() + t.Y.Min()) / 2;
            var mid = new Point(a.Left + a.Width / 2, a.Top + a.Height / 2);
            place = pct =>
            {
                var (px, py) = t.At(pct);
                double dx = (px - cx) * k, dy = (py - cy) * k;
                return turn ? new Point(mid.X + dy, mid.Y + dx) : new Point(mid.X + dx, mid.Y - dy);
            };
            path = new StreamGeometry();
            using (var g = path.Open())
            {
                const int Points = 360;
                g.BeginFigure(place(0), false, true);
                for (int i = 1; i < Points; i++) g.LineTo(place((double)i / Points), true, true);
            }
            path.Freeze();
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            if (v.Shape == null) { p.Text("De kaart komt na je eerste hele ronde", a, 26 * Unit, Theme.Dim, 0.5); return; }
            double r = 13 * Unit;
            Shape(v.Shape, a, r * 1.6);
            p.Path(path, Theme.Line, 11 * Unit);
            p.Path(path, Theme.Asphalt, 7 * Unit);
            var start = place(0);
            p.Box(new Rect(start.X - 3 * Unit, start.Y - 9 * Unit, 6 * Unit, 18 * Unit), Theme.Text);
            foreach (var d in v.Dots)
            {
                var at = place((double)d.At / Steps);
                double size = d.Kind == 2 ? r * 1.3 : d.Kind == 0 ? r * 0.55 : r;
                if (d.Kind == 2) p.Dot(at, size + 4 * Unit, Theme.Text);
                p.Dot(at, size, Theme.Rgb(d.Color));
                if (d.Kind > 0) p.Text(d.Text, new Rect(at.X - size * 0.8, at.Y - size, size * 1.6, size * 2), size * 1.15, Theme.OnColor(d.Color), 0.5, true);
            }
        }
    }

    /// <summary>The fight with the car ahead and behind.</summary>
    sealed class DuelBlock : Block<DuelBlock.Data>
    {
        public sealed record Side(string Car, string Gap, string Trend, int Good, string Catch);
        public sealed record Data(Side Ahead, Side Behind);
        protected override string Title { get { return "Duel in je klasse"; } }
        public override int Every { get { return 5; } }

        protected override Data Read(RaceSnapshot s)
        {
            if (s.Player == null) return null;
            var a = From(s, s.Duel.Ahead); var b = From(s, s.Duel.Behind);
            return a == null && b == null ? null : new Data(a, b);
        }

        internal static Side From(RaceSnapshot s, DuelCar d)
        {
            var c = d.CarIdx >= 0 ? s.Cars.FirstOrDefault(x => x.CarIdx == d.CarIdx) : null;
            if (c == null) return null;
            string gap = d.LapsApart > 0 ? Fmt.Laps(d.LapsApart) : d.Gap is double g ? Fmt.Num(Math.Abs(g), 1) + " s" : Fmt.None;
            double? gain = d.Gain5 ?? d.Gain3;
            double won = gain is double x ? Math.Round(x, 1) : 0;
            string trend = gain == null ? "nog geen vergelijking" : won == 0 ? "even snel" : (won > 0 ? "gewonnen " : "verloren ") + Fmt.Num(Math.Abs(won), 1) + " s in " + (d.Gain5 != null ? 5 : 3) + " ronden";
            string reach = d.Catch switch
            {
                DuelCatch.Lap => (d.Ahead ? "je haalt hem in ronde " : "haalt je in ronde ") + d.CatchLap,
                DuelCatch.Now => "vlakbij",
                DuelCatch.TooLate => d.Ahead ? "niet te halen voor de finish" : "haalt je niet voor de finish",
                _ => "",
            };
            return new Side("P" + c.ClassPos + "  #" + c.Number, gap, trend, Math.Sign(won), reach);
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            Half(p, Painter.Part(a, 0, 0.48), "Voor je", v.Ahead);
            p.Box(new Rect(a.Left, a.Top + a.Height * 0.5, a.Width, Math.Max(1, Unit)), Theme.Line);
            Half(p, Painter.Part(a, 0.52, 1), "Achter je", v.Behind);
        }

        void Half(Painter p, Rect a, string label, Side s)
        {
            if (s == null) { p.Text(label + ": niemand", a, 28 * Unit, Theme.Dim, 0); return; }
            var top = Painter.Part(a, 0, 0.5);
            p.Text(s.Car, new Rect(top.Left, top.Top, top.Width * 0.5, top.Height), 36 * Unit, Theme.Text, 0, true);
            p.Text(s.Gap, new Rect(top.Left + top.Width * 0.52, top.Top, top.Width * 0.48, top.Height), 50 * Unit, Theme.Text, 1, true);
            p.Text(s.Trend, Painter.Part(a, 0.52, 0.76), 25 * Unit, s.Good > 0 ? Theme.Good : s.Good < 0 ? Theme.Bad : Theme.Dim, 0);
            p.Text(s.Catch, Painter.Part(a, 0.77, 1), 23 * Unit, Theme.Dim, 0);
        }
    }

    /// <summary>A faster class coming up from behind.</summary>
    sealed class TrafficBlock : Block<TrafficBlock.Data>
    {
        public sealed record Data(string Text, string More, uint Color, bool Near);
        const double WarnAt = 8;
        protected override string Title { get { return "Sneller verkeer achter je"; } }

        protected override Data Read(RaceSnapshot s)
        {
            if (!s.InCar) return null;
            var c = s.FasterClass.Warning(WarnAt, true, out int more);
            if (c == null) return new Data("Vrij", "", 0, false);
            return new Data((c.OwnClass ? "Koploper" : c.ClassName) + (c.Passing ? " naast je" : "  " + Fmt.Num(c.Gap, 1) + " s"), more > 0 ? "en nog " + more : "", c.ClassColor, true);
        }

        protected override void Draw(Painter p, Rect a, Data v)
        {
            if (!v.Near) { p.Text(v.Text, a, 36 * Unit, Theme.Dim, 0); return; }
            p.Box(new Rect(a.Left, a.Top, 10 * Unit, a.Height), Theme.Rgb(v.Color));
            p.Text(v.Text, new Rect(a.Left + 26 * Unit, a.Top, a.Width * 0.68, a.Height), 60 * Unit, Theme.Text, 0, true);
            p.Text(v.More, new Rect(a.Left + a.Width * 0.75, a.Top, a.Width * 0.25, a.Height), 28 * Unit, Theme.Dim, 1);
        }
    }
}
