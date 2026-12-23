using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.App.Widgets;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;
using Num = vibeRacingOverlays.App.Rendering.Fmt;

namespace vibeRacingDashboards
{
    // What the overlays have no widget for, made of the same parts, so it looks the same.
    // Cars are shown by number, class and brand. Never by name or customer id: iRacing wants consent for that
    // (the plan of vibeRacingHub, chapter 7).

    sealed class OwnSettings : WidgetSettings
    {
        public OwnSettings(ShowWhen show) { Style = WidgetStyle.Klasse; Show = show; }
        public override string TypeName { get { return "Dashboard"; } }
        public override bool HasClassic { get { return false; } }
    }

    /// <summary>A widget from a function that says what is in it.</summary>
    sealed class OwnWidget : Widget
    {
        readonly Func<PanelContext, Stack> plan;
        readonly Func<RaceSnapshot, bool> any;

        /// <param name="any">There is something to show; null = always.</param>
        public OwnWidget(ShowWhen show, Func<PanelContext, Stack> plan, Func<RaceSnapshot, bool> any = null) : base(new OwnSettings(show)) { this.plan = plan; this.any = any; }

        public override bool ShouldShow(RaceSnapshot s) { return base.ShouldShow(s) && (any == null || any(s)); }
        protected override IReadOnlyList<Stack> Plans(PanelContext ctx) { return new[] { plan(ctx) }; }
    }

    static class Parts
    {
        // ---------------------------------------------------------------- tables

        /// <summary>A column of our own next to those of the overlays: what it says about a row, and in which colour (0 = the normal one).</summary>
        sealed class Col
        {
            public Column Column; public Func<object, (string Text, uint Color)> Read;
        }

        static Col Make(string key, string title, string sample, Func<object, (string, uint)> read, Align align = Align.Right)
        {
            return new Col { Read = read, Column = new Column { Key = key, Title = title, Align = align, Width = m => Metrics.EmOf(sample) * m.T + 1 } };
        }

        static void Cell(Col c, Pen p, object item, float x, float y, float w, float h, bool me)
        {
            var (text, color) = c.Read(item);
            p.Text(x, y, w, h, text, color != 0 ? color : p.S.ValueOf(me), c.Column.Align);
        }

        /// <summary>A table of cars: columns of the overlays ("key" or "key:format"), and our own.</summary>
        static Table Cars(PanelContext ctx, params object[] columns)
        {
            var cells = new CarCells(ctx.Snap, ctx.Memory);
            var defs = StandingsDefs.Columns(ctx.Snap.IsRace ? SessionKind.Race : SessionKind.PracticeQualify);
            var own = new Dictionary<Column, Col>();
            var t = new Table();
            foreach (var c in columns)
            {
                if (c is Col mine) { own[mine.Column] = mine; t.Columns.Add(mine.Column); continue; }
                string key = ((string)c).Split(':')[0], format = ((string)c).Contains(':') ? ((string)c).Split(':')[1] : null;
                var def = defs.First(d => d.Key == key);
                t.Columns.Add(cells.Make(new ColumnConfig { Key = key, Enabled = true, Format = format ?? def.DefaultFormat }, def));
            }
            t.Cell = (p, c, item, x, y, w, h, me) => { if (own.TryGetValue(c, out var o)) Cell(o, p, item, x, y, w, h, me); else cells.Draw(p, c, item, x, y, w, h, me); };
            return t;
        }

        static Table Rows(params Col[] columns)
        {
            var own = columns.ToDictionary(c => c.Column);
            var t = new Table { Cell = (p, c, item, x, y, w, h, me) => Cell(own[c], p, item, x, y, w, h, me) };
            t.Columns.AddRange(columns.Select(c => c.Column));
            return t;
        }

