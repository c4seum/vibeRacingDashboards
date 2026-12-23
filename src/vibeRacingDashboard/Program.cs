using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using vibeRacingOverlays.Data.Engine;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboard
{
    /// <summary>
    /// Options: --demo (a made-up race), --data FOLDER (settings and log somewhere else, for tests),
    /// --snapshot FOLDER (draws every page with demo data, and the list, to PNG files and stops).
    /// </summary>
    static class Program
    {
        const string Name = "vibeRacingDashboard";

        [STAThread]
        static int Main(string[] args)
        {
            string Value(string option) { int i = Array.IndexOf(args, option); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            string data = Value("--data");
            string folder = data ?? DashboardModule.DefaultFolder;

            string snapshots = Value("--snapshot");
            if (snapshots != null) return Snapshots(snapshots);

            // the sim goes first
            try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception) { }

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.Resources.MergedDictionaries.Add(Look());
            app.DispatcherUnhandledException += (s, e) => { Log.Write("Fout: " + e.Exception); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("Gestopt door een fout: " + e.ExceptionObject);

            Window main = null;
            void Front() { if (main == null) return; if (main.WindowState == WindowState.Minimized) main.WindowState = WindowState.Normal; main.Activate(); }
            using var module = DashboardModule.Open(null, Front, () => main?.Close(), folder);
            if (module == null) return 0;   // the running one shows its window
            module.Demo = args.Contains("--demo");
            main = new Window { Title = Name, Content = module.CreateList(), Width = 1080, Height = 800, MinWidth = 420, MinHeight = 360, WindowStartupLocation = WindowStartupLocation.CenterScreen, UseLayoutRounding = true };
            main.SetResourceReference(Control.BackgroundProperty, "Bg");
            // before the windows of the dashboards close by themselves: that would count as closed by the user
            main.Closing += (s, e) => module.Dispose();
            app.SessionEnding += (s, e) => module.Dispose();
            // the dashboards from last time are back: the list then only waits in the taskbar
            if (module.Start() > 0) { main.WindowState = WindowState.Minimized; main.ShowActivated = false; }
            app.Run(main);
            return 0;
        }

        /// <summary>The colours and controls of the list, for when no other program provides them.</summary>
        static ResourceDictionary Look() { return new ResourceDictionary { Source = new Uri("pack://application:,,,/vibeRacingDashboard;component/Look.xaml") }; }

        static readonly (int W, int H)[] Sizes = { (2560, 1440), (1920, 1080), (1080, 1920), (800, 480), (1920, 480) };

        static int Snapshots(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (bool practice in new[] { false, true })
            {
                using var t = new TelemetryService { Mode = SourceMode.Demo, DemoEvents = true, DemoPractice = practice };
                t.Start();
                var stop = DateTime.UtcNow.AddSeconds(60);
                while (t.Latest.SessionTime < 600.5 && DateTime.UtcNow < stop) Thread.Sleep(50);
                var s = t.Latest;
                if (!s.Connected) return 1;
                foreach (Page p in practice ? new[] { Page.Qualify } : new[] { Page.Overview, Page.Field, Page.Strategy, Page.Track, Page.Car, Page.Race, Page.Pit })
                {
                    if (p == Page.Pit) MakePitStop(s);
                    foreach (var (w, h) in Sizes) Save(Render(s, p, w, h), Path.Combine(folder, p.ToString().ToLowerInvariant() + "-" + w + "x" + h + ".png"));
                }
            }
            return List(Path.Combine(folder, "lijst.png"));
        }

        /// <summary>The list, without putting a window on screen.</summary>
        static int List(string file)
        {
            var app = new Application();
            app.Resources.MergedDictionaries.Add(Look());
            string temp = Path.Combine(Path.GetTempPath(), "vibeRacingDashboard-" + Guid.NewGuid().ToString("N"));
            using (var module = DashboardModule.Open(null, () => { }, () => { }, temp))
            {
                var list = new DashboardList(module);
                list.Fill();
                list.Measure(new Size(1080, 800)); list.Arrange(new Rect(0, 0, 1080, 800)); list.UpdateLayout();
                var bmp = new RenderTargetBitmap(1080, 800, 96, 96, PixelFormats.Pbgra32);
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

        static RenderTargetBitmap Render(RaceSnapshot s, Page p, int w, int h)
        {
            var view = new DashView { Fixed = p };
            void Layout() { view.Measure(new Size(w, h)); view.Arrange(new Rect(0, 0, w, h)); view.UpdateLayout(); }
            Layout();
            view.Update(s, true);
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
