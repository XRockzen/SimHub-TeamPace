using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// The table of the career and of the history: a few common columns, then the same columns for
    /// every displayed driver. When the room is short (three or four drivers, narrow window) the
    /// secondary columns go away one after the other, for every driver at once.
    /// </summary>
    internal class DriverTable : DockPanel
    {
        public class Col
        {
            public string Title;
            public double Width;   // the least it needs
            public double Star;    // its share of the room left
            public int Drop;       // 0 = always there, otherwise the order it goes away in

            public Col(string title, double width, double star, int drop) { Title = title; Width = width; Star = star; Drop = drop; }
        }

        private readonly List<DriverView> _drivers;
        private readonly Col[] _lead, _block;
        private readonly List<Grid> _grids = new List<Grid>();
        private readonly List<TextBlock> _notes = new List<TextBlock>();
        private readonly StackPanel _rows = new StackPanel();
        private readonly ScrollViewer _scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        private const int HeaderGrids = 2;
        private int _dropped;   // columns with 1 <= Drop <= _dropped are hidden
        private double _fitted;  // the width the columns were computed for
        private readonly Dictionary<Col, double> _widths = new Dictionary<Col, double>();

        public DriverTable(List<DriverView> drivers, Col[] lead, Col[] block)
        {
            _drivers = drivers; _lead = lead; _block = block;
            foreach (var c in lead) _widths[c] = c.Width;
            foreach (var c in block) _widths[c] = c.Width;
            var head = BuildHeader();
            SetDock(head, Dock.Top);
            Children.Add(head);
            _scroll.Content = _rows;
            Children.Add(_scroll);
            // The rows' scroll bar narrows them: the header follows, so the columns stay aligned
            _scroll.LayoutUpdated += (s, e) =>
            {
                double bar = Math.Max(0, _scroll.ActualWidth - _scroll.ViewportWidth);
                if (Math.Abs(head.Margin.Right - bar) > 0.5) head.Margin = new Thickness(0, 0, bar, 0);
                if (_scroll.ViewportWidth > 0 && Math.Abs(_scroll.ViewportWidth - _fitted) > 0.5) Fit(_scroll.ViewportWidth);
            };
        }

        public Panel Rows { get { return _rows; } }

        public void Clear()
        {
            _rows.Children.Clear();
            _grids.RemoveRange(HeaderGrids, _grids.Count - HeaderGrids);
            _scroll.ScrollToTop();
        }

        public double Offset
        {
            get { return _scroll.VerticalOffset; }
            set { _scroll.UpdateLayout(); _scroll.ScrollToVerticalOffset(value); }
        }

        /// <summary>Grid column of a driver's first cell.</summary>
        public int DriverCol(int driver) { return _lead.Length + driver * _block.Length; }

        /// <summary>The short text at the right of a driver's name in the header.</summary>
        public void SetNote(int driver, string text, string tip) { _notes[driver].Text = text; _notes[driver].ToolTip = tip; }

        public Grid NewRow()
        {
            var g = NewGrid();
            g.MinHeight = 31;
            for (int i = 0; i < _drivers.Count; i++)
            {
                var line = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), IsHitTestVisible = false };
                Grid.SetColumn(line, DriverCol(i));
                g.Children.Add(line);
            }
            return g;
        }

        public static void Place(Grid g, FrameworkElement e, int col)
        {
            e.Margin = new Thickness(12, 0, 2, 0);
            Grid.SetColumn(e, col);
            g.Children.Add(e);
        }

        /// <summary>
        /// A circuit's name. LMU repeats the place in the layout ("Bahrain International Circuit – Bahrain
        /// Outer Circuit"): only what tells the layout apart is kept ("Outer"), and it is never cut.
        /// </summary>
        public static FrameworkElement Circuit(string full, out TextBlock name)
        {
            full = full ?? "";
            int dash = full.IndexOf(" – ", StringComparison.Ordinal);
            var place = dash > 0 ? full.Substring(0, dash) : full;
            var layout = dash > 0 ? Layout(place, full.Substring(dash + 3)) : "";
            name = Ui.T(place, 13);
            var line = new DockPanel { HorizontalAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent, ToolTip = full };
            if (layout.Length > 0)
            {
                var t = Ui.T("  ·  " + layout, 13, Ui.Muted);
                SetDock(t, Dock.Right);
                line.Children.Add(t);
            }
            line.Children.Add(name);
            return line;
        }

        private static string Layout(string place, string layout)
        {
            var known = new HashSet<string>(place.Split(' '), StringComparer.OrdinalIgnoreCase);
            known.Add("Circuit"); known.Add("-"); known.Add("–");
            var kept = new List<string>();
            foreach (var w in layout.Split(' ')) if (!known.Contains(w)) kept.Add(w);
            return kept.Count > 0 ? string.Join(" ", kept) : string.Equals(place, layout, StringComparison.OrdinalIgnoreCase) ? "" : layout;
        }

        /// <summary>A driver's time: the fastest in green with a star, the others with their gap.</summary>
        public static TextBlock Time(string text, long ticks, long best, int timed)
        {
            var t = Ui.T(null);
            bool first = timed > 1 && ticks > 0 && ticks == best;
            t.Inlines.Add(new Run(text) { Foreground = first ? Ui.Green : Ui.Text, FontWeight = first ? FontWeights.Bold : FontWeights.Normal });
            if (first) t.Inlines.Add(new Run("  ★") { Foreground = Ui.Green, FontSize = 11.5 });
            else if (timed > 1 && ticks > 0) t.Inlines.Add(new Run("  +" + Fmt.Seconds(TimeSpan.FromTicks(ticks - best))) { Foreground = Ui.Red, FontSize = 12 });
            return t;
        }

        // ─── Columns ──────────────────────────────────────────────────────────

        private Grid NewGrid()
        {
            var g = new Grid();
            foreach (var c in _lead) g.ColumnDefinitions.Add(new ColumnDefinition());
            foreach (var d in _drivers) foreach (var c in _block) g.ColumnDefinitions.Add(new ColumnDefinition());
            Apply(g);
            _grids.Add(g);
            return g;
        }

        private Col ColAt(int i) { return i < _lead.Length ? _lead[i] : _block[(i - _lead.Length) % _block.Length]; }

        private bool Hidden(Col c, int dropped) { return c.Drop > 0 && c.Drop <= dropped; }

        private void Apply(Grid g)
        {
            for (int i = 0; i < g.ColumnDefinitions.Count; i++) g.ColumnDefinitions[i].Width = new GridLength(_widths[ColAt(i)]);
        }

        private double Needed(int dropped)
        {
            double w = 0;
            foreach (var c in _lead) if (!Hidden(c, dropped)) w += c.Width;
            foreach (var c in _block) if (!Hidden(c, dropped)) w += c.Width * _drivers.Count;
            return w;
        }

        private void Fit(double width)
        {
            int last = 0;
            foreach (var c in _lead) last = Math.Max(last, c.Drop);
            foreach (var c in _block) last = Math.Max(last, c.Drop);
            int dropped = 0;
            while (dropped < last && Needed(dropped) > width) dropped++;
            _fitted = width;
            _dropped = dropped;

            // The room left is shared out; when even the main columns lack some, the first shared one gives it
            double left = width - Needed(dropped), stars = 0;
            foreach (var c in _lead) stars += c.Star;
            foreach (var c in _block) stars += c.Star * _drivers.Count;
            bool given = false;
            foreach (var c in new List<Col>(_widths.Keys))
            {
                double w = Hidden(c, dropped) ? 0 : c.Width;
                if (w > 0 && c.Star > 0 && left > 0) w += left * c.Star / stars;
                _widths[c] = w;
            }
            foreach (var c in _lead)
                if (left < 0 && c.Star > 0 && !given) { _widths[c] = Math.Max(60, c.Width + left); given = true; }
            foreach (var g in _grids) Apply(g);
        }

        private FrameworkElement BuildHeader()
        {
            var names = NewGrid(); var titles = NewGrid();
            for (int i = 0; i < _drivers.Count; i++)
            {
                var d = _drivers[i];
                var line = new DockPanel { LastChildFill = false };
                var name = Ui.T(d.Name, 13.5, Ui.Light(d.Brush), FontWeights.SemiBold);
                name.ToolTip = d.Name;
                line.Children.Add(name);
                var note = Ui.T("", 12, Ui.Muted);
                note.Margin = new Thickness(10, 1, 0, 0);
                _notes.Add(note);
                line.Children.Add(note);
                var band = new Border { Child = line, BorderBrush = d.Brush, BorderThickness = new Thickness(0, 0, 0, 2), Padding = new Thickness(0, 7, 0, 5), Margin = new Thickness(12, 0, 8, 0) };
                Grid.SetColumn(band, DriverCol(i)); Grid.SetColumnSpan(band, _block.Length);
                names.Children.Add(band);
            }
            for (int i = 0; i < titles.ColumnDefinitions.Count; i++) Place(titles, Ui.T(ColAt(i).Title, 12, Ui.Faint), i);
            titles.MinHeight = 26;
            var both = new StackPanel();
            both.Children.Add(names);
            both.Children.Add(titles);
            return new Border { Background = Ui.HeaderBg, CornerRadius = new CornerRadius(7, 7, 0, 0), Child = both };
        }
    }
}
