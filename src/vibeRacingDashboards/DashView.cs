using System.Windows;
using System.Windows.Media;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboards
{
    /// <summary>The page on screen: puts the tiles in their grid and hands them the newest data.</summary>
    sealed class DashView : FrameworkElement
    {
        readonly List<(Tile Tile, Cell Cell)> tiles = new List<(Tile, Cell)>();
        readonly Sheet sheet = new Sheet();
        Layout layout;
        Page page;
        bool portrait, waiting = true, demo;
        int tick;
        const double DemoLine = 34, Gap = 8;

        public DashView() { SoftText.Apply(this); }

        /// <summary>Said below "Waiting for iRacing", for example that the chosen screen is missing.</summary>
        public string Hint = "";
        public Page? Fixed;
        public Page Shown { get { return page; } }
        public LapLog Laps { set { sheet.Laps = value; } }
        internal IEnumerable<(Tile Tile, Cell Cell)> Tiles { get { return tiles; } }

        /// <summary>The look of the widgets.</summary>
        public WidgetStyle Look
        {
            set { if (value == sheet.Style) return; sheet.Style = value; foreach (var t in tiles) t.Tile.Use(sheet); tick = -1; InvalidateVisual(); }
        }

        public void Update(RaceSnapshot s, bool isDemo)
        {
            bool wait = !s.Connected;
            if (wait != waiting || demo != isDemo)
            {
                waiting = wait; demo = isDemo;
                foreach (var t in tiles) t.Tile.Visibility = waiting ? Visibility.Hidden : Visibility.Visible;
                InvalidateArrange();   // the demo has a line of its own above the tiles
                InvalidateVisual();
            }
            if (waiting) return;
            bool all = Arrange(Fixed ?? Pages.Auto(s), ActualHeight > ActualWidth) || tick < 0;
            if (all) { UpdateLayout(); tick = 0; }   // the tiles look at their size
            tick++;
            // spread out, so the slow tiles don't all draw in the same tick
            for (int i = 0; i < tiles.Count; i++) if (all || (tick + i) % tiles[i].Tile.Every == 0) tiles[i].Tile.Update(s);
        }

        /// <summary>True when the tiles are new.</summary>
        bool Arrange(Page p, bool tall)
        {
            if (layout != null && p == page && tall == portrait) return false;
            page = p; portrait = tall;
            layout = Layout.For(p, tall);
            foreach (var t in tiles) RemoveVisualChild(t.Tile);
            tiles.Clear();
            foreach (var c in layout.Cells)
            {
                var t = c.Make(sheet);
                t.Use(sheet);
                tiles.Add((t, c));
                AddVisualChild(t);
            }
            InvalidateMeasure();
            InvalidateArrange();
            return true;
        }

        protected override int VisualChildrenCount { get { return tiles.Count; } }
        protected override Visual GetVisualChild(int i) { return tiles[i].Tile; }

        protected override Size MeasureOverride(Size size)
        {
            foreach (var t in tiles) t.Tile.Measure(size);
            return new Size(double.IsInfinity(size.Width) ? 0 : size.Width, double.IsInfinity(size.Height) ? 0 : size.Height);
        }

        protected override Size ArrangeOverride(Size size)
        {
            if (layout == null) return size;
            sheet.Dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            sheet.Unit = Unit(size) * layout.Scale;
            double unit = Unit(size), dpi = sheet.Dpi, gap = Math.Max(2, Math.Round(Gap * unit * dpi)), top = demo ? Math.Round(DemoLine * unit * dpi) : 0;
            double w = (size.Width * dpi - gap) / layout.Cols, h = (size.Height * dpi - gap - top) / layout.Rows;
            // on whole pixels: sharp edges, and the same space between all tiles
            foreach (var (t, c) in tiles)
            {
                double x0 = Math.Round(gap + c.Col * w), y0 = Math.Round(top + gap + c.Row * h), x1 = Math.Round(gap + (c.Col + c.Cols) * w) - gap, y1 = Math.Round(top + gap + (c.Row + c.Rows) * h) - gap;
                t.Arrange(new Rect(x0 / dpi, y0 / dpi, Math.Max(1, x1 - x0) / dpi, Math.Max(1, y1 - y0) / dpi));
            }
            tick = -1;
            return size;
        }

        /// <summary>1 on 1920x1080, also on its side. By area, but not too big for the short side of a long, narrow screen.</summary>
        static double Unit(Size s)
        {
            double area = Math.Sqrt(Math.Max(1, s.Width * s.Height) / (1920.0 * 1080));
            return Math.Max(0.1, Math.Min(area, Math.Min(s.Width, s.Height) / 1080 * 1.2));
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo info) { base.OnRenderSizeChanged(info); InvalidateVisual(); }

        protected override void OnRender(DrawingContext dc)
        {
            float w = (float)RenderSize.Width, h = (float)RenderSize.Height, u = (float)Unit(RenderSize);
            var t = sheet.Tokens;
            var list = new DisplayList { Font = Sheet.Font, CapCenter = true, Width = w, Height = h };
            list.Rect(0, 0, w, h, Theme.Back);
            // also full screen, without a title bar, made-up data must never pass for a real race
            if (demo && !waiting) list.Text(0, (float)Gap * u, w, (float)(DemoLine - Gap) * u, "Demo: this race is made up", 17 * u, t.Warn, Align.Center);
            if (waiting)
            {
                list.Text(w * 0.05f, h * 0.38f, w * 0.9f, h * 0.12f, "Waiting for iRacing", Math.Min(54 * u, h * 0.1f), t.Value, Align.Center);
                list.Text(w * 0.05f, h * 0.52f, w * 0.9f, h * 0.07f, Hint, Math.Min(22 * u, h * 0.05f), t.Label, Align.Center, false, TextFit.Shrink);
            }
            // a renderer of its own: this one counts in WPF units
            var r = new WpfRenderer(Sheet.Font);
            r.SetDpi(VisualTreeHelper.GetDpi(this).PixelsPerDip);
            using (TextMeasure.Use(Sheet.Font)) r.Render(dc, list);
        }

        public void SetHint(string hint) { if (hint != Hint) { Hint = hint; InvalidateVisual(); } }
    }
}