        /// <summary>The titles and the rows; places without an item count for the size only.</summary>
        static Stack Fill<T>(Table t, IReadOnlyList<T> items, int rows, Func<T, bool> me) where T : class
        {
            var s = new Stack().Add(new TitlesBlock(t));
            for (int i = 0; i < Math.Max(rows, 1); i++)
            {
                var item = i < items.Count ? items[i] : null;
                s.Add(new RowBlock(t, item, i, i == items.Count - 1, item != null && me(item)) { Absent = item == null });
            }
            return s;
        }

        /// <summary>The first three, and the cars around you; always as many as fit.</summary>
        internal static List<CarInfo> Around(IReadOnlyList<CarInfo> cars, CarInfo me, int rows)
        {
            if (cars.Count <= rows) return cars.ToList();
            int at = me != null ? cars.ToList().IndexOf(me) : -1;
            int top = at < 0 ? rows : Math.Min(3, rows / 2), rest = rows - top;
            int from = Math.Clamp(at - rest / 2, top, cars.Count - rest);
            return cars.Take(top).Concat(cars.Skip(from).Take(rest)).ToList();
        }

        static (string, uint) Lap(double seconds, uint color = 0) { return (seconds > 0 ? Num.Lap(seconds, 3) : "", color); }

        /// <summary>Seconds: longer in the pit lane isn't a stop any more.</summary>
        const double Parked = 300;

        /// <summary>Your class: who is quick over a stint, and who stopped when.</summary>
        public static OwnWidget Pace(Func<int> rows)
        {
            return new OwnWidget(ShowWhen.Always, ctx =>
            {
                var s = ctx.Snap;
                var st = ctx.Style;
                double mine = s.Player != null ? s.Player.PaceLap : 0;
                var t = Cars(ctx, "pos", "num", "brand", "gap:1", "last:3",
                    Make("pace", "Pace", "8:88.88", o => ((CarInfo)o).PaceLap > 0 ? (Num.Lap(((CarInfo)o).PaceLap, 2), 0u) : ("", 0u)),
                    Make("diff", "To you", "+8.88", o =>
                    {
                        var c = (CarInfo)o;
                        if (c.IsPlayer || !(mine > 0) || !(c.PaceLap > 0) || Math.Abs(c.PaceLap - mine) > 20) return ("", 0);
                        double d = c.PaceLap - mine;
                        return (Num.Signed(d, 2), d > 0.005 ? st.Good : d < -0.005 ? st.Bad : 0);
                    }),
                    "stint",
                    Make("stops", "Stops", "88", o => (((CarInfo)o).PitCount.ToString(), 0)),
                    Make("lane", "Lane", "188 s", o => (((CarInfo)o).PitLaneTime is > 0 and < Parked ? Num.Num(((CarInfo)o).PitLaneTime, "0") + " s" : "", 0)),
                    "pit");
                return Fill(t, Around(s.PlayerClass.Cars, s.Player, rows()), rows(), c => c.IsPlayer);
            }, s => s.PlayerClass != null && s.PlayerClass.Cars.Count > 0);
        }

        /// <summary>The best laps of your class.</summary>
        public static OwnWidget Fastest(Func<int> rows)
        {
            static List<CarInfo> With(RaceSnapshot s) { return s.PlayerClass == null ? new List<CarInfo>() : s.PlayerClass.Cars.Where(c => c.BestLap > 0).OrderBy(c => c.BestLap).ToList(); }
            return new OwnWidget(ShowWhen.Always, ctx =>
            {
                var all = With(ctx.Snap);
                float first = all[0].BestLap;
                var show = all.Take(rows()).ToList();
                int me = ctx.Snap.Player != null ? all.IndexOf(ctx.Snap.Player) : -1;
                if (me >= rows()) show[^1] = ctx.Snap.Player;   // you are always in it
                var st = ctx.Style;
                var t = Cars(ctx, Make("rank", "", "88", o => ((all.IndexOf((CarInfo)o) + 1).ToString(), st.Label)), "num", "brand",
                    Make("best", "Best", "8:88.888", o => Lap(((CarInfo)o).BestLap, ((CarInfo)o).BestLap == first ? st.Best : 0)),
                    Make("diff", "Gap", "+8.888", o => (((CarInfo)o).BestLap == first ? "" : "+" + Num.Num(((CarInfo)o).BestLap - first, "0.000"), st.Label)));
                return Fill(t, show, rows(), c => c.IsPlayer);
            }, s => With(s).Count > 0);
        }

