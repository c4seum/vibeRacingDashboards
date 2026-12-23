using System.Windows;
using System.Windows.Media;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.App.Widgets;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboards
{
    /// <summary>What is the same for all tiles on one dashboard.</summary>
    sealed class Sheet
    {
        /// <summary>Lexend Semibold: the font the styles Klasse and Focus are made for.</summary>
        public static readonly string Font = FontCatalog.Key(WidgetFont.Lexend, TextWeight.SemiBold);

        public WidgetStyle Style = WidgetStyle.Klasse;
        public StyleTokens Tokens { get { return StyleTokens.For(Style); } }
        /// <summary>One for all tiles: they share the prepared texts and brushes.</summary>
        public readonly WpfRenderer Renderer = new WpfRenderer(Font);
        /// <summary>Size of everything: 1 on a 1920x1080 screen.</summary>
        public double Unit = 1;
        /// <summary>Device pixels per WPF unit.</summary>
        public double Dpi = 1;
        /// <summary>The laps you drove, kept by the program: a dashboard that opens later has them too.</summary>
        public LapLog Laps = new LapLog();
        /// <summary>Device pixels for a distance on a 1920x1080 screen.</summary>
        public float Px(double v) { return (float)(v * Unit * Dpi); }
    }

    /// <summary>
    /// A place on a dashboard: a title and a widget of vibeRacingOverlays that fills it, or one of our own made of the same
    /// parts. It only draws again when the picture differs from the last one: a second screen must cost the race as little as
    /// possible.
    /// </summary>
    sealed class Tile : FrameworkElement
    {
        /// <summary>In device pixels at 1920x1080.</summary>
        internal const float Head = 32, Radius = 8, HeadText = 16, Foot = 5;

        readonly Widget first;
        Widget widget;
        readonly DrawingVisual visual = new DrawingVisual();
        DisplayList shown = new DisplayList(), next = new DisplayList();
        Sheet sheet;
        double w, h;   // device pixels
        bool force;

        public Tile(string title, Widget widget)
        {
            Title = Label = title;
            first = this.widget = SetUp(widget);
            SoftText.Apply(this);
            AddVisualChild(visual);
        }

        static Widget SetUp(Widget w)
        {
            var s = w.Settings;
            s.Font = WidgetFont.Lexend;
            s.TextWeight = TextWeight.SemiBold;
            s.SizeMode = SizeMode.Own;
            s.BackgroundOpacity = 0;   // the tile has the background
            return w;
        }

        Widget other;
        /// <summary>Takes the place while the first widget has nothing to show.</summary>
        public Widget Otherwise { set { other = SetUp(value); } }

        /// <summary>Above the tile; empty = none.</summary>
        public readonly string Title;
        /// <summary>What it is called in the log, also without a title.</summary>
        public string Label;
        /// <summary>There is something to show, next to what the widget itself says; null = that is enough.</summary>
        public Func<RaceSnapshot, bool> Any;
        /// <summary>Looks for new values every so many ticks of 50 ms: 1 for what moves, 4 for most, 10 for big tables. Drawing is what costs.</summary>
        public int Every = 4;
        /// <summary>The biggest text at 1920x1080, so a tile with little in it doesn't shout.</summary>
        public float MaxText = 24;
        /// <summary>No space above and below the content: a line of text.</summary>
        public bool Bare;
        /// <summary>To the right of the title.</summary>
        public Func<RaceSnapshot, List<HeaderItem>> Info;
        /// <summary>Shown while the widget has nothing to show.</summary>
        public string Idle = "Not in the car";
        /// <summary>Sets up the widget for this moment. The number is how many rows of text of a good size fit.</summary>
        public Action<RaceSnapshot, double> Prepare;
        /// <summary>Text size of those rows at 1920x1080.</summary>
        public float RowText = 17;
        /// <summary>A background that is a message by itself (a flag, too fast in the pits); 0 = the normal one.</summary>
        public Func<RaceSnapshot, uint> Fill;

        /// <summary>The last drawing went wrong; the tile says so.</summary>
        public bool Failed { get; private set; }
        /// <summary>The widget has something to show.</summary>
        public bool Active { get; private set; }
        internal Widget Widget { get { return widget; } }
        /// <summary>What is on screen now, for the tests.</summary>
        internal DisplayList Drawn { get { return shown; } }
        /// <summary>How much wider and higher than its place the content is, in device pixels; 0 = it fits.</summary>
        internal double Over { get; private set; }

        protected override int VisualChildrenCount { get { return 1; } }
        protected override Visual GetVisualChild(int index) { return visual; }

        public void Use(Sheet s) { sheet = s; force = true; }

        protected override Size ArrangeOverride(Size size) { force = true; return size; }

        public void Update(RaceSnapshot s)
        {
            if (sheet == null || ActualWidth < 8 || ActualHeight < 8) return;
            w = Math.Round(ActualWidth * sheet.Dpi); h = Math.Round(ActualHeight * sheet.Dpi);
            next.Clear();
            Over = 0;
            using (TextMeasure.Use(Sheet.Font))
            {
                try { Compose(s); Failed = false; }
                catch (Exception ex)
                {
                    // one broken tile must not take the others along; it says so and never keeps an old value on screen
                    if (!Failed) Log.Write(Label + ": " + ex);
                    Failed = true;
                    next.Clear();
                    Frame(0, null);
                    Say("Error, see the log file", sheet.Tokens.Bad);
                }
            }
            if (!force && next.SameAs(shown)) return;
            force = false;
            (shown, next) = (next, shown);
            double back = 1 / sheet.Dpi;
            sheet.Renderer.SetDpi(sheet.Dpi, back);
            using (var dc = visual.RenderOpen())
            {
                dc.PushTransform(new ScaleTransform(back, back));
                sheet.Renderer.Render(dc, shown);
                dc.Pop();
            }
        }

        void Compose(RaceSnapshot s)
        {
            uint fill = Fill != null ? Fill(s) : 0;
            widget = other != null && !first.ShouldShow(s) ? other : first;
            Active = widget.ShouldShow(s) && (Any == null || Any(s));
            Frame(fill, Active ? s : null);
            if (!Active) { Say(Idle, sheet.Tokens.Quiet); return; }

            float low = Bare ? 0 : sheet.Px(Foot), top = Title.Length > 0 && fill == 0 ? sheet.Px(Head) : low;
            float bw = (float)w, bh = (float)h - top - low;
            var set = widget.Settings;
            if (set.Style != sheet.Style) set.Style = sheet.Style;
            set.Width = (int)bw; set.Height = (int)bh;
            // the limits of the text size go along with this scale
            widget.Px = sheet.Px(MaxText) / StyleTokens.MaxText;
            if (Prepare != null) Prepare(s, bh / (sheet.Px(RowText) * sheet.Tokens.RowHeight));
            content.Clear();
            widget.Paint(content, s, Sheet.Font);
            Over = Math.Max(0, Math.Max(widget.Size.Width - bw, widget.Size.Height - bh));
            // a place that is far too small: smaller as a whole, never outside the tile
            Put(content, 0, top, Math.Min(1, Math.Min(bw / Math.Max(1, widget.Size.Width), bh / Math.Max(1, widget.Size.Height))));
        }

        readonly DisplayList content = new DisplayList();

        void Put(DisplayList from, float x, float y, float scale)
        {
            int points = next.Points.Count;
            foreach (var p in from.Points) next.Points.Add((x + p.X * scale, y + p.Y * scale));
            foreach (var o in from.Ops)
                next.Ops.Add(o with { X = x + o.X * scale, Y = y + o.Y * scale, W = o.W * scale, H = o.H * scale, FontSize = o.FontSize * scale, Radius = o.Radius * scale, Thickness = o.Thickness * scale, First = o.Count > 0 ? o.First + points : 0 });
        }

        /// <summary>The background, the title and what is next to it.</summary>
        void Frame(uint fill, RaceSnapshot s)
        {
            var t = sheet.Tokens;
            next.Font = Sheet.Font;
            next.CapCenter = true;
            next.Width = (float)w; next.Height = (float)h;
            next.Rect(0, 0, (float)w, (float)h, fill != 0 ? fill : t.Bg, sheet.Px(Radius));
            if (Title.Length == 0 || fill != 0) return;
            float head = sheet.Px(Head), px = sheet.Px(0.5), pad = sheet.Px(12);
            var m = new Metrics(t, sheet.Px(HeadText), px);
            var pen = new vibeRacingOverlays.App.Panels.Pen(next, m);
            float width = m.Width(Title);
            pen.Text(pad, 0, (float)w - 2 * pad, head, Title, t.Value);
            next.Rect(0, head - 1, (float)w, Math.Max(1, sheet.Px(1)), t.Line);
            if (s == null || Info == null) return;
            var items = Info(s);
            foreach (var i in items) i.Right = true;
            var small = new Metrics(t, Math.Max(sheet.Px(HeadText * 0.88), Math.Min(sheet.Px(HeadText), (float)(9 * sheet.Dpi))), px);
            // what doesn't fit next to the title goes, the last one stays longest
            while (items.Count > 0 && HeaderRow.Need(small, items) > w - 3 * pad - width) items.RemoveAt(0);
            HeaderRow.Draw(new vibeRacingOverlays.App.Panels.Pen(next, small), pad, 0, (float)w - 2 * pad, head, items);
        }

        void Say(string text, uint color)
        {
            float top = Title.Length > 0 ? sheet.Px(Head) : 0, pad = sheet.Px(12);
            next.Text(pad, top, (float)w - 2 * pad, (float)h - top, text, Math.Min(sheet.Px(18), ((float)h - top) * 0.5f), color, Align.Center, false, TextFit.Shrink);
        }
    }
}
