using System.IO;
using vibeRacingDashboards;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingDashboards.Tests
{
    static class Program
    {
        static int failed, count;

        static void Equal<T>(string what, T expected, T got)
        {
            count++;
            if (EqualityComparer<T>.Default.Equals(expected, got)) return;
            failed++;
            if (failed <= 60) Console.WriteLine("FOUT  " + what + ": verwacht <" + expected + ">, kreeg <" + got + ">");
        }

        [STAThread]
        static int Main(string[] args)
        {
            var app = new System.Windows.Application();   // the fonts of the widgets are resources
            Fuel();
            Laps();
            PageChoice();
            ScreenChoice();
            SettingsFile();
            Table();
            OneAtATime();
            Updates();
            Drawn();
            GC.KeepAlive(app);
            Console.WriteLine(count - failed + " van " + count + " goed");
            return failed == 0 ? 0 : 1;
        }

        static void Fuel()
        {
            FuelPlan Plan(float level, float togo) { return FuelPlan.From(new FuelInfo { Level = level, AvgPerLap = 3, ValidLaps = 3, LapsToGo = togo }); }
            Equal("genoeg", "Enough to finish", Plan(40, 10).Text);
            Equal("sparen kan, naar boven afgerond", "Save 0.10 L per lap to skip the stop", Plan(29, 10).Text);
            Equal("doel per ronde", 2.9, Plan(29, 10).PerLap);
            Equal("te ver om te sparen", true, Plan(20, 10).Short && Plan(20, 10).Text.EndsWith("for fuel"));
            Equal("afstand onbekend", 0.0, Plan(40, -1).PerLap);
            Equal("nog geen verbruik", "Race length not known yet", FuelPlan.From(new FuelInfo { Level = 40, LapsToGo = 10 }).Text);

            Equal("banden achter", "LR RR", Parts.TiresText(0x1C));
            Equal("alle banden", "All 4", Parts.TiresText(0x1F));
            Equal("geen banden", "No", Parts.TiresText(0x10));

            Equal("pit: goed", 0, Parts.PitState(new PitAssistInfo { Phase = PitPhase.Lane }));
            Equal("pit: te hard gaat voor remmen", 2, Parts.PitState(new PitAssistInfo { Speeding = true, SlowDown = true }));
            Equal("pit: remmen", 1, Parts.PitState(new PitAssistInfo { SlowDown = true }));
        }

        static void Laps()
        {
            var log = new LapLog();
            var me = new CarInfo { IsPlayer = true, ClassPos = 5, LapCompleted = 2, LastLap = 90 };
            var s = new RaceSnapshot { Connected = true, IsRace = true, SessionType = "Race", TrackName = "A", Player = me };
            double t = 100;
            void See(double dt) { t += dt; s.SessionTime = t; log.See(s); }
            See(0); See(0.5);
            me.LapCompleted = 3; See(0.5);
            Equal("wacht op de tijd van iRacing", 0, log.Laps.Count);
            me.LastLap = 88.5f; See(1); See(1); See(1.5);
            Equal("een ronde", new LoggedLap(3, 88.5, 0, 5, false, 0), log.Laps.Single());
            me.OnPitRoad = true; See(0.5); me.OnPitRoad = false; See(0.5);
            me.LapCompleted = 4; me.LastLap = 85; See(0.5); See(0.9); See(0.9); See(0.9); See(0.9);
            Equal("ronde door de pit", true, log.Laps[^1].Pit);
            Equal("een pitronde is nooit de beste", 88.5, log.Best);

            // the laps before the dashboard was open come from the duel, in the right order and without doubles
            s.Duel.Ahead.CarIdx = 7;
            for (int i = 0; i < 4; i++) s.Duel.Ahead.Laps[i] = new DuelLap { Lap = 4 - i, Mine = new DuelLapTime { Seconds = 91 + i } };
            See(0.5); See(0.5);
            Equal("gemiste ronden erbij", "1 2 3 4", string.Join(" ", log.Laps.Select(l => l.Lap)));
            Equal("gemeten rondes blijven staan", 88.5, log.Laps[2].Time);

            me.LapCompleted = 5; See(60);
            Equal("streep gemist: geen verkeerde tijd", 4, log.Laps.Count);
            s.TrackName = "B"; s.Duel = new DuelInfo(); See(0.5);
            Equal("andere sessie begint leeg", 0, log.Laps.Count);
        }

        static void PageChoice()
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
            string dir = Path.Combine(Path.GetTempPath(), "vibeRacingDashboards-test-" + Guid.NewGuid().ToString("N"));
            string file = Path.Combine(dir, "dashboards.json");
            try
            {
                var f = new DashFile();
                f.Style = WidgetStyle.Focus;
                f.Of(Dash.Driving).Page = Page.Pit;
                f.Of(Dash.Overview).Screen = "d"; f.Of(Dash.Overview).FullScreen = f.Of(Dash.Overview).Open = true;
                f.Save(file);
                var back = DashFile.Load(file, out string problem);
                Equal("bewaarde stijl", WidgetStyle.Focus, back.Style);
                Equal("bewaard scherm", "d", back.Of(Dash.Overview).Screen);
                Equal("bewaard dat het open was", true, back.Of(Dash.Overview).Open);
                Equal("bewaarde pagina", Page.Pit, back.Of(Dash.Driving).Page);
                Equal("nog nooit geopend", false, back.Of(Dash.Track).Open);
                Equal("geen melding", null, problem);
                File.WriteAllText(file, "{ kapot");
                DashFile.Load(file, out problem);
                Equal("kapot bestand geeft een melding", true, problem != null);
                Equal("kapot bestand blijft bewaard", 1, Directory.GetFiles(dir, "*.unreadable-*").Length);
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        /// <summary>Which cars of a class are in a table.</summary>
        static void Table()
        {
            var cars = Enumerable.Range(1, 40).Select(i => new CarInfo { Number = i.ToString(), ClassPos = i, IsPlayer = i == 25 }).ToList();
            var me = cars[24];
            string Show(List<CarInfo> l) { return string.Join(" ", l.Select(c => c.Number)); }
            Equal("kop en rond jou", "1 2 3 23 24 25 26 27", Show(Parts.Around(cars, me, 8)));
            Equal("vooraan", "1 2 3 4 5 6 7 8", Show(Parts.Around(cars, cars[1], 8)));
            Equal("achteraan", "1 2 3 36 37 38 39 40", Show(Parts.Around(cars, cars[39], 8)));
            Equal("alles past", 40, Parts.Around(cars, me, 40).Count);
            Equal("zonder eigen auto", "1 2 3 4", Show(Parts.Around(cars, null, 4)));
            foreach (int n in Enumerable.Range(1, 39))
                foreach (var who in new[] { cars[0], cars[3], cars[7], me, cars[38] })
                {
                    var l = Parts.Around(cars, who, n);
                    Equal(n + " rijen, auto " + who.Number + ": precies genoeg, geen dubbele, en jij erbij", true, l.Count == n && l.Distinct().Count() == n && l.Contains(who));
                }
        }

        static readonly (int W, int H)[] Screen = { (2560, 1440), (1920, 1080), (1366, 768), (1080, 1920), (800, 480), (1920, 480), (640, 400) };

        /// <summary>
        /// Every page on every size in both styles, with a race, a practice and nothing at all: no tile fails, nothing sticks
        /// out, everything can be read, and no name of a driver is on it.
        /// </summary>
        static void Drawn()
        {
            var made = new[] { false, true }.AsParallel().Select(practice => vibeRacingDashboards.Program.Demo(practice)).ToArray();
            var race = made.First(x => x.Service.Latest.IsRace); var practice = made.First(x => !x.Service.Latest.IsRace);
            Equal("demo levert een race en een training", true, race.Service.Latest.Player != null && practice.Service.Latest.Player != null);
            var snaps = new[] { ("race", race.Service.Latest, race.Laps), ("training", practice.Service.Latest, practice.Laps), ("leeg", new RaceSnapshot { Connected = true }, new LapLog()) };
            var names = race.Service.Latest.Cars.Concat(practice.Service.Latest.Cars).SelectMany(c => new[] { c.Name, c.ShortName }).Where(n => !string.IsNullOrEmpty(n)).Distinct().ToArray();
            Equal("demo heeft namen om op te letten", true, names.Length > 20);
            foreach (var (what, s, laps) in snaps)
                foreach (var style in new[] { WidgetStyle.Klasse, WidgetStyle.Focus })
                    foreach (var p in Enum.GetValues<Page>())
                        foreach (var (w, h) in Screen)
                        {
                            var view = new DashView { Fixed = p, Laps = laps, Look = style };
                            view.Measure(new System.Windows.Size(w, h));
                            view.Arrange(new System.Windows.Rect(0, 0, w, h));
                            view.Update(s, true);
                            string at = p + " " + w + "x" + h + " " + style + " " + what + ": ";
                            foreach (var (tile, _) in view.Tiles)
                            {
                                Equal(at + tile.Label + " zonder fout", false, tile.Failed);
                                // a size nobody has a screen of may shrink a little more
                                if (tile.Over > 1 && w >= 800) Equal(at + tile.Label + " past (px te groot)", 0, (int)Math.Ceiling(tile.Over));
                                var texts = tile.Drawn.Ops.Where(o => o.Kind == OpKind.Text).ToList();
                                Equal(at + tile.Label + " tekent iets", true, texts.Count > 0 || tile.Label == "Radar" || tile.Label == "Track map");
                                // the big dashboards are for a normal screen, only Driving is made for a small one
                                bool driving = p is Page.Race or Page.Qualify or Page.Pit;
                                float small = texts.Count > 0 ? texts.Min(o => o.FontSize) : 99, least = driving && w >= 800 ? 6.9f : Math.Min(w, h) >= 1080 ? 9.5f : w >= 1366 && h >= 768 ? 6.9f : 0;
                                if (small < least) Equal(at + tile.Label + " leesbaar (kleinste letter " + texts.First(o => o.FontSize == small).Text + ")", least.ToString("0.0"), small.ToString("0.0"));
                                if (texts.Any(o => names.Any(n => o.Text.Contains(n)))) Equal(at + tile.Label + " zonder namen", "", texts.First(o => names.Any(n => o.Text.Contains(n))).Text);
                            }
                        }
            foreach (var m in made) m.Service.Dispose();
        }

        /// <summary>The notice about a new release, with a made-up one: never GitHub itself.</summary>
        static void Updates()
        {
            string dir = Path.Combine(Path.GetTempPath(), "vibeRacingDashboards-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string feed = Path.Combine(dir, "feed.json");
            void Feed(string json) { File.WriteAllText(feed, json); }
            UpdateInfo Find(string mine) { UpdateInfo i = null; Pump(async () => i = await UpdateCheck.FindAsync("c4seum/vibeRacingDashboards", mine)); return i; }
            const string Page = "https://github.com/c4seum/vibeRacingDashboards/releases/tag/v2026.53.1";
            try
            {
                using (var dev = new UpdateWatch("c4seum/vibeRacingDashboards", "2026.52.1", () => false, i => { }))
                    Equal("DEV kijkt niet, een release wel", !BuildInfo.IsDev, dev.Active);

                UpdateCheck.FeedOverride = feed;
                Equal("geen antwoord", null, Find("2026.52.1"));
                Feed("{ \"tag_name\": \"v2026.53.1\", \"html_url\": \"" + Page + "\" }");
                Equal("nieuwere release", "2026.53.1 " + Page, Find("2026.52.1") is UpdateInfo n ? n.Version + " " + n.Url : null);
                Equal("nieuw jaar gaat voor de week", null, Find("2027.1.1"));
                Equal("tweede versie in een week", "2026.53.1", Find("2026.52.12")?.Version);
                Equal("dezelfde versie", null, Find("2026.53.1"));
                Feed("{ \"tag_name\": \"v2026.53.1\", \"html_url\": \"file:///C:/x.exe\" }");
                Equal("alleen een gewone webpagina", "https://github.com/c4seum/vibeRacingDashboards/releases/latest", Find("2026.52.1")?.Url);
                Feed("{ \"tag_name\": \"v2026.53.1\", \"prerelease\": true }");
                Equal("een proefversie telt niet", null, Find("2026.52.1"));
                Feed("{ kapot");
                Equal("onleesbaar antwoord", null, Find("2026.52.1"));

                Equal("iRacing uit", false, UpdateWatch.Racing(false, new RaceSnapshot()));
                Equal("sessie laadt nog", true, UpdateWatch.Racing(true, new RaceSnapshot()));
                Equal("training", false, UpdateWatch.Racing(true, new RaceSnapshot { Connected = true }));
                Equal("race", true, UpdateWatch.Racing(true, new RaceSnapshot { Connected = true, IsRace = true }));

                Feed("{ \"tag_name\": \"v2026.53.1\", \"html_url\": \"" + Page + "\" }");
                using var data = new TelemetryService { Mode = SourceMode.IRacing };   // not started
                using var module = DashboardModule.Open(data, null, null, Path.Combine(dir, "dashboards"));
                var list = new DashboardList(module);
                bool race = true; int told = 0;
                using var watch = new UpdateWatch("c4seum/vibeRacingDashboards", "2026.52.1", () => race, i => { told++; list.ShowUpdate(i); });
                TimeSpan wait = default;
                Pump(async () => wait = await watch.Look());
                Equal("tijdens een race niet kijken", "0 " + UpdateWatch.AfterRace, told + " " + wait);
                Equal("geen melding zonder nieuwe versie", false, Texts(list).Any(t => t.Contains("available")));
                race = false;
                Pump(async () => { wait = await watch.Look(); await watch.Look(); });
                Equal("na de race wel, en één keer", "1 " + UpdateWatch.Next, told + " " + wait);
                Equal("melding in de lijst", true, Texts(list).Contains("Version 2026.53.1 is available.") && Texts(list).Contains("Download page"));
            }
            finally
            {
                UpdateCheck.FeedOverride = null;
                Directory.Delete(dir, true);
            }
        }

        /// <summary>Runs it like the program does: on the UI thread, which goes on while it waits.</summary>
        static void Pump(Func<Task> what)
        {
            var frame = new System.Windows.Threading.DispatcherFrame();
            Exception wrong = null;
            System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke((Action)(async () =>
            {
                try { await what(); } catch (Exception ex) { wrong = ex; }
                frame.Continue = false;
            }));
            System.Windows.Threading.Dispatcher.PushFrame(frame);
            if (wrong != null) throw new Exception("Fout in een test", wrong);
        }

        /// <summary>Everything that is written in it.</summary>
        static List<string> Texts(System.Windows.DependencyObject o)
        {
            var all = new List<string>();
            void See(object x)
            {
                if (x is System.Windows.Controls.TextBlock t) all.Add(t.Text);
                if (x is System.Windows.Controls.Button { Content: string s }) all.Add(s);
                if (x is System.Windows.DependencyObject d) foreach (object c in System.Windows.LogicalTreeHelper.GetChildren(d)) See(c);
            }
            See(o);
            return all;
        }

        /// <summary>Two programs with the same dashboards would write the same settings.</summary>
        static void OneAtATime()
        {
            string dir = Path.Combine(Path.GetTempPath(), "vibeRacingDashboards-test-" + Guid.NewGuid().ToString("N"));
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
