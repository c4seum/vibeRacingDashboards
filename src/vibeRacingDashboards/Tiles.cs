using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.App.Widgets;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;
using Num = vibeRacingOverlays.App.Rendering.Fmt;

namespace vibeRacingDashboards
{
    /// <summary>All tiles you can put on a page. The widgets of the overlays get their settings here; those of the user don't count.</summary>
    static class Tiles
    {
        // ---------------------------------------------------------------- helpers

        static void On(IEnumerable<ColumnConfig> items, params string[] keys) { foreach (var c in items) c.Enabled = keys.Contains(c.Key); }

        /// <summary>These items, in this order. "key:format" also sets the format.</summary>
        static List<ColumnConfig> Pick(IReadOnlyList<ColumnDef> defs, params string[] keys)
        {
            var list = new List<ColumnConfig>();
            foreach (string k in keys)
            {
                var part = k.Split(':');
                var d = defs.First(x => x.Key == part[0]);
                list.Add(new ColumnConfig { Key = d.Key, Enabled = true, Width = d.Width, Format = part.Length > 1 ? part[1] : d.DefaultFormat });
            }
            foreach (var d in defs) if (!list.Any(x => x.Key == d.Key)) list.Add(new ColumnConfig { Key = d.Key, Enabled = false, Width = d.Width, Format = d.DefaultFormat });
            return list;
        }

        static HeaderItem Item(string label, string value, uint color = 0) { return new HeaderItem { Label = label, Value = value, Color = color }; }
        static List<HeaderItem> Items(params HeaderItem[] items) { return items.Where(i => !string.IsNullOrEmpty(i.Value)).ToList(); }
        static string Header(RaceSnapshot s, string key, string format) { return HeaderBar.Text(new ColumnConfig { Key = key, Enabled = true, Format = format }, s); }

        // ---------------------------------------------------------------- the whole field

        public static Tile Bar() { return new Tile("", Parts.Bar()) { Label = "Session", Every = 10, MaxText = 21, Bare = true }; }

        /// <summary>Big numbers next to each other.</summary>
        public static Tile Numbers(int columns, params string[] blocks)
        {
            var set = new DataBlocksSettings { Show = ShowWhen.Always, Columns = columns, KeyBlock = KeyBlock.Position };
            set.Blocks = Pick(DataBlocksSettings.AvailableBlocks, blocks);
            return new Tile("", new DataBlocksWidget(set)) { Label = "Numbers", Every = 4, MaxText = 26 };
        }

        public static Tile Standings(bool all)
        {
            var set = new StandingsSettings();
            foreach (var p in new[] { set.Race, set.PracticeQualify })
            {
                bool race = p.Kind == SessionKind.Race;
                p.ShowHeader = false;
                p.ShowColumnTitles = true;
                p.Columns = Pick(p.AvailableColumns, !all ? race ? new[] { "pos", "gain", "num", "brand", "ir", "gap", "int", "last", "best", "pit", "stint" } : new[] { "pos", "num", "brand", "ir", "gap", "last", "best", "laps", "pit" }
                    : race ? new[] { "pos", "gain", "num", "brand", "lic", "ir", "irdelta", "gap", "int", "last:3", "best", "laps", "tire:always", "pit", "stint" } : new[] { "pos", "num", "brand", "lic", "ir", "gap", "int", "last", "best", "laps", "tire:always", "pit" });
            }
            return new Tile("Standings", new StandingsWidget(set))
            {
                Every = 10,
                Info = s => Items(Item("SOF", Header(s, "sof", "full")?.Replace("SOF ", "")), Item("Cars", Header(s, "cars", "running"))),
                Prepare = (s, rows) => Share(set.For(s.IsRace), s, rows),
            };
        }

        /// <summary>Divides the rows over the classes: yours gets the most, and nothing stays empty while there are cars left.</summary>
        internal static void Share(StandingsProfile p, RaceSnapshot s, double fit)
        {
            const double Title = 0.85, ClassHead = 0.95;
            int rows = Math.Max(3, (int)(fit - Title));
            p.Rows = Math.Max(3, s.PlayerClass != null && s.Classes.Count <= 1 ? Math.Min(rows, Math.Max(3, s.PlayerClass.Cars.Count)) : rows);
            p.TopRows = Math.Min(5, p.Rows / 3);
            if (s.Classes.Count <= 1) return;
            var others = s.Classes.Where(c => c != s.PlayerClass && c.Cars.Count > 0).ToList();
            int mine = s.PlayerClass != null ? s.PlayerClass.Cars.Count : 0, most = others.Count > 0 ? others.Max(c => c.Cars.Count) : 0;
            rows = Math.Max(s.Classes.Count, (int)(fit - Title - s.Classes.Count * ClassHead));
            int other = Math.Min(most, Math.Max(1, Math.Min(3, rows / (s.Classes.Count + 1))));
            // what your class doesn't need goes to the others
            while (other < most && others.Count * (other + 1) + mine <= rows) other++;
            p.OtherClassRows = other;
            p.MyClassRows = Math.Max(1, Math.Min(Math.Max(1, mine), rows - others.Count * other));
            p.MyClassTopRows = Math.Min(3, p.MyClassRows / 2);
        }

