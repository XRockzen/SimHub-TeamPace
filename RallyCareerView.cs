using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// Rally career, same pages as the other games. "Records": one row per stage × category, every
    /// driver's best run, penalties included. "Bilan et activité": the key figures and the driving time.
    /// </summary>
    internal class RallyCareerView : UserControl
    {
        public event Action<RallyDriver, RallySession, string> SessionOpened;   // driver, session, category

        private class Line { public string Key; public RallyStage Stage; public string ClassId; public RallyBest[] Cells; public int Best = int.MaxValue, Timed; }

        // Kept while browsing
        private static string _page = "records";
        private static string _focus;   // the stage which stands out in the activity
        private static bool _hideHome;
        private static readonly HashSet<string> _classes = new HashSet<string>(), _surfaces = new HashSet<string>();
        private static DateTime? _from, _to;

        private readonly List<RallyDriver> _drivers;
        private readonly List<Line> _lines = new List<Line>();
        private readonly List<GlobalActivityChartRenderer> _charts = new List<GlobalActivityChartRenderer>();
        private readonly Grid _content = new Grid();
        private readonly StackPanel _filter = new StackPanel();
        private DriverTable _table;

        public RallyCareerView(List<RallyDriver> drivers)
        {
            _drivers = drivers;
            Collect();
            var menu = new StackPanel();
            Page(menu, "Records", "records");
            Page(menu, "Bilan et activité", "summary");
            menu.Children.Add(_filter);
            if (_lines.Count > 1)
            {
                _filter.Children.Add(Ui.MenuLine());
                RallyUi.Tags(_filter, _lines.ConvertAll(l => new KeyValuePair<RallyStage, string>(l.Stage, l.ClassId)), _classes, _surfaces, FillRecords);
                if (_lines.Exists(l => l.Stage.Home) && _lines.Exists(l => !l.Stage.Home))
                    Ui.MenuSwitch(_filter, "Spéciales maison", "Montrer aussi les spéciales ajoutées au jeu", !_hideHome, v => { _hideHome = !v; FillRecords(); });
                else _hideHome = false;
            }
            else { _classes.Clear(); _surfaces.Clear(); _hideHome = false; }
            Content = Ui.SideMenu(new ScrollViewer { Content = menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }, _content);
            Show();
            Unloaded += (s, e) => DetachCharts();
        }

        private void Page(Panel menu, string title, string key)
        {
            var item = Ui.MenuItem(title, "rallycareer", null);
            item.IsChecked = _page == key;
            item.Checked += (s, e) => { _page = key; Show(); };
            menu.Children.Add(item);
        }

        private void Show()
        {
            DetachCharts();
            _content.Children.Clear();
            _filter.Visibility = _page == "records" ? Visibility.Visible : Visibility.Collapsed;
            if (_lines.Count == 0) _content.Children.Add(Ui.PanelTitle("Aucune spéciale terminée", "Terminez une spéciale dans Assetto Corsa Rally : son temps arrive ici.", null));
            else _content.Children.Add(_page == "records" ? BuildRecords() : BuildSummary());
        }

        private void DetachCharts()
        {
            foreach (var c in _charts) c.Detach();
            _charts.Clear();
        }

        private void Collect()
        {
            var byKey = new Dictionary<string, Line>();
            for (int i = 0; i < _drivers.Count; i++)
                foreach (var b in _drivers[i].Bests)
                {
                    Line l;
                    if (!byKey.TryGetValue(b.Key, out l))
                    {
                        byKey[b.Key] = l = new Line { Key = b.Key, Stage = b.Stage, ClassId = b.ClassId, Cells = new RallyBest[_drivers.Count] };
                        _lines.Add(l);
                    }
                    l.Cells[i] = b;
                    l.Timed++;
                    l.Best = Math.Min(l.Best, b.Run.TotalMs);
                }
            _lines.Sort((a, b) =>
            {
                int c = RallyUi.Compare(a.Stage, b.Stage);
                return c != 0 ? c : string.Compare(a.ClassId, b.ClassId, StringComparison.OrdinalIgnoreCase);
            });
        }

        private bool Passes(Line l) { return RallyUi.Passes(l.Stage, l.ClassId, _classes, _surfaces, _hideHome); }

        private int RecordsHeld(int driver, bool filtered)
        {
            int n = 0;
            foreach (var l in _lines)
                if (l.Stage.Comparable && l.Timed > 1 && l.Cells[driver] != null && l.Cells[driver].Run.TotalMs == l.Best && (!filtered || Passes(l))) n++;
            return n;
        }

        // ─── Records ──────────────────────────────────────────────────────────

        private UIElement BuildRecords()
        {
            var root = new DockPanel();
            var title = Ui.PanelTitle("Records par spéciale", null, null, "Temps total, pénalités comprises. Une spéciale maison ne se compare entre pilotes qu'à partir d'une version officielle (V1, V2…).");
            DockPanel.SetDock(title, Dock.Top);
            root.Children.Add(title);
            _table = new DriverTable(_drivers.ConvertAll(d => d.View),
                new[] { new DriverTable.Col("Spéciale", 216, 1, 0), new DriverTable.Col("Surface", 84, 0, 3), new DriverTable.Col("Catégorie", 96, 0, 0) },
                new[] { new DriverTable.Col("Record", 138, 0.35, 0), new DriverTable.Col("Voiture", 146, 0, 2), new DriverTable.Col("Passages", 74, 0, 1) });
            FillRecords();
            root.Children.Add(Ui.Card(_table, new Thickness(0)));
            return root;
        }

        private void FillRecords()
        {
            _table.Clear();
            string previous = null;
            foreach (var l in _lines)
            {
                if (!Passes(l)) continue;
                var line = l;
                var g = _table.NewRow();
                TextBlock name;
                DriverTable.Place(g, RallyUi.Stage(l.Stage, out name), 0);
                if (l.Stage.Key == previous) name.Foreground = Ui.Faint;   // the same stage in another category
                previous = l.Stage.Key;
                if (l.Stage.Surface != null) DriverTable.Place(g, Ui.T(RallyStages.SurfaceName(l.Stage.Surface), 12, Ui.Muted), 1);
                DriverTable.Place(g, RallyUi.Category(l.ClassId), 2);
                for (int i = 0; i < _drivers.Count; i++)
                {
                    var b = l.Cells[i]; int col = _table.DriverCol(i);
                    if (b == null) { DriverTable.Place(g, Ui.T("—", 13, Ui.Faint), col); continue; }
                    var time = DriverTable.Time(RallyUi.Time(b.Run.TotalMs), RallyUi.Ticks(b.Run.TotalMs), RallyUi.Ticks(l.Best), l.Stage.Comparable ? l.Timed : 0);
                    var tip = RallyStages.CarName(b.Run.CarId) + "  ·  " + b.Session.Date().ToString("dd/MM/yy");
                    if (b.Run.PenaltyMs > 0) tip += "\nDont " + RallyUi.Penalty(b.Run.PenaltyMs) + " de pénalité";
                    var weather = RallyStages.WeatherName(b.Run.Weather);
                    if (weather != null) tip += "\n" + weather;
                    time.ToolTip = tip;
                    DriverTable.Place(g, time, col);
                    DriverTable.Place(g, RallyUi.Note(RallyStages.CarName(b.Run.CarId)), col + 1);
                    DriverTable.Place(g, Ui.T(b.Count.ToString(), 12, Ui.Muted), col + 2);
                }
                // The session of the best time, else the first driver's
                int best = Array.FindIndex(l.Cells, c => c != null && c.Run.TotalMs == line.Best);
                _table.AddRow(g, false, null, e => { var h = SessionOpened; if (h != null) h(_drivers[best], line.Cells[best].Session, line.ClassId); });
            }
            if (previous == null) _table.Rows.Children.Add(Ui.Empty("Aucune spéciale pour ces filtres."));
            if (_drivers.Count > 1)
                for (int i = 0; i < _drivers.Count; i++) _table.SetNote(i, "★ " + RecordsHeld(i, true), "Records détenus face aux pilotes affichés");
        }

        // ─── Key figures ──────────────────────────────────────────────────────

        private UIElement BuildSummary()
        {
            var page = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            page.Children.Add(Ui.PanelTitle("Bilan et activité", null, null));
            var names = new List<string> { "Passages", "Spéciales", "Kilomètres", "Roulage", "Sans pénalité" };
            if (_drivers.Count > 1) names.Add("Records");
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.5, GridUnitType.Star) });
            foreach (var n in names) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(26) });
            for (int k = 0; k < names.Count; k++) Cell(g, Ui.T(names[k], 12, Ui.Muted), 0, k + 1);
            for (int i = 0; i < _drivers.Count; i++)
            {
                g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
                var line = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 1, 0, 0) };
                Grid.SetColumnSpan(line, names.Count + 1);
                Cell(g, line, i + 1, 0);
                Cell(g, Ui.T(_drivers[i].Name, 13, Ui.Light(_drivers[i].Brush), FontWeights.SemiBold), i + 1, 0);
                var values = Figures(i);
                for (int k = 0; k < names.Count; k++) Cell(g, Ui.T(values[k], 16, Ui.Text, FontWeights.SemiBold), i + 1, k + 1);
            }
            Ui.Section(page, "Chiffres clés", "Les spéciales terminées seulement : le jeu ne garde pas les abandons.").Children.Add(g);
            page.Children.Add(BuildActivity());
            return new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        }

        private static void Cell(Grid g, UIElement e, int row, int col)
        {
            Grid.SetRow(e, row); Grid.SetColumn(e, col);
            g.Children.Add(e);
        }

        private string[] Figures(int driver)
        {
            int runs = 0, clean = 0; double km = 0, ms = 0;
            var stages = new HashSet<string>();
            foreach (var s in _drivers[driver].Sessions)
            {
                stages.Add(s.StageId);
                double length = RallyRules.Stage(s).Km;
                foreach (var r in s.Runs) { runs++; km += length; ms += r.DrivenMs(); if (r.PenaltyMs == 0) clean++; }
            }
            return new[] { runs.ToString(), stages.Count.ToString(), Math.Round(km).ToString("N0", Fmt.Fr), Fmt.TotalTime(TimeSpan.FromMilliseconds(ms)), clean.ToString(), RecordsHeld(driver, false).ToString() };
        }

        // ─── Activity ─────────────────────────────────────────────────────────

        private UIElement BuildActivity()
        {
            DateTime? first = null; double max = 0;
            var acts = new List<List<ActivityLap>>();
            var totals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var stages = new Dictionary<string, RallyStage>();
            foreach (var d in _drivers)
            {
                var act = new List<ActivityLap>();
                foreach (var s in d.Sessions)
                {
                    var stage = RallyRules.Stage(s); double ms = 0;
                    stages[stage.Title] = stage;
                    foreach (var r in s.Runs) ms += r.DrivenMs();
                    var date = s.Date();
                    act.Add(new ActivityLap { TrackName = stage.Title, Date = date, LapTime = TimeSpan.FromMilliseconds(ms) });
                    if (!first.HasValue || date < first.Value) first = date;
                    int n; totals.TryGetValue(stage.Title, out n); totals[stage.Title] = n + 1;
                }
                acts.Add(act);
                max = Math.Max(max, GlobalActivityChartRenderer.MaxWeeklyValue(act, true));
            }
            var names = new List<string>(totals.Keys);
            names.Sort((a, b) => totals[b].CompareTo(totals[a]));

            var panel = new StackPanel();
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var box = new ComboBox { Width = 280, Height = 26, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, ToolTip = "Faire ressortir une spéciale" };
            RallyUi.Fill(box, stages.Values);
            bool syncing = false;
            Action<string> select = title =>
            {
                RallyStage chosen; string key = title != null && stages.TryGetValue(title, out chosen) ? chosen.Key : null;
                _focus = key != null ? title : null;
                foreach (var c in _charts) c.SelectTrack(_focus);
                syncing = true; Circuits.Choose(box, key); syncing = false;
            };
            box.SelectedIndex = 0;
            box.SelectionChanged += (s, e) =>
            {
                if (syncing) return;
                var key = Circuits.Chosen(box); string title = null;
                foreach (var kv in stages) if (kv.Value.Key == key) title = kv.Key;
                select(title);
            };
            DockPanel.SetDock(box, Dock.Right);
            head.Children.Add(box);
            var t = new StackPanel { Orientation = Orientation.Horizontal };
            t.Children.Add(Ui.T("Heures par semaine", 14, Ui.Text, FontWeights.SemiBold));
            t.Children.Add(Ui.HelpMark("Une couleur par spéciale : cliquez sur une barre pour la faire ressortir chez tous les pilotes. Les deux poignées sous le dernier graphique choisissent la période ; double-clic entre elles : tout l'historique."));
            head.Children.Add(t);
            panel.Children.Add(head);

            double height = _drivers.Count <= 2 ? 130 : _drivers.Count == 3 ? 105 : 85;
            for (int i = 0; i < _drivers.Count; i++)
            {
                var row = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
                var name = Ui.T(_drivers[i].Name, 13, Ui.Light(_drivers[i].Brush), FontWeights.SemiBold);
                name.Width = 110;
                DockPanel.SetDock(name, Dock.Left);
                row.Children.Add(name);
                bool last = i == _drivers.Count - 1;
                var canvas = new Canvas { Height = height + (last ? 18 : 0), Background = Brushes.Transparent, ClipToBounds = true };
                row.Children.Add(canvas);
                panel.Children.Add(row);
                var chart = new GlobalActivityChartRenderer { ScaleMinDate = first, ScaleMaxValue = max > 0 ? (double?)max : null, RangeHandles = last, ViewFrom = _from, ViewTo = _to };
                if (last) { chart.RangeChanged += () => ApplyPeriod(chart, acts); chart.RangeMoving += () => ApplyPeriod(chart, acts); }
                chart.Attach(canvas, acts[i], names);
                chart.SetMode(true);
                chart.TrackClicked += select;
                _charts.Add(chart);
                if (last) ApplyPeriod(chart, acts);
            }
            if (_focus != null) Dispatcher.BeginInvoke(new Action(() => select(_focus)), System.Windows.Threading.DispatcherPriority.Loaded);
            return Ui.Card(panel, new Thickness(16, 12, 16, 12));
        }

        /// <summary>The period chosen with the handles, on every driver's chart, with a common scale.</summary>
        private void ApplyPeriod(GlobalActivityChartRenderer source, List<List<ActivityLap>> acts)
        {
            _from = source.ViewFrom; _to = source.ViewTo;
            double max = 0;
            foreach (var a in acts) max = Math.Max(max, GlobalActivityChartRenderer.MaxWeeklyValue(a, true, _from, _to));
            foreach (var c in _charts)
            {
                c.ViewFrom = _from; c.ViewTo = _to;
                c.PeriodScaleMax = max > 0 ? (double?)max : null;
                c.SetMode(c.UseHours);
            }
        }
    }
}
