using System.IO;
using vibeRacingDashboard;
using vibeRacingOverlays.Data.Engine;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingDashboard.Tests
{
    static class Program
    {
        static int failed, count;

        static void Equal<T>(string what, T expected, T got)
        {
            count++;
            if (EqualityComparer<T>.Default.Equals(expected, got)) return;
            failed++;
            Console.WriteLine("FOUT  " + what + ": verwacht <" + expected + ">, kreeg <" + got + ">");
        }

        [STAThread]
        static int Main(string[] args)
        {
            Formats();
            Fuel();
            PagesAndTables();
            ScreenChoice();
            SettingsFile();
            Demo();
            Field();
            CarBlocks();
            OneAtATime();
            Console.WriteLine(count - failed + " van " + count + " goed");
            return failed == 0 ? 0 : 1;
        }

        static void Formats()
        {
            Equal("rondetijd", "1:27.412", Fmt.Lap(87.412));
            Equal("rondetijd rond de minuut", "1:00.000", Fmt.Lap(59.9996));
            Equal("rondetijd onder een minuut", "58.120", Fmt.Lap(58.12));
            Equal("geen rondetijd", Fmt.None, Fmt.Lap(-1));
            Equal("plus", "+1.3", Fmt.Signed(1.26, 1));
            Equal("geen -0.0", "0.0", Fmt.Signed(-0.04, 1));
            Equal("klok met uren", "1:06:40", Fmt.Clock(4000));
            Equal("klok", "6:40", Fmt.Clock(400));
            Equal("onbekende tijd", Fmt.None, Fmt.Clock(-1));
            Equal("naar beneden", "17.9", Fmt.Down(17.99, 1));
            Equal("naar boven", "12.1", Fmt.Up(12.01, 1));
            Equal("heel getal blijft staan", "12.0", Fmt.Up(12, 1));
            Equal("enkelvoud", "1 ronde", Fmt.Laps(1));
        }

        static void Fuel()
        {
            var none = FuelBlock.From(new FuelInfo { Level = 40 });
            Equal("zonder meting geen ronden", Fmt.None, none.Laps);
            Equal("zonder meting wel liters", "40.0 l", none.Level);

            var shortOf = FuelBlock.From(new FuelInfo { Level = 30, AvgPerLap = 3, ValidLaps = 4, LapsToGo = 12.5 });
            Equal("ronden", "10.0", shortOf.Laps);
            Equal("tekort", "7.5 l", shortOf.End);
            Equal("tekort is tanken", "Nog te tanken", shortOf.EndLabel);

            var enough = FuelBlock.From(new FuelInfo { Level = 30, AvgPerLap = 3, ValidLaps = 14, LapsToGo = 9 });
            Equal("over", "3.0 l", enough.End);
            Equal("gemiddelde is over hooguit 10 ronden", "gemeten over 10 ronden", enough.Measured);

            var grid = FuelBlock.From(new FuelInfo { Level = 30, PreviousAvgPerLap = 2.5, PreviousLaps = 1, LapsToGo = -1 });
            Equal("op de grid de vorige sessie", "uit de vorige sessie, 1 ronde", grid.Measured);
            Equal("einde onbekend", Fmt.None, grid.End);

            Equal("banden", "LA RA", PitServiceBlock.Tires(0x1C));
            Equal("alle banden", "alle vier", PitServiceBlock.Tires(0x1F));
            Equal("geen banden", "niet", PitServiceBlock.Tires(0x10));
        }

        static void PagesAndTables()
        {
            Equal("training", Page.Qualify, Pages.Auto(new RaceSnapshot()));
            Equal("race", Page.Race, Pages.Auto(new RaceSnapshot { IsRace = true }));
            var pit = new PitAssistInfo { Phase = PitPhase.Lane };
            Equal("pit", Page.Pit, Pages.Auto(new RaceSnapshot { IsRace = true, InCar = true, PitAssist = pit }));
            Equal("niet in de auto, dus geen pit", Page.Race, Pages.Auto(new RaceSnapshot { IsRace = true, PitAssist = pit }));

            foreach (var p in Enum.GetValues<Page>())
                foreach (bool tall in new[] { false, true })
                {
                    var l = Layout.For(p, tall);
                    var taken = new int[l.Cols, l.Rows];
                    foreach (var c in l.Cells)
                        for (int x = c.Col; x < c.Col + c.Cols; x++)
                            for (int y = c.Row; y < c.Row + c.Rows; y++) taken[x, y]++;
                    Equal("pagina " + p + (tall ? " staand" : " liggend") + " vult het scherm zonder overlap", true, taken.Cast<int>().All(n => n == 1));
                }

            var me = new CarInfo { IsPlayer = true, Number = "7", ClassPos = 2 };
            var s = new RaceSnapshot { IsRace = true, Player = me, Relative = { new CarInfo { Number = "12", RelativeTime = 1.2, RelativeLap = 1 }, me } };
            var rows = RelativeBlock.From(s, 2);
            Equal("aantal rijen", 5, rows.Count);
            Equal("jij in het midden", "7", rows[2].Number);
            Equal("auto voor je", "+1.2", rows[1].Value);
            Equal("ronde voor", 2, rows[1].Kind);
            Equal("lege rij", 5, rows[4].Kind);
        }

        static void ScreenChoice()
        {
            var main = new ScreenInfo("a", 0, 0, 2560, 1440, true);
            var dash = new ScreenInfo("d", 2560, 0, 1280, 800, false);
            var full = new DashSettings { FullScreen = true, Screen = "d" };
            Equal("nog niets gekozen", Place.Window, Screens.Decide(new DashSettings(), new[] { main, dash }).Place);
            Equal("gekozen scherm", dash, Screens.Decide(full, new[] { main, dash }).Screen);
            Equal("scherm weg: verbergen, nooit over het racebeeld", Place.Hide, Screens.Decide(full, new[] { main }).Place);
            Equal("andere volgorde", dash, Screens.Decide(full, new[] { dash, main }).Screen);
            var here = Screens.All();
            Equal("deze pc: elk scherm een eigen id", here.Count, here.Select(x => x.Id).Distinct().Count());
        }

        static void SettingsFile()
        {
            string dir = Path.Combine(Path.GetTempPath(), "vibeRacingDashboard-test-" + Guid.NewGuid().ToString("N"));
            string file = Path.Combine(dir, "dashboards.json");
            try
            {
                var f = new DashFile();
                f.Of(Dash.Driving).Page = Page.Pit;
                f.Of(Dash.Overview).Screen = "d"; f.Of(Dash.Overview).FullScreen = f.Of(Dash.Overview).Open = true;
                f.Save(file);
                var back = DashFile.Load(file, out string problem);
                Equal("bewaard scherm", "d", back.Of(Dash.Overview).Screen);
                Equal("bewaard dat het open was", true, back.Of(Dash.Overview).Open);
                Equal("bewaarde pagina", Page.Pit, back.Of(Dash.Driving).Page);
                Equal("nog nooit geopend", false, back.Of(Dash.Track).Open);
                Equal("geen melding", null, problem);
                File.WriteAllText(file, "{ kapot");
                DashFile.Load(file, out problem);
                Equal("kapot bestand geeft een melding", true, problem != null);
                Equal("kapot bestand blijft bewaard", 1, Directory.GetFiles(dir, "*.onleesbaar-*").Length);
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        /// <summary>The whole chain with the demo race; no driver's name may end up on the dashboard.</summary>
        static void Demo()
        {
            using var t = new TelemetryService { Mode = SourceMode.Demo, DemoEvents = true };
            t.Start();
            var stop = DateTime.UtcNow.AddSeconds(60);
            while (t.Latest.SessionTime < 600.5 && DateTime.UtcNow < stop) Thread.Sleep(20);
            var s = t.Latest;
            Equal("demo levert een race", true, s.Connected && s.IsRace && s.Player != null);
            var rows = RelativeBlock.From(s, 3);
            Equal("demo: zeven rijen", 7, rows.Count);
            string shown = string.Join("|", rows);
            Equal("geen namen in de tabel", false, s.Cars.Any(c => shown.Contains(c.Name) || shown.Contains(c.ShortName)));

            var field = StandingsBlock.From(s, 100);
            Equal("stand: elke auto en elke klasse een rij", s.Cars.Count(c => s.Classes.Any(k => k.Cars.Contains(c))) + s.Classes.Count, field.Count);
            shown = string.Join("|", field);
            Equal("geen namen in de stand", false, s.Cars.Any(c => shown.Contains(c.Name) || shown.Contains(c.ShortName)));

            foreach (var p in Enum.GetValues<Page>())
                foreach (var c in Layout.For(p, false).Cells)
                {
                    var b = c.Make();
                    b.Update(s);
                    b.Update(new RaceSnapshot());   // just connected: nothing known yet
                    Equal(p + ", " + b.Label + " leest zonder fout", false, b.Failed);
                    Equal(p + ": blok heeft een naam", true, b.Label.Length > 0);
                }
        }

        static void Field()
        {
            CarInfo Car(int pos, bool me = false) { return new CarInfo { Number = pos.ToString(), ClassPos = pos, IsPlayer = me }; }
            var cars = Enumerable.Range(1, 40).Select(i => Car(i, i == 25)).ToList();
            var me = cars[24];
            string Show(List<CarInfo> l) { return string.Join(" ", l.Select(c => c.Number)); }
            Equal("kop en rond jou", "1 2 3 23 24 25 26 27", Show(StandingsBlock.Around(cars, me, 8)));
            Equal("vooraan", "1 2 3 4 5 6 7 8", Show(StandingsBlock.Around(cars, cars[1], 8)));
            Equal("achteraan", "1 2 3 36 37 38 39 40", Show(StandingsBlock.Around(cars, cars[39], 8)));
            Equal("alles past", 40, StandingsBlock.Around(cars, me, 40).Count);
            Equal("zonder eigen auto", "1 2 3 4", Show(StandingsBlock.Around(cars, null, 4)));
            foreach (int n in Enumerable.Range(1, 39))
                foreach (var who in new[] { cars[0], cars[3], cars[7], me, cars[38] })
                {
                    var l = StandingsBlock.Around(cars, who, n);
                    Equal(n + " rijen, auto " + who.Number + ": precies genoeg, geen dubbele, en jij erbij", true, l.Count == n && l.Distinct().Count() == n && l.Contains(who));
                }

            var fast = new ClassStandings { Name = "GTP" }; fast.Cars.AddRange(Enumerable.Range(1, 12).Select(i => Car(i)));
            var own = new ClassStandings { Name = "GT3" }; own.Cars.AddRange(cars);
            var classes = new List<ClassStandings> { fast, own };
            foreach (int rows in new[] { 4, 10, 20, 30, 54, 70 })
            {
                var got = StandingsBlock.Pick(classes, own, me, rows);
                Equal(rows + " rijen: past", true, got.Sum(x => x.Cars.Count + 1) <= rows);
                Equal(rows + " rijen: jij staat erin", true, got.Any(x => x.Cars.Contains(me)));
                Equal(rows + " rijen: geen ruimte over", true, got.Sum(x => x.Cars.Count + 1) == Math.Min(rows, 54));
            }
            Equal("andere klasse hooguit drie", 3, StandingsBlock.Pick(classes, own, me, 30)[0].Cars.Count);

            var s = new RaceSnapshot { IsRace = true };
            s.Cars.Add(new CarInfo { CarIdx = 4, Number = "31", ClassPos = 2 });
            Equal("niemand voor je", null, DuelBlock.From(s, new DuelCar { Ahead = true }));
            var duel = DuelBlock.From(s, new DuelCar { Ahead = true, CarIdx = 4, Gap = 2.34, Gain5 = 0.82, Gain3 = -1, Catch = DuelCatch.Lap, CatchLap = 17 });
            Equal("duel", new DuelBlock.Side("P2  #31", "2.3 s", "gewonnen 0.8 s in 5 ronden", 1, "je haalt hem in ronde 17"), duel);
            Equal("duel zonder meting", "nog geen vergelijking", DuelBlock.From(s, new DuelCar { CarIdx = 4 }).Trend);
        }

        static void CarBlocks()
        {
            Equal("lopende sector", new SectorsBlock.Line("S1", "21.4", "", 0, false, false), SectorsBlock.From("S1", new SectorTime { State = SectorState.Running, Seconds = 21.49 }));
            Equal("snelste sector", new SectorsBlock.Line("S2", "30.120", "-0.081", -1, false, true), SectorsBlock.From("S2", new SectorTime { State = SectorState.Done, Seconds = 30.12, VsBestLap = -0.081, IsBest = true }));
            Equal("nog niets", Fmt.None, SectorsBlock.From("S3", new SectorTime()).Time);

            Equal("verbruik zonder ronden", null, FuelLapsBlock.From(new FuelInfo { Level = 40 }));
            var save = FuelLapsBlock.From(new FuelInfo { Level = 29, AvgPerLap = 3, ValidLaps = 3, LapsToGo = 10, Laps = new[] { 3.0, 3.1, 2.9 } });
            Equal("sparen kan", "0.10 l per ronde sparen voor geen stop", save.Text);
            Equal("doel per ronde", 290, save.Target);
            Equal("genoeg", "genoeg zonder stop", FuelLapsBlock.From(new FuelInfo { Level = 40, AvgPerLap = 3, ValidLaps = 3, LapsToGo = 10, Laps = new[] { 3.0 } }).Text);
            Equal("afstand onbekend", 0, FuelLapsBlock.From(new FuelInfo { Level = 40, AvgPerLap = 3, ValidLaps = 3, LapsToGo = -1, Laps = new[] { 3.0 } }).Target);
        }

        /// <summary>Two programs with the same dashboards would write the same settings.</summary>
        static void OneAtATime()
        {
            string dir = Path.Combine(Path.GetTempPath(), "vibeRacingDashboard-test-" + Guid.NewGuid().ToString("N"));
            using var data = new TelemetryService { Mode = SourceMode.IRacing };   // not started: this is about the lock
            bool shown = false, stopped = false;
            var frame = new System.Windows.Threading.DispatcherFrame();
            Equal("draait nog niet", false, DashboardModule.Running(dir));
            using (var m = DashboardModule.Open(data, () => { shown = true; frame.Continue = !stopped; }, () => { stopped = true; frame.Continue = !shown; }, dir))
            {
                Equal("draait", true, DashboardModule.Running(dir));
                DashboardModule second = null;
                var t = new Thread(() => second = DashboardModule.Open(data, null, null, dir)); t.Start(); t.Join();
                Equal("geen tweede", null, second);
                Equal("vraag om te stoppen", true, DashboardModule.AskToStop(dir));
                var late = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                late.Tick += (s, e) => frame.Continue = false;
                late.Start();
                System.Windows.Threading.Dispatcher.PushFrame(frame);
                late.Stop();
                Equal("de eerste komt naar voren", true, shown);
                Equal("en stopt op verzoek", true, stopped);
            }
            Equal("daarna weer vrij", false, DashboardModule.Running(dir));
            Equal("niets om te stoppen", false, DashboardModule.AskToStop(dir));
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }
}
