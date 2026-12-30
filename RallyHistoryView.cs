using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace User.TeamPace
{
    /// <summary>Rally history: one row per session, grouped by day, newest first; two drivers on the same stage at the same time share it.</summary>
    internal class RallyHistoryView : UserControl
    {
        public event Action<RallyDriver, RallySession, string> SessionOpened;

        private class Event { public RallySession[] Sessions; public RallySession Any; public RallyStage Stage; public string ClassId; public int Count; }

        // Filters kept while browsing; nothing chosen = everything
        private static string _stage;
        private static bool _hideHome;
        private static readonly HashSet<string> _classes = new HashSet<string>(), _surfaces = new HashSet<string>();
        private const int PageSize = 200;

        private readonly List<RallyDriver> _drivers;
        private readonly List<Event> _events = new List<Event>();
        private readonly StackPanel _menu = new StackPanel();
        private readonly ContentControl _title = new ContentControl { Focusable = false };
        private readonly DriverTable _table;
        private int _shown = PageSize;

        public RallyHistoryView(List<RallyDriver> drivers)
        {
            _drivers = drivers;
            Collect();
            _table = new DriverTable(drivers.ConvertAll(d => d.View),
                new[] { new DriverTable.Col("Heure", 58, 0, 0), new DriverTable.Col("Spéciale", 216, 1, 0), new DriverTable.Col("Surface", 84, 0, 4), new DriverTable.Col("Catégorie", 96, 0, 0) },
                new[] { new DriverTable.Col("Meilleur temps", 138, 0.2, 0), new DriverTable.Col("Pénalité", 80, 0, 3), new DriverTable.Col("Voiture", 146, 0, 2), new DriverTable.Col("Passages", 74, 0, 1) });
            BuildMenu();
            var page = new DockPanel();
            DockPanel.SetDock(_title, Dock.Top);
            page.Children.Add(_title);
            page.Children.Add(Ui.Card(_table, new Thickness(0)));
            Content = Ui.SideMenu(new ScrollViewer { Content = _menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }, page);
            Refresh();
        }

        private void Collect()
        {
            for (int i = 0; i < _drivers.Count; i++)
                foreach (var s in _drivers[i].Sessions)
                {
                    var cls = RallyRules.Best(s).ClassId;
                    Event e = null;
                    foreach (var x in _events) if (x.Sessions[i] == null && x.ClassId == cls && RallyRules.Together(x.Any, s)) { e = x; break; }
                    if (e == null) _events.Add(e = new Event { Sessions = new RallySession[_drivers.Count], Any = s, Stage = RallyRules.Stage(s), ClassId = cls });
                    e.Sessions[i] = s;
                    e.Count++;
                }
            _events.Sort((a, b) => b.Any.StartTicks.CompareTo(a.Any.StartTicks));
        }

        private bool Passes(Event e) { return (_stage == null || e.Stage.Key == _stage) && RallyUi.Passes(e.Stage, e.ClassId, _classes, _surfaces, _hideHome); }

        private bool AnyFilter { get { return _stage != null || _hideHome || _classes.Count + _surfaces.Count > 0; } }

        private void Filtered() { _shown = PageSize; Refresh(); }

        private void BuildMenu()
        {
            _menu.Children.Clear();
            if (_stage != null && !_events.Exists(e => e.Stage.Key == _stage)) _stage = null;
            _menu.Children.Add(Ui.MenuLabel("Spéciale"));
            var cb = new ComboBox { Height = 26, FontSize = 12, Margin = new Thickness(12, 0, 4, 12) };
            RallyUi.Fill(cb, _events.ConvertAll(e => e.Stage));
            Circuits.Choose(cb, _stage);
            cb.SelectionChanged += (s, e) => { _stage = Circuits.Chosen(cb); Filtered(); };
            _menu.Children.Add(cb);
            RallyUi.Tags(_menu, _events.ConvertAll(e => new KeyValuePair<RallyStage, string>(e.Stage, e.ClassId)), _classes, _surfaces, Filtered);
            if (_events.Exists(e => e.Stage.Home) && _events.Exists(e => !e.Stage.Home))
            {
                _menu.Children.Add(Ui.MenuLine());
                Ui.MenuSwitch(_menu, "Spéciales maison", "Montrer aussi les spéciales ajoutées au jeu", !_hideHome, v => { _hideHome = !v; Filtered(); });
            }
            else _hideHome = false;
        }

        private void Refresh()
        {
            var visible = _events.FindAll(Passes);
            int common = visible.FindAll(e => e.Count > 1).Count;
            Button reset = null;
            if (AnyFilter)
            {
                reset = Ui.Button("Effacer les filtres");
                reset.Click += (s, e) => { _classes.Clear(); _surfaces.Clear(); _stage = null; _hideHome = false; BuildMenu(); Filtered(); };
            }
            _title.Content = Ui.PanelTitle(Fmt.Count(visible.Count, "session"), common > 0 ? string.Format("Dont {0} en commun", common) : null, reset);

            _table.Clear();
            var day = DateTime.MinValue;
            for (int i = 0; i < visible.Count && i < _shown; i++)
            {
                var date = visible[i].Any.Date();
                if (date.Date != day)
                {
                    day = date.Date;
                    var label = date.ToString(date.Day == 1 ? "dddd '1er' MMMM yyyy" : "dddd d MMMM yyyy", Fmt.Fr);
                    _table.Rows.Children.Add(new Border
                    {
                        Padding = new Thickness(12, 13, 10, 5), BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1),
                        Child = Ui.T(char.ToUpper(label[0], Fmt.Fr) + label.Substring(1), 12, Ui.Muted, FontWeights.SemiBold),
                    });
                }
                AddRow(visible[i], date);
            }
            if (visible.Count > _shown)
            {
                var more = Ui.Button(string.Format("Afficher plus  ({0} sessions restantes)", visible.Count - _shown));
                more.Margin = new Thickness(10);
                more.HorizontalAlignment = HorizontalAlignment.Left;
                more.Click += (s, e) => { _shown += PageSize; double at = _table.Offset; Refresh(); _table.Offset = at; };
                _table.Rows.Children.Add(more);
            }
            if (visible.Count == 0) _table.Rows.Children.Add(Ui.Empty(AnyFilter ? "Aucune session pour ces filtres." : "Aucune session pour l'instant."));
        }

        private void AddRow(Event e, DateTime date)
        {
            var g = _table.NewRow();
            DriverTable.Place(g, Ui.T(date.ToString("HH:mm"), 12, Ui.Muted), 0);
            TextBlock name;
            DriverTable.Place(g, RallyUi.Stage(e.Stage, out name), 1);
            if (e.Stage.Surface != null) DriverTable.Place(g, Ui.T(RallyStages.SurfaceName(e.Stage.Surface), 12, Ui.Muted), 2);
            DriverTable.Place(g, RallyUi.Category(e.ClassId), 3);
            int best = int.MaxValue;
            foreach (var s in e.Sessions) if (s != null) best = Math.Min(best, RallyRules.Best(s, e.ClassId).TotalMs);
            for (int i = 0; i < _drivers.Count; i++)
            {
                var s = e.Sessions[i];
                if (s == null) continue;
                int col = _table.DriverCol(i);
                var r = RallyRules.Best(s, e.ClassId);
                DriverTable.Place(g, DriverTable.Time(RallyUi.Time(r.TotalMs), RallyUi.Ticks(r.TotalMs), RallyUi.Ticks(best), e.Stage.Comparable ? e.Count : 0), col);
                DriverTable.Place(g, RallyUi.Note(RallyUi.Penalty(r.PenaltyMs)), col + 1);
                DriverTable.Place(g, RallyUi.Note(RallyStages.CarName(r.CarId)), col + 2);
                DriverTable.Place(g, Ui.T(s.Runs.Count.ToString(), 12, Ui.Muted), col + 3);
            }
            int first = Array.FindIndex(e.Sessions, s => s != null);
            _table.AddRow(g, e.Count > 1, null, ev => { var h = SessionOpened; if (h != null) h(_drivers[first], e.Sessions[first], e.ClassId); });
        }
    }
}
