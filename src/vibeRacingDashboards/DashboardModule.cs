using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.Data.Engine;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboards
{
    /// <summary>
    /// All dashboards with their windows and settings. This program puts a window with the list around it; another program can
    /// run the same dashboards on its own telemetry and show the list on a page. Make and use it on the UI thread.
    /// </summary>
    public sealed class DashboardModule : IDisposable
    {
        readonly string file;
        readonly bool shared;
        readonly TelemetryService telemetry;
        TelemetryService demo;
        readonly DispatcherTimer timer;
        readonly Dictionary<Dash, DashWindow> windows = new Dictionary<Dash, DashWindow>();
        readonly Mutex one;
        readonly DashFile settings;

        /// <summary>Said to the user: the settings could not be read. Null = fine.</summary>
        public string Problem { get; }

        /// <summary>A dashboard was opened, closed or put on another screen.</summary>
        public event Action Changed;

        /// <summary>vibeRacingDashboards, or with DEV behind it: a DEV build never touches the settings of an installed release.</summary>
        public static string AppName { get { return BuildInfo.IsDev ? "vibeRacingDashboards DEV" : "vibeRacingDashboards"; } }

        /// <summary>Like 2026.52.1.</summary>
        public static string Version { get { return typeof(DashboardModule).Assembly.GetName().Version.ToString(3); } }

        /// <summary>The folder of the program itself, also when it runs inside another one: the same dashboards both ways.</summary>
        public static string DefaultFolder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), BuildInfo.IsDev ? "vibeRacingDashboards-dev" : "vibeRacingDashboards"); } }

        /// <summary>The name of the lock, signals and settings that belong to a folder.</summary>
        internal static string LockName(string folder) { return @"Local\vibeRacingDashboards-" + Path.GetFullPath(folder).TrimEnd('\\').ToLowerInvariant().Replace('\\', '/'); }

        /// <summary>Null when the dashboards of this folder already run, here or in another program: two would write the same settings.
        /// The running one is then asked to show itself.</summary>
        /// <param name="telemetry">Null = its own.</param>
        /// <param name="show">Another start asks to come to the front.</param>
        /// <param name="exit">Another program asks to stop.</param>
        public static DashboardModule Open(TelemetryService telemetry, Action show, Action exit, string folder = null)
        {
            folder ??= DefaultFolder;
            var one = new Mutex(true, LockName(folder), out bool first);
            if (!first) { one.Dispose(); Signal(folder, "-show"); return null; }
            var m = new DashboardModule(telemetry, folder, one);
            m.On(LockName(folder) + "-show", show);
            m.On(LockName(folder) + "-exit", exit);
            // the installer and the script for the DEV build only know the process
            m.On(@"Local\vibeRacingDashboards-exit-" + Environment.ProcessId, exit);
            return m;
        }

        readonly List<(EventWaitHandle Event, RegisteredWaitHandle Wait)> requests = new List<(EventWaitHandle, RegisteredWaitHandle)>();

        void On(string name, Action what)
        {
            var e = new EventWaitHandle(false, EventResetMode.AutoReset, name);
            requests.Add((e, ThreadPool.RegisterWaitForSingleObject(e, (s, late) => timer.Dispatcher.BeginInvoke(what), null, -1, false)));
        }

        static bool Signal(string folder, string what)
        {
            if (!EventWaitHandle.TryOpenExisting(LockName(folder) + what, out var e)) return false;
            using (e) return e.Set();
        }

        /// <summary>The dashboards of this folder run, here or in another program.</summary>
        public static bool Running(string folder = null)
        {
            if (!Mutex.TryOpenExisting(LockName(folder ?? DefaultFolder), out var m)) return false;
            m.Dispose();
            return true;
        }

        /// <summary>Asks the program that runs them to stop.</summary>
        public static bool AskToStop(string folder = null) { return Signal(folder ?? DefaultFolder, "-exit"); }

        DashboardModule(TelemetryService telemetry, string folder, Mutex one)
        {
            this.one = one;
            Log.Open(folder);
            file = Path.Combine(folder, "dashboards.json");
            settings = DashFile.Load(file, out string problem);
            Problem = problem;
            shared = telemetry != null;
            // never SourceMode.Auto: that shows a made-up race when iRacing isn't running
            this.telemetry = telemetry ?? new TelemetryService { Mode = SourceMode.IRacing, StoreFolder = Path.Combine(folder, "measured") };
            if (!shared) this.telemetry.Start();
            timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(50) };
            timer.Tick += (s, e) => { var now = Latest; Laps.See(now); foreach (var w in windows.Values) w.Tick(now, Demo); };
            SystemEvents.DisplaySettingsChanged += OnDisplays;
        }

        /// <summary>Opens the dashboards that were on screen the last time. Returns how many.</summary>
        public int Start()
        {
            foreach (var d in Pages.Dashboards) if (settings.Of(d).Open) Show(d);
            return windows.Count;
        }

        /// <summary>The laps driven while a dashboard was open.</summary>
        internal readonly LapLog Laps = new LapLog();

        /// <summary>Klasse or Focus, for all dashboards.</summary>
        internal WidgetStyle Look
        {
            get { return settings.Style == WidgetStyle.Focus ? WidgetStyle.Focus : WidgetStyle.Klasse; }
            set { if (value == Look) return; settings.Style = value; foreach (var w in windows.Values) w.Apply(); Save(); }
        }

        RaceSnapshot Latest { get { return (demo ?? telemetry).Latest; } }

        /// <summary>In iRacing itself, so the demo doesn't count.</summary>
        internal bool Racing { get { return UpdateWatch.Racing(telemetry); } }

        /// <summary>A made-up race on all dashboards. Not saved: a real race never starts with made-up data.</summary>
        public bool Demo
        {
            get { return demo != null; }
            set
            {
                if (value == Demo) return;
                if (value) { demo = new TelemetryService { Mode = SourceMode.Demo, DemoEvents = true }; demo.Start(); }
                else { demo.Dispose(); demo = null; }
                foreach (var w in windows.Values) w.Apply();
                Changed?.Invoke();
            }
        }

        /// <summary>The list with all dashboards. It takes its colours from the program around it, see <see cref="DashboardList"/>.</summary>
        public FrameworkElement CreateList() { return new DashboardList(this); }

        /// <summary>How many are on screen.</summary>
        public int OpenCount { get { return windows.Count; } }

        internal DashSettings Settings(Dash d) { return settings.Of(d); }
        internal bool IsOpen(Dash d) { return windows.ContainsKey(d); }
        internal void Save() { settings.Save(file); Changed?.Invoke(); }

        internal void Show(Dash d)
        {
            if (windows.TryGetValue(d, out var there)) { there.BringUp(); return; }
            var w = new DashWindow(this, d);
            windows[d] = w;
            // closed by the user, so it stays away the next time
            w.Closed += (s, e) =>
            {
                windows.Remove(d);
                if (windows.Count == 0) timer.Stop();
                if (disposed) return;
                settings.Of(d).Open = false;
                Save();
            };
            settings.Of(d).Open = true;
            w.Show();
            timer.Start();
            Save();
        }

        internal void Close(Dash d) { if (windows.TryGetValue(d, out var w)) w.Close(); }

        /// <summary>Puts a dashboard on a screen (null = an ordinary window), open or not.</summary>
        internal void Place(Dash d, ScreenInfo s)
        {
            var x = settings.Of(d);
            x.FullScreen = s != null;
            if (s != null) { x.Screen = s.Id; x.ScreenName = s.Name; }
            if (windows.TryGetValue(d, out var w)) w.Placed();
            Save();
        }

        void OnDisplays(object sender, EventArgs e)
        {
            // comes on a thread of its own
            timer.Dispatcher.BeginInvoke((Action)(() => { if (disposed) return; foreach (var w in windows.Values) if (settings.Of(w.Dash).FullScreen) w.Apply(); Changed?.Invoke(); }));
        }

        bool disposed;

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;   // from here closing a window doesn't mean the user closed it
            timer.Stop();
            SystemEvents.DisplaySettingsChanged -= OnDisplays;
            foreach (var w in windows.Values.ToList()) w.Close();
            demo?.Dispose();
            if (!shared) telemetry.Dispose();
            foreach (var r in requests) { r.Wait.Unregister(null); r.Event.Dispose(); }
            one.ReleaseMutex();
            one.Dispose();
        }
    }
}