        /// <summary>One line per class.</summary>
        public static OwnWidget Classes()
        {
            return new OwnWidget(ShowWhen.Always, ctx =>
            {
                var s = ctx.Snap;
                CarInfo First(object o) { return ((ClassStandings)o).Cars.FirstOrDefault(); }
                var t = Rows(
                    Make("class", "Class", string.Join("|", s.Classes.Select(c => c.Name).Append("GTP")), o => (((ClassStandings)o).Name, Argb.FromRgb(((ClassStandings)o).Color)), Align.Left),
                    Make("leader", "Leader", "#888", o => (First(o) != null ? "#" + First(o).Number : "", 0)),
                    Make("laps", "Laps", "888", o => (First(o) != null ? First(o).LapsComplete.ToString() : "", 0)),
                    Make("best", "Best", "8:88.888", o => Lap(((ClassStandings)o).BestLap)),
                    Make("sof", "SOF", "8888", o => (((ClassStandings)o).Sof > 0 ? ((ClassStandings)o).Sof.ToString() : "", 0)),
                    Make("cars", "Cars", "88/88", o => (((ClassStandings)o).Cars.Count(c => c.InWorld) + "/" + ((ClassStandings)o).Cars.Count, 0)));
                return Fill(t, s.Classes, Math.Max(2, s.Classes.Count), c => c == s.PlayerClass);
            }, s => s.Classes.Count > 0);
        }

        /// <summary>Your last laps, the newest first.</summary>
        public static OwnWidget LapTable(Func<LapLog> log, Func<int> rows)
        {
            return new OwnWidget(ShowWhen.Always, ctx =>
            {
                double best = log().Best;
                var st = ctx.Style;
                var t = Rows(
                    Make("lap", "Lap", "888", o => (((LoggedLap)o).Lap.ToString(), st.Label)),
                    Make("time", "Time", "8:88.888", o => Lap(((LoggedLap)o).Time, ((LoggedLap)o).Pit ? st.Quiet : ((LoggedLap)o).Time == best ? st.Good : 0)),
                    Make("diff", "To best", "+88.888|Pit", o => { var l = (LoggedLap)o; return l.Pit ? ("Pit", st.Warn) : !(l.Time > 0) || l.Time == best ? ("", 0) : ("+" + Num.Num(Math.Min(99.999, l.Time - best), "0.000"), st.Label); }),
                    Make("fuel", "Fuel", "88.88", o => (((LoggedLap)o).Fuel > 0 ? Num.Num(((LoggedLap)o).Fuel, "0.00") : "", 0)),
                    Make("pos", "P", "88", o => (((LoggedLap)o).Pos > 0 ? ((LoggedLap)o).Pos.ToString() : "", 0)));
                return Fill(t, log().Laps.Reverse().Take(rows()).ToList(), rows(), l => false);
            }, s => log().Laps.Count > 0);
        }

        // ---------------------------------------------------------------- charts

        /// <summary>Your lap times; laps through the pits are left out.</summary>
        public static OwnWidget LapChart(Func<LapLog> log)
        {
            const int Shown = 24;
            static List<LoggedLap> Clean(LapLog l) { return l.Laps.Where(x => !x.Pit && x.Time > 0).TakeLast(Shown).ToList(); }
            return new OwnWidget(ShowWhen.Always, ctx => new Stack().Add(new LineBlock(Clean(log()).Select(l => (l.Lap, l.Time)).ToArray())), s => Clean(log()).Count > 1);
        }

