using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>A displayed driver and their rally sessions.</summary>
    internal class RallyDriver
    {
        public readonly DriverView View;
        private List<RallyBest> _bests;
        private List<RallySession> _of;

        public RallyDriver(DriverView view) { View = view; }

        public string Name { get { return View.Name; } }
        public SolidColorBrush Brush { get { return View.Brush; } }
        public List<RallySession> Sessions { get { return RallyStore.Sessions(View.DbPath); } }

        public List<RallyBest> Bests
        {
            get
            {
                var s = Sessions;
                if (_of != s) { _of = s; _bests = RallyRules.Bests(s); }
                return _bests;
            }
        }
    }

    /// <summary>What the rally pages write the same way.</summary>
    internal static class RallyUi
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Time(int ms) { return Fmt.Lap(TimeSpan.FromMilliseconds(ms)); }
        public static long Ticks(int ms) { return TimeSpan.FromMilliseconds(ms).Ticks; }

        /// <summary>"22 s", "3.983 s", "1:38.500": nothing when there is none.</summary>
        public static string Penalty(int ms)
        {
            return ms <= 0 ? "" : ms >= 60000 ? Time(ms) : (ms / 1000.0).ToString("0.###", Inv) + " s";
        }

        /// <summary>By region, then name: the stages of a rally stay together, the home-made ones come first.</summary>
        public static int Compare(RallyStage a, RallyStage b)
        {
            if (a.Home != b.Home) return a.Home ? -1 : 1;
            int c = string.Compare(a.Region ?? "", b.Region ?? "", StringComparison.CurrentCultureIgnoreCase);
            if (c == 0) c = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            return c != 0 ? c : VersionNo(b).CompareTo(VersionNo(a));   // the newest version first
        }

        private static int VersionNo(RallyStage s) { return s.Version == null ? 0 : int.Parse(s.Version.Substring(1), Inv); }

        /// <summary>"Pays de Galles · 4,8 km · Terre".</summary>
        public static string Facts(RallyStage s)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(s.Region)) parts.Add(s.Region);
            if (s.Km > 0) parts.Add(string.Format(Fmt.Fr, "{0:0.0} km", s.Km));
            if (s.Surface != null) parts.Add(RallyStages.SurfaceName(s.Surface));
            if (s.Home) parts.Add(s.Comparable ? "spéciale maison" : "spéciale maison en essai, non comparée");
            return string.Join("  ·  ", parts);
        }

        /// <summary>A stage: its flag, its name, the version of a home-made one; the facts on hover.</summary>
        public static FrameworkElement Stage(RallyStage s, out TextBlock name)
        {
            name = Ui.T(s.Title, 13);
            var line = new DockPanel { HorizontalAlignment = HorizontalAlignment.Left };
            var flag = new Image { Source = Circuits.Flag(s.Country), Width = 18, Height = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 9, 0) };
            DockPanel.SetDock(flag, Dock.Left);
            line.Children.Add(flag);
            if (!s.Comparable)
            {
                var t = Ui.T("  ·  essai", 13, Ui.Muted);
                DockPanel.SetDock(t, Dock.Right);
                line.Children.Add(t);
            }
            line.Children.Add(name);
            return new Border { Background = Brushes.Transparent, Child = line, ToolTip = s.Title + "\n" + Facts(s) };
        }

        public static Border Category(string classId) { return Ui.Badge(RallyCategoryStyle.GetShortName(classId), RallyCategoryStyle.GetBg(classId)); }

        public static TextBlock Note(string text) { var t = Ui.T(text, 12, Ui.Muted); if (!string.IsNullOrEmpty(text)) t.ToolTip = text; return t; }

        /// <summary>The list of stages, in the order of the table.</summary>
        public static void Fill(ComboBox box, IEnumerable<RallyStage> stages)
        {
            var byKey = new Dictionary<string, RallyStage>();
            foreach (var s in stages) byKey[s.Key] = s;
            var list = new List<RallyStage>(byKey.Values);
            list.Sort(Compare);
            box.ItemTemplate = Circuits.Template(false);
            box.MaxDropDownHeight = 460;
            box.Items.Clear();
            box.Items.Add(new Circuits.Item { Text = "Toutes les spéciales" });
            foreach (var s in list) box.Items.Add(new Circuits.Item { Value = s.Key, Text = s.Title + (s.Comparable ? "" : "  ·  essai"), Flag = Circuits.Flag(s.Country) });
        }

        /// <summary>The tags of the categories and surfaces present, under their labels.</summary>
        public static void Tags(Panel menu, IEnumerable<KeyValuePair<RallyStage, string>> present, HashSet<string> classes, HashSet<string> surfaces, Action changed)
        {
            var c = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase); var s = new HashSet<string>();
            foreach (var p in present) { c[RallyCategoryStyle.GetShortName(p.Value)] = RallyCategoryStyle.GetBg(p.Value); if (p.Key.Surface != null) s.Add(p.Key.Surface); }
            classes.IntersectWith(c.Keys); surfaces.IntersectWith(s);   // a filter on what is no longer there would hide everything
            if (c.Count > 1)
            {
                menu.Children.Add(Ui.MenuLabel("Catégorie"));
                var tags = new List<string[]>();
                foreach (var kv in c) tags.Add(new[] { kv.Key, kv.Key, kv.Value, "Afficher ou masquer cette catégorie" });
                Ui.MenuTags(menu, tags, classes, changed);
            }
            if (s.Count > 1)
            {
                menu.Children.Add(Ui.MenuLabel("Surface"));
                var tags = new List<string[]>();
                foreach (var k in new[] { "T", "G", "S" }) if (s.Contains(k)) tags.Add(new[] { k, RallyStages.SurfaceName(k), RallyStages.SurfaceBg(k), "Afficher ou masquer cette surface" });
                Ui.MenuTags(menu, tags, surfaces, changed);
            }
        }

        public static bool Passes(RallyStage stage, string classId, HashSet<string> classes, HashSet<string> surfaces, bool hideHome)
        {
            return (classes.Count == 0 || classes.Contains(RallyCategoryStyle.GetShortName(classId))) && (surfaces.Count == 0 || stage.Surface != null && surfaces.Contains(stage.Surface)) && !(hideHome && stage.Home);
        }
    }
}
