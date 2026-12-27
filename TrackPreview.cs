using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// The outline of a circuit, shown when the mouse stops on its name. The other layouts of the
    /// same place are drawn in grey behind it, at the same scale, and what only this layout has is in
    /// yellow (circled when it is as small as a chicane): what differs is seen at once.
    /// The outlines come with the plugin (lib\Tracks.txt); a circuit that is not there yet gets its
    /// own from the team's telemetry, or from the map SimHub recorded.
    /// </summary>
    internal static class TrackPreview
    {
        private class Outline { public string Circuit; public double Length; public Point[] Points; }

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly object Lock = new object();
        private static Dictionary<string, Outline> _known;
        private static readonly Dictionary<string, Task<Outline>> Searches = new Dictionary<string, Task<Outline>>(StringComparer.OrdinalIgnoreCase);

        // ─── Outlines ─────────────────────────────────────────────────────────

        private static Dictionary<string, Outline> Known
        {
            get
            {
                lock (Lock)
                {
                    if (_known != null) return _known;
                    _known = new Dictionary<string, Outline>(StringComparer.OrdinalIgnoreCase);
                    try
                    {
                        // One circuit per line: name, length in metres, "x,y x,y…" in metres from the start line, north up
                        using (var s = typeof(TrackPreview).Assembly.GetManifestResourceStream("TeamPace.Tracks.txt"))
                        using (var r = new StreamReader(s))
                            for (string line; (line = r.ReadLine()) != null;)
                            {
                                var f = line.Split('\t');
                                if (f.Length < 3) continue;
                                _known[f[0]] = new Outline { Circuit = f[0], Length = double.Parse(f[1], Inv), Points = f[2].Split(' ').Select(p => Point.Parse(p)).ToArray() };
                            }
                    }
                    catch (Exception ex) { SimHub.Logging.Current.Warn("[TeamPace] Circuit outlines: " + ex.Message); }
                    return _known;
                }
            }
        }

        /// <summary>Looks for the outline of a circuit the plugin does not know, off the interface thread; asked again at most every minute when there is none.</summary>
        private static Task<Outline> Search(string circuit)
        {
            lock (Lock)
            {
                Task<Outline> t;
                if (Searches.TryGetValue(circuit, out t)) return t;
                t = Task.Run(() =>
                {
                    Outline o = null;
                    try { o = FromTelemetry(circuit) ?? FromSimHub(circuit); }
                    catch (Exception ex) { SimHub.Logging.Current.Warn("[TeamPace] Outline of " + circuit + ": " + ex.Message); }
                    if (o != null) { var known = Known; lock (Lock) known[circuit] = o; }
                    else Task.Delay(60000).ContinueWith(x => { lock (Lock) Searches.Remove(circuit); });
                    return o;
                });
                return Searches[circuit] = t;
            }
        }

        private static Outline FromTelemetry(string circuit)
        {
            var m = TelemetryService.TrackModelFor(circuit, new TeleLapRef[0]);
            if (m == null) return null;
            var pts = new List<Point>();
            for (int i = 0; i < m.N; i += 4) pts.Add(new Point(m.Cx[i], m.Cy[i]));
            return new Outline { Circuit = circuit, Length = m.Length, Points = pts.ToArray() };
        }

        private static Outline FromSimHub(string circuit)
        {
            int dash = circuit.IndexOf(" – ", StringComparison.Ordinal);
            double length;
            var raw = TrackMapService.RawPoints("LMU", dash > 0 ? circuit.Substring(dash + 3) : circuit, 3, out length);
            // SimHub's map and LMU's telemetry have the same origin, not the same direction north
            return raw == null || raw.Count < 20 ? null : new Outline { Circuit = circuit, Length = length, Points = raw.Select(p => new Point(p.X, -p.Y)).ToArray() };
        }

        // ─── What only one layout has ─────────────────────────────────────────

        private const double Apart = 14;   // m: further than the width of a track, whatever the line driven
        private const double Shortest = 40;

        /// <summary>The stretches of a layout that no other layout of the place goes through.</summary>
        private static List<List<Point>> OwnStretches(Outline o, List<Outline> others)
        {
            var found = new List<List<Point>>();
            if (others.Count == 0) return found;
            List<Point> run = null;
            foreach (var p in EveryFewMetres(o.Points, 5))
            {
                if (!others.Exists(x => Near(p, x.Points)))
                {
                    if (run == null) found.Add(run = new List<Point>());
                    run.Add(p);
                }
                else run = null;
            }
            found.RemoveAll(r => r.Count * 5 < Shortest);
            return found;
        }

        private static IEnumerable<Point> EveryFewMetres(Point[] line, double step)
        {
            for (int i = 0; i < line.Length; i++)
            {
                Point a = line[i], b = line[(i + 1) % line.Length];
                int n = Math.Max(1, (int)((b - a).Length / step));
                for (int k = 0; k < n; k++) yield return a + (b - a) * ((double)k / n);
            }
        }

        private static bool Near(Point p, Point[] line)
        {
            for (int i = 0; i < line.Length; i++)
            {
                Point a = line[i]; var ab = line[(i + 1) % line.Length] - a; var ap = p - a;
                double t = ab.LengthSquared > 0 ? Math.Max(0, Math.Min(1, (ap * ab) / ab.LengthSquared)) : 0;
                if ((ap - ab * t).LengthSquared < Apart * Apart) return true;
            }
            return false;
        }

        // ─── Tooltip ──────────────────────────────────────────────────────────

        /// <summary>Shows the circuit's outline when the mouse stops on an element; a null circuit shows nothing.</summary>
        public static void Attach(FrameworkElement on, Func<string> circuit, string extra = null, PlacementMode placement = PlacementMode.Right)
        {
            // Quick from one name to the next, and as long as the mouse stays
            ToolTipService.SetInitialShowDelay(on, 350);
            ToolTipService.SetBetweenShowDelay(on, 1000);
            ToolTipService.SetShowDuration(on, 60000);
            on.ToolTip = "";   // drawn only when asked for
            on.ToolTipOpening += (s, e) =>
            {
                var c = circuit();
                if (string.IsNullOrEmpty(c)) { e.Handled = true; return; }
                on.ToolTip = Tip(c, extra, placement);
            };
        }

        private static ToolTip Tip(string circuit, string extra, PlacementMode placement)
        {
            var box = new StackPanel { Width = Map.W };
            var tip = new ToolTip { Content = box, Placement = placement, Template = Frame(), HasDropShadow = false, HorizontalOffset = placement == PlacementMode.Right ? 6 : 0, VerticalOffset = placement == PlacementMode.Bottom ? 6 : 0 };
            Outline o;
            var known = Known;
            lock (Lock) known.TryGetValue(circuit, out o);
            Show(box, circuit, extra, o, o == null);
            if (o == null)
                Search(circuit).ContinueWith(t => tip.Dispatcher.BeginInvoke(new Action(() => Show(box, circuit, extra, t.Result, false))));
            return tip;
        }

        private static void Show(Panel box, string circuit, string extra, Outline o, bool searching)
        {
            box.Children.Clear();
            var head = new DockPanel();
            if (o != null)
            {
                var km = Ui.T(string.Format(CultureInfo.GetCultureInfo("fr-FR"), "{0:0.00} km", o.Length / 1000), 12.5, Ui.Muted);
                DockPanel.SetDock(km, Dock.Right);
                head.Children.Add(km);
            }
            head.Children.Add(Ui.T(Circuits.Name(circuit), 14, Ui.Text, FontWeights.SemiBold));
            box.Children.Add(head);
            var full = Ui.T(circuit, 11.5, Ui.Faint);
            full.TextWrapping = TextWrapping.Wrap;
            box.Children.Add(full);
            if (o != null)
            {
                List<Outline> others;
                var known = Known;
                lock (Lock) others = known.Values.Where(x => x != o && Circuits.Short(x.Circuit) == Circuits.Short(circuit)).ToList();
                box.Children.Add(new Map(o, others));
            }
            else if (!searching)
            {
                var none = Ui.T("Tracé disponible après un premier tour dessus.", 12, Ui.Muted);
                none.Margin = new Thickness(0, 10, 0, 0);
                box.Children.Add(none);
            }
            if (extra != null)
            {
                var t = Ui.T(extra, 12, Ui.Muted);
                t.TextWrapping = TextWrapping.Wrap; t.Margin = new Thickness(0, 8, 0, 0);
                box.Children.Add(t);
            }
        }

        private static ControlTemplate Frame()
        {
            var b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.BackgroundProperty, Ui.Frozen(Color.FromRgb(0x1B, 0x1C, 0x21)));
            b.SetValue(Border.BorderBrushProperty, Ui.Frozen(Color.FromRgb(0x4A, 0x4C, 0x55)));
            b.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            b.SetValue(Border.PaddingProperty, new Thickness(14, 10, 14, 12));
            b.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
            return new ControlTemplate(typeof(ToolTip)) { VisualTree = b };
        }

        // ─── Drawing ──────────────────────────────────────────────────────────

        private class Map : FrameworkElement
        {
            public const double W = 300, H = 200;
            private static readonly Pen Other = Line(Color.FromArgb(85, 255, 255, 255), 2.2);
            private static readonly Pen Road = Line(Color.FromRgb(0x4D, 0xA3, 0xF5), 3.4);
            private static readonly Pen Own = Line(Color.FromRgb(0xFF, 0xC8, 0x57), 3.8);
            private static readonly Pen Ring = Line(Color.FromRgb(0xFF, 0xC8, 0x57), 1.4);
            private static readonly Pen Start = Line(Colors.White, 2.6);

            private readonly Outline _o;
            private readonly List<Outline> _others;
            private readonly List<List<Point>> _own;

            public Map(Outline o, List<Outline> others) { _o = o; _others = others; _own = OwnStretches(o, others); Width = W; Height = H; Margin = new Thickness(0, 10, 0, 0); }

            private static Pen Line(Color c, double width)
            {
                var p = new Pen(Ui.Frozen(c), width) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                p.Freeze();
                return p;
            }

            protected override void OnRender(DrawingContext dc)
            {
                // The same frame for every layout of the place, so they overlay from one name to the next
                var all = _others.Concat(new[] { _o }).SelectMany(x => x.Points).ToList();
                double x0 = all.Min(p => p.X), x1 = all.Max(p => p.X), y0 = all.Min(p => p.Y), y1 = all.Max(p => p.Y);
                const double edge = 12;
                double k = Math.Min((W - 2 * edge) / Math.Max(1, x1 - x0), (H - 2 * edge) / Math.Max(1, y1 - y0));
                Func<Point, Point> at = p => new Point(W / 2 + (p.X - (x0 + x1) / 2) * k, H / 2 - (p.Y - (y0 + y1) / 2) * k);

                foreach (var x in _others) dc.DrawGeometry(null, Other, Shape(x.Points, at, true));
                dc.DrawGeometry(null, Road, Shape(_o.Points, at, true));
                foreach (var stretch in _own)
                {
                    var g = Shape(stretch, at, false);
                    dc.DrawGeometry(null, Own, g);
                    var r = g.Bounds;
                    if (Math.Max(r.Width, r.Height) < 16) dc.DrawEllipse(null, Ring, new Point(r.X + r.Width / 2, r.Y + r.Height / 2), 11, 11);
                }

                // Start line, across the track
                Point a = at(_o.Points[0]), b = at(_o.Points[1]);
                var along = b - a;
                if (along.Length < 0.01) return;
                along.Normalize();
                var across = new Vector(-along.Y, along.X) * 6;
                dc.DrawLine(Start, a - across, a + across);
            }

            private static Geometry Shape(IList<Point> line, Func<Point, Point> at, bool closed)
            {
                var g = new StreamGeometry();
                using (var c = g.Open())
                {
                    c.BeginFigure(at(line[0]), false, closed);
                    c.PolyLineTo(line.Skip(1).Select(at).ToList(), true, true);
                }
                g.Freeze();
                return g;
            }
        }
    }
}
