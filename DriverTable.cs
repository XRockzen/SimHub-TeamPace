using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// The table of the career, the history, a circuit and a session: a few common columns, then the same columns for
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
        private readonly bool _relay;   // one block for everybody: the drivers of one car, one after the other
        private int Blocks { get { return _relay ? 1 : _drivers.Count; } }
        private readonly List<Grid> _grids = new List<Grid>();
        private readonly List<TextBlock> _notes = new List<TextBlock>();
        private readonly StackPanel _rows = new StackPanel();
        private readonly ScrollViewer _scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        private const int HeaderGrids = 2;
        private int _dropped;   // columns with 1 <= Drop <= _dropped are hidden
        private double _fitted;  // the width the columns were computed for
        private readonly Dictionary<Col, double> _widths = new Dictionary<Col, double>();

        public DriverTable(List<DriverView> drivers, Col[] lead, Col[] block, bool relay = false)
        {
            _drivers = drivers; _lead = lead; _block = block; _relay = relay;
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
            _selected = null;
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
            for (int i = 0; i < Blocks; i++)
            {
                var line = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), IsHitTestVisible = false };
                Grid.SetColumn(line, DriverCol(i));
                g.Children.Add(line);
            }
            return g;
        }

        private Border _selected;

        /// <summary>Adds a row: hover, one click selects it, a double click opens it.</summary>
        public Border AddRow(Grid g, bool tinted, Action<MouseButtonEventArgs> selected, Action<MouseButtonEventArgs> opened)
        {
            var normal = tinted ? Ui.Frozen(Color.FromArgb(14, 255, 200, 87)) : Brushes.Transparent;
            var row = new Border { Child = g, Background = normal, Tag = normal, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1), Cursor = Cursors.Hand };
            row.MouseEnter += (s, e) => { if (_selected != row && !tinted) row.Background = Ui.Hover; };
            row.MouseLeave += (s, e) => { if (_selected != row) row.Background = normal; };
            row.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                if (e.ClickCount == 2) { opened(e); return; }
                Select(row);
                if (selected != null) selected(e);
            };
            _rows.Children.Add(row);
            return row;
        }

        public void Select(Border row)
        {
            if (_selected != null) _selected.Background = (Brush)_selected.Tag;
            _selected = row;
            if (row != null) row.Background = Ui.Selected;
        }

        public static void Place(Grid g, FrameworkElement e, int col)
        {
            e.Margin = new Thickness(12, 0, 2, 0);
            Grid.SetColumn(e, col);
            g.Children.Add(e);
        }

        /// <summary>A circuit: its flag, its usual name, its layout; its outline on hover.</summary>
        public static FrameworkElement Circuit(string full, out TextBlock name, string extra = null)
        {
            name = Ui.T(Circuits.Short(full), 13);
            var line = new DockPanel { HorizontalAlignment = HorizontalAlignment.Left };
            var flag = Circuits.FlagImage(full);
            SetDock(flag, Dock.Left);
            line.Children.Add(flag);
            var layout = Circuits.Layout(full);
            if (layout.Length > 0)
            {
                var t = Ui.T("  ·  " + layout, 13, Ui.Muted);
                SetDock(t, Dock.Right);
                line.Children.Add(t);
            }
            line.Children.Add(name);
            // The whole cell answers to the mouse, not only the name
            var cell = new Border { Background = Brushes.Transparent, Child = line };
            TrackPreview.Attach(cell, () => full, extra);
            return cell;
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
            for (int i = 0; i < Blocks; i++) foreach (var c in _block) g.ColumnDefinitions.Add(new ColumnDefinition());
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
            foreach (var c in _block) if (!Hidden(c, dropped)) w += c.Width * Blocks;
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
            foreach (var c in _lead) if (!Hidden(c, dropped)) stars += c.Star;
            foreach (var c in _block) if (!Hidden(c, dropped)) stars += c.Star * Blocks;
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
            var all = new StackPanel { Orientation = Orientation.Horizontal };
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
                if (_relay) { band.Margin = new Thickness(12, 0, 16, 0); all.Children.Add(band); continue; }
                Grid.SetColumn(band, DriverCol(i)); Grid.SetColumnSpan(band, _block.Length);
                names.Children.Add(band);
            }
            if (_relay) { Grid.SetColumnSpan(all, titles.ColumnDefinitions.Count); names.Children.Add(all); }
            for (int i = 0; i < titles.ColumnDefinitions.Count; i++) Place(titles, Ui.T(ColAt(i).Title, 12, Ui.Faint), i);
            titles.MinHeight = 26;
            var both = new StackPanel();
            both.Children.Add(names);
            both.Children.Add(titles);
            return new Border { Background = Ui.HeaderBg, CornerRadius = new CornerRadius(7, 7, 0, 0), Child = both };
        }
    }
}
