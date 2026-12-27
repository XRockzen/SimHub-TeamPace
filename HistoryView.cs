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

        // Filters kept while browsing; nothing chosen = everything
        private static string _circuit;
        private static readonly HashSet<string> _classes = new HashSet<string>();
        private static readonly HashSet<string> _types = new HashSet<string>();   // "R", "Q", "P"
        private static readonly HashSet<string> _modes = new HashSet<string>();   // "Hors ligne", "En ligne", "Équipage"
        private static bool _commonOnly, _simOnly, _showEmpty;
        private const int PageSize = 200;

        private readonly List<DriverView> _drivers;
        private readonly List<SessionEvent> _events;
        private readonly StackPanel _menu = new StackPanel();
        private readonly ContentControl _title = new ContentControl { Focusable = false };
        private readonly DriverTable _table;
        private int _shown = PageSize;

        public HistoryView(List<DriverView> drivers)
        {
            _drivers = drivers;
            _events = SessionEvent.Merge(drivers, null);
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

        private bool Passes(SessionEvent e)
        {
            var s = e.Any;
            if (_types.Count > 0 && !_types.Contains(s.IsRace ? "R" : s.IsQuali ? "Q" : "P")) return false;
            if (_modes.Count > 0 && !_modes.Contains(e.Mode)) return false;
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
            Circuits.Fill(cb, circuits, "Tous les circuits");
            Circuits.Choose(cb, _circuit);
            cb.SelectionChanged += (s, e) => { _circuit = Circuits.Chosen(cb); Filtered(); };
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
            if (_drivers.Count > 1) Ui.MenuSwitch(_menu, "Sessions communes", "Seulement les sessions courues par au moins deux des pilotes affichés", _commonOnly, v => { _commonOnly = v; Filtered(); });
            Ui.MenuSwitch(_menu, "Simulation complète", "Seulement les sessions avec dégâts, carburant et usure réalistes", _simOnly, v => { _simOnly = v; Filtered(); });
            Ui.MenuSwitch(_menu, "Sessions vides", "Montrer aussi les sessions sans aucun tour chronométré", _showEmpty, v => { _showEmpty = v; Filtered(); });
        }

        // ─── Rows ─────────────────────────────────────────────────────────────

        private void Refresh()
        {
            var visible = new List<SessionEvent>();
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
                common > 0 ? string.Format("Dont {0} en commun", common) : null, reset);

            _table.Clear();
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
                AddRow(e);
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

        private void AddRow(SessionEvent e)
        {
            var g = _table.NewRow();
            var s0 = e.Any;
            DriverTable.Place(g, Ui.T(e.Date == DateTime.MinValue ? "" : e.Date.ToString("HH:mm"), 12.5, Ui.Muted), 0);
            var crew = e.Crew;
            TextBlock name;
            var circuit = DriverTable.Circuit(s0.TrackDisplayName, out name);
            if (crew != null) circuit.ToolTip = s0.TrackDisplayName + "\nVoiture partagée · " + crew + " tours";
            DriverTable.Place(g, circuit, 1);
            // The car shared by the crew stands out, the rest is only told
            FrameworkElement mode = crew != null ? (FrameworkElement)Ui.Badge("Équipage", "#FF5E4B8B") : Ui.T(e.Mode, 12.5, Ui.Faint);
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

            _table.AddRow(g, e.Count > 1, null, ev =>
            {
                var h = SessionOpened;
                if (h != null) h(_drivers[e.FirstDriver], e.Sessions[e.FirstDriver]);
            });
        }
    }
}
