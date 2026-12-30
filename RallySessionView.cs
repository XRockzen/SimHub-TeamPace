using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// A rally session: its best run, sector by sector, next to the other drivers' (their run of the
    /// same session, else their record on the stage), then every run when there were several.
    /// </summary>
    internal class RallySessionView : UserControl
    {
        private class Column { public RallyDriver Driver; public RallySession Session; public RallyRun Run; public RallyBest Record; public bool Here; }

        private readonly RallyStage _stage;
        private readonly List<Column> _columns = new List<Column>();

        public RallySessionView(List<RallyDriver> drivers, RallyDriver owner, RallySession session, string classId)
        {
            _stage = RallyRules.Stage(session);
            if (RallyRules.Best(session, classId) == null) classId = RallyRules.Best(session).ClassId;
            var key = _stage.Key + "|" + RallyCategoryStyle.GetShortName(classId);
            foreach (var d in drivers)
            {
                var record = d.Bests.Find(b => b.Key == key);
                var s = d == owner ? session : d.Sessions.Find(x => RallyRules.Together(x, session) && RallyRules.Best(x, classId) != null);
                if (s != null) _columns.Add(new Column { Driver = d, Session = s, Run = RallyRules.Best(s, classId), Record = record, Here = true });
                else if (record != null && _stage.Comparable) _columns.Add(new Column { Driver = d, Session = record.Session, Run = record.Run, Record = record });
            }

            var page = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            page.Children.Add(BuildSummary());
            var here = _columns.FindAll(c => c.Here);
            if (here.Exists(c => c.Session.Runs.Count > 1)) page.Children.Add(BuildRuns(here));
            Content = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        }

        // ─── The best run ─────────────────────────────────────────────────────

        private UIElement BuildSummary()
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
            foreach (var c in _columns) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var bar = new Border { Background = Ui.HeaderBg, CornerRadius = new CornerRadius(8, 8, 0, 0) };
            Grid.SetColumnSpan(bar, _columns.Count + 1);
            g.Children.Add(bar);
            for (int i = 0; i < _columns.Count; i++)
            {
                var c = _columns[i];
                var head = new StackPanel();
                head.Children.Add(Ui.T(c.Driver.Name, 14, Ui.Light(c.Driver.Brush), FontWeights.SemiBold));
                head.Children.Add(Ui.T(RallyStages.CarName(c.Run.CarId) + (c.Here ? "" : "  ·  record du " + c.Session.Date().ToString("dd/MM/yy")), 12, Ui.Muted));
                Put(g, new Border { Child = head, BorderBrush = c.Driver.Brush, BorderThickness = new Thickness(0, 0, 0, 2), Padding = new Thickness(0, 9, 0, 6), Margin = new Thickness(12, 0, 8, 0) }, 0, i + 1);
            }

            Line(g, "Temps", "Pénalités comprises.", c => Timed(c.Run.TotalMs, _columns.ConvertAll(x => x.Run.TotalMs)));
            if (_columns.Exists(c => c.Run.PenaltyMs > 0))
                Line(g, "Pénalités", null, c => Value(c.Run.PenaltyMs > 0 ? RallyUi.Penalty(c.Run.PenaltyMs) : "—", null, null));
            int sectors = _columns.Exists(c => c.Run.Sectors.Count != _columns[0].Run.Sectors.Count) ? 0 : _columns[0].Run.Sectors.Count;
            for (int k = 0; k < sectors; k++)
            {
                int at = k;
                Line(g, "Secteur " + (k + 1), null, c => Timed(c.Run.Sectors[at], _columns.ConvertAll(x => x.Run.Sectors[at])));
            }
            if (_stage.Km > 0)
                Line(g, "Vitesse moyenne", "Sur le temps roulé, sans les pénalités.", c => Value(string.Format(Fmt.Fr, "{0:0.0} km/h", _stage.Km / (c.Run.DrivenMs() / 3600000.0)), null, null));
            if (_columns.Exists(c => c.Here && c.Record != null && c.Record.Count > 1))
                Line(g, "Record personnel", null, c =>
                {
                    if (!c.Here || c.Record == null) return Value("—", null, null);
                    if (c.Record.Run.TotalMs >= c.Run.TotalMs) return Value("Ce passage", null, null, Ui.Green);
                    return Value(RallyUi.Time(c.Record.Run.TotalMs), Gap(c.Run.TotalMs - c.Record.Run.TotalMs), "le " + c.Record.Session.Date().ToString("dd/MM/yy"));
                });
            if (_columns.Exists(c => RallyStages.WeatherName(c.Run.Weather) != null))
                Line(g, "Météo", null, c => Value(RallyStages.WeatherName(c.Run.Weather) ?? "—", null, null));

            var page = new StackPanel();
            page.Children.Add(Ui.PanelTitle("Résumé", null, null));
            var fit = new Grid();
            fit.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 170 + 460 * _columns.Count });
            fit.Children.Add(Ui.Card(g, new Thickness(0)));
            page.Children.Add(fit);
            return page;
        }

        private static void Put(Grid g, UIElement e, int row, int col)
        {
            Grid.SetRow(e, row); Grid.SetColumn(e, col);
            g.Children.Add(e);
        }

        private void Line(Grid g, string label, string help, Func<Column, UIElement> value)
        {
            int row = g.RowDefinitions.Count;
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, MinHeight = 40 });
            var rule = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1) };
            Grid.SetColumnSpan(rule, _columns.Count + 1);
            Put(g, rule, row, 0);
            var name = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 0, 0, 0) };
            name.Children.Add(Ui.T(label, 13, Ui.Muted));
            if (help != null) name.Children.Add(Ui.HelpMark(help));
            Put(g, name, row, 0);
            for (int i = 0; i < _columns.Count; i++)
                Put(g, new ContentControl { Content = value(_columns[i]), Focusable = false, Margin = new Thickness(12, 6, 8, 6), VerticalAlignment = VerticalAlignment.Center }, row, i + 1);
        }

        private static Run Gap(int ms) { return new Run("  +" + Fmt.Seconds(TimeSpan.FromMilliseconds(ms))) { Foreground = Ui.Red, FontSize = 13, FontWeight = FontWeights.Normal }; }

        private static FrameworkElement Value(string text, Inline after, string note, Brush colour = null)
        {
            var line = new WrapPanel();
            var t = Ui.T("", 16, colour ?? Ui.Text, FontWeights.SemiBold);
            t.Inlines.Add(new Run(text));
            if (after != null) t.Inlines.Add(after);
            t.Margin = new Thickness(0, 0, 12, 0);
            line.Children.Add(t);
            if (note != null) { var n = Ui.T(note, 12, Ui.Muted); n.Margin = new Thickness(0, 2, 0, 0); line.Children.Add(n); }
            return line;
        }

        /// <summary>The fastest in green with a star, the others with their gap.</summary>
        private static FrameworkElement Timed(int ms, List<int> everyone)
        {
            int best = int.MaxValue;
            foreach (var x in everyone) best = Math.Min(best, x);
            if (everyone.Count < 2) return Value(RallyUi.Time(ms), null, null);
            return ms == best ? Value(RallyUi.Time(ms), new Run("  ★") { FontSize = 13 }, null, Ui.Green) : Value(RallyUi.Time(ms), Gap(ms - best), null);
        }

        // ─── Every run ────────────────────────────────────────────────────────

        private UIElement BuildRuns(List<Column> here)
        {
            int sectors = 0, rows = 0;
            foreach (var c in here) foreach (var r in c.Session.Runs) { sectors = Math.Max(sectors, r.Sectors.Count); rows = Math.Max(rows, r.Index + 1); }
            var block = new List<DriverTable.Col> { new DriverTable.Col("Temps", 138, 0.3, 0) };
            for (int k = 0; k < sectors; k++) block.Add(new DriverTable.Col("Secteur " + (k + 1), 86, 0.1, 2));
            block.Add(new DriverTable.Col("Pénalité", 80, 0.1, 1));
            var table = new DriverTable(here.ConvertAll(c => c.Driver.View), new[] { new DriverTable.Col("Passage", 74, 0, 0) }, block.ToArray());

            for (int no = 0; no < rows; no++)
            {
                if (!here.Exists(c => c.Session.Runs.Exists(r => r.Index == no))) continue;   // not finished
                var g = table.NewRow();
                DriverTable.Place(g, Ui.T((no + 1).ToString(), 12, Ui.Muted), 0);
                for (int i = 0; i < here.Count; i++)
                {
                    var runs = here[i].Session.Runs;
                    var r = runs.Find(x => x.Index == no);
                    if (r == null) continue;
                    int col = table.DriverCol(i), best = int.MaxValue;
                    foreach (var x in runs) best = Math.Min(best, x.TotalMs);
                    DriverTable.Place(g, DriverTable.Time(RallyUi.Time(r.TotalMs), RallyUi.Ticks(r.TotalMs), RallyUi.Ticks(best), runs.Count), col);
                    for (int k = 0; k < r.Sectors.Count; k++)
                    {
                        int fastest = int.MaxValue;
                        foreach (var x in runs) if (k < x.Sectors.Count) fastest = Math.Min(fastest, x.Sectors[k]);
                        DriverTable.Place(g, Ui.T(RallyUi.Time(r.Sectors[k]), 12, runs.Count > 1 && r.Sectors[k] == fastest ? Ui.Purple : Ui.Muted), col + 1 + k);
                    }
                    DriverTable.Place(g, RallyUi.Note(RallyUi.Penalty(r.PenaltyMs)), col + 1 + sectors);
                }
                table.Rows.Children.Add(new Border { Child = g, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1) });
            }

            var page = new StackPanel { Margin = new Thickness(0, 22, 0, 0) };
            page.Children.Add(Ui.PanelTitle("Passages", null, null, "Les passages terminés : un numéro qui manque est un passage recommencé ou abandonné. En violet, le meilleur temps du secteur."));
            page.Children.Add(Ui.Card(table, new Thickness(0)));
            return page;
        }
    }
}
