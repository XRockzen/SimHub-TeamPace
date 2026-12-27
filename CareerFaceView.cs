using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// Career: a menu on the left, one page on the right. "Records": one row per circuit × category
    /// with every displayed driver's best lap. "Bilan et activité": the key figures, one row per
    /// driver, and the hours driven week after week.
    /// </summary>
    internal class CareerFaceView : UserControl
    {
        public event Action<string, string, string> CircuitOpened;   // circuit, class label, raw class

        private class Line
        {
            public string Key, Circuit, ClassLabel, RawClass, ClassBg;
            public LmuCircuitBestRow[] Cells;   // per driver, null when never driven
            public long Best;
            public int Timed;                   // drivers with a time
            public Border Row;
            public TextBlock Name;
        }

        // Kept while browsing
        private static string _page = "records";
        private static string _focusKey;
        private static DateTime? _from, _to;   // the period of the activity

        private readonly List<DriverView> _drivers;
        private readonly HashSet<string> _classes;   // none = all
        private readonly List<Line> _lines = new List<Line>();
        private readonly List<GlobalActivityChartRenderer> _charts = new List<GlobalActivityChartRenderer>();
        private readonly Grid _content = new Grid();
        private readonly StackPanel _filter = new StackPanel();
        private DriverTable _table;
        private ComboBox _circuits;
        private bool _syncing;

        public CareerFaceView(List<DriverView> drivers, HashSet<string> activeClasses)
        {
            _drivers = drivers;
            _classes = activeClasses;
            Collect();

            var menu = new StackPanel();
            Page(menu, "Records", "records");
            Page(menu, "Bilan et activité", "summary");
            menu.Children.Add(_filter);
            BuildFilter();
            Content = Ui.SideMenu(new ScrollViewer { Content = menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }, _content);
            Show();
            Unloaded += (s, e) => DetachCharts();
        }

        private void Page(Panel menu, string title, string key)
        {
            var item = Ui.MenuItem(title, "career", null);
            item.IsChecked = _page == key;
            item.Checked += (s, e) => { _page = key; Show(); };
            menu.Children.Add(item);
        }

        private void Show()
        {
            DetachCharts();
            _content.Children.Clear();
            _circuits = null;
            foreach (var l in _lines) { l.Row = null; l.Name = null; }
            bool records = _page == "records";
            _filter.Visibility = records ? Visibility.Visible : Visibility.Collapsed;
            if (_lines.Count == 0) _content.Children.Add(Ui.PanelTitle("Aucun tour chronométré", "Roulez dans LMU, puis cliquez sur « Tout mettre à jour ».", null));
            else _content.Children.Add(records ? BuildRecords() : BuildSummary());
            if (_focusKey != null) Dispatcher.BeginInvoke(new Action(() => Select(_focusKey, true)), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void DetachCharts()
        {
            foreach (var c in _charts) c.Detach();
            _charts.Clear();
        }

        // ─── Data ─────────────────────────────────────────────────────────────

        private void Collect()
        {
            var byKey = new Dictionary<string, Line>();
            for (int i = 0; i < _drivers.Count; i++)
            {
                foreach (var r in CareerColumn.BuildCircuitRows(_drivers[i].Sessions))
                {
                    Line l;
                    if (!byKey.TryGetValue(r.Key, out l))
                    {
                        l = new Line { Key = r.Key, Circuit = r.Circuit, ClassLabel = r.CarClassLabel, ClassBg = r.CarClassBg, Best = long.MaxValue, Cells = new LmuCircuitBestRow[_drivers.Count] };
                        byKey[r.Key] = l;
                        _lines.Add(l);
                    }
                    l.Cells[i] = r;
                    if (r.BestTicks > 0) { l.Timed++; l.Best = Math.Min(l.Best, r.BestTicks); }
                }
                foreach (var s in _drivers[i].Sessions)
                {
                    Line l;
                    if (byKey.TryGetValue(s.TrackDisplayName + "|" + LmuCategoryStyle.GetShortName(s.CarClass), out l) && l.RawClass == null) l.RawClass = s.CarClass;
                }
            }
            // By circuit, then category ("Monza" before "Monza – Curva Grande")
            _lines.Sort((a, b) =>
            {
                int c = string.Compare(a.Circuit, b.Circuit, StringComparison.OrdinalIgnoreCase);
                return c != 0 ? c : string.Compare(a.ClassLabel, b.ClassLabel, StringComparison.OrdinalIgnoreCase);
            });
        }

        private bool Passes(Line l) { return _classes.Count == 0 || _classes.Contains(l.ClassLabel); }

        private int RecordsHeld(int driver, bool filtered)
        {
            int n = 0;
            foreach (var l in _lines)
                if (l.Timed > 1 && l.Cells[driver] != null && l.Cells[driver].BestTicks == l.Best && (!filtered || Passes(l))) n++;
            return n;
        }

        // ─── Categories ───────────────────────────────────────────────────────

        private void BuildFilter()
        {
            var colours = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in _lines) colours[l.ClassLabel] = l.ClassBg ?? "#555555";
            _classes.IntersectWith(colours.Keys);
            if (colours.Count < 2) return;
            _filter.Children.Add(Ui.MenuLine());
            _filter.Children.Add(Ui.MenuLabel("Catégories"));
            var tags = new List<string[]>();
            foreach (var kv in colours) tags.Add(new[] { kv.Key, kv.Key, kv.Value, "Afficher ou masquer cette catégorie" });
            Ui.MenuTags(_filter, tags, _classes, ApplyClassFilter);
        }

        private void ApplyClassFilter()
        {
            string previous = null;
            foreach (var l in _lines)
            {
                bool on = Passes(l);
                l.Row.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
                if (!on) continue;
                l.Name.Foreground = l.Circuit == previous ? Ui.Faint : Ui.Text;   // the same circuit in another category
                previous = l.Circuit;
            }
            if (_drivers.Count > 1)
                for (int i = 0; i < _drivers.Count; i++) _table.SetNote(i, "★ " + RecordsHeld(i, true), "Records détenus face aux pilotes affichés");
        }

        // ─── Records ──────────────────────────────────────────────────────────

        private UIElement BuildRecords()
        {
            var root = new DockPanel();
            var title = Ui.PanelTitle("Records par circuit", _drivers.Count > 1
                ? "Le plus rapide en vert, l'écart des autres à côté. Double-clic : la page du circuit."
                : "Votre meilleur tour sur chaque circuit. Double-clic : la page du circuit.", null);
            DockPanel.SetDock(title, Dock.Top);
            root.Children.Add(title);

            _table = new DriverTable(_drivers,
                new[] { new DriverTable.Col("Circuit", 200, 1, 0), new DriverTable.Col("Catégorie", 96, 0, 0) },
                new[] { new DriverTable.Col("Record", 132, 0.35, 0), new DriverTable.Col("Voiture", 134, 0, 2), new DriverTable.Col("Roulage", 80, 0, 1) });
            foreach (var l in _lines) { l.Row = BuildRow(l); _table.Rows.Children.Add(l.Row); }
            root.Children.Add(Ui.Card(_table, new Thickness(0)));
            ApplyClassFilter();
            return root;
        }

        private Border BuildRow(Line l)
        {
            var g = _table.NewRow();
            DriverTable.Place(g, DriverTable.Circuit(l.Circuit, out l.Name), 0);
            DriverTable.Place(g, Ui.Badge(l.ClassLabel, l.ClassBg ?? "#555555"), 1);
            for (int i = 0; i < _drivers.Count; i++)
            {
                var r = l.Cells[i];
                int col = _table.DriverCol(i);
                if (r == null) { DriverTable.Place(g, Ui.T("—", 13, Ui.Faint), col); continue; }
                var time = DriverTable.Time(r.BestLap, r.BestTicks, l.Best, l.Timed);
                time.ToolTip = string.Format("{0}  ·  {1}  ·  {2} de roulage", r.Voiture, r.Date, r.TotalTime);
                DriverTable.Place(g, time, col);
                var car = Ui.T(r.Voiture, 12.5, Ui.Muted);
                car.ToolTip = r.Voiture;
                DriverTable.Place(g, car, col + 1);
                DriverTable.Place(g, Ui.T(r.TotalTime, 12.5, Ui.Muted), col + 2);
            }

            var row = new Border { Child = g, Background = Brushes.Transparent, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1), Cursor = Cursors.Hand };
            row.MouseEnter += (s, e) => { if (_focusKey != l.Key) row.Background = Ui.Hover; };
            row.MouseLeave += (s, e) => { if (_focusKey != l.Key) row.Background = Brushes.Transparent; };
            row.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                if (e.ClickCount != 2) { Select(_focusKey == l.Key ? null : l.Key, false); return; }
                var h = CircuitOpened;
                if (h != null) h(l.Circuit, l.ClassLabel, l.RawClass);
            };
            return row;
        }

        /// <summary>The chosen circuit (null = none): its row in the records, its colour in the activity.</summary>
        private void Select(string key, bool scroll)
        {
            _focusKey = key;
            Line focused = null;
            foreach (var l in _lines)
            {
                if (l.Key == key) focused = l;
                if (l.Row != null) l.Row.Background = l.Key == key ? Ui.Selected : Brushes.Transparent;
            }
            foreach (var c in _charts) c.SelectTrack(focused != null ? focused.Circuit : null);
            if (_circuits != null)
            {
                _syncing = true;
                _circuits.SelectedIndex = focused != null ? Math.Max(0, _circuits.Items.IndexOf(focused.Circuit)) : 0;
                _syncing = false;
            }
            if (scroll && focused != null && focused.Row != null) focused.Row.BringIntoView();
        }

        private void SelectCircuit(string circuit)
        {
            Line match = null;
            if (circuit != null) match = _lines.Find(l => string.Equals(l.Circuit, circuit, StringComparison.OrdinalIgnoreCase));
            Select(match != null ? match.Key : null, false);
        }

        // ─── Key figures ──────────────────────────────────────────────────────

        private UIElement BuildSummary()
        {
            var page = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            page.Children.Add(Ui.PanelTitle("Bilan et activité", "Tout ce qui a été roulé dans LMU, toutes catégories confondues.", null));
            BuildFigures(Ui.Section(page, "Chiffres clés", null));
            page.Children.Add(BuildActivity());
            return new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        }

        private void BuildFigures(Panel host)
        {
            var names = new List<string> { "Courses", "Victoires", "Podiums", "Top 5", "Abandons", "Tours", "Roulage" };
            if (_drivers.Count > 1) names.Add("Records");
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.5, GridUnitType.Star) });
            foreach (var n in names) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(26) });
            for (int k = 0; k < names.Count; k++) Cell(g, Ui.T(names[k], 12, Ui.Faint), 0, k + 1);
            for (int i = 0; i < _drivers.Count; i++)
            {
                g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
                var line = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 1, 0, 0) };
                Grid.SetColumnSpan(line, names.Count + 1);
                Cell(g, line, i + 1, 0);
                Cell(g, Ui.T(_drivers[i].Name, 13.5, Ui.Light(_drivers[i].Brush), FontWeights.SemiBold), i + 1, 0);
                var values = Figures(i);
                for (int k = 0; k < names.Count; k++) Cell(g, Ui.T(values[k], 17, Ui.Text, FontWeights.SemiBold), i + 1, k + 1);
            }
            host.Children.Add(g);
        }

        private static void Cell(Grid g, UIElement e, int row, int col)
        {
            Grid.SetRow(e, row); Grid.SetColumn(e, col);
            g.Children.Add(e);
        }

        private string[] Figures(int driver)
        {
            int races = 0, wins = 0, podiums = 0, top5 = 0, dnf = 0, laps = 0;
            var driving = TimeSpan.Zero;
            foreach (var s in _drivers[driver].Sessions)
            {
                laps += s.TotalLaps;
                driving = driving + CareerColumn.SessionDuration(s);
                if (!s.IsRace) continue;
                races++;
                if (s.IsFinished)
                {
                    int p = s.ClassPosition > 0 ? s.ClassPosition : s.Position;
                    if (p == 1) wins++;
                    if (p > 0 && p <= 3) podiums++;
                    if (p > 0 && p <= 5) top5++;
                }
                else if (s.TotalLaps > 0) dnf++;
            }
            return new[] { races.ToString(), wins.ToString(), podiums.ToString(), top5.ToString(), dnf.ToString(), laps.ToString(), Hours(driving), RecordsHeld(driver, false).ToString() };
        }

        /// <summary>Driving time in whole hours ("97 h"), minutes under an hour.</summary>
        private static string Hours(TimeSpan t)
        {
            if (t <= TimeSpan.Zero) return "—";
            return t.TotalHours < 1 ? string.Format("{0} min", Math.Max(1, (int)Math.Round(t.TotalMinutes))) : string.Format("{0} h", (int)Math.Round(t.TotalHours));
        }

        // ─── Activity ─────────────────────────────────────────────────────────

        private UIElement BuildActivity()
        {
            DateTime? scaleMin = null;
            double scaleMax = 0;
            var acts = new List<List<ActivityLap>>();
            var totals = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in _drivers)
            {
                var act = CareerColumn.BuildActivity(d.Sessions);
                acts.Add(act);
                foreach (var a in act)
                {
                    if (!scaleMin.HasValue || a.Date < scaleMin.Value) scaleMin = a.Date;
                    double t; totals.TryGetValue(a.TrackName, out t); totals[a.TrackName] = t + 1;
                }
                scaleMax = Math.Max(scaleMax, GlobalActivityChartRenderer.MaxWeeklyValue(act, true));
            }
            // Same colour for a circuit in every driver's chart
            var tracks = new List<string>(totals.Keys);
            tracks.Sort((a, b) => totals[b].CompareTo(totals[a]));

            var panel = new StackPanel();
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            _circuits = new ComboBox { Width = 280, Height = 26, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, ToolTip = "Faire ressortir un circuit" };
            _circuits.Items.Add("Tous les circuits");
            foreach (var l in _lines) if (!_circuits.Items.Contains(l.Circuit)) _circuits.Items.Add(l.Circuit);
            _circuits.SelectedIndex = 0;
            _circuits.SelectionChanged += (s, e) => { if (!_syncing) SelectCircuit(_circuits.SelectedIndex <= 0 ? null : (string)_circuits.SelectedItem); };
            DockPanel.SetDock(_circuits, Dock.Right);
            head.Children.Add(_circuits);
            var title = new StackPanel { Orientation = Orientation.Horizontal };
            title.Children.Add(Ui.T("Heures par semaine", 14, Ui.Text, FontWeights.SemiBold));
            title.Children.Add(Ui.HelpMark("Une couleur par circuit : cliquez sur une barre pour le faire ressortir chez tous les pilotes. Les deux poignées sous le dernier graphique choisissent la période ; double-clic entre elles : tout l'historique."));
            head.Children.Add(title);
            panel.Children.Add(head);

            double height = _drivers.Count <= 2 ? 130 : _drivers.Count == 3 ? 105 : 85;
            for (int i = 0; i < _drivers.Count; i++)
            {
                var row = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
                var name = Ui.T(_drivers[i].Name, 13, Ui.Light(_drivers[i].Brush), FontWeights.SemiBold);
                name.Width = 110;
                DockPanel.SetDock(name, Dock.Left);
                row.Children.Add(name);
                bool last = i == _drivers.Count - 1;   // the period handles under the last chart, for every driver
                var canvas = new Canvas { Height = height + (last ? 18 : 0), Background = Brushes.Transparent, ClipToBounds = true };
                row.Children.Add(canvas);
                panel.Children.Add(row);

                var chart = new GlobalActivityChartRenderer
                {
                    ScaleMinDate = scaleMin, ScaleMaxValue = scaleMax > 0 ? (double?)scaleMax : null,
                    RangeHandles = last, ViewFrom = _from, ViewTo = _to,
                };
                if (last) { chart.RangeChanged += () => ApplyPeriod(chart, acts); chart.RangeMoving += () => ApplyPeriod(chart, acts); }
                chart.Attach(canvas, acts[i], tracks);
                chart.SetMode(true);
                chart.TrackClicked += SelectCircuit;
                _charts.Add(chart);
                if (last) ApplyPeriod(chart, acts);
            }
            return Ui.Card(panel, new Thickness(16, 12, 16, 12));
        }

        /// <summary>The period chosen with the handles, on every driver's chart, with a scale common to them.</summary>
        private void ApplyPeriod(GlobalActivityChartRenderer source, List<List<ActivityLap>> acts)
        {
            _from = source.ViewFrom; _to = source.ViewTo;
            double max = 0;
            foreach (var a in acts) max = Math.Max(max, GlobalActivityChartRenderer.MaxWeeklyValue(a, true, _from, _to));
            foreach (var c in _charts)
            {
                c.ViewFrom = _from; c.ViewTo = _to;
                c.PeriodScaleMax = max > 0 ? (double?)max : null;
                c.SetMode(c.UseHours);   // the dragged chart too: the common scale
            }
        }
    }
}
