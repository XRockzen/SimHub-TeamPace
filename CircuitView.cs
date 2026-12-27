using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace User.TeamPace
{
    /// <summary>
    /// A circuit in one category: the best lap of every session (progression), laps superposed
    /// (telemetry) and the corners worth working on (work plan).
    /// </summary>
    internal class CircuitView : UserControl
    {
        public enum Tab { Progress, Telemetry, Work }

        public event Action<DriverView, LmuSessionRecord> SessionOpened;
        public event Action<List<TelemetryView.Preset>, double, double> TelemetryRequested;
        public event Action<Tab> TabChanged;

        private readonly List<DriverView> _drivers;
        private readonly string _circuit, _classLabel;
        private readonly Grid _content = new Grid();
        private readonly ContentControl _extra = new ContentControl { Focusable = false };   // what the open page adds to the menu
        private readonly List<TelemetryView.Preset> _presets;
        private double _zoomFrom, _zoomTo;
        private ProgressionChart _chart;

        /// <summary>The presets belong to the caller: the telemetry keeps them up to date.</summary>
        public CircuitView(List<DriverView> drivers, string circuit, string classLabel, Tab tab, List<TelemetryView.Preset> presets, double zoomFrom, double zoomTo)
        {
            _drivers = drivers; _circuit = circuit; _classLabel = classLabel; _presets = presets; _zoomFrom = zoomFrom; _zoomTo = zoomTo;
            var menu = new StackPanel();
            Page(menu, "Progression", Tab.Progress, tab);
            Page(menu, "Télémétrie", Tab.Telemetry, tab);
            Page(menu, "Plan de travail", Tab.Work, tab);
            menu.Children.Add(_extra);
            Content = Ui.SideMenu(new ScrollViewer { Content = menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }, _content);
            Show(tab);
            Unloaded += (s, e) => { if (_chart != null) _chart.Detach(); };
        }

        private void Page(Panel menu, string title, Tab tab, Tab current)
        {
            var item = Ui.MenuItem(title, "circuit", null);
            item.IsChecked = tab == current;
            item.Checked += (s, e) => { Show(tab); var h = TabChanged; if (h != null) h(tab); };
            menu.Children.Add(item);
        }

        private void Show(Tab tab)
        {
            if (_chart != null) { _chart.Detach(); _chart = null; }
            _content.Children.Clear();
            _extra.Content = null;
            if (tab == Tab.Progress) { _content.Children.Add(BuildProgress()); return; }
            if (tab == Tab.Telemetry)
            {
                var tele = new TelemetryView(_drivers, _circuit, _presets, _zoomFrom, _zoomTo);
                _zoomFrom = _zoomTo = double.NaN;   // only on arrival
                _extra.Content = tele.Menu;
                _content.Children.Add(tele);
                return;
            }
            var work = new CoachingView(_drivers, _circuit, _classLabel);
            work.TelemetryRequested += (presets, from, to) => { var h = TelemetryRequested; if (h != null) h(presets, from, to); };
            _extra.Content = work.Menu;
            _content.Children.Add(work);
        }

        // ─── Progression ──────────────────────────────────────────────────────

        private bool Here(LmuSessionRecord s)
        {
            return s.BestLapTime.Ticks > 0 && string.Equals(s.TrackDisplayName, _circuit, StringComparison.OrdinalIgnoreCase)
                && string.Equals(LmuCategoryStyle.GetShortName(s.CarClass), _classLabel, StringComparison.OrdinalIgnoreCase);
        }

        private UIElement BuildProgress()
        {
            var events = SessionEvent.Merge(_drivers, Here);
            var page = new DockPanel();
            var title = Ui.PanelTitle("Meilleur tour par session", null, null);
            DockPanel.SetDock(title, Dock.Top);
            page.Children.Add(title);

            var canvas = new Canvas { Height = 190, ClipToBounds = false };
            var card = Ui.Card(canvas, new Thickness(10, 10, 10, 6));
            card.Margin = new Thickness(0, 0, 0, 14);
            DockPanel.SetDock(card, Dock.Top);
            if (events.Count > 1) page.Children.Add(card);   // one session draws nothing

            var table = new DriverTable(_drivers,
                new[] { new DriverTable.Col("Date", 118, 0, 0), new DriverTable.Col("Type", 56, 0, 0) },
                new[] { new DriverTable.Col("Meilleur tour", 132, 1, 0), new DriverTable.Col("Position", 90, 0.4, 2), new DriverTable.Col("Tours", 58, 0.3, 1) });
            var records = new long[_drivers.Count];
            var series = new List<ProgressionChart.Series>();
            for (int i = 0; i < _drivers.Count; i++)
            {
                var own = new List<LmuSessionRecord>(); var common = new HashSet<LmuSessionRecord>();
                int laps = 0; var driving = TimeSpan.Zero;
                foreach (var e in events)
                {
                    var s = e.Sessions[i];
                    if (s == null) continue;
                    own.Add(s);
                    if (e.Count > 1) common.Add(s);
                    laps += s.TotalLaps; driving += CareerColumn.SessionDuration(s);
                    if (records[i] == 0 || s.BestLapTime.Ticks < records[i]) records[i] = s.BestLapTime.Ticks;
                }
                series.Add(new ProgressionChart.Series { Driver = _drivers[i], Sessions = own, IsCommon = common.Contains });
                table.SetNote(i, own.Count == 0 ? "jamais roulé ici" : string.Format("{0} tours · {1}", laps, Fmt.TotalTime(driving)),
                    own.Count == 0 ? null : string.Format("{0} session{1}", own.Count, own.Count > 1 ? "s" : ""));
            }

            _chart = new ProgressionChart();
            var chart = _chart;
            var rows = new Dictionary<LmuSessionRecord, Border>();
            foreach (var ev in events)
            {
                var e = ev;
                var g = table.NewRow();
                DriverTable.Place(g, Ui.T(e.Date == DateTime.MinValue ? "—" : e.Date.ToString("dd/MM/yy  HH:mm"), 12.5, Ui.Muted), 0);
                var info = new LmuSessionRow { Record = e.Any };
                DriverTable.Place(g, Ui.Badge(info.TypeLabel, info.TypeBg), 1);
                for (int i = 0; i < _drivers.Count; i++)
                {
                    var s = e.Sessions[i];
                    if (s == null) continue;
                    int col = table.DriverCol(i);
                    var one = new LmuSessionRow { Record = s };
                    // Against the driver's own record: how far this session was from it
                    var time = DriverTable.Time(one.BestLap, s.BestLapTime.Ticks, records[i], 2);
                    time.ToolTip = s.CarType;
                    DriverTable.Place(g, time, col);
                    if (s.IsRace) DriverTable.Place(g, Ui.T(one.Position, 12.5, Ui.Muted), col + 1);
                    DriverTable.Place(g, Ui.T(s.TotalLaps.ToString(), 12.5, Ui.Muted), col + 2);
                }
                var row = table.AddRow(g, e.Count > 1, x => chart.Highlight(e.Any), x => Open(_drivers[e.FirstDriver], e.Sessions[e.FirstDriver]));
                foreach (var s in e.Sessions) if (s != null) rows[s] = row;
            }
            chart.PointSelected += (d, s) => { table.Select(rows[s]); rows[s].BringIntoView(); chart.Highlight(s); };
            chart.PointOpened += Open;
            chart.Attach(canvas, series);
            page.Children.Add(Ui.Card(table, new Thickness(0)));
            return page;
        }

        private void Open(DriverView d, LmuSessionRecord s) { var h = SessionOpened; if (h != null) h(d, s); }
    }
}
