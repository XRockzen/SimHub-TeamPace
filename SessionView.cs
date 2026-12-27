using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// A session: its summary (one column per driver), its laps (one row per lap, the drivers side
    /// by side) and, for a race, the race of the car. Only the drivers who took part are shown.
    /// </summary>
    internal class SessionView : UserControl
    {
        /// <summary>Raised on a lap double-click: open that lap's telemetry.</summary>
        public event Action<DriverView, int> LapOpened;
        public event Action PageChanged;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static string _page = "summary";   // kept from one session to the next

        private readonly List<DriverView> _all;
        private readonly List<SessionLaps> _runs = new List<SessionLaps>();
        private readonly List<DriverView> _drivers;
        private readonly LmuSessionRecord _any;
        private readonly string _circuit, _classLabel;
        private readonly Grid _content = new Grid();
        private Action _refresh;   // the counted laps changed: what the open page shows again
        private UIElement _race;

        public SessionView(List<DriverView> drivers, Dictionary<string, LmuSessionRecord> sessions, string circuit, string classLabel)
        {
            _all = drivers; _circuit = circuit; _classLabel = classLabel;
            foreach (var d in drivers)
            {
                LmuSessionRecord s;
                if (!sessions.TryGetValue(d.Key, out s)) continue;
                var run = new SessionLaps(d, s);
                run.Changed += () => { if (_refresh != null) _refresh(); };
                _runs.Add(run);
            }
            _drivers = _runs.ConvertAll(r => r.Driver);
            _any = sessions.Values.First();
            if (_page == "race" && !_any.IsRace) _page = "summary";

            var menu = new StackPanel();
            Page(menu, "Résumé", "summary");
            Page(menu, "Tour par tour", "laps");
            if (_any.IsRace) Page(menu, "Course", "race");
            Content = Ui.SideMenu(menu, _content);
            Show();
        }

        /// <summary>The page open, for the help: "summary", "laps" or "race".</summary>
        public static string CurrentPage { get { return _page; } }

        private void Page(Panel menu, string title, string key)
        {
            var item = Ui.MenuItem(title, "session", null);
            item.IsChecked = _page == key;
            item.Checked += (s, e) => { _page = key; Show(); var h = PageChanged; if (h != null) h(); };
            menu.Children.Add(item);
        }

        private void Show()
        {
            _refresh = null;
            _content.Children.Clear();
            if (_page == "race")
            {
                // The race as the car lived it: against the team's plan, then every car
                if (_race == null)
                {
                    var page = new StackPanel();
                    page.Children.Add(Ui.PanelTitle("Course", null, null));
                    page.Children.Add(new RaceReviewView(_all, _any, RaceReviewView.PlanFor(_circuit, _classLabel)));
                    _race = new ScrollViewer
                    {
                        Content = page,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 6, 0), Focusable = false,
                    };
                }
                _content.Children.Add(_race);
            }
            else if (_runs.Count > 0) _content.Children.Add(_page == "laps" ? BuildLaps() : BuildSummary());
        }

        // ─── Summary ──────────────────────────────────────────────────────────

        private UIElement BuildSummary()
        {
            var page = new DockPanel();
            var title = Ui.PanelTitle("Résumé", null, null);
            DockPanel.SetDock(title, Dock.Top);
            page.Children.Add(title);
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
            foreach (var r in _runs) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var bar = new Border { Background = Ui.HeaderBg, CornerRadius = new CornerRadius(7, 7, 0, 0) };
            Grid.SetColumnSpan(bar, _runs.Count + 1);
            g.Children.Add(bar);
            for (int i = 0; i < _runs.Count; i++)
            {
                var d = _drivers[i]; var s = _runs[i].Session;
                var head = new StackPanel { Background = Brushes.Transparent, ToolTip = s.CarType + (string.IsNullOrEmpty(s.TeamName) ? "" : "\n" + s.TeamName.Trim()) };
                head.Children.Add(Ui.T(d.Name, 14, Ui.Light(d.Brush), FontWeights.SemiBold));
                head.Children.Add(Ui.T(s.CarType, 12, Ui.Muted));
                Put(g, new Border { Child = head, BorderBrush = d.Brush, BorderThickness = new Thickness(0, 0, 0, 2), Padding = new Thickness(0, 9, 0, 6), Margin = new Thickness(12, 0, 8, 0) }, 0, i + 1);
            }

            if (_any.IsRace)
                Line(g, "Arrivée", null, r => Value(r.Session.IsFinished ? Pos(r.Session.ClassPosition, r.Session.Position) : r.Session.TotalLaps > 0 ? "Abandon" : "—", null,
                    "départ " + Pos(r.Session.ClassGridPos, r.Session.GridPos), "Position dans la catégorie, puis au général entre parenthèses"));
            Line(g, "Meilleur tour", null, r => Timed(r.Session.BestLapTime.Ticks, _runs.ConvertAll(x => x.Session.BestLapTime.Ticks),
                r.Theoretical != null ? "théorique " + r.Theoretical : null, r.TheoreticalTip));
            Line(g, "Rythme moyen", "Moyenne des tours comptés. Les tours de rythme le sont au départ ; ils se choisissent dans « Tour par tour ».",
                r => Timed(r.Average, _runs.ConvertAll(x => x.Average), r.Counted + (r.Counted > 1 ? " tours" : " tour"), null));
            Line(g, "Régularité", "Écart-type des tours comptés : plus il est bas, plus les tours se ressemblent.",
                r => Value(double.IsNaN(r.Sigma) ? "—" : string.Format(Inv, "± {0:0.000} s", r.Sigma), null, null,
                    r.Average > 0 ? string.Format(Inv, "{0:0.000} s entre le meilleur et le pire tour compté", r.Spread) : null));
            if (_runs.Exists(r => r.HasVe))
                Line(g, "Énergie virtuelle", null, r => r.VePerLap <= 0 ? Value("—", null, null, null)
                    : Value(string.Format(Inv, "{0:0.00} %", r.VePerLap), null, string.Format(Inv, "par tour · {0:0.0} tours par plein", 100 / r.VePerLap), null));
            if (_runs.Exists(r => r.HasFuel))
                Line(g, "Essence", null, r => r.FuelPerLap <= 0 ? Value("—", null, null, null)
                    : Value(string.Format(Inv, "{0:0.00} {1}", r.FuelPerLap, r.FuelUnit), null, r.FuelUnit == "%" ? "du réservoir par tour" : "par tour", null));
            if (_runs.Exists(r => r.HasTyres))
                Line(g, "Usure des pneus", "En % par tour, la voiture vue de dessus.", r => Tyres(r.Wear));
            if (_runs.Exists(r => r.HasHeart)) Line(g, "Cardio", "Moyenne de la session, et temps passé dans chaque zone.", r => Heart(r));
            if (_runs.Exists(r => r.HasPits)) Line(g, "Arrêts", "Le tour de chaque arrêt et le temps perdu ; le détail au survol.", r => Stops(r));
            Line(g, "Tours", null, r => Value(r.Session.TotalLaps.ToString(), null, r.Invalid > 0 ? r.Invalid + (r.Invalid > 1 ? " invalidés" : " invalidé") : null,
                (string.IsNullOrEmpty(r.Session.TeamDrivers) ? "" : string.Format("Équipage : {0} tours, {1} pour la voiture\n\n", r.Session.TeamDrivers, r.Session.CarLaps)) + r.RaceControlTip));
            if (_runs.Exists(r => r.Session.IncidentCount + r.Session.PenaltyCount > 0))
                Line(g, "Incidents", null, r => Value(r.Session.IncidentCount.ToString(), null,
                    r.Session.PenaltyCount > 0 ? r.Session.PenaltyCount + (r.Session.PenaltyCount > 1 ? " pénalités" : " pénalité") : null, r.RaceControlTip));

            // As wide as its drivers need, not more
            var fit = new Grid();
            fit.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 170 + 460 * _runs.Count });
            fit.Children.Add(new Border { Child = Ui.Card(g, new Thickness(0)), VerticalAlignment = VerticalAlignment.Top });
            page.Children.Add(new ScrollViewer { Content = fit, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
            return page;
        }

        private static void Put(Grid g, UIElement e, int row, int col)
        {
            Grid.SetRow(e, row); Grid.SetColumn(e, col);
            g.Children.Add(e);
        }

        /// <summary>A line of the summary: its name, then every driver's value.</summary>
        private void Line(Grid g, string label, string help, Func<SessionLaps, UIElement> value)
        {
            int row = g.RowDefinitions.Count;
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, MinHeight = 44 });
            var rule = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1) };
            Grid.SetColumnSpan(rule, _runs.Count + 1);
            Put(g, rule, row, 0);
            var name = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 0, 0, 0) };
            name.Children.Add(Ui.T(label, 13, Ui.Muted));
            if (help != null) name.Children.Add(Ui.HelpMark(help));
            Put(g, name, row, 0);
            for (int i = 0; i < _runs.Count; i++)
                Put(g, new ContentControl { Content = value(_runs[i]), Focusable = false, Margin = new Thickness(12, 6, 8, 6), VerticalAlignment = VerticalAlignment.Center }, row, i + 1);
        }

        /// <summary>A value, a time gap or a star after it, and a word about it.</summary>
        private static FrameworkElement Value(string text, Inline after, string note, string tip, Brush colour = null)
        {
            var line = new WrapPanel { Background = Brushes.Transparent, ToolTip = tip };
            if (tip != null) ToolTipService.SetShowDuration(line, 30000);
            var t = Ui.T("", 16, colour ?? Ui.Text, FontWeights.SemiBold);
            t.Inlines.Add(new Run(text));
            if (after != null) t.Inlines.Add(after);
            t.Margin = new Thickness(0, 0, 12, 0);
            line.Children.Add(t);
            if (note != null) { var n = Ui.T(note, 12.5, Ui.Muted); n.Margin = new Thickness(0, 2, 0, 0); line.Children.Add(n); }
            return line;
        }

        private static FrameworkElement Timed(long ticks, List<long> everyone, string note, string tip)
        {
            if (ticks <= 0) return Value("—", null, null, null);
            var timed = everyone.FindAll(x => x > 0);
            bool first = timed.Count > 1 && ticks == timed.Min();
            Inline after = null;
            if (first) after = new Run("  ★") { FontSize = 13 };
            else if (timed.Count > 1) after = new Run("  +" + Fmt.Seconds(TimeSpan.FromTicks(ticks - timed.Min()))) { FontSize = 13, Foreground = Ui.Red, FontWeight = FontWeights.Normal };
            return Value(Fmt.Lap(TimeSpan.FromTicks(ticks)), after, note, tip, first ? Ui.Green : null);
        }

        private static string Pos(int cls, int overall)
        {
            if (cls > 0 && overall > 0 && cls != overall) return string.Format(Inv, "P{0} (P{1})", cls, overall);
            return cls > 0 ? "P" + cls : overall > 0 ? "P" + overall : "—";
        }

        private static UIElement Stops(SessionLaps r)
        {
            if (r.Pits.Count == 0) return Value("0", null, null, null);
            double total = r.Pits.Where(x => !double.IsNaN(x.Loss)).Sum(x => x.Loss);
            var p = new StackPanel();
            p.Children.Add(Value(r.Pits.Count.ToString(), null, total > 0 ? string.Format(Inv, "{0:0} s perdues", total) : null, null));
            var chips = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            foreach (var x in r.Pits)
            {
                var chip = new Border { Background = Ui.HeaderBg, CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 2, 7, 2), Margin = new Thickness(0, 0, 5, 4), ToolTip = x.Detail,
                    Child = Ui.T("tour " + x.Lap + (double.IsNaN(x.Loss) || r.Pits.Count == 1 ? "" : string.Format(Inv, " · {0:0} s", x.Loss)), 12, Ui.Text) };
                chips.Children.Add(chip);
            }
            p.Children.Add(chips);
            return p;
        }

        private static UIElement Heart(SessionLaps r)
        {
            double avg; int max, start; double[] zones;
            var laps = new List<LmuLiveLap>();
            foreach (var row in r.Rows) if (row.Lap.Live != null) laps.Add(row.Lap.Live);
            if (!HeartData.Summary(laps, out avg, out max, out start, out zones)) return Value("—", null, null, null);
            var p = new StackPanel { Background = Brushes.Transparent };
            p.Children.Add(Value(string.Format(Inv, "{0:0} bpm", avg), null, start > 0 ? string.Format(Inv, "départ {0} · maxi {1}", start, max) : string.Format(Inv, "maxi {0}", max), null));
            var bar = new Grid { Height = 6, Margin = new Thickness(0, 5, 0, 0), MaxWidth = 260, HorizontalAlignment = HorizontalAlignment.Left, Width = 260 };
            var tip = new List<string>();
            double total = zones.Sum();
            for (int z = 0; z < 6; z++)
            {
                if (zones[z] <= 0) continue;
                bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(zones[z], GridUnitType.Star) });
                var cell = new Border { Background = Ui.Frozen(User.TeamPace.Heart.ZoneColors[z]), Margin = new Thickness(0, 0, 1, 0) };
                Put(bar, cell, 0, bar.ColumnDefinitions.Count - 1);
                tip.Add(string.Format(Inv, "zone {0} ({1}) : {2} · {3:0} %", z, User.TeamPace.Heart.ZoneNames[z], Fmt.TotalTime(TimeSpan.FromSeconds(zones[z])), 100 * zones[z] / total));
            }
            p.Children.Add(bar);
            p.ToolTip = string.Join("\n", tip);
            return p;
        }

        /// <summary>The car seen from above: four tyres coloured by their wear per lap, the value beside each.</summary>
        private static UIElement Tyres(double[] wear)
        {
            var g = new Grid { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 4) };
            foreach (var w in new[] { 44.0, 9, 24, 9, 44 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
            foreach (var h in new[] { 20.0, 8, 20 }) g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(h) });
            var body = new Border { CornerRadius = new CornerRadius(8, 8, 5, 5), Background = Ui.HeaderBg };
            Grid.SetRowSpan(body, 3);
            Put(g, body, 0, 2);
            var names = new[] { "Avant gauche", "Avant droit", "Arrière gauche", "Arrière droit" };
            for (int k = 0; k < 4; k++)
            {
                bool left = k % 2 == 0; int row = k < 2 ? 0 : 2;
                Put(g, new Border { CornerRadius = new CornerRadius(3), Background = Ui.Frozen(WearColour(wear[k])), ToolTip = names[k] }, row, left ? 1 : 3);
                var t = Ui.T(double.IsNaN(wear[k]) ? "—" : string.Format(Inv, "{0:0.00}", wear[k]), 13, Ui.Text);
                t.HorizontalAlignment = left ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                t.Margin = left ? new Thickness(0, 0, 8, 0) : new Thickness(8, 0, 0, 0);
                Put(g, t, row, left ? 0 : 4);
            }
            return g;
        }

        private static Color WearColour(double wear)
        {
            if (double.IsNaN(wear)) return Color.FromArgb(40, 255, 255, 255);
            double k = Math.Max(0, Math.Min(1, (wear - 0.3) / 0.9));   // 0.3 %/lap → green, 1.2 %/lap → coral
            var green = Color.FromRgb(0x4C, 0xAF, 0x7D); var amber = Color.FromRgb(0xF2, 0xB1, 0x3C); var coral = Color.FromRgb(0xEF, 0x6C, 0x5A);
            Func<Color, Color, double, Color> mix = (a, b, t) => Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
            return k < 0.5 ? mix(green, amber, k * 2) : mix(amber, coral, (k - 0.5) * 2);
        }

        // ─── Lap by lap ───────────────────────────────────────────────────────

        /// <summary>What changes on a lap's cells with the counted laps.</summary>
        private class LapCells
        {
            public AnalysisLapRow Row;
            public Border Check;
            public Run Time, Star;
            public bool Slower;   // than another driver on that lap
            public List<FrameworkElement> Dim = new List<FrameworkElement>();
            public TextBlock[] Sectors;
        }

        private UIElement BuildLaps()
        {
            var page = new DockPanel();
            var end = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var label = Ui.T("Tours comptés", 12.5, Ui.Muted);
            label.Margin = new Thickness(0, 0, 8, 0);
            end.Children.Add(label);
            CountButton(end, "Rythme", "Les tours valides, sans le premier, les passages aux stands ni les tours de sortie", x => x.IsRhythmLap);
            CountButton(end, "Tous", null, x => true);
            CountButton(end, "Aucun", null, x => false);
            var title = Ui.PanelTitle("Tour par tour", null, end);
            DockPanel.SetDock(title, Dock.Top);
            page.Children.Add(title);

            // One row per lap number; a number seen twice (a restarted session) keeps both
            var rows = new SortedDictionary<int, AnalysisLapRow[]>();
            for (int i = 0; i < _runs.Count; i++)
                foreach (var row in _runs[i].Rows)
                {
                    int key = row.LapNum * 100;
                    AnalysisLapRow[] at;
                    while (rows.TryGetValue(key, out at) && at[i] != null) key++;
                    if (at == null) rows[key] = at = new AnalysisLapRow[_runs.Count];
                    at[i] = row;
                }

            // Drivers sharing a car are never on the same lap: one list, with who was driving
            int together = rows.Values.Count(x => x.Count(r => r != null) > 1);
            bool relay = _runs.Count > 1 && _runs.TrueForAll(r => r.Session.IsCrew) && together * 10 <= rows.Count;
            bool gaps = _any.IsRace && _runs.Count > 1 && !relay;

            // Only what was recorded; the least useful goes away first when the room is short
            var block = new List<DriverTable.Col> { new DriverTable.Col("", 28, 0, 0), new DriverTable.Col("Temps", gaps ? 111 : 90, 0.6, 0), new DriverTable.Col("", 90, 0.6, 0) };
            var kinds = new List<string> { "check", "time", "marks" };
            Action<bool, string, string, double, int> add = (on, kind, name, width, drop) => { if (on) { block.Add(new DriverTable.Col(name, width, 0.3, drop)); kinds.Add(kind); } };
            // Room for "1:02.312" only where the good laps have such sectors
            bool wide = _runs.Exists(r => r.Rows.Exists(x => x.IsBest && Math.Max(x.Lap.S1, Math.Max(x.Lap.S2, x.Lap.S3)) >= 60));
            double sector = wide ? 64 : 51;
            add(true, "s1", "S1", sector, 5); add(true, "s2", "S2", sector, 5); add(true, "s3", "S3", sector, 5);
            add(_runs.Exists(r => r.HasVe), "ve", "Énergie", 62, 4);
            add(_runs.Exists(r => r.HasFuel), "fuel", "Essence", 62, 3);
            add(_runs.Exists(r => r.HasHeart), "heart", "Cardio", 58, 2);
            add(_runs.Exists(r => r.HasTyres), "wear", "Usure", 62, 1);
            var lead = new List<DriverTable.Col> { new DriverTable.Col("Tour", 48, 0, 0) };
            if (relay) lead.Add(new DriverTable.Col("Pilote", 90, 0.4, 0));
            var table = new DriverTable(_drivers, lead.ToArray(), block.ToArray(), relay);

            var cells = new List<LapCells>();
            foreach (var kv in rows)
            {
                int lap = kv.Key / 100; var line = kv.Value;
                if (relay)
                {
                    for (int i = 0; i < line.Length; i++)
                    {
                        if (line[i] == null) continue;
                        var one = table.NewRow(); var driver = _drivers[i];
                        DriverTable.Place(one, Ui.T(lap.ToString(), 13, Ui.Muted), 0);
                        DriverTable.Place(one, Ui.T(driver.Name, 13, Ui.Light(driver.Brush)), 1);
                        cells.Add(LapOf(one, table.DriverCol(0), kinds, line[i], 0, wide));
                        table.AddRow(one, false, null, e => { var h = LapOpened; if (h != null) h(driver, lap); });
                    }
                    continue;
                }
                var g = table.NewRow();
                DriverTable.Place(g, Ui.T(lap.ToString(), 13, Ui.Muted), 0);
                long fastest = 0;
                if (gaps)
                    foreach (var x in line) if (x != null && x.IsValid && x.Lap.LapTimeTicks > 0 && (fastest == 0 || x.Lap.LapTimeTicks < fastest)) fastest = x.Lap.LapTimeTicks;
                for (int i = 0; i < _runs.Count; i++)
                    if (line[i] != null) cells.Add(LapOf(g, table.DriverCol(i), kinds, line[i], fastest, wide));
                table.AddRow(g, false, null, e =>
                {
                    // The lap of the driver under the mouse
                    int i = DriverAt(g, e, block.Count);
                    if (line[i] == null) i = Array.FindIndex(line, x => x != null);
                    var h = LapOpened;
                    if (h != null) h(_drivers[i], lap);
                });
            }
            if (rows.Count == 0) table.Rows.Children.Add(new TextBlock { Text = "Aucun tour.", Margin = new Thickness(12, 20, 0, 20), Foreground = Ui.Faint, FontSize = 13 });
            page.Children.Add(Ui.Card(table, new Thickness(0)));

            _refresh = () =>
            {
                foreach (var c in cells) Update(c);
                for (int i = 0; i < _runs.Count; i++)
                {
                    var r = _runs[i];
                    table.SetNote(i, r.Average > 0 ? "moyenne " + Fmt.Lap(TimeSpan.FromTicks(r.Average)) : "", string.Format("Moyenne des tours comptés : {0} sur {1}", r.Counted, r.Rows.Count));
                }
            };
            _refresh();
            return page;
        }

        private void CountButton(Panel host, string text, string tip, Func<AnalysisLapRow, bool> which)
        {
            var b = Ui.SmallButton(text, tip);
            b.Click += (s, e) => { foreach (var r in _runs) r.Count(which); };
            host.Children.Add(b);
        }

        private int DriverAt(Grid g, MouseButtonEventArgs e, int block)
        {
            var from = e.OriginalSource as DependencyObject;
            while (from is TextElement) from = ((TextElement)from).Parent;
            while (from != null && from != g && VisualTreeHelper.GetParent(from) != g) from = VisualTreeHelper.GetParent(from);
            int col = 0;
            if (from != null && from != g) col = Grid.GetColumn((UIElement)from);
            else
            {
                double x = e.GetPosition(g).X;
                while (col + 1 < g.ColumnDefinitions.Count && g.ColumnDefinitions[col + 1].Offset <= x) col++;
            }
            return Math.Max(0, Math.Min(_runs.Count - 1, (col - 1) / block));
        }

        private static LapCells LapOf(Grid g, int col, List<string> kinds, AnalysisLapRow row, long fastest, bool wide)
        {
            var c = new LapCells { Row = row, Sectors = new TextBlock[3] };
            for (int k = 0; k < kinds.Count; k++)
            {
                FrameworkElement cell = null;
                switch (kinds[k])
                {
                    case "check":
                        c.Check = new Border { Width = 15, Height = 15, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Left,
                            Child = new TextBlock { Text = "✓", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
                        var hit = new Border { Background = Brushes.Transparent, Child = c.Check, ToolTip = "Compter ce tour dans les moyennes", Tag = row };
                        hit.MouseLeftButtonDown += (s, e) => { row.IsChecked = !row.IsChecked; e.Handled = true; };
                        cell = hit;
                        break;
                    case "time":
                        var t = Ui.T("", 13);
                        t.Inlines.Add(c.Time = new Run(row.LapTime));
                        t.Inlines.Add(c.Star = new Run());
                        c.Slower = fastest > 0 && row.IsValid && row.Lap.LapTimeTicks > fastest;
                        if (c.Slower)
                            t.Inlines.Add(new Run("  +" + Fmt.Seconds(TimeSpan.FromTicks(row.Lap.LapTimeTicks - fastest))) { Foreground = Ui.Red, FontSize = 12 });
                        if (!row.IsValid) t.FontStyle = FontStyles.Italic;
                        cell = t;
                        break;
                    case "marks":
                        var marks = row.Marks;
                        var line = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent };
                        if (marks.Count > 0) line.Children.Add(Ui.Badge(marks[0][0], marks[0][1]));
                        if (marks.Count > 1) { var more = Ui.T(" +" + (marks.Count - 1), 12, Ui.Muted); line.Children.Add(more); }
                        cell = line;
                        break;
                    case "s1": cell = c.Sectors[0] = Sector(row.S1, wide); break;
                    case "s2": cell = c.Sectors[1] = Sector(row.S2, wide); break;
                    case "s3": cell = c.Sectors[2] = Sector(row.S3, wide); break;
                    case "ve":    cell = Ui.T(row.HasVe ? row.VeUsed : "", 12.5, Ui.Muted); break;
                    case "fuel":  cell = Ui.T(row.FuelUsed == "—" ? "" : row.FuelUsed, 12.5, Ui.Muted); if (row.FuelRemaining != "—") cell.ToolTip = "Reste " + row.FuelRemaining; break;
                    case "heart": cell = Ui.T(row.HasHeart ? "♥ " + row.HeartAvg : "", 12.5, Ui.Muted); cell.ToolTip = row.HeartTip; break;
                    case "wear":  cell = Ui.T(row.HasTireData ? row.TireWearAvg : "", 12.5, Ui.Muted); break;
                }
                if (kinds[k] == "time" || kinds[k] == "marks") { cell.ToolTip = row.InfoTooltip; }
                if (kinds[k] != "check" && kinds[k] != "marks") c.Dim.Add(cell);
                DriverTable.Place(g, cell, col + k);
            }
            return c;
        }

        /// <summary>A sector time; an odd one over a minute loses its last digits rather than its end (whole on hover).</summary>
        private static TextBlock Sector(string text, bool wide)
        {
            var t = Ui.T(wide || text.Length < 8 ? text : text.Substring(0, text.Length - 2), 12.5);
            if (!wide && text.Length >= 8) t.ToolTip = text;
            return t;
        }

        private static readonly Brush Blue = Ui.Frozen(Color.FromRgb(0x21, 0x96, 0xF3));
        private static readonly Brush Purple = Ui.Frozen(Color.FromRgb(0xBA, 0x68, 0xC8));

        private static void Update(LapCells c)
        {
            var row = c.Row;
            c.Check.Background = row.IsChecked ? Blue : Brushes.Transparent;
            c.Check.BorderBrush = row.IsChecked ? Blue : Ui.Faint;
            c.Check.Child.Visibility = row.IsChecked ? Visibility.Visible : Visibility.Hidden;
            foreach (var e in c.Dim) e.Opacity = row.IsChecked ? 1 : 0.45;
            c.Time.Foreground = row.IsBest ? Ui.Green : Ui.Text;
            c.Time.FontWeight = row.IsBest ? FontWeights.Bold : FontWeights.Normal;
            c.Star.Text = row.IsBest && !c.Slower ? "  ★" : "";   // no star beside a gap: the green is enough
            c.Star.Foreground = Ui.Green;
            c.Sectors[0].Foreground = row.IsBestS1 ? Purple : Ui.Text;
            c.Sectors[1].Foreground = row.IsBestS2 ? Purple : Ui.Text;
            c.Sectors[2].Foreground = row.IsBestS3 ? Purple : Ui.Text;
        }
    }
}
