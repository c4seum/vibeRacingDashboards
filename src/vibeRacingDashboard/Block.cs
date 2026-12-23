using System.Globalization;
using System.Windows;
using System.Windows.Media;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboard
{
    /// <summary>
    /// One tile. It reads what it shows into a value and only draws again when that value changes: a second screen must
    /// cost the race as little as possible.
    /// </summary>
    abstract class Block : FrameworkElement
    {
        /// <summary>Size of everything on the page: 1 on a 1920x1080 screen.</summary>
        public double Unit = 1;
        /// <summary>Looks for new values every so many ticks of 50 ms. Pedals and gear 1, most things 2, big tables 10: drawing is what costs.</summary>
        public virtual int Every { get { return 2; } }
        public abstract void Update(RaceSnapshot s);
        /// <summary>What it is called where the block itself isn't shown.</summary>
        public abstract string Label { get; }
        /// <summary>The last Read went wrong; the tile says so.</summary>
        public bool Failed { get; protected set; }
    }

    abstract class Block<T> : Block where T : class
    {
        T shown;

        protected abstract string Title { get; }
        public override string Label { get { return Title; } }
        protected abstract T Read(RaceSnapshot s);
        protected abstract void Draw(Painter p, Rect area, T v);
        protected virtual bool Same(T a, T b) { return a.Equals(b); }
        /// <summary>A background that is a message in itself (a flag); null = the normal one.</summary>
        protected virtual Brush Fill(T v) { return null; }

        public override void Update(RaceSnapshot s)
        {
            T v;
            try { v = Read(s); }
            catch (Exception ex)
            {
                // one broken tile must not take the other tiles along; say so on the tile, never leave an old value on it
                if (!Failed) Log.Write(GetType().Name + ": " + ex);
                Failed = true;
                if (shown != null) { shown = null; InvalidateVisual(); }
                return;
            }
            Failed = false;
            if (shown != null && v != null && Same(shown, v)) return;
            if (shown == null && v == null) return;
            shown = v;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 8 || h < 8) return;
            var fill = shown != null ? Fill(shown) : null;
            dc.DrawRoundedRectangle(fill ?? Theme.Panel, null, new Rect(0, 0, w, h), 10 * Unit, 10 * Unit);
            var p = new Painter(dc, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            double pad = 18 * Unit, head = 26 * Unit;
            if (fill == null) p.Text(Title, new Rect(pad, pad * 0.7, w - 2 * pad, head), 21 * Unit, Theme.Dim, 0);
            var area = fill == null ? new Rect(pad, pad * 0.7 + head, Math.Max(1, w - 2 * pad), Math.Max(1, h - pad * 1.5 - head)) : new Rect(pad, pad * 0.5, Math.Max(1, w - 2 * pad), Math.Max(1, h - pad));
            if (shown == null) p.Text(Failed ? "Fout, zie logboek" : Fmt.None, area, 40 * Unit, Theme.Dim, 0.5);
            else Draw(p, area, shown);
        }
    }

    /// <summary>Text and bars inside a rectangle. Text that is too wide gets smaller instead of running out of its tile.</summary>
    sealed class Painter
    {
        const double Cap = 0.7;   // height of a capital in Segoe UI, as part of the font size
        readonly DrawingContext dc;
        readonly double dpi;

        public Painter(DrawingContext dc, double dpi) { this.dc = dc; this.dpi = dpi; }

        /// <param name="align">0 = left, 0.5 = centre, 1 = right.</param>
        /// <returns>The width that was used.</returns>
        public double Text(string s, Rect box, double size, Brush brush, double align, bool bold = false)
        {
            if (string.IsNullOrEmpty(s) || box.Width < 2 || box.Height < 2) return 0;
            size = Math.Max(1, Math.Min(size, box.Height / Cap));
            var t = Make(s, size, brush, bold);
            if (t.WidthIncludingTrailingWhitespace > box.Width) t = Make(s, Math.Max(1, size * box.Width / t.WidthIncludingTrailingWhitespace * 0.995), brush, bold);
            // centred on the digits, not on the line with its room for descenders
            double y = box.Top + box.Height / 2 + Cap * t.MaxFont / 2 - t.Baseline;
            dc.DrawText(t.Text, new Point(box.Left + (box.Width - t.WidthIncludingTrailingWhitespace) * align, y));
            return t.WidthIncludingTrailingWhitespace;
        }

        readonly struct Sized
        {
            public readonly FormattedText Text; public readonly double MaxFont;
            public Sized(FormattedText t, double f) { Text = t; MaxFont = f; }
            public double WidthIncludingTrailingWhitespace { get { return Text.WidthIncludingTrailingWhitespace; } }
            public double Baseline { get { return Text.Baseline; } }
        }

        Sized Make(string s, double size, Brush b, bool bold)
        {
            return new Sized(new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, bold ? Theme.Bold : Theme.Regular, size, b, dpi), size);
        }

        /// <summary>A label on the left and its value on the right, on one line.</summary>
        public void Row(string label, string value, Rect box, double size, Brush brush, bool bold = true)
        {
            Text(label, new Rect(box.Left, box.Top, box.Width * 0.42, box.Height), Math.Min(size * 0.72, box.Height * 0.62), Theme.Dim, 0);
            Text(value, new Rect(box.Left + box.Width * 0.44, box.Top, box.Width * 0.56, box.Height), size, brush, 1, bold);
        }

        public void Box(Rect r, Brush b, double radius = 0)
        {
            if (r.Width > 0 && r.Height > 0) dc.DrawRoundedRectangle(b, null, r, radius, radius);
        }

        /// <summary>A horizontal bar filled from the left, 0..1.</summary>
        public void Bar(Rect r, double part, Brush b)
        {
            double rad = r.Height / 4;
            Box(r, Theme.Track, rad);
            part = Math.Clamp(part, 0, 1);
            if (part > 0.004) Box(new Rect(r.Left, r.Top, r.Width * part, r.Height), b, Math.Min(rad, r.Width * part / 2));
        }

        public void Path(Geometry g, Brush b, double width)
        {
            var pen = new Pen(b, width) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pen.Freeze();
            dc.DrawGeometry(null, pen, g);
        }

        public void Dot(Point at, double radius, Brush b) { dc.DrawEllipse(b, null, at, radius, radius); }

        /// <summary>Column i of n equal columns.</summary>
        public static Rect Column(Rect r, int i, int n) { return new Rect(r.Left + r.Width * i / n, r.Top, r.Width / n, r.Height); }
        /// <summary>Row i of n equal rows.</summary>
        public static Rect Slice(Rect r, int i, int n) { return new Rect(r.Left, r.Top + r.Height * i / n, r.Width, r.Height / n); }
        public static Rect Part(Rect r, double from, double to) { return new Rect(r.Left, r.Top + r.Height * from, r.Width, r.Height * (to - from)); }
    }
}