        public static Tile Relative(bool all = false, float text = 17)
        {
            var set = new RelativeSettings { ShowHeader = false };
            set.Columns = Pick(RelativeSettings.Defs, all ? new[] { "classbar", "pos", "num", "lic", "ir", "last:3", "stint", "lap", "pit", "rel" } : new[] { "classbar", "pos", "num", "ir", "last", "lap", "pit", "rel" });
            return new Tile("Relative", new RelativeWidget(set))
            {
                Every = 5,
                RowText = text,
                Prepare = (s, rows) => { int n = Math.Clamp(((int)rows - 1) / 2, 1, 10); set.CarsAhead = set.CarsBehind = n; },
            };
        }

        public static Tile Classes() { return new Tile("Classes", Parts.Classes()) { Every = 20, MaxText = 20 }; }

        public static Tile Fastest(float text = 17)
        {
            int rows = 5;
            return new Tile("Fastest laps", Parts.Fastest(() => rows)) { Every = 20, RowText = text, Idle = "No lap times yet", Info = s => Items(Item(null, s.PlayerClass?.Name)), Prepare = (s, fit) => rows = Math.Clamp((int)(fit - 0.85), 2, 40) };
        }

        public static Tile Pace()
        {
            int rows = 5;
            return new Tile("Pace and pit stops", Parts.Pace(() => rows)) { Every = 20, Idle = "No cars yet", Info = s => Items(Item(null, s.PlayerClass?.Name)), Prepare = (s, fit) => rows = Math.Clamp((int)(fit - 0.85), 2, 40) };
        }

        // ---------------------------------------------------------------- around you

        public static Tile Map()
        {
            return new Tile("Track map", new TrackMapWidget(new TrackMapSettings { Orientation = TrackMapOrientation.BestFit }))
            {
                Every = 2, MaxText = 16,
                Info = s => Items(Item(null, s.TrackLengthKm > 0 ? Num.Num(s.TrackLengthKm, "0.00") + " km" : null)),
            };
        }

        public static Tile Duel(bool ahead)
        {
            var set = new DuelSettings { Opponent = ahead ? DuelTarget.Ahead : DuelTarget.Behind, LastLaps = 3, Show = ShowWhen.Always };
            On(set.Columns, "pos", "ir", "pit", "laps");
            return new Tile(ahead ? "Car ahead" : "Car behind", new DuelWidget(set))
            {
                Every = 5, Any = s => Car(s, ahead) != null, Idle = ahead ? "No car ahead in your class" : "No car behind in your class",
                Info = s => Items(Item(null, "#" + Car(s, ahead).Number), Item("Best", Car(s, ahead).BestLap > 0 ? Num.Lap(Car(s, ahead).BestLap, 3) : null)),
            };
        }

        static CarInfo Car(RaceSnapshot s, bool ahead)
        {
            int i = (ahead ? s.Duel.Ahead : s.Duel.Behind).CarIdx;
            return i < 0 ? null : s.Cars.FirstOrDefault(c => c.CarIdx == i);
        }

        public static Tile Flag()
        {
            return new Tile("Flag", new FlagsWidget(new FlagsSettings())) { Idle = "No flag", MaxText = 30 };
        }

        /// <summary>After a spin when it is safe to go again, else who comes up from behind.</summary>
        public static Tile Traffic()
        {
            return new Tile("Traffic", new TrackRejoinWidget(new TrackRejoinSettings())) { Otherwise = new FasterClassWidget(new FasterClassSettings { OnlyRaces = false }), Every = 2, Idle = "No faster cars behind", MaxText = 30 };
        }

        public static Tile Radar() { return new Tile("Radar", new RadarWidget(new RadarSettings { Display = RadarDisplay.Bars })) { Every = 1, Idle = "No cars next to you" }; }

        // ---------------------------------------------------------------- laps

