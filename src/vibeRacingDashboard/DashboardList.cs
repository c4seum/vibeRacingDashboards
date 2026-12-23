using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace vibeRacingDashboard
{
    /// <summary>
    /// A card for every dashboard: what is on it, on which screen, open and close. The colours are resources of the program
    /// around it (Bg, Panel, Card, CardBorder, Fg, Muted, Accent), and so are the styles of the controls: the list then looks
    /// like the program it is in. This program sets them in <see cref="Look"/>.
    /// </summary>
    sealed class DashboardList : UserControl
    {
        readonly DashboardModule module;
        readonly WrapPanel cards = new WrapPanel { Margin = new Thickness(18, 6, 6, 18) };
        readonly CheckBox demo = new CheckBox { Content = "Demo met een nagemaakte race", VerticalAlignment = VerticalAlignment.Center };
        bool filling;

        public DashboardList(DashboardModule module)
        {
            this.module = module;
            SetResourceReference(BackgroundProperty, "Bg");
            SetResourceReference(ForegroundProperty, "Fg");
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            FontSize = 13;

            var top = new DockPanel { Margin = new Thickness(24, 20, 24, 8) };
            DockPanel.SetDock(demo, Dock.Right);
            demo.Click += (s, e) => module.Demo = demo.IsChecked == true;
            top.Children.Add(demo);
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = "Dashboards", FontSize = 22, FontWeight = FontWeights.SemiBold });
            text.Children.Add(Muted(module.Problem ?? "Elk dashboard heeft een eigen venster of een eigen scherm. Een gesloten dashboard kost niets.", new Thickness(0, 4, 0, 0)));
            top.Children.Add(text);

            var all = new DockPanel();
            DockPanel.SetDock(top, Dock.Top);
            all.Children.Add(top);
            all.Children.Add(new ScrollViewer { Content = cards, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            Content = all;
            // only while it can be seen: a program holds on to pages that aren't shown
            Loaded += (s, e) => { module.Changed -= Fill; module.Changed += Fill; Fill(); };
            Unloaded += (s, e) => module.Changed -= Fill;
        }

        static TextBlock Muted(string text, Thickness margin)
        {
            var t = new TextBlock { Text = text, Margin = margin, TextWrapping = TextWrapping.Wrap };
            t.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
            return t;
        }

        internal void Fill()
        {
            filling = true;
            demo.IsChecked = module.Demo;
            cards.Children.Clear();
            var screens = Screens.All();
            foreach (var d in Pages.Dashboards) cards.Children.Add(Card(d, screens));
            filling = false;
        }

        UIElement Card(Dash d, List<ScreenInfo> screens)
        {
            bool open = module.IsOpen(d);
            var set = module.Settings(d);
            var box = new StackPanel();
            box.Children.Add(new LayoutSketch(Layout.For(Pages.Of(d) ?? Page.Race, false)) { Height = 156, Margin = new Thickness(0, 0, 0, 12) });
            box.Children.Add(new TextBlock { Text = Pages.Name(d), FontSize = 15, FontWeight = FontWeights.SemiBold });
            var about = Muted(Pages.About(d), new Thickness(0, 3, 0, 12));
            about.Height = 36;
            box.Children.Add(about);

            var line = new DockPanel();
            var button = new Button { Content = open ? "Sluiten" : "Openen", Width = 84, Margin = new Thickness(10, 0, 0, 0) };
            System.Windows.Automation.AutomationProperties.SetName(button, (open ? "Sluiten: " : "Openen: ") + Pages.Name(d));
            button.Click += (s, e) => { if (open) module.Close(d); else module.Show(d); };
            DockPanel.SetDock(button, Dock.Right);
            line.Children.Add(button);

            var where = new ComboBox();
            System.Windows.Automation.AutomationProperties.SetName(where, "Scherm voor " + Pages.Name(d));
            where.Items.Add(new ComboBoxItem { Content = "Gewoon venster" });
            foreach (var s in screens) where.Items.Add(new ComboBoxItem { Content = s.Label, Tag = s });
            int at = set.FullScreen ? screens.FindIndex(s => s.Id == set.Screen) + 1 : 0;
            if (set.FullScreen && at == 0) { where.Items.Add(new ComboBoxItem { Content = set.ScreenName + " (niet gevonden)", IsEnabled = false }); at = where.Items.Count - 1; }
            where.SelectedIndex = at;
            where.SelectionChanged += (s, e) => { if (!filling && where.SelectedItem is ComboBoxItem i) module.Place(d, i.Tag as ScreenInfo); };
            line.Children.Add(where);
            box.Children.Add(line);

            var card = new Border { Child = box, Width = 330, Padding = new Thickness(14), Margin = new Thickness(6, 6, 6, 6), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(open ? 2 : 1) };
            if (open) card.Padding = new Thickness(13);
            card.SetResourceReference(Border.BackgroundProperty, "Card");
            card.SetResourceReference(Border.BorderBrushProperty, open ? "Accent" : "CardBorder");
            return card;
        }
    }

    /// <summary>Shows where the blocks of a page are, with their names.</summary>
    sealed class LayoutSketch : FrameworkElement
    {
        readonly Layout layout;
        readonly List<(Cell Cell, string Name)> cells;

        public LayoutSketch(Layout layout)
        {
            this.layout = layout;
            cells = layout.Cells.Select(c => (c, c.Make().Label)).ToList();
        }

        protected override void OnRender(DrawingContext dc)
        {
            const double Gap = 3;
            var all = new Rect(RenderSize);
            dc.DrawRoundedRectangle(Theme.Back, null, all, 6, 6);
            double w = (all.Width - Gap) / layout.Cols, h = (all.Height - Gap) / layout.Rows;
            var p = new Painter(dc, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            foreach (var (c, name) in cells)
            {
                var r = new Rect(Gap + c.Col * w, Gap + c.Row * h, Math.Max(1, c.Cols * w - Gap), Math.Max(1, c.Rows * h - Gap));
                p.Box(r, Theme.Panel, 3);
                if (r.Height >= 11) p.Text(name, new Rect(r.Left + 3, r.Top, Math.Max(1, r.Width - 6), r.Height), 9.5, Theme.Dim, 0.5);
            }
        }
    }
}
