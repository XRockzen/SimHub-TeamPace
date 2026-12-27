using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// History, one row per session: the same session run by several displayed drivers is one
    /// row with each driver's result side by side, grouped by day, newest first.
    /// </summary>
    internal class HistoryView : UserControl
    {
        public event Action<DriverView, LmuSessionRecord> SessionOpened;

        private class Event
        {
            public LmuSessionRecord[] Sessions;   // per driver
            public LmuSessionRecord Any;
            public DateTime Date;
            public int Count;
            public bool IsEmpty;
        }

        // Filters kept while browsing; nothing chosen = everything
        private static string _circuit;
        private static readonly HashSet<string> _classes = new HashSet<string>();
        private static readonly HashSet<string> _types = new HashSet<string>();   // "R", "Q", "P"
        private static readonly HashSet<string> _modes = new HashSet<string>();   // "Hors ligne", "En ligne", "Équipage"
        private static bool _commonOnly, _simOnly, _showEmpty;
        private const int PageSize = 200;

        private readonly List<DriverView> _drivers;
        private readonly List<Event> _events = new List<Event>();
        private readonly StackPanel _menu = new StackPanel();
        private readonly ContentControl _title = new ContentControl { Focusable = false };
        private readonly DriverTable _table;
        private int _shown = PageSize;
        private Border _selected;

        public HistoryView(List<DriverView> drivers)
        {
            _drivers = drivers;
            Collect();
            _table = new DriverTable(drivers,
                new[] { new DriverTable.Col("Heure", 58, 0, 0), new DriverTable.Col("Circuit", 170, 1, 0), new DriverTable.Col("Mode", 90, 0, 2),
                        new DriverTable.Col("Type", 52, 0, 0), new DriverTable.Col("Catégorie", 96, 0, 0) },
                new[] { new DriverTable.Col("Meilleur tour", 132, 0.2, 0), new DriverTable.Col("Position", 86, 0, 3), new DriverTable.Col("Tours", 54, 0, 1) });
            BuildMenu();
            var page = new DockPanel();
            DockPanel.SetDock(_title, Dock.Top);
            page.Children.Add(_title);
            page.Children.Add(Ui.Card(_table, new Thickness(0)));
            Content = Ui.SideMenu(new ScrollViewer { Content = _menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }, page);
            Refresh();
        }

        // ─── Data ─────────────────────────────────────────────────────────────

        /// <summary>Every driver's sessions merged: a session matching another driver's joins its row.</summary>
        private void Collect()
        {
            var all = new List<KeyValuePair<int, LmuSessionRecord>>();
            for (int i = 0; i < _drivers.Count; i++)
                foreach (var s in _drivers[i].Sessions) all.Add(new KeyValuePair<int, LmuSessionRecord>(i, s));
            all.Sort((a, b) => b.Value.SessionDate.CompareTo(a.Value.SessionDate));

            foreach (var kv in all)
            {
                Event target = null;
                // Only recent rows can match (sessions within a few minutes)
                for (int k = _events.Count - 1; k >= 0 && k >= _events.Count - 40; k--)
                {
                    var e = _events[k];
                    if (e.Sessions[kv.Key] == null && SessionMatch.Same(e.Any, kv.Value)) { target = e; break; }
                }
                if (target == null)
                {
                    target = new Event { Sessions = new LmuSessionRecord[_drivers.Count], Any = kv.Value, Date = kv.Value.SessionDate };
                    _events.Add(target);
                }
                target.Sessions[kv.Key] = kv.Value;
                target.Count++;
            }
            foreach (var e in _events)
            {
                e.IsEmpty = true;
                foreach (var s in e.Sessions)
                    if (s != null && s.TotalLaps > 0 && s.BestLapTime.Ticks > 0) e.IsEmpty = false;
            }
        }

        private bool Passes(Event e)
        {
            var s = e.Any;
            if (_types.Count > 0 && !_types.Contains(s.IsRace ? "R" : s.IsQuali ? "Q" : "P")) return false;
            if (_modes.Count > 0 && !_modes.Contains(Mode(e))) return false;
            if (_classes.Count > 0 && !_classes.Contains(LmuCategoryStyle.GetShortName(s.CarClass))) return false;
            if (_circuit != null && s.TrackDisplayName != _circuit) return false;
            if (_commonOnly && _drivers.Count > 1 && e.Count < 2) return false;
            if (_simOnly && !s.IsFullSim) return false;
            return true;
        }

        // ─── Menu: the filters ────────────────────────────────────────────────

        private void Filtered() { _shown = PageSize; Refresh(); }

        private bool AnyFilter { get { return _types.Count + _modes.Count + _classes.Count > 0 || _circuit != null || _commonOnly && _drivers.Count > 1 || _simOnly || _showEmpty; } }

        private void BuildMenu()
        {
            _menu.Children.Clear();
            var classes = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var circuits = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in _events)
            {
                classes[LmuCategoryStyle.GetShortName(e.Any.CarClass)] = LmuCategoryStyle.GetBg(e.Any.CarClass);
                circuits.Add(e.Any.TrackDisplayName);
            }
            // A filter on what the displayed drivers no longer have would hide everything
            _classes.IntersectWith(classes.Keys);
            if (_circuit != null && !circuits.Contains(_circuit)) _circuit = null;

            _menu.Children.Add(Ui.MenuLabel("Circuit"));
            var cb = new ComboBox { Height = 26, FontSize = 12, Margin = new Thickness(12, 0, 4, 12) };
            cb.Items.Add("Tous les circuits");
            foreach (var c in circuits) cb.Items.Add(c);
            cb.SelectedIndex = _circuit == null ? 0 : Math.Max(0, cb.Items.IndexOf(_circuit));
            cb.SelectionChanged += (s, e) => { _circuit = cb.SelectedIndex <= 0 ? null : (string)cb.SelectedItem; Filtered(); };
            _menu.Children.Add(cb);

            _menu.Children.Add(Ui.MenuLabel("Type"));
            Ui.MenuTags(_menu, new[]
            {
                new[] { "R", "Courses", "#CC1565B0", "Afficher ou masquer les courses" },
                new[] { "Q", "Qualifs", "#CC6A1E8E", "Afficher ou masquer les qualifications" },
                new[] { "P", "Essais", "#CC2E7D32", "Afficher ou masquer les essais" },
            }, _types, Filtered);
            _menu.Children.Add(Ui.MenuLabel("Mode"));
            Ui.MenuTags(_menu, new[]
            {
                new[] { "En ligne", "En ligne", "#FF1F6FB5", "En ligne, seul dans la voiture" },
                new[] { "Équipage", "Équipage", "#FF5E4B8B", "En ligne, voiture partagée avec des coéquipiers" },
                new[] { "Hors ligne", "Hors ligne", "#FF55585F", "Sessions hors ligne" },
            }, _modes, Filtered);
            if (classes.Count > 1)
            {
                _menu.Children.Add(Ui.MenuLabel("Catégorie"));
                var tags = new List<string[]>();
                foreach (var kv in classes) tags.Add(new[] { kv.Key, kv.Key, kv.Value, "Afficher ou masquer cette catégorie" });
                Ui.MenuTags(_menu, tags, _classes, Filtered);
            }

            _menu.Children.Add(Ui.MenuLine());
            if (_drivers.Count > 1) Switch("Sessions communes", "Seulement les sessions courues par au moins deux des pilotes affichés", _commonOnly, v => _commonOnly = v);
            Switch("Simulation complète", "Seulement les sessions avec dégâts, carburant et usure réalistes", _simOnly, v => _simOnly = v);
            Switch("Sessions vides", "Montrer aussi les sessions sans aucun tour chronométré", _showEmpty, v => _showEmpty = v);
        }

        private void Switch(string text, string tip, bool on, Action<bool> set)
        {
            var line = new DockPanel { Margin = new Thickness(12, 4, 4, 4), ToolTip = tip, Background = Brushes.Transparent };
            var sw = new ToggleButton { IsChecked = on, VerticalAlignment = VerticalAlignment.Center };
            sw.SetResourceReference(StyleProperty, "SwitchToggle");
            sw.Click += (s, e) => { set(sw.IsChecked == true); Filtered(); };
            DockPanel.SetDock(sw, Dock.Right);
            line.Children.Add(sw);
            line.Children.Add(Ui.T(text, 13));
            _menu.Children.Add(line);
        }

        // ─── Rows ─────────────────────────────────────────────────────────────

        private void Refresh()
        {
            var visible = new List<Event>();
            int common = 0;
            foreach (var e in _events)
            {
                if (!Passes(e) || e.IsEmpty && !_showEmpty) continue;
                visible.Add(e);
                if (e.Count > 1) common++;
            }

            Button reset = null;
            if (AnyFilter)
            {
                reset = Ui.Button("Effacer les filtres");
                reset.Click += (s, e) =>
                {
                    _types.Clear(); _modes.Clear(); _classes.Clear(); _circuit = null; _commonOnly = _simOnly = _showEmpty = false;
                    BuildMenu();
                    Filtered();
                };
            }
            _title.Content = Ui.PanelTitle(string.Format("{0} session{1}", visible.Count, visible.Count > 1 ? "s" : ""),
                (common > 0 ? string.Format("Dont {0} en commun. ", common) : "") + "Double-clic : l'analyse de la session.", reset);

            _table.Clear();
            _selected = null;
            DateTime day = DateTime.MinValue;
            bool first = true;
            var culture = new CultureInfo("fr-FR");
            for (int i = 0; i < visible.Count && i < _shown; i++)
            {
                var e = visible[i];
                if (first || e.Date.Date != day)
                {
                    first = false;
                    day = e.Date.Date;
                    var label = e.Date == DateTime.MinValue ? "Date inconnue" : e.Date.ToString(e.Date.Day == 1 ? "dddd '1er' MMMM yyyy" : "dddd d MMMM yyyy", culture);
                    _table.Rows.Children.Add(new Border
                    {
                        Padding = new Thickness(12, 13, 10, 5), BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1),
                        Child = Ui.T(char.ToUpper(label[0], culture) + label.Substring(1), 12.5, Ui.Muted, FontWeights.SemiBold),
                    });
                }
                _table.Rows.Children.Add(BuildRow(e));
            }
            if (visible.Count > _shown)
            {
                var more = Ui.Button(string.Format("Afficher plus  ({0} sessions restantes)", visible.Count - _shown));
                more.Margin = new Thickness(10);
                more.HorizontalAlignment = HorizontalAlignment.Left;
                more.Click += (s, ev) => { _shown += PageSize; double at = _table.Offset; Refresh(); _table.Offset = at; };
                _table.Rows.Children.Add(more);
            }
            if (visible.Count == 0)
                _table.Rows.Children.Add(new TextBlock { Text = AnyFilter ? "Aucune session pour ces filtres." : "Aucune session pour l'instant.", Margin = new Thickness(12, 20, 0, 20), Foreground = Ui.Faint, FontSize = 13 });
        }

        /// <summary>The crew when the car was shared ("Amaury Marin 75 · Pascal Marin 51"), else null.</summary>
        private static string Crew(Event e)
        {
            foreach (var s in e.Sessions) if (s != null && !string.IsNullOrEmpty(s.TeamDrivers)) return s.TeamDrivers;
            return null;
        }

        private static string Mode(Event e)
        {
            if (Crew(e) != null) return "Équipage";
            return e.Any.IsOnline ? "En ligne" : "Hors ligne";
        }

        private Border BuildRow(Event e)
        {
            var g = _table.NewRow();
            var s0 = e.Any;
            DriverTable.Place(g, Ui.T(e.Date == DateTime.MinValue ? "" : e.Date.ToString("HH:mm"), 12.5, Ui.Muted), 0);
            var crew = Crew(e);
            TextBlock name;
            var circuit = DriverTable.Circuit(s0.TrackDisplayName, out name);
            if (crew != null) circuit.ToolTip = s0.TrackDisplayName + "\nVoiture partagée · " + crew + " tours";
            DriverTable.Place(g, circuit, 1);
            // The car shared by the crew stands out, the rest is only told
            FrameworkElement mode = crew != null ? (FrameworkElement)Ui.Badge("Équipage", "#FF5E4B8B") : Ui.T(Mode(e), 12.5, Ui.Faint);
            if (crew != null) mode.ToolTip = "Voiture partagée · " + crew + " tours";
            DriverTable.Place(g, mode, 2);
            var info = new LmuSessionRow { Record = s0 };
            DriverTable.Place(g, Ui.Badge(info.TypeLabel, info.TypeBg), 3);
            DriverTable.Place(g, Ui.Badge(info.CarClassLabel, info.CarClassBg), 4);

            long best = long.MaxValue; int timed = 0;
            foreach (var s in e.Sessions) if (s != null && s.BestLapTime.Ticks > 0) { timed++; best = Math.Min(best, s.BestLapTime.Ticks); }
            for (int i = 0; i < _drivers.Count; i++)
            {
                var s = e.Sessions[i];
                if (s == null) continue;
                int col = _table.DriverCol(i);
                var row = new LmuSessionRow { Record = s };
                DriverTable.Place(g, DriverTable.Time(row.BestLap, s.BestLapTime.Ticks, best, timed), col);
                if (s.IsRace) DriverTable.Place(g, Ui.T(row.Position, 12.5, Ui.Muted), col + 1);
                DriverTable.Place(g, Ui.T(s.TotalLaps.ToString(), 12.5, Ui.Muted), col + 2);
            }

            var border = new Border
            {
                Child = g, Background = e.Count > 1 ? Ui.Frozen(Color.FromArgb(14, 255, 200, 87)) : Brushes.Transparent,
                BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1), Cursor = Cursors.Hand,
            };
            var normal = border.Background;
            border.MouseEnter += (snd, ev) => { if (_selected != border && e.Count < 2) border.Background = Ui.Hover; };
            border.MouseLeave += (snd, ev) => { if (_selected != border) border.Background = normal; };
            border.MouseLeftButtonDown += (snd, ev) =>
            {
                if (ev.ClickCount == 2)
                {
                    int idx = 0;
                    for (int i = 0; i < e.Sessions.Length; i++) if (e.Sessions[i] != null) { idx = i; break; }
                    var h = SessionOpened;
                    if (h != null) h(_drivers[idx], e.Sessions[idx]);
                }
                else
                {
                    if (_selected != null) _selected.Background = (Brush)_selected.Tag;
                    _selected = border;
                    border.Tag = normal;
                    border.Background = Ui.Selected;
                }
                ev.Handled = true;
            };
            return border;
        }
    }
}