        sealed class LineBlock : Block
        {
            readonly (int Lap, double Time)[] laps;
            public LineBlock((int, double)[] laps) { this.laps = laps; }
            public override float NeedWidth(Metrics m) { return m.Of(14); }
            public override float NeedHeight(Metrics m) { return m.Of(5); }

            public override void Draw(Pen p, float x, float y, float w, float h)
            {
                var m = p.M;
                double best = laps.Min(l => l.Time);
                // a spin must not press all other laps into one line
                double top = Math.Max(best + 0.5, Math.Min(laps.Max(l => l.Time), laps.OrderBy(l => l.Time).ElementAt(laps.Length / 2).Time + 2.5));
                float label = m.Width("8:88.888", 0.85f) + m.Pad, line = m.Of(1.3f), left = x + m.Pad + label, right = x + w - m.Pad - m.Of(0.4f), high = y + line * 0.7f, low = y + h - line * 1.7f;
                float Y(double t) { return (float)(low - (Math.Min(t, top) - best) / (top - best) * (low - high)); }
                float X(int i) { return left + (right - left) * i / Math.Max(1, laps.Length - 1); }
                foreach (double t in new[] { best, top })
                {
                    p.Rect(left, (float)Math.Round(Y(t)), right - left, 1, p.S.Line);
                    p.Text(x + m.Pad, Y(t) - line / 2, label - m.Pad / 2, line, Num.Lap(t, 3), t == best ? p.S.Good : p.S.Label, Align.Left, 0.85f, false);
                }
                p.List.Polyline(laps.Select((l, i) => (X(i), Y(l.Time))).ToArray(), p.S.LapBehind, Math.Max(1.5f, m.Of(0.14f)));
                float dot = m.Of(0.45f);
                for (int i = 0; i < laps.Length; i++)
                {
                    bool fast = laps[i].Time == best;
                    p.Rect(X(i) - dot / 2, Y(laps[i].Time) - dot / 2, dot, dot, fast ? p.S.Good : p.S.LapBehind, dot / 2);
                    int every = Math.Max(1, (int)Math.Ceiling(m.Width("888", 0.85f) * 1.6 / Math.Max(1, (right - left) / Math.Max(1, laps.Length - 1))));
                    if ((laps.Length - 1 - i) % every == 0) p.Text(X(i) - line, low + line * 0.5f, 2 * line, line, laps[i].Lap.ToString(), p.S.Label, Align.Center, 0.85f, false);
                }
            }
        }

        /// <summary>What every lap used, against what you may use to reach the end without another stop.</summary>
        public static OwnWidget FuelLaps()
        {
            return new OwnWidget(ShowWhen.InCar, ctx =>
            {
                var f = ctx.Snap.Fuel;
                var plan = FuelPlan.From(f);
                return new Stack().Add(new BarsBlock(f.Laps.TakeLast(BarsBlock.Shown).ToArray(), plan.PerLap, plan.Text, plan.Short));
            }, s => s.Fuel.Laps.Length > 0);
        }

        sealed class BarsBlock : Block
        {
            public const int Shown = 12;
            readonly double[] laps; readonly double may; readonly string text; readonly bool warn;
            public BarsBlock(double[] laps, double may, string text, bool warn) { this.laps = laps; this.may = may; this.text = text; this.warn = warn; }
            public override float NeedWidth(Metrics m) { return Math.Max(m.Of(16), m.Width(text) + 2 * m.Pad); }
            public override float NeedHeight(Metrics m) { return m.Of(6.5f); }

