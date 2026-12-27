using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// What the three overlays share: one palette, one type scale and the same gauges, so they
    /// read as one family. Text is placed by its baseline. Nothing is written smaller than 13 (11 at worst, for a name too long for its room).
    /// </summary>
    internal abstract class OverlayCanvas : FrameworkElement
    {
        public bool EditMode;

        protected static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
        private static readonly FontFamily Face = new FontFamily("Bahnschrift, Segoe UI");
        private static readonly Typeface Reg = new Typeface(Face, FontStyles.Normal, FontWeights.Normal, FontStretches.SemiCondensed);
        private static readonly Typeface Bold = new Typeface(Face, FontStyles.Normal, FontWeights.Bold, FontStretches.SemiCondensed);

        protected static readonly Brush White = B(255, 0xFF, 0xFF, 0xFF), Muted = B(190, 255, 255, 255), Faint = B(110, 255, 255, 255);
        protected static readonly Brush Track = B(34, 255, 255, 255), Sep = B(26, 255, 255, 255), CardFill = B(15, 255, 255, 255);
        protected static readonly Brush Green = B(255, 0x4C, 0xD0, 0x7D), Red = B(255, 0xFF, 0x6B, 0x5E), Amber = B(255, 0xFF, 0xC8, 0x57), Blue = B(255, 0x42, 0xA5, 0xF5);
        protected static readonly Brush Dark = B(255, 0x14, 0x16, 0x1B);
        private static readonly Pen Edge = P(B(30, 255, 255, 255), 1), EditPen = P(Amber, 2, true), BodyPen = P(B(70, 255, 255, 255), 1);
        private static readonly Brush Body = B(30, 255, 255, 255), KeptTyre = B(90, 255, 255, 255);

        private double _ppd = 1, _opacity = -1;
        private Brush _background;

        protected OverlayCanvas(double width, double height)
        {
            Width = width; Height = height;
            SnapsToDevicePixels = true;
            Loaded += (s, e) => { try { _ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip; } catch { } };
        }

        protected static Brush B(byte a, byte r, byte g, byte b) { return Solid(Color.FromArgb(a, r, g, b)); }
        protected static Brush Solid(Color c) { var x = new SolidColorBrush(c); x.Freeze(); return x; }
        protected static Pen P(Brush b, double w, bool dashed = false)
        {
            var p = new Pen(b, w) { LineJoin = PenLineJoin.Round };
            if (dashed) p.DashStyle = new DashStyle(new double[] { 2, 1.5 }, 0);
            p.Freeze();
            return p;
        }

        /// <summary>The dark panel, at the opacity chosen in the settings.</summary>
        protected void Panel(DrawingContext dc, double opacity, double radius)
        {
            if (_background == null || opacity != _opacity) { _opacity = opacity; _background = B((byte)(Math.Max(0.05, Math.Min(1, opacity)) * 255), 0x14, 0x16, 0x1B); }
            dc.DrawRoundedRectangle(_background, Edge, new Rect(0.5, 0.5, Width - 1, Height - 1), radius, radius);
            if (EditMode) dc.DrawRoundedRectangle(null, EditPen, new Rect(1, 1, Width - 2, Height - 2), radius, radius);
        }

        private FormattedText Format(string s, double size, Brush b, bool bold)
        {
            return new FormattedText(s ?? "", Fr, FlowDirection.LeftToRight, bold ? Bold : Reg, size, b, _ppd);
        }

        /// <summary>Text on a baseline; align 0 left, 1 right, 2 centre. Returns its width.</summary>
        protected double T(DrawingContext dc, string s, double x, double baseline, double size, Brush b, bool bold = false, int align = 0)
        {
            var ft = Format(s, size, b, bold);
            double w = ft.WidthIncludingTrailingWhitespace;
            if (align == 1) x -= w; else if (align == 2) x -= w / 2;
            dc.DrawText(ft, new Point(x, baseline - ft.Baseline));
            return w;
        }

        /// <summary>The same, smaller when it would be wider than the room it has.</summary>
        protected double Fit(DrawingContext dc, string s, double x, double baseline, double size, double room, Brush b, bool bold = false, int align = 0)
        {
            double w = Format(s, size, b, bold).WidthIncludingTrailingWhitespace;
            return T(dc, s, x, baseline, w > room ? Math.Max(11, size * room / w) : size, b, bold, align);
        }

        protected static string Signed(double v, string format) { return (v < 0 ? "−" : "+") + Math.Abs(v).ToString(format, CultureInfo.InvariantCulture); }

        protected static Brush GapBrush(double v) { return double.IsNaN(v) ? Faint : v <= 0 ? Green : Red; }

        protected static string Clock(double sec)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, sec));
            return string.Format("{0} h {1:00}", (int)t.TotalHours, t.Minutes);
        }

        /// <summary>A horizontal gauge, filled from 0 to 1, with a mark where it is needed (NaN: none).</summary>
        protected static void Gauge(DrawingContext dc, double x, double y, double w, double h, double value, double mark, Brush fill)
        {
            dc.DrawRoundedRectangle(Track, null, new Rect(x, y, w, h), h / 2, h / 2);
            double f = double.IsNaN(value) ? 0 : Math.Max(0, Math.Min(1, value)) * w;
            if (f > 1) dc.DrawRoundedRectangle(fill, null, new Rect(x, y, Math.Max(h, f), h), h / 2, h / 2);
            if (!double.IsNaN(mark)) dc.DrawRoundedRectangle(White, null, new Rect(x + Math.Max(0, Math.Min(1, mark)) * w - 1.5, y - 4, 3, h + 8), 1.5, 1.5);
        }

        /// <summary>Fuel or energy left after the stop is reached: green, tight or short.</summary>
        protected static Brush MarginBrush(double laps) { return laps >= 0.3 ? Green : laps >= 0 ? Amber : Red; }

        /// <summary>A number in a filled square: a corner, a stop.</summary>
        protected void Badge(DrawingContext dc, string s, double x, double y, double size, Brush fill, Brush ink)
        {
            dc.DrawRoundedRectangle(fill, null, new Rect(x, y, size, size), size * 0.2, size * 0.2);
            double t = size * (s.Length > 2 ? 0.42 : 0.6);
            T(dc, s, x + size / 2, y + size / 2 + t * 0.36, t, ink, true, 2);
        }

        /// <summary>The car from above, the wheels to change in blue. 44 × 56 at scale 1.</summary>
        protected static void Car(DrawingContext dc, double x, double y, double scale, int wheels)
        {
            dc.DrawRoundedRectangle(Body, BodyPen, new Rect(x + 12 * scale, y, 20 * scale, 56 * scale), 6 * scale, 6 * scale);
            for (int c = 0; c < 4; c++)
            {
                bool on = (wheels & (1 << c)) != 0;
                double wx = c % 2 == 0 ? x : x + 34 * scale, wy = c < 2 ? y + 4 * scale : y + 32 * scale;
                dc.DrawRoundedRectangle(on ? Blue : KeptTyre, null, new Rect(wx, wy, 10 * scale, 20 * scale), 3 * scale, 3 * scale);
            }
        }

        /// <summary>A short message in a pill, centred on x.</summary>
        protected void Pill(DrawingContext dc, string s, double x, double y, Brush fill, Brush ink)
        {
            double w = Format(s, 15, ink, true).WidthIncludingTrailingWhitespace;
            dc.DrawRoundedRectangle(fill, null, new Rect(x - w / 2 - 14, y, w + 28, 26), 13, 13);
            T(dc, s, x, y + 18.5, 15, ink, true, 2);
        }

        protected const string PlaceHint = "Glissez pour placer · molette : taille";
    }
}
