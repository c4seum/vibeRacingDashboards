using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.UI;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboards
{
    /// <summary>
    /// The window of one dashboard: an ordinary, opaque window, or without a frame filling the chosen screen. It never takes
    /// the focus by itself and is never on top, so it stays out of the way of the sim.
    /// </summary>
    sealed class DashWindow : Window
    {
        readonly DashboardModule module;
        readonly DashView view = new DashView();
        bool hiddenByUs;
        public readonly Dash Dash;

        /// <summary>For the taskbar, also when another program shows the dashboards.</summary>
        internal static readonly ImageSource AppIcon = BitmapFrame.Create(new Uri("pack://application:,,,/vibeRacingDashboards;component/app.ico"));

        public DashWindow(DashboardModule module, Dash dash)
        {
            this.module = module;
            Dash = dash;
            view.Laps = module.Laps;
            SetPage();
            Title = Pages.Name(dash);
            Icon = AppIcon;
            Content = view;
            Background = Theme.BackBrush;
            ShowActivated = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = 1120; Height = 660; MinWidth = 320; MinHeight = 240;
            UseLayoutRounding = true;
            ContextMenu = new ContextMenu();
            ContextMenuOpening += (s, e) => FillMenu();
            MouseDoubleClick += (s, e) => { if (e.ChangedButton == MouseButton.Left) ToggleFullScreen(); };
            KeyDown += OnKey;
            // the processor draws it, so the graphics card is left to iRacing: 0% instead of 0.5 to 1.3% of the card, for
            // 3 to 17% of one processor core (full screen on 2560x1440, demo race). The overlays do the same
            SourceInitialized += (s, e) => { ((HwndSource)PresentationSource.FromVisual(this)).CompositionTarget.RenderMode = RenderMode.SoftwareOnly; ThemeManager.ApplyTitleBar(this); StartPosition(); Apply(); };
        }

        DashSettings Settings { get { return module.Settings(Dash); } }
        IntPtr Handle { get { return new WindowInteropHelper(this).Handle; } }

        public void Tick(RaceSnapshot s, bool demo)
        {
            if (WindowState != WindowState.Minimized) view.Update(s, demo);
        }

        void SetPage() { view.Fixed = Dash == Dash.Driving ? Settings.Page : Pages.Of(Dash); }

        /// <summary>The first time next to the main screen, if there is room: you probably race on that one. Each one a bit lower, so none hides another.</summary>
        void StartPosition()
        {
            var screens = Screens.All();
            var s = screens.FirstOrDefault(x => x.Id == Settings.Screen) ?? screens.FirstOrDefault(x => !x.Primary) ?? screens.FirstOrDefault();
            if (s == null) return;
            int step = (int)Dash * s.Height / 40;
            Screens.Move(Handle, s.Left + s.Width / 10 + step, s.Top + s.Height / 10 + step, s.Width * 7 / 10, s.Height * 7 / 10);
        }

        /// <summary>Another place was chosen.</summary>
        public void Placed()
        {
            Apply();
            if (!Settings.FullScreen) StartPosition();
        }

        public void Apply()
        {
            var (place, screen) = Screens.Decide(Settings, Screens.All());
            view.Look = module.Look;
            string title = Pages.Name(Dash) + (module.Demo ? " (demo)" : "");
            view.SetHint(module.Problem ?? "Right-click to choose a screen");
            if (place == Place.Hide)
            {
                hiddenByUs = true;
                Title = title + ": screen " + Settings.ScreenName + " not found";
                view.SetHint("The chosen screen (" + Settings.ScreenName + ") is not connected. Right-click to choose another one");
                // with its frame back, so whoever opens it from the taskbar can move and close it
                Frame(false);
                WindowState = WindowState.Minimized;
                return;
            }
            Title = title;
            if (hiddenByUs) { hiddenByUs = false; WindowState = WindowState.Normal; }
            Frame(place == Place.FullScreen);
            if (place != Place.FullScreen) return;
            WindowState = WindowState.Normal;
            void Fill() { Screens.Move(Handle, screen.Left, screen.Top, screen.Width, screen.Height); }
            Fill();
            // a screen with another scaling makes WPF resize the window once more
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)Fill);
        }

        void Frame(bool fullScreen)
        {
            WindowStyle = fullScreen ? WindowStyle.None : WindowStyle.SingleBorderWindow;
            ResizeMode = fullScreen ? ResizeMode.NoResize : ResizeMode.CanResize;
        }

        /// <summary>The screen the window is on now.</summary>
        ScreenInfo Current(List<ScreenInfo> all)
        {
            var p = PointToScreen(new Point(ActualWidth / 2, ActualHeight / 2));
            return all.FirstOrDefault(s => p.X >= s.Left && p.X < s.Left + s.Width && p.Y >= s.Top && p.Y < s.Top + s.Height) ?? all.FirstOrDefault();
        }

        void ToggleFullScreen() { module.Place(Dash, Settings.FullScreen ? null : Current(Screens.All())); }

        void ChoosePage(Page? p) { Settings.Page = p; SetPage(); module.Save(); }

        void OnKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F11) ToggleFullScreen();
            else if (e.Key == Key.Escape && Settings.FullScreen) ToggleFullScreen();
            else if (Dash == Dash.Driving && Pages.Keys.FirstOrDefault(k => k.Digit == e.Key || k.Pad == e.Key) is { Name: not null } key) ChoosePage(key.Page);
            else return;
            e.Handled = true;
        }

        void FillMenu()
        {
            var m = ContextMenu;
            m.Items.Clear();
            MenuItem Item(ItemsControl to, string text, bool on, Action click, string key = "")
            {
                var i = new MenuItem { Header = text, IsChecked = on, InputGestureText = key };
                if (click != null) i.Click += (s, e) => click();
                to.Items.Add(i);
                return i;
            }
            var screens = Item(m, "Fill a screen", false, null);
            foreach (var s in Screens.All()) Item(screens, s.Label, Settings.FullScreen && s.Id == Settings.Screen, () => module.Place(Dash, s));
            Item(m, "Full screen", Settings.FullScreen, ToggleFullScreen, "F11");
            if (Dash == Dash.Driving)
            {
                m.Items.Add(new Separator());
                foreach (var k in Pages.Keys) Item(m, k.Name, Settings.Page == k.Page, () => ChoosePage(k.Page), k.Digit.ToString().Substring(1));
            }
            m.Items.Add(new Separator());
            foreach (var d in Pages.Dashboards) if (d != Dash) Item(m, Pages.Name(d), module.IsOpen(d), () => { if (module.IsOpen(d)) module.Close(d); else module.Show(d); });
            m.Items.Add(new Separator());
            var look = Item(m, "Style", false, null);
            foreach (var s in new[] { WidgetStyle.Klasse, WidgetStyle.Focus }) Item(look, s.ToString(), module.Look == s, () => module.Look = s);
            Item(m, "Demo race", module.Demo, () => module.Demo = !module.Demo);
            Item(m, "Close", false, Close);
        }

        public void BringUp()
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }
    }
}