            public override void Draw(Pen p, float x, float y, float w, float h)
            {
                var m = p.M;
                float line = m.Of(1.6f), low = y + h - line, high = y + m.Of(1.5f), bar = (w - 2 * m.Pad) / Shown;
                double max = laps.Max() * 1.05;
                // the target only when it is near: far away it would make every bar tiny
                bool target = may > 0 && may <= max * 1.25;
                if (target) max = Math.Max(max, may * 1.02);
                for (int i = 0; i < laps.Length; i++)
                {
                    float bh = Metrics.Round((low - high) * laps[i] / max), bx = Metrics.Round(x + m.Pad + i * bar), bw = Metrics.Round(bar * 0.86f);
                    uint color = target && laps[i] > may ? p.S.Warn : p.S.LapBehind;
                    p.Rect(bx, low - bh, bw, bh, color, 2);
                    p.Text(bx, low - line, bw, line, Num.Num(laps[i], "0.00"), p.S.OnBlock, Align.Center, 0.82f);
                }
                if (target)
                {
                    float at = Metrics.Round(low - (low - high) * may / max);
                    p.Rect(x + m.Pad, at, w - 2 * m.Pad, Math.Max(2, m.Of(0.12f)), p.S.Value);
                    p.Text(x + m.Pad, at - line, w - 2 * m.Pad, line, "Target " + Num.Num(Math.Floor(may * 100) / 100, "0.00"), p.S.Value, Align.Right, 0.85f);
                }
                p.Text(x + m.Pad, low, w - 2 * m.Pad, line, text, warn ? p.S.Warn : p.S.Label, Align.Left, 0.9f);
            }
        }

        // ---------------------------------------------------------------- the car

        /// <summary>
        /// The engine has no redline yet, so the bar is filled against the most revs seen in this car. It only warns once the
        /// limiter was seen: before that nobody knows whether those revs are high.
        /// </summary>
        sealed class Revs
        {
            float max; bool seen; string car;
            /// <summary>Level: -1 = no idea yet what is high, 0 = fine, 1 = near the limiter, 2 = on it.</summary>
            public (float Part, int Level) Of(RaceSnapshot s)
            {
                string now = s.Player != null ? s.Player.CarName : "";
                if (now != car) { car = now; max = 0; seen = false; }
                max = Math.Max(max, s.Car.Rpm);
                bool limit = (s.Car.Warnings & EngineWarnings.RevLimiter) != 0;
                seen |= limit;
                // in steps you can see, so a steady car draws nothing
                float part = max > 0 ? (float)Math.Round(s.Car.Rpm / max * 100) / 100 : 0;
                return (part, limit ? 2 : !seen ? -1 : part >= 0.95 ? 1 : 0);
            }
        }

        /// <summary>Gear, speed and revs, big.</summary>
        public static OwnWidget Drive()
        {
            var revs = new Revs();
            return new OwnWidget(ShowWhen.InCar, ctx =>
            {
                var c = ctx.Snap.Car;
                return new Stack().Add(new DriveBlock(revs.Of(ctx.Snap), c.Gear < 0 ? "R" : c.Gear == 0 ? "N" : c.Gear.ToString(), (int)Math.Round(Math.Abs(c.Speed) * 3.6), (int)Math.Round(c.Rpm / 20) * 20));
            }, s => s.Car != null);
        }

        sealed class DriveBlock : Block
        {
            readonly (float Part, int Level) rev; readonly string gear; readonly int speed, rpm;
            public DriveBlock((float, int) rev, string gear, int speed, int rpm) { this.rev = rev; this.gear = gear; this.speed = speed; this.rpm = rpm; }
            public override float NeedWidth(Metrics m) { return m.Of(12); }
            public override float NeedHeight(Metrics m) { return m.Of(6); }

