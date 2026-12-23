using System.Windows;
using System.Windows.Media;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboard
{
    /// <summary>The page on screen: puts the blocks in their grid and hands them the newest data.</summary>
    sealed class DashView : FrameworkElement
    {
        readonly List<(Block Block, Cell Cell)> blocks = new List<(Block, Cell)>();
        Layout layout;
        Page page;
        bool portrait, waiting = true, demo;
        int tick;
        const double DemoLine = 40;

        /// <summary>Said below "wait for iRacing", for example that the chosen screen is missing.</summary>
        public string Hint = "";
        public Page? Fixed;
        public Page Shown { get { return page; } }

        public void Update(RaceSnapshot s, bool isDemo)
        {
            bool wait = !s.Connected;
            if (wait != waiting || demo != isDemo)
            {
                waiting = wait; demo = isDemo;
                foreach (var b in blocks) b.Block.Visibility = waiting ? Visibility.Hidden : Visibility.Visible;
                InvalidateArrange();   // the demo has a line of its own above the blocks
                InvalidateVisual();
            }
            if (waiting) return;
            bool all = Arrange(Fixed ?? Pages.Auto(s), ActualHeight > ActualWidth);
            if (all) UpdateLayout();   // the tables look at their size to see how many rows fit
            tick++;
            // spread out, so the slow blocks don't all draw in the same tick
            for (int i = 0; i < blocks.Count; i++) if (all || (tick + i) % blocks[i].Block.Every == 0) blocks[i].Block.Update(s);
        }

        /// <summary>True when the blocks are new.</summary>
        bool Arrange(Page p, bool tall)
        {
            if (layout != null && p == page && tall == portrait) return false;
            page = p; portrait = tall;
            layout = Layout.For(p, tall);
            foreach (var b in blocks) RemoveVisualChild(b.Block);
            blocks.Clear();
            foreach (var c in layout.Cells)
            {
                var b = c.Make();
                blocks.Add((b, c));
                AddVisualChild(b);
            }
            InvalidateMeasure();
            InvalidateArrange();
            return true;
        }

        protected override int VisualChildrenCount { get { return blocks.Count; } }
        protected override Visual GetVisualChild(int i) { return blocks[i].Block; }

        protected override Size MeasureOverride(Size size)
        {
            foreach (var b in blocks) b.Block.Measure(size);
            return new Size(double.IsInfinity(size.Width) ? 0 : size.Width, double.IsInfinity(size.Height) ? 0 : size.Height);
        }

        protected override Size ArrangeOverride(Size size)
        {
            if (layout == null) return size;
            double unit = Unit(size), gap = 12 * unit, top = demo ? DemoLine * unit : 0;
            double w = (size.Width - gap) / layout.Cols, h = (size.Height - gap - top) / layout.Rows;
            foreach (var (b, c) in blocks)
            {
                if (b.Unit != unit) { b.Unit = unit; b.InvalidateVisual(); }
                b.Arrange(new Rect(gap + c.Col * w, top + gap + c.Row * h, Math.Max(1, c.Cols * w - gap), Math.Max(1, c.Rows * h - gap)));
            }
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
            var all = new Rect(RenderSize);
            dc.DrawRectangle(Theme.Back, null, all);
            var p = new Painter(dc, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            double u = Unit(RenderSize);
            // also full screen, without a title bar, made-up data must never pass for a real race
            if (demo) p.Text("Demo: dit is een nagemaakte race", new Rect(0, 12 * u, all.Width, (DemoLine - 12) * u), 24 * u, Theme.Warn, 0.5, true);
            if (!waiting) return;
            var inner = new Rect(all.Width * 0.05, 0, all.Width * 0.9, all.Height);
            p.Text("Wacht op iRacing", Painter.Part(inner, 0.38, 0.52), 64 * u, Theme.Text, 0.5, true);
            p.Text(Hint, Painter.Part(inner, 0.54, 0.62), 30 * u, Theme.Dim, 0.5);
        }

        public void SetHint(string hint) { if (hint != Hint) { Hint = hint; InvalidateVisual(); } }
    }
}
