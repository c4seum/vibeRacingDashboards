using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;

namespace vibeRacingDashboards
{
    /// <summary>
    /// A card for every dashboard: a picture of it, on which screen it goes, open and close. The colours and controls are
    /// those of the editor of vibeRacingOverlays (Themes, UI\Styles.xaml); the program around it has to load them.
    /// </summary>
    sealed class DashboardList : UserControl
    {
        const double CardWidth = 330;
        readonly DashboardModule module;
        readonly UniformGrid cards = new UniformGrid { Margin = new Thickness(18, 4, 18, 18), VerticalAlignment = VerticalAlignment.Top };
        readonly CheckBox demo = new CheckBox { Content = "Demo race", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 0, 0), ToolTip = "Fills all dashboards with a made-up race, to try them without iRacing" };
        readonly Dictionary<WidgetStyle, RadioButton> styles = new Dictionary<WidgetStyle, RadioButton>();
        readonly ContentControl notice = new ContentControl { Focusable = false };
        bool filling;

        public DashboardList(DashboardModule module)
        {
            this.module = module;
            SetResourceReference(BackgroundProperty, "Bg");
            SetResourceReference(ForegroundProperty, "Fg");
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            FontSize = 13;

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            right.Children.Add(Muted("Style", new Thickness(0, 0, 10, 0)));
            var segment = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var s in new[] { WidgetStyle.Klasse, WidgetStyle.Focus })
            {
                var b = new RadioButton { Content = s.ToString(), GroupName = "dashboard style", ToolTip = s == WidgetStyle.Klasse ? "Class, position and pit stops in blocks of colour" : "The key number stands out, the rest is quiet" };
                b.SetResourceReference(StyleProperty, "Segment");
                b.Checked += (x, e) => { if (!filling) module.Look = s; };
                styles[s] = b;
                segment.Children.Add(b);
            }
            var frame = new Border { Child = segment, CornerRadius = new CornerRadius(6), Padding = new Thickness(2) };
            frame.SetResourceReference(Border.BackgroundProperty, "Field");
            right.Children.Add(frame);
            demo.Click += (s, e) => module.Demo = demo.IsChecked == true;
            right.Children.Add(demo);

