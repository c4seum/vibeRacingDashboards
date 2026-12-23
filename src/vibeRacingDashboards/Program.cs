using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.Data.Engine;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboards
{
    /// <summary>
    /// Options: --demo (a made-up race), --data FOLDER (settings and log somewhere else, for tests),
    /// --update-feed FILE-OR-URL (a made-up release, to see the notice about a new version; also in a DEV build),
    /// --snapshot FOLDER [PAGE] (draws every page, or one, with demo data, and the list, to PNG files and stops),
    /// --previews FOLDER (the pictures in the list).
    /// </summary>
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            string Value(string option) { int i = Array.IndexOf(args, option); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            string data = Value("--data");
            string folder = data ?? DashboardModule.DefaultFolder;

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            Look(app);
            string snapshots = Value("--snapshot");
            if (snapshots != null) return Snapshots(snapshots, args.Length > Array.IndexOf(args, "--snapshot") + 2 ? args[Array.IndexOf(args, "--snapshot") + 2] : null);
            if (Value("--previews") is string previews) return Previews(previews);

            // the sim goes first
            try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception) { }

            app.DispatcherUnhandledException += (s, e) => { Log.Write("Error: " + e.Exception); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("Stopped by an error: " + e.ExceptionObject);

            Window main = null;
            void Front() { if (main == null) return; if (main.WindowState == WindowState.Minimized) main.WindowState = WindowState.Normal; main.Activate(); }
            using var module = DashboardModule.Open(null, Front, () => main?.Close(), folder);
            if (module == null) return 0;   // the running one shows its window
            module.Demo = args.Contains("--demo");
            var list = new DashboardList(module);
            main = new Window { Title = BuildInfo.IsDev ? DashboardModule.AppName : DashboardModule.AppName + " " + DashboardModule.Version, Content = list, Width = 1180, Height = 880, MinWidth = 420, MinHeight = 360, WindowStartupLocation = WindowStartupLocation.CenterScreen, UseLayoutRounding = true, Icon = DashWindow.AppIcon };
            main.SourceInitialized += (s, e) => vibeRacingOverlays.App.UI.ThemeManager.ApplyTitleBar(main);
            main.SetResourceReference(Control.BackgroundProperty, "Bg");
            // before the windows of the dashboards close by themselves: that would count as closed by the user
            main.Closing += (s, e) => module.Dispose();
            app.SessionEnding += (s, e) => module.Dispose();
            // the dashboards from last time are back: the list then only waits in the taskbar
            if (module.Start() > 0) { main.WindowState = WindowState.Minimized; main.ShowActivated = false; }
            // here and not in the module: inside another program that one tells about new versions
            UpdateCheck.FeedOverride = Value("--update-feed");
            using var updates = new UpdateWatch(Repository, DashboardModule.Version, () => module.Racing, list.ShowUpdate);
            app.Run(main);
            return 0;
        }

        const string Repository = "c4seum/vibeRacingDashboards";

        /// <summary>The colours and controls of the overlays, for when no other program provides them.</summary>
        static void Look(Application app)
        {
            foreach (string part in new[] { "Themes/Dark.xaml", "UI/Styles.xaml" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(BuildInfo.Resources + part) });
        }

        static readonly (int W, int H)[] Sizes = { (2560, 1440), (1920, 1080), (1080, 1920), (800, 480), (1920, 480) };

        /// <summary>The demo after ten minutes, and the laps until then.</summary>
        internal static (TelemetryService Service, LapLog Laps) Demo(bool practice)
        {
            var t = new TelemetryService { Mode = SourceMode.Demo, DemoEvents = true, DemoPractice = practice };
            var laps = new LapLog();
            t.Start();
            var stop = DateTime.UtcNow.AddSeconds(60);
            while (t.Latest.SessionTime < 600.5 && DateTime.UtcNow < stop) { laps.See(t.Latest); Thread.Sleep(10); }
            laps.See(t.Latest);
            return (t, laps);
        }

        static int Snapshots(string folder, string only)
        {
            Directory.CreateDirectory(folder);
            foreach (bool practice in new[] { false, true })
            {
                var (t, laps) = Demo(practice);
                using var end = t;
                var s = t.Latest;
                if (!s.Connected) return 1;
                foreach (Page p in practice ? new[] { Page.Qualify } : new[] { Page.Overview, Page.Field, Page.Strategy, Page.Track, Page.Car, Page.Race, Page.Pit })
                {
                    if (only != null && !p.ToString().Equals(only, StringComparison.OrdinalIgnoreCase)) continue;
                    if (p == Page.Pit) MakePitStop(s);
                    foreach (var (w, h) in Sizes) Save(Render(s, laps, p, w, h, WidgetStyle.Klasse), Path.Combine(folder, p.ToString().ToLowerInvariant() + "-" + w + "x" + h + ".png"));
                    Save(Render(s, laps, p, 1920, 1080, WidgetStyle.Focus), Path.Combine(folder, p.ToString().ToLowerInvariant() + "-focus.png"));
                }
            }
            return List(Path.Combine(folder, "list.png"));
        }

        static int Previews(string folder)
        {
            Directory.CreateDirectory(folder);
            var (t, laps) = Demo(false);
            using var end = t;
            foreach (var d in Pages.Dashboards) Save(Render(t.Latest, laps, Pages.Of(d) ?? Page.Race, 1280, 720, WidgetStyle.Klasse, false), Path.Combine(folder, d.ToString().ToLowerInvariant() + ".png"));
            return 0;
        }

        /// <summary>The list, without putting a window on screen.</summary>
        static int List(string file)
        {
            string temp = Path.Combine(Path.GetTempPath(), "vibeRacingDashboards-" + Guid.NewGuid().ToString("N"));
            using (var module = DashboardModule.Open(null, () => { }, () => { }, temp))
            {
                var list = new DashboardList(module);
                list.Fill();
                list.Measure(new Size(1280, 860)); list.Arrange(new Rect(0, 0, 1280, 860)); list.UpdateLayout();
                var bmp = new RenderTargetBitmap(1280, 860, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(list);
                Save(bmp, file);
            }
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
            return 0;
        }

        /// <summary>The demo's own stop is far away: a moment halfway the pit lane.</summary>
        static void MakePitStop(RaceSnapshot s)
        {
            s.PitAssist = new PitAssistInfo { Phase = PitPhase.Lane, Metres = 85, Speed = 17.6f, Speeding = true };
            s.Car.Speed = 17.6f; s.Car.PitServiceFlags = 0x1C; s.Car.PitServiceFuel = 45;
            s.Player.OnPitRoad = true; s.Player.PitLaneTime = 7.4;
        }

        internal static RenderTargetBitmap Render(RaceSnapshot s, LapLog laps, Page p, int w, int h, WidgetStyle style, bool demo = true)
        {
            var view = new DashView { Fixed = p, Laps = laps, Look = style };
            void Layout() { view.Measure(new Size(w, h)); view.Arrange(new Rect(0, 0, w, h)); view.UpdateLayout(); }
            Layout();
            view.Update(s, demo);
            Layout();
            var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(view);
            return bmp;
        }

        static void Save(BitmapSource b, string file)
        {
            var e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(b));
            using var f = File.Create(file);
            e.Save(f);
        }
    }
}