        public static Tile Delta() { return new Tile("Delta", new DeltaWidget(new DeltaSettings { ShowPredicted = true })) { Every = 2, MaxText = 34 }; }
        public static Tile Sectors() { return new Tile("Sectors", new SectorsWidget(new SectorsSettings { Decimals = 3 })) { Every = 2 }; }

        public static Tile Laps(Func<LapLog> log)
        {
            int rows = 5;
            return new Tile("Your laps", Parts.LapTable(log, () => rows)) { Every = 20, Idle = "No laps yet", Info = s => Items(Item("Best", s.Player != null && s.Player.BestLap > 0 ? Num.Lap(s.Player.BestLap, 3) : null)), Prepare = (s, fit) => rows = Math.Clamp((int)(fit - 0.85), 2, 40) };
        }

        public static Tile LapChart(Func<LapLog> log) { return new Tile("Lap times", Parts.LapChart(log)) { Every = 20, Idle = "Needs two clean laps", MaxText = 17 }; }

        public static Tile Corners(bool list)
        {
            var set = new CornerSpeedSettings { ShowList = list };
            var t = new Tile("Corner speeds", new CornerSpeedWidget(set)) { Info = s => Items(Item(null, "km/h")) };
            if (list) t.Prepare = (s, fit) => set.ListRows = Math.Clamp((int)(fit - 3.2), 2, 20);
            return t;
        }

        // ---------------------------------------------------------------- fuel and pit stops

        public static Tile Fuel(bool table = true)
        {
            var set = new FuelSettings { ShowHeader = false, ShowBar = true, Show = ShowWhen.InCar };
            On(set.EstimateRows, table ? new[] { "avg", "last", "lastn", "stint" } : Array.Empty<string>());
            return new Tile("Fuel", new FuelWidget(set)) { Info = s => Items(Item("Per lap", s.Fuel.Valid ? Num.Num(s.Fuel.AvgPerLap, "0.00") : null), Item("Tank", s.Fuel.MaxFuel > 0 ? Num.Num(s.Fuel.MaxFuel, "0") + " L" : null)) };
        }

        public static Tile FuelLaps() { return new Tile("Fuel per lap", Parts.FuelLaps()) { Every = 20, Idle = "No clean lap yet" }; }
        public static Tile FuelDelta() { return new Tile("Fuel this lap", new FuelDeltaWidget(new FuelDeltaSettings { Show = ShowWhen.InCar })) { Every = 5 }; }
        public static Tile Rejoin() { return new Tile("If you pit now", new PitRejoinWidget(new PitRejoinSettings { Show = ShowWhen.InCar })) { Every = 10 }; }
        public static Tile PitMenu() { return new Tile("Next stop", Parts.PitMenu()) { MaxText = 28 }; }
        public static Tile PitAssist() { return new Tile("Pit lane", new PitAssistWidget(new PitAssistSettings())) { Every = 1, Idle = "Not in the pits", MaxText = 34 }; }

        public static Tile PitSpeed()
        {
            return new Tile("Pit speed", Parts.PitSpeed()) { Every = 1, MaxText = 40, Fill = s => { int x = s.InCar ? Parts.PitState(s.PitAssist) : 0; return x == 2 ? StyleTokens.Klasse.Bad : x == 1 ? StyleTokens.Klasse.Warn : 0; } };
        }

        // ---------------------------------------------------------------- the car and the weather

        public static Tile Drive() { return new Tile("", Parts.Drive()) { Label = "Gear and speed", Every = 1, MaxText = 40 }; }

        public static Tile Inputs(bool full)
        {
            var set = new InputsSettings { TraceSeconds = full ? 10 : 6, TraceSteering = full };
            On(set.Parts, full ? new[] { "trace", "throttle", "brake", "clutch", "gear", "speed", "steering" } : new[] { "trace", "throttle", "brake" });
            return new Tile("Pedals", new InputsWidget(set)) { Every = 1, MaxText = 20 };
        }

        public static Tile Tires() { return new Tile("", new TiresWidget(new TiresSettings { Zones = true, Show = ShowWhen.InCar })) { Every = 20, Label = "Tires" }; }
        public static Tile Settings() { return new Tile("Car settings", new CarSettingsWidget(new CarSettingsSettings { Show = ShowWhen.InCar })) { MaxText = 26 }; }
        public static Tile Weather() { return new Tile("Weather", new WeatherWidget(new WeatherSettings { Show = ShowWhen.Always })) { Every = 20, MaxText = 20 }; }
    }
}