            var top = new DockPanel { Margin = new Thickness(26, 22, 26, 12) };
            DockPanel.SetDock(right, Dock.Right);
            top.Children.Add(right);
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = "Dashboards", FontSize = 24, FontWeight = FontWeights.SemiBold });
            text.Children.Add(Muted(module.Problem ?? "Put them on a second screen or in a window. Right-click a dashboard for its menu.", new Thickness(0, 3, 20, 0)));
            top.Children.Add(text);

            var all = new DockPanel();
            DockPanel.SetDock(top, Dock.Top);
            all.Children.Add(top);
            DockPanel.SetDock(notice, Dock.Top);
            all.Children.Add(notice);
            all.Children.Add(new ScrollViewer { Content = cards, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            Content = all;
            cards.SizeChanged += (s, e) => { int fit = (int)(cards.ActualWidth / CardWidth); cards.Columns = fit >= 6 ? 6 : Math.Clamp(fit, 1, 3); };
            // only while it can be seen: a program holds on to pages that aren't shown
            Loaded += (s, e) => { module.Changed -= Fill; module.Changed += Fill; Fill(); };
            Unloaded += (s, e) => module.Changed -= Fill;
        }

        static TextBlock Muted(string text, Thickness margin)
        {
            var t = new TextBlock { Text = text, Margin = margin, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            t.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
            return t;
        }

        /// <summary>A line above the cards: there is a newer release, with a button to its download page.</summary>
        internal void ShowUpdate(UpdateInfo info)
        {
            var button = new Button { Content = "Download page", Height = 28, Padding = new Thickness(12, 0, 12, 0) };
            button.Click += (s, e) => UpdateCheck.Open(info);
            var line = new DockPanel();
            DockPanel.SetDock(button, Dock.Right);
            line.Children.Add(button);
            line.Children.Add(new TextBlock { Text = "Version " + info.Version + " is available.", TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
            var card = new Border { Child = line, Margin = new Thickness(26, 0, 26, 8), Padding = new Thickness(14, 8, 8, 8), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1) };
            card.SetResourceReference(Border.BackgroundProperty, "Card");
            card.SetResourceReference(Border.BorderBrushProperty, "CardBorder");
            notice.Content = card;
        }

        internal void Fill()
        {
            filling = true;
            demo.IsChecked = module.Demo;
            styles[module.Look].IsChecked = true;
            // the keyboard stays on the button you pressed
            string focus = System.Windows.Input.Keyboard.FocusedElement is FrameworkElement f && cards.IsAncestorOf(f) ? f.Name : null;
            cards.Children.Clear();
            var screens = Screens.All();
            foreach (var d in Pages.Dashboards) cards.Children.Add(Card(d, screens, focus));
            filling = false;
        }

        /// <summary>A picture of the dashboard with the demo race, made with --previews.</summary>
        static ImageSource Picture(Dash d)
        {
            var b = new BitmapImage(new Uri("pack://application:,,,/vibeRacingDashboards;component/Previews/" + d.ToString().ToLowerInvariant() + ".png"));
            b.Freeze();
            return b;
        }

        UIElement Card(Dash d, List<ScreenInfo> screens, string focus)
        {
            bool open = module.IsOpen(d);
            var set = module.Settings(d);

            var picture = new Border { CornerRadius = new CornerRadius(7, 7, 0, 0), Background = new ImageBrush(Picture(d)) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top }, Cursor = System.Windows.Input.Cursors.Hand };
            RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
            picture.SizeChanged += (s, e) => { double h = Math.Round(picture.ActualWidth * 9 / 16); if (Math.Abs(picture.Height - h) > 0.5 || double.IsNaN(picture.Height)) picture.Height = h; };
            picture.MouseLeftButtonUp += (s, e) => module.Show(d);

            var box = new DockPanel { Margin = new Thickness(14, 12, 14, 14) };
            var text = new StackPanel();
            var head = new DockPanel();
            if (open)
            {
                var chip = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(8, 1, 8, 2), VerticalAlignment = VerticalAlignment.Center };
                chip.SetResourceReference(Border.BackgroundProperty, "Selection");
                var word = new TextBlock { Text = "Open", FontSize = 11.5, FontWeight = FontWeights.SemiBold };
                word.SetResourceReference(TextBlock.ForegroundProperty, "AccentHover");
                chip.Child = word;
                DockPanel.SetDock(chip, Dock.Right);
                head.Children.Add(chip);
            }
            head.Children.Add(new TextBlock { Text = Pages.Name(d), FontSize = 16, FontWeight = FontWeights.SemiBold });
            text.Children.Add(head);
            var about = Muted(Pages.About(d), new Thickness(0, 3, 0, 12));
            text.Children.Add(about);

            var line = new DockPanel();
            var button = new Button { Name = "button" + d, Content = open ? "Close" : "Open", Width = 84, Margin = new Thickness(10, 0, 0, 0) };
            if (!open) button.SetResourceReference(StyleProperty, "PrimaryButton");
            AutomationProperties.SetName(button, (open ? "Close " : "Open ") + Pages.Name(d));
            button.Click += (s, e) => { if (open) module.Close(d); else module.Show(d); };
            DockPanel.SetDock(button, Dock.Right);
            line.Children.Add(button);

            var where = new ComboBox { Name = "screen" + d };
            AutomationProperties.SetName(where, "Screen for " + Pages.Name(d));
            where.Items.Add(new ComboBoxItem { Content = "In a window" });
            foreach (var s in screens) where.Items.Add(new ComboBoxItem { Content = s.Label, Tag = s });
            int at = set.FullScreen ? screens.FindIndex(s => s.Id == set.Screen) + 1 : 0;
            if (set.FullScreen && at == 0) { where.Items.Add(new ComboBoxItem { Content = set.ScreenName + " (not found)", IsEnabled = false }); at = where.Items.Count - 1; }
            where.SelectedIndex = at;
            where.SelectionChanged += (s, e) => { if (!filling && where.SelectedItem is ComboBoxItem i) module.Place(d, i.Tag as ScreenInfo); };
            line.Children.Add(where);
            // the buttons at the bottom, on one line for all cards next to each other
            DockPanel.SetDock(line, Dock.Bottom);
            box.Children.Add(line);
            box.Children.Add(text);
            foreach (var c in new Control[] { button, where }) if (c.Name == focus) c.Loaded += (s, e) => c.Focus();

            var all = new DockPanel();
            DockPanel.SetDock(picture, Dock.Top);
            all.Children.Add(picture);
            all.Children.Add(box);
            var card = new Border { Child = all, Margin = new Thickness(8), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1) };
            card.SetResourceReference(Border.BackgroundProperty, "Card");
            void Edge() { card.SetResourceReference(Border.BorderBrushProperty, open || card.IsMouseOver ? "Accent" : "CardBorder"); }
            card.MouseEnter += (s, e) => Edge();
            card.MouseLeave += (s, e) => Edge();
            Edge();
            return card;
        }
    }
}
