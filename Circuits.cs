using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// Circuits as drivers call them ("Le Mans", "Imola"), with the flag of their country, and the
    /// lists they are chosen from. LMU's own name stays the key everywhere: only the display changes.
    /// </summary>
    internal static class Circuits
    {
        // What LMU's name contains, the usual name, the country
        private static readonly string[][] Known =
        {
            new[] { "sarthe", "Le Mans", "FR" },            new[] { "paul ricard", "Paul Ricard", "FR" },
            new[] { "monza", "Monza", "IT" },               new[] { "enzo e dino", "Imola", "IT" },
            new[] { "carlos pace", "Interlagos", "BR" },    new[] { "algarve", "Portimão", "PT" },
            new[] { "bahrain", "Bahreïn", "BH" },           new[] { "barcelona", "Barcelone", "ES" },
            new[] { "spa-francorchamps", "Spa", "BE" },     new[] { "of the americas", "COTA", "US" },
            new[] { "daytona", "Daytona", "US" },           new[] { "fuji", "Fuji", "JP" },
            new[] { "long beach", "Long Beach", "US" },     new[] { "indianapolis", "Indianapolis", "US" },
            new[] { "lusail", "Lusail", "QA" },             new[] { "road atlanta", "Road Atlanta", "US" },
            new[] { "sebring", "Sebring", "US" },           new[] { "silverstone", "Silverstone", "GB" },
            new[] { "laguna seca", "Laguna Seca", "US" },   new[] { "watkins glen", "Watkins Glen", "US" },
        };

        private static string[] Find(string full)
        {
            var place = (Place(full)).ToLowerInvariant();
            foreach (var k in Known) if (place.Contains(k[0])) return k;
            return null;
        }

        private static string Place(string full)
        {
            full = full ?? "";
            int dash = full.IndexOf(" – ", StringComparison.Ordinal);
            return dash > 0 ? full.Substring(0, dash) : full;
        }

        /// <summary>The usual name of the place, LMU's when it is not known.</summary>
        public static string Short(string full)
        {
            var k = Find(full);
            return k != null ? k[1] : Place(full);
        }

        /// <summary>The usual name and, when it is not the main one, the layout: "Bahreïn · Outer".</summary>
        public static string Name(string full)
        {
            var layout = Layout(full);
            return Short(full) + (layout.Length > 0 ? " · " + layout : "");
        }

        /// <summary>
        /// LMU repeats the place in the layout ("Bahrain International Circuit – Bahrain Outer
        /// Circuit"): only what tells the layout apart is kept ("Outer"), "" for the main one.
        /// </summary>
        public static string Layout(string full)
        {
            full = full ?? "";
            int dash = full.IndexOf(" – ", StringComparison.Ordinal);
            if (dash <= 0) return "";
            var place = full.Substring(0, dash); var layout = full.Substring(dash + 3);
            var known = new HashSet<string>(place.Split(' '), StringComparer.OrdinalIgnoreCase) { "Circuit", "COTA", "-", "–" };
            var kept = new List<string>();
            foreach (var w in layout.Split(' ')) if (!known.Contains(w)) kept.Add(w);
            var text = string.Join(" ", kept);
            // LMU has no oval, and "Grand Prix" says nothing next to ELMS or WEC
            if (text == "Road Course" || text == "Road" || text == "International") return "";
            if (text.StartsWith("Grand Prix ", StringComparison.Ordinal)) text = text.Substring(11);
            return text.Length > 0 ? text : string.Equals(place, layout, StringComparison.OrdinalIgnoreCase) ? "" : layout;
        }

        public static int Compare(string a, string b) { return string.Compare(Name(a), Name(b), StringComparison.CurrentCultureIgnoreCase); }

        // ─── Lists ────────────────────────────────────────────────────────────

        public class Item
        {
            public string Value { get; set; }   // "circuit" or "circuit|category", null = all
            public string Text { get; set; }
            public ImageSource Flag { get; set; }
            public override string ToString() { return Text; }   // typing the first letters finds it
        }

        /// <summary>Fills a list with circuits ("circuit" or "circuit|category"), in the order of their usual names.</summary>
        public static void Fill(ComboBox box, IEnumerable<string> values, string all)
        {
            var items = new List<Item>();
            foreach (var v in new HashSet<string>(values, StringComparer.OrdinalIgnoreCase))
            {
                int bar = v.IndexOf('|');
                var circuit = bar < 0 ? v : v.Substring(0, bar);
                items.Add(new Item { Value = v, Text = Name(circuit) + (bar < 0 ? "" : "  ·  " + v.Substring(bar + 1)), Flag = FlagOf(circuit) });
            }
            items.Sort((a, b) => string.Compare(a.Text, b.Text, StringComparison.CurrentCultureIgnoreCase));
            box.ItemTemplate = Template(true);
            box.MaxDropDownHeight = 460;
            box.Items.Clear();
            if (all != null) box.Items.Add(new Item { Text = all });
            foreach (var i in items) box.Items.Add(i);
        }

        public static string Chosen(ComboBox box) { var i = box.SelectedItem as Item; return i != null ? i.Value : null; }

        public static void Choose(ComboBox box, string value)
        {
            foreach (Item i in box.Items)
                if (string.Equals(i.Value, value, StringComparison.OrdinalIgnoreCase)) { box.SelectedItem = i; return; }
            box.SelectedIndex = box.Items.Count > 0 && ((Item)box.Items[0]).Value == null ? 0 : -1;
        }

        internal static DataTemplate Template(bool outlines)
        {
            var line = new FrameworkElementFactory(typeof(StackPanel));
            line.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
            var image = new FrameworkElementFactory(typeof(Image));
            image.SetBinding(Image.SourceProperty, new Binding("Flag"));
            image.SetValue(FrameworkElement.WidthProperty, 18.0);
            image.SetValue(FrameworkElement.HeightProperty, 12.0);
            image.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 8, 0));
            image.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            var text = new FrameworkElementFactory(typeof(TextBlock));
            text.SetBinding(TextBlock.TextProperty, new Binding("Text"));
            text.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            line.AppendChild(image);
            line.AppendChild(text);
            if (outlines) line.AddHandler(FrameworkElement.LoadedEvent, new RoutedEventHandler(PreviewInList));
            var t = new DataTemplate { VisualTree = line };
            // "Tous les circuits" has no flag, and no room kept for it
            var none = new DataTrigger { Binding = new Binding("Value"), Value = null };
            image.Name = "Flag";
            none.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "Flag"));
            t.Triggers.Add(none);
            return t;
        }

        /// <summary>The outline beside the list, for the circuit under the mouse.</summary>
        private static void PreviewInList(object sender, RoutedEventArgs e)
        {
            DependencyObject at = (DependencyObject)sender;
            while (at != null && !(at is ComboBoxItem) && !(at is ComboBox)) at = VisualTreeHelper.GetParent(at);
            var row = at as ComboBoxItem;
            if (row == null || row.ToolTip != null) return;
            TrackPreview.Attach(row, () =>
            {
                var i = row.DataContext as Item;   // rows are reused while scrolling
                return i == null || i.Value == null ? null : i.Value.Split('|')[0];
            });
        }

        // ─── Flags (Windows draws no flag emoji) ──────────────────────────────

        private static readonly Dictionary<string, ImageSource> _flags = new Dictionary<string, ImageSource>();

        public static ImageSource FlagOf(string full)
        {
            var k = Find(full);
            return k != null ? Flag(k[2]) : null;
        }

        /// <summary>The flag of a country, "HOME" for the sign of a home-made stage, null for none.</summary>
        public static ImageSource Flag(string country)
        {
            if (country == null) return null;
            ImageSource flag;
            if (_flags.TryGetValue(country, out flag)) return flag;
            var d = new DrawingGroup { ClipGeometry = new RectangleGeometry(new Rect(0, 0, 18, 12)) };
            Draw(d, country);
            flag = new DrawingImage(d);
            flag.Freeze();
            return _flags[country] = flag;
        }

        public static Image FlagImage(string full)
        {
            return new Image { Source = FlagOf(full), Width = 18, Height = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 9, 0) };
        }

        private static void Draw(DrawingGroup d, string country)
        {
            switch (country)
            {
                case "FR": Bands(d, false, "#0055A4", "#FFFFFF", "#EF4135"); break;
                case "IT": Bands(d, false, "#009246", "#FFFFFF", "#CE2B37"); break;
                case "BE": Bands(d, false, "#1A1A1A", "#FAE042", "#ED2939"); break;
                case "ES": Bands(d, true, "#C60B1E", "#FFC400", "#FFC400", "#C60B1E"); break;
                case "PT": Shape(d, "#DA291C", "M0,0H18V12H0Z"); Shape(d, "#046A38", "M0,0H7.2V12H0Z"); Disc(d, "#FFE900", 7.2, 6, 2.6); Disc(d, "#DA291C", 7.2, 6, 1.4); break;
                case "JP": Shape(d, "#FFFFFF", "M0,0H18V12H0Z"); Disc(d, "#BC002D", 9, 6, 3.6); break;
                case "BR": Shape(d, "#009739", "M0,0H18V12H0Z"); Shape(d, "#FEDD00", "M9,1.2L16.6,6L9,10.8L1.4,6Z"); Disc(d, "#012169", 9, 6, 2.6); break;
                case "BH": Shape(d, "#CE1126", "M0,0H18V12H0Z"); Shape(d, "#FFFFFF", "M0,0H5L8,1.2L5,2.4L8,3.6L5,4.8L8,6L5,7.2L8,8.4L5,9.6L8,10.8L5,12H0Z"); break;
                case "QA": Shape(d, "#8A1538", "M0,0H18V12H0Z"); Shape(d, "#FFFFFF", "M0,0H5L7.5,1L5,2L7.5,3L5,4L7.5,5L5,6L7.5,7L5,8L7.5,9L5,10L7.5,11L5,12H0Z"); break;
                case "US":
                    Bands(d, true, "#B22234", "#FFFFFF", "#B22234", "#FFFFFF", "#B22234", "#FFFFFF", "#B22234");
                    Shape(d, "#3C3B6E", "M0,0H8V6.86H0Z");
                    for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) Disc(d, "#FFFFFF", 1.6 + x * 2.4, 1.3 + y * 2.1, 0.5);
                    break;
                case "MC": Bands(d, true, "#CE1126", "#FFFFFF"); break;
                case "SE": Shape(d, "#006AA7", "M0,0H18V12H0Z"); Shape(d, "#FECC02", "M5,0H7.4V12H5Z M0,4.8H18V7.2H0Z"); break;
                case "GR":
                    Bands(d, true, "#0D5EAF", "#FFFFFF", "#0D5EAF", "#FFFFFF", "#0D5EAF", "#FFFFFF", "#0D5EAF", "#FFFFFF", "#0D5EAF");
                    Shape(d, "#0D5EAF", "M0,0H6.67V6.67H0Z"); Shape(d, "#FFFFFF", "M2.67,0H4V6.67H2.67Z M0,2.67H6.67V4H0Z");
                    break;
                case "HOME": Shape(d, "#00000000", "M0,0H18V12H0Z"); Shape(d, "#A6FFFFFF", "M9,0.5L16,6.3H14V11.5H10.5V8H7.5V11.5H4V6.3H2Z"); break;
                case "GB":
                    Shape(d, "#012169", "M0,0H18V12H0Z");
                    Shape(d, "#FFFFFF", "M0,0L2.4,0L18,10.4L18,12L15.6,12L0,1.6Z M18,0L15.6,0L0,10.4L0,12L2.4,12L18,1.6Z M7,0H11V12H7Z M0,4H18V8H0Z");
                    Shape(d, "#C8102E", "M0,0L0.9,0L18,11.4L18,12L17.1,12L0,0.6Z M18,0L17.1,0L0,11.4L0,12L0.9,12L18,0.6Z M7.9,0H10.1V12H7.9Z M0,4.9H18V7.1H0Z");
                    break;
            }
        }

        private static void Bands(DrawingGroup d, bool flat, params string[] colours)
        {
            for (int i = 0; i < colours.Length; i++)
            {
                double n = colours.Length;
                var r = flat ? new Rect(0, 12 * i / n, 18, 12 / n) : new Rect(18 * i / n, 0, 18 / n, 12);
                d.Children.Add(new GeometryDrawing(Fill(colours[i]), null, new RectangleGeometry(r)));
            }
        }

        private static void Shape(DrawingGroup d, string colour, string path)
        {
            // F1: overlapping parts stay filled
            d.Children.Add(new GeometryDrawing(Fill(colour), null, Geometry.Parse("F1 " + path)));
        }

        private static void Disc(DrawingGroup d, string colour, double x, double y, double r)
        {
            d.Children.Add(new GeometryDrawing(Fill(colour), null, new EllipseGeometry(new Point(x, y), r, r)));
        }

        private static Brush Fill(string hex) { return Ui.Frozen((Color)ColorConverter.ConvertFromString(hex)); }
    }
}