            public override void Draw(Pen p, float x, float y, float w, float h)
            {
                const int Steps = 24;
                float pad = p.M.Pad, bar = Metrics.Round(h * 0.13f), step = (w - 2 * pad) / Steps;
                uint ink = rev.Level == 2 ? p.S.Bad : rev.Level == 1 ? p.S.Warn : p.S.Value;
                for (int i = 0; i < Steps; i++)
                {
                    float a = Metrics.Round(x + pad + i * step), b = Metrics.Round(x + pad + (i + 1) * step) - 2;
                    p.Rect(a, y + pad, b - a, bar, i < rev.Part * Steps - 0.01f ? rev.Level > 0 ? ink : rev.Level < 0 ? p.S.LapBehind : i >= Steps - 3 ? p.S.Bad : i >= Steps - 8 ? p.S.Warn : p.S.Good : p.S.Soft, 2);
                }
                float top = y + pad + bar, left = h - pad - bar, half = Metrics.Round(w * 0.42f), big = left * 0.92f, fast = Math.Min(left * 0.5f, (w - half - pad) / (Metrics.Em("888") + 0.2f + 0.95f));
                p.List.Text(x, top, half, left, gear, big, ink, Align.Center);
                p.List.Text(x + half, top + left * 0.08f, w - half - pad, left * 0.5f, speed.ToString(), fast, p.S.Value, Align.Left);
                float unit = Metrics.Em("888") * fast + fast * 0.2f, small = Math.Min(fast * 0.3f, left * 0.17f);
                p.List.Text(x + half + unit, top + left * 0.08f + fast * 0.2f, w - half - unit - pad, left * 0.5f, "km/h", small, p.S.Label, Align.Left, false, TextFit.Shrink);
                p.List.Text(x + half, top + left * 0.62f, w - half - pad, left * 0.24f, rpm.ToString(), fast * 0.5f, p.S.Label, Align.Left);
                p.List.Text(x + half + unit, top + left * 0.62f, w - half - unit - pad, left * 0.24f, "rpm", small, p.S.Label, Align.Left, false, TextFit.Shrink);
            }
        }

        // ---------------------------------------------------------------- the pits

        /// <summary>Your speed against the limit. State: 0 = fine, 1 = brake for the line, 2 = too fast, 3 = limiter off.</summary>
        internal static int PitState(PitAssistInfo a) { return a.Speeding ? 2 : a.SlowDown ? 1 : a.LimiterForgotten ? 3 : 0; }

        public static OwnWidget PitSpeed()
        {
            return new OwnWidget(ShowWhen.InCar, ctx =>
            {
                var s = ctx.Snap;
                int state = PitState(s.PitAssist);
                string limit = s.PitSpeedLimit > 0 ? "Limit " + Num.Num(s.PitSpeedLimit * 3.6, "0") + " km/h" : "Limit unknown";
                return new Stack().Add(new SpeedBlock(((int)Math.Round(Math.Abs(s.Car.Speed) * 3.6)).ToString(), state == 2 ? "Too fast, " + limit.ToLowerInvariant() : state == 1 ? "Brake, " + limit.ToLowerInvariant() : state == 3 ? "Limiter is off" : limit, state));
            }, s => s.Car != null);
        }

        sealed class SpeedBlock : Block
        {
            readonly string speed, line; readonly int state;
            public SpeedBlock(string speed, string line, int state) { this.speed = speed; this.line = line; this.state = state; }
            public override float NeedWidth(Metrics m) { return m.Of(10); }
            public override float NeedHeight(Metrics m) { return m.Of(6); }

            public override void Draw(Pen p, float x, float y, float w, float h)
            {
                bool bright = state == 1 || state == 2;
                p.List.Text(x, y, w, h * 0.72f, speed, Math.Min(h * 0.78f, w * 0.42f), bright ? p.S.OnBlock : p.S.Value, Align.Center);
                p.List.Text(x + p.M.Pad, y + h * 0.74f, w - 2 * p.M.Pad, h * 0.2f, line, Math.Min(h * 0.13f, w * 0.06f), bright ? p.S.OnBlock : state == 3 ? p.S.Warn : p.S.Label, Align.Center, true, TextFit.Shrink);
            }
        }

