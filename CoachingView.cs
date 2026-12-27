using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// Work plan of a circuit: the team's ideal lap (best passage of anyone in each corner),
    /// then, for the chosen driver, the three corners worth working on against it, each with
    /// the phase that costs time and the measure that explains it.
    /// </summary>
    internal class CoachingView : UserControl
    {
        /// <summary>Open the telemetry on two laps, zoomed on a corner (from, to in metres).</summary>
        public event Action<List<TelemetryView.Preset>, double, double> TelemetryRequested;

        private static string _subjectKey = "";   // the driver whose plan is shown

        private readonly List<DriverView> _drivers;
        private readonly string _circuit, _classLabel;
        private DriverView _subject;
        /// <summary>What the page adds to the menu: whose plan it is.</summary>
        public readonly StackPanel Menu = new StackPanel();
        private readonly Grid _body = new Grid();
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public CoachingView(List<DriverView> drivers, string circuit, string classLabel)
        {
            _drivers = drivers; _circuit = circuit; _classLabel = classLabel;
            _subject = drivers.Find(d => d.Key == _subjectKey) ?? drivers.Find(d => d.DbPath == null) ?? drivers[0];
            Content = new ScrollViewer { Content = _body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
            if (drivers.Count > 1)
            {
                Menu.Children.Add(Ui.MenuLine());
                Menu.Children.Add(Ui.MenuLabel("Pilote"));
                foreach (var d in drivers)
                {
                    var driver = d;
                    var item = Ui.MenuItem(d.Name, "workdriver", null);
                    item.IsChecked = d == _subject;
                    item.Checked += (s, e) => { _subject = driver; _subjectKey = driver.Key; Run(); };
                    Menu.Children.Add(item);
                }
            }
            Run();
        }

        // ─── Analysis ─────────────────────────────────────────────────────────

        private void Run()
        {
            _body.Children.Clear();
            _body.Children.Add(new TextBlock { Text = "Analyse des tours…", Foreground = Ui.Faint, FontStyle = FontStyles.Italic, FontSize = 13, Margin = new Thickness(4, 20, 0, 0) });
            var subject = _subject;
            Task.Run(() =>
            {
                CoachingEngine.Result result = null;
                TrackModel model = null;
                try
                {
                    var team = new List<CoachingEngine.Lap>();
                    var known = new List<TeleLapRef>();
                    foreach (var d in _drivers)
                    {
                        team.AddRange(Laps(d));
                        known.AddRange(TelemetryService.GetLaps(d, _circuit));
                    }
                    model = TelemetryService.TrackModelFor(_circuit, known);
                    if (model != null) team = Consistent(team, model);
                    result = CoachingEngine.Analyze(model, team, subject);
                }
                catch (Exception ex)
                {
                    SimHub.Logging.Current.Warn("[TeamPace] Work plan: " + ex);
                    result = new CoachingEngine.Result { Error = "Analyse impossible : " + ex.Message };
                }
                Dispatcher.BeginInvoke(new Action(() => Render(result, model)));
            });
        }

        /// <summary>
        /// Clean laps with telemetry of a driver on this circuit and category, the 40 most recent.
        /// Only laps tied to a results file: their category and validity are known.
        /// </summary>
        private List<CoachingEngine.Lap> Laps(DriverView d)
        {
            var refs = TelemetryService.GetLaps(d, _circuit).FindAll(l =>
                l.IsClean && l.File.Version >= 2 && l.Session != null && l.XmlLap != null &&
                (_classLabel == null || LmuCategoryStyle.GetShortName(l.Session.CarClass) == _classLabel));
            // The 40 most recent laps (the usual passage), plus the 10 fastest (a record set in
            // qualifying before a long race must count in the ideal lap)
            var fastest = new List<TeleLapRef>(refs);
            fastest.Sort((a, b) => a.LapSec.CompareTo(b.LapSec));
            refs.Sort((a, b) => b.Date.CompareTo(a.Date));
            if (refs.Count > 40) refs.RemoveRange(40, refs.Count - 40);
            for (int i = 0; i < Math.Min(10, fastest.Count); i++) if (!refs.Contains(fastest[i])) refs.Add(fastest[i]);
            var laps = new List<CoachingEngine.Lap>();
            foreach (var r in refs)
            {
                try { laps.Add(new CoachingEngine.Lap { Driver = d, Ref = r, Trace = TelemetryService.LoadTrace(r) }); }
                catch { }
            }
            return laps;
        }

        /// <summary>
        /// Laps whose recording matches the track: full length, and a recorded duration equal to
        /// the official time (a lap distance that jumped would shift every corner).
        /// </summary>
        private static List<CoachingEngine.Lap> Consistent(List<CoachingEngine.Lap> laps, TrackModel model)
        {
            return laps.FindAll(l =>
            {
                var t = l.Trace;
                return t.FirstDist < 10 && Math.Abs(t.DistAt(t.N - 1) - model.Length) < 40
                       && Math.Abs(t.Time[t.N - 1] - l.Ref.LapSec) < 0.6;
            });
        }

        // ─── Rendering ────────────────────────────────────────────────────────

        private void Render(CoachingEngine.Result r, TrackModel model)
        {
            _body.Children.Clear();
            _body.ColumnDefinitions.Clear();
            if (r.Error != null)
            {
                _body.Children.Add(new TextBlock
                {
                    Text = r.Error + "\n\nLa télémétrie de LMU est extraite à la fin de chaque session et avec « ⟳ Tout mettre à jour ».",
                    Foreground = Ui.Muted, FontSize = 13.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 20, 0, 0), MaxWidth = 700,
                    HorizontalAlignment = HorizontalAlignment.Left,
                });
                return;
            }
            _body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });

            var left = new StackPanel();
            bool own = _subject.DbPath == null;
            double gain = 0;
            foreach (var p in r.Priorities) gain += p.Gain;
            left.Children.Add(Ui.PanelTitle(r.Priorities.Count == 0 ? "Aucune priorité nette"
                    : string.Format("{0}{1} priorité{2}{3}", own ? "Tes " : "Les ", r.Priorities.Count, r.Priorities.Count > 1 ? "s" : "", own ? "" : " de " + r.SubjectName),
                r.Priorities.Count == 0 ? "Les passages habituels sont proches du tour idéal dans tous les virages." : string.Format(Inv, "{0:0.00} s à gagner par tour", gain), Records(r)));
            foreach (var p in r.Priorities) left.Children.Add(Card(p));

            left.Children.Add(AllCorners(r));
            Grid.SetColumn(left, 0);
            _body.Children.Add(left);

            var side = new StackPanel { Margin = new Thickness(14, 0, 0, 0) };
            var map = new TrackMap { Height = 300, ShowLegend = false, Cursor = Cursors.Arrow };
            if (model != null)
            {
                map.SetData(model, new List<TrackMap.Line>(), model.Length);
                map.SetView(0, model.Length);
                var marks = new List<KeyValuePair<double, string>>();
                foreach (var p in r.Priorities) marks.Add(new KeyValuePair<double, string>(p.Corner.Apex, p.Rank.ToString()));
                map.Highlights = marks;
            }
            side.Children.Add(Ui.Card(map, new Thickness(6)));
            Grid.SetColumn(side, 1);
            _body.Children.Add(side);
        }

        /// <summary>The three times the plan is about, at the right of the title.</summary>
        private static UIElement Records(CoachingEngine.Result r)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Action<string, double, Brush, string> add = (label, time, colour, tip) =>
            {
                var p = new StackPanel { Margin = new Thickness(26, 0, 0, 0), Background = Brushes.Transparent, ToolTip = tip };
                p.Children.Add(Ui.T(label, 12, Ui.Muted));
                p.Children.Add(Ui.T(double.IsNaN(time) ? "—" : Fmt.LapSec(time), 17, colour, FontWeights.SemiBold));
                line.Children.Add(p);
            };
            add("Tour idéal", r.Ideal, Ui.Amber, "Le meilleur passage de chacun, virage par virage");
            add("Record de l'équipe", r.TeamRecord, Ui.Green, r.TeamRecordBy);
            add("Record de " + r.SubjectName, r.SubjectRecord, Ui.Text, double.IsNaN(r.Ideal) || double.IsNaN(r.SubjectRecord) ? null
                : "+" + Fmt.Seconds(TimeSpan.FromSeconds(Math.Max(0, r.SubjectRecord - r.Ideal))) + " du tour idéal");
            return line;
        }

        private UIElement Card(CoachingEngine.Priority p)
        {
            var panel = new StackPanel();
            var head = new DockPanel();
            var num = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Ui.Amber, Margin = new Thickness(0, 0, 10, 0),
                Child = new TextBlock { Text = p.Rank.ToString(), FontWeight = FontWeights.Bold, FontSize = 14, Foreground = Ui.Frozen(Color.FromRgb(0x22, 0x23, 0x28)),
                                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
            DockPanel.SetDock(num, Dock.Left);
            head.Children.Add(num);
            var gain = Ui.T(string.Format(Inv, "−{0:0.00} s", p.Gain), 17, Ui.Amber, FontWeights.Bold);
            DockPanel.SetDock(gain, Dock.Right);
            head.Children.Add(gain);
            var name = new StackPanel { Orientation = Orientation.Horizontal };
            name.Children.Add(Ui.T(string.Format(Inv, "{0} · {1} {2:0}°", p.Corner.Name, p.Corner.Left ? "gauche" : "droite", p.Corner.Angle), 16, Ui.Text, FontWeights.Bold));
            // Only told when it is not the driver's own best
            if (!p.Against.EndsWith("meilleur passage")) name.Children.Add(Ui.T("   " + p.Against, 12, Ui.Muted));
            head.Children.Add(name);
            panel.Children.Add(head);

            panel.Children.Add(new TextBlock { Text = p.Text, TextWrapping = TextWrapping.Wrap, FontSize = 14, Foreground = Ui.Text, Margin = new Thickness(0, 8, 0, 8) });

            var mid = new DockPanel();
            var phases = new StackPanel { Width = 270, Margin = new Thickness(0, 0, 16, 0) };
            var bars = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
            var labels = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
            double worst = Math.Max(0.01, Math.Max(p.PhaseLoss[0], Math.Max(p.PhaseLoss[1], p.PhaseLoss[2])));
            var names = new[] { "freinage", "corde", "sortie" };
            for (int i = 0; i < 3; i++)
            {
                double share = Math.Max(0, p.PhaseLoss[i]) / worst;
                var c = share > 0.66 ? Color.FromRgb(0xFF, 0x8A, 0x65) : share > 0.33 ? Color.FromRgb(0x8D, 0x6E, 0x63) : Color.FromRgb(0x3A, 0x3B, 0x42);
                bars.Children.Add(new Border { Height = 8, CornerRadius = new CornerRadius(3), Background = Ui.Frozen(c), Margin = new Thickness(0, 0, 4, 0) });
                labels.Children.Add(Ui.T(string.Format(Inv, "{0} {1:0.00}", names[i], Math.Max(0, p.PhaseLoss[i])), 11, Ui.Muted));
            }
            phases.Children.Add(bars);
            phases.Children.Add(labels);
            phases.ToolTip = "Temps perdu dans chaque phase du virage";
            DockPanel.SetDock(phases, Dock.Left);
            mid.Children.Add(phases);
            // What costs time first
            var chips = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            foreach (var e in p.Evidence.OrderBy(x => x.Verdict))
            {
                var bg = e.Verdict < 0 ? Color.FromArgb(46, 239, 138, 99) : e.Verdict > 0 ? Color.FromArgb(36, 102, 187, 106) : Color.FromArgb(30, 255, 255, 255);
                var fg = e.Verdict < 0 ? Color.FromRgb(0xF5, 0xB4, 0x9B) : e.Verdict > 0 ? Color.FromRgb(0x9F, 0xD3, 0xA2) : Color.FromRgb(0xD5, 0xD7, 0xDD);
                var chip = new Border
                {
                    Background = Ui.Frozen(bg), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 6),
                    Child = new TextBlock { Text = e.Text, FontSize = 12, Foreground = Ui.Frozen(fg) },
                };
                chips.Children.Add(chip);
            }
            var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            if (chips.Children.Count > 0)
            {
                chips.Visibility = Visibility.Collapsed;
                var link = Ui.Button("Mesures", "Les mesures de ce virage, face au meilleur passage");
                link.Margin = new Thickness(0, 0, 8, 0);
                link.Click += (snd, ev) => { bool open = chips.Visibility != Visibility.Visible; chips.Visibility = open ? Visibility.Visible : Visibility.Collapsed; Ui.SetOn(link, open); };
                foot.Children.Add(link);
            }
            var go = Ui.Button("Télémétrie →", "Les deux tours superposés, zoomés sur ce virage\n" + p.Basis);
            go.Click += (s, e) => OpenTelemetry(p);
            foot.Children.Add(go);
            mid.Children.Add(foot);
            panel.Children.Add(mid);
            panel.Children.Add(chips);

            var card = Ui.Card(panel, new Thickness(14, 12, 14, 12));
            card.Margin = new Thickness(0, 0, 0, 10);
            return card;
        }

        private void OpenTelemetry(CoachingEngine.Priority p)
        {
            var presets = new List<TelemetryView.Preset>();
            foreach (var lap in new[] { p.Mine, p.Reference })
            {
                if (lap == null) continue;
                presets.Add(new TelemetryView.Preset
                {
                    DriverKey = lap.Driver.Key,
                    SessionFileId = lap.Ref.Session != null ? lap.Ref.Session.FileId : null,
                    LapNum = lap.Ref.Session != null ? lap.Ref.LapNum : 0,
                });
            }
            var h = TelemetryRequested;
            if (h != null) h(presets, p.Corner.Start - 120, p.Corner.End + 60);
        }

        private UIElement AllCorners(CoachingEngine.Result r)
        {
            var table = new StackPanel { Margin = new Thickness(0, 10, 0, 0), Visibility = Visibility.Collapsed };
            var all = Ui.Button("Tous les virages");
            all.HorizontalAlignment = HorizontalAlignment.Left;
            all.Click += (s, e) => { bool open = table.Visibility != Visibility.Visible; table.Visibility = open ? Visibility.Visible : Visibility.Collapsed; Ui.SetOn(all, open); };
            var widths = new[] { 150.0, 110, 110, 110, 100, 140 };
            Func<string[], Brush, bool, UIElement> row = (cells, color, head) =>
            {
                var g = new Grid { MinHeight = 26 };
                foreach (var w in widths) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
                for (int i = 0; i < cells.Length; i++)
                {
                    var t = Ui.T(cells[i], head ? 12 : 13, head ? Ui.Faint : (i == 4 ? color : Ui.Text));
                    t.Margin = new Thickness(6, 0, 6, 0);
                    Grid.SetColumn(t, i);
                    g.Children.Add(t);
                }
                return new Border { Child = g, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1), Background = head ? Ui.HeaderBg : Brushes.Transparent };
            };
            table.Children.Add(row(new[] { "Virage", "Meilleur", "Habituel", "Tour idéal", "À gagner", "Phase" }, Ui.Text, true));
            foreach (var c in r.Corners)
                table.Children.Add(row(new[]
                {
                    string.Format(Inv, "{0} · {1} {2:0}°", c.Corner.Name, c.Corner.Left ? "G" : "D", c.Corner.Angle),
                    string.Format(Inv, "{0:0.000}", c.MyBest), string.Format(Inv, "{0:0.000}", c.MyMedian),
                    c.Reference > 0 ? string.Format(Inv, "{0:0.000}  {1}", c.Reference, Initials(c.ReferenceBy)) : "—",
                    c.Gain > 0.005 ? string.Format(Inv, "−{0:0.00} s", c.Gain) : "—",
                    c.Phase ?? "",
                }, c.Gain > 0.1 ? Ui.Amber : Ui.Muted, false));
            var host = new StackPanel { Margin = new Thickness(0, 2, 0, 0) };
            host.Children.Add(all);
            host.Children.Add(table);
            return host;
        }

        private static string Initials(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            var s = "";
            foreach (var w in name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) s += char.ToUpperInvariant(w[0]);
            return "(" + s + ")";
        }
    }
}