        /// <summary>What is ticked in iRacing's pit menu; it unticks the tires one by one as the crew finishes.</summary>
        public static OwnWidget PitMenu()
        {
            return new OwnWidget(ShowWhen.InCar, ctx =>
            {
                var c = ctx.Snap.Car;
                var me = ctx.Snap.Player;
                var cells = new List<HeroCell>
                {
                    new HeroCell { Label = "In pit lane", Value = me != null && me.OnPitRoad ? Num.Num(me.PitLaneTime, "0") + " s" : "-", Sample = "188 s", IsKey = true },
                    new HeroCell { Label = "Tires", Value = TiresText(c.PitServiceFlags), Sample = "LF RF LR", State = (c.PitServiceFlags & 0xF) != 0 ? Attention.Soft : Attention.None, Color = (c.PitServiceFlags & 0xF) != 0 ? ctx.Style.Warn : ctx.Style.Quiet },
                    new HeroCell { Label = "Add fuel", Value = (c.PitServiceFlags & 0x10) != 0 ? Num.Num(c.PitServiceFuel, "0.0") : "No", Sample = "188.8", State = (c.PitServiceFlags & 0x10) != 0 ? Attention.Soft : Attention.None, Color = (c.PitServiceFlags & 0x10) != 0 ? ctx.Style.Warn : ctx.Style.Quiet },
                };
                return new Stack().Add(new HeroBlock(cells, cells.Count));
            }, s => s.Car != null);
        }

        internal static string TiresText(int flags)
        {
            flags &= 0xF;
            if (flags == 0) return "No";
            if (flags == 0xF) return "All 4";
            string[] names = { "LF", "RF", "LR", "RR" };
            return string.Join(" ", names.Where((n, i) => (flags & 1 << i) != 0));
        }

        // ---------------------------------------------------------------- the line on top

        /// <summary>Which session on which track, and the clocks.</summary>
        public static OwnWidget Bar()
        {
            return new OwnWidget(ShowWhen.Always, ctx =>
            {
                var s = ctx.Snap;
                var items = new List<HeaderItem>();
                void Add(string label, string value, bool right = false, uint color = 0, string icon = null) { if (!string.IsNullOrEmpty(value)) items.Add(new HeaderItem { Label = label, Value = value, Right = right, Color = color, Icon = icon, Em = ctx.Memory.Keep("bar " + label + icon, Metrics.Em(value)) }); }
                string H(string key, string format) { return HeaderBar.Text(new ColumnConfig { Key = key, Enabled = true, Format = format }, s); }
                Add(null, s.SessionType);
                Add(null, s.TrackName, false, ctx.Style.Label);
                if (s.PlayerClass != null) Add(null, s.PlayerClass.Name, false, Argb.FromRgb(s.PlayerClass.Color));
                Add("Sim", H("clock", "sim"), true);
                Add("Clock", H("clock", "real"), true);
                return new Stack().Add(new HeaderBlock(items));
            });
        }
    }

    /// <summary>What the fuel in the car means for the rest of the race.</summary>
    sealed record FuelPlan(double PerLap, string Text, bool Short)
    {
        public static FuelPlan From(FuelInfo f)
        {
            var line = f.AtLine ?? f;   // once a lap instead of all the time
            if (line.LapsToGo <= 0 || !(f.AvgPerLap > 0)) return new FuelPlan(0, "Race length not known yet", false);
            double may = line.Level / line.LapsToGo, save = f.AvgPerLap - may;
            if (save <= 0) return new FuelPlan(may, "Enough to finish", false);
            if (save / f.AvgPerLap <= 0.1) return new FuelPlan(may, "Save " + Num.Num(Math.Ceiling(save * 100 - 1e-6) / 100, "0.00") + " L per lap to skip the stop", true);
            int stops = line.StopsNeeded(f.AvgPerLap, 0);
            return new FuelPlan(may, stops == 1 ? "1 more stop for fuel" : stops + " more stops for fuel", true);
        }
    }
}
