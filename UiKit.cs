using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>Small shared helpers for the views built in code (one look everywhere).</summary>
    internal static class Ui
    {
        // Every colour of the window is one of these (docs/GUIDE-DESIGN.md). Nothing else is written in the views.

        // Text, from the most to the least important
        public static readonly SolidColorBrush Text      = Rgb(0xE8, 0xE9, 0xEC);
        public static readonly SolidColorBrush Muted     = White(166);
        public static readonly SolidColorBrush Faint     = White(128);
        public static readonly SolidColorBrush Ink       = Rgb(0x22, 0x23, 0x28);   // on a light or yellow fill

        // Surfaces and lines: white over SimHub's own background, so they follow its theme
        public static readonly SolidColorBrush Panel     = White(14);
        public static readonly SolidColorBrush HeaderBg  = White(22);
        public static readonly SolidColorBrush Hover     = White(20);
        public static readonly SolidColorBrush Track     = White(40);    // the empty part of a gauge or a slider
        public static readonly SolidColorBrush Line      = White(18);    // between two rows
        public static readonly SolidColorBrush GridLine  = White(26);    // in a chart
        public static readonly SolidColorBrush Axis      = White(80);    // zero, bounds
        public static readonly SolidColorBrush Edge      = White(68);    // around a control
        public static readonly SolidColorBrush Field     = Frozen(Color.FromArgb(60, 0, 0, 0));
        public static readonly SolidColorBrush Popup     = Rgb(0x2C, 0x2D, 0x33);
        public static readonly SolidColorBrush PopupEdge = Rgb(0x4A, 0x4C, 0x55);
        public static readonly SolidColorBrush Well      = Rgb(0x1B, 0x1C, 0x21);   // darker than the page

        public static readonly SolidColorBrush Scene     = Rgb(0x3A, 0x46, 0x54);   // behind the preview of an overlay, in place of the game

        // What can be used
        public static readonly SolidColorBrush Accent     = Rgb(0x21, 0x96, 0xF3);
        public static readonly SolidColorBrush AccentSoft = Tint(Accent, 38);
        public static readonly SolidColorBrush Link       = Rgb(0x7F, 0xB6, 0xF0);

        // What it means
        public static readonly SolidColorBrush Green     = Rgb(0x66, 0xBB, 0x6A);   // the best, a gain, all right
        public static readonly SolidColorBrush Red       = Rgb(0xEF, 0x9A, 0x9A);   // a gap, a loss: text
        public static readonly SolidColorBrush Alert     = Rgb(0xEF, 0x53, 0x50);   // the same, as a shape
        public static readonly SolidColorBrush Amber     = Rgb(0xFF, 0xC8, 0x57);   // us, the chosen one, changed by hand, to watch
        public static readonly SolidColorBrush Purple    = Rgb(0xCE, 0x93, 0xD8);   // best sector
        public static readonly SolidColorBrush Info      = Rgb(0x5A, 0xA9, 0xF0);   // neutral data
        public static readonly SolidColorBrush Selected  = Tint(Amber, 34);
        public static readonly SolidColorBrush Shared    = Tint(Amber, 14);         // a session run together
        public static readonly SolidColorBrush AlertSoft = Tint(Alert, 26);
        public static readonly SolidColorBrush GreenSoft = Tint(Green, 36);

        /// <summary>Series without a meaning of their own (circuits, cars), in this order.</summary>
        public static readonly Color[] Series =
        {
            Color.FromRgb(0x5A, 0xA9, 0xF0), Color.FromRgb(0x66, 0xBB, 0x6A), Color.FromRgb(0xF2, 0xA0, 0x4C), Color.FromRgb(0xBA, 0x68, 0xC8),
            Color.FromRgb(0xF2, 0xD0, 0x4C), Color.FromRgb(0xEF, 0x6C, 0x5A), Color.FromRgb(0x4D, 0xD0, 0xC4), Color.FromRgb(0xF4, 0x8F, 0xB1),
            Color.FromRgb(0xB4, 0xD0, 0x5A), Color.FromRgb(0x9F, 0x8F, 0xEF), Color.FromRgb(0xA1, 0x88, 0x7F), Color.FromRgb(0x9E, 0xA3, 0xAD),
        };

        /// <summary>From good (0) to bad (1): wear, losses. Green, then amber, then coral.</summary>
        public static Color Scale(double bad)
        {
            Color good = Color.FromRgb(0x4C, 0xAF, 0x7D), mid = Color.FromRgb(0xF2, 0xB1, 0x3C), worst = Color.FromRgb(0xEF, 0x6C, 0x5A);
            bad = Math.Max(0, Math.Min(1, bad));
            return bad < 0.5 ? Mix(good, mid, bad * 2) : Mix(mid, worst, bad * 2 - 1);
        }

        private static Color Mix(Color a, Color b, double t)
        {
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }

        private static SolidColorBrush Rgb(byte r, byte g, byte b) { return Frozen(Color.FromRgb(r, g, b)); }
        private static SolidColorBrush White(byte alpha) { return Frozen(Color.FromArgb(alpha, 255, 255, 255)); }
        public static Pen Pen(Color c, double width)
        {
            var p = new Pen(Frozen(c), width) { LineJoin = PenLineJoin.Round };
            p.Freeze();
            return p;
        }

        public static SolidColorBrush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        public static SolidColorBrush Tint(SolidColorBrush b, byte alpha)
        {
            return Frozen(Color.FromArgb(alpha, b.Color.R, b.Color.G, b.Color.B));
        }

        /// <summary>Lighter version of a driver colour, readable as text on the dark background.</summary>
        public static SolidColorBrush Light(SolidColorBrush b)
        {
            var c = b.Color;
            return Frozen(Color.FromRgb((byte)(c.R + (255 - c.R) * 0.25), (byte)(c.G + (255 - c.G) * 0.25), (byte)(c.B + (255 - c.B) * 0.25)));
        }

        public static TextBlock T(string text, double size = 13, Brush fg = null, FontWeight? weight = null)
        {
            return new TextBlock
            {
                Text = text ?? "", FontSize = size, Foreground = fg ?? Text,
                FontWeight = weight ?? FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
        }

        public static Border Badge(string text, string bgHex, double size = 11)
        {
            return new Border
            {
                Background = Frozen((Color)ColorConverter.ConvertFromString(bgHex)),
                CornerRadius = new CornerRadius(3), Padding = new Thickness(6, 1, 6, 1),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = text, FontSize = size, FontWeight = FontWeights.Bold, Foreground = Brushes.White },
            };
        }

        public static Border Card(UIElement child, Thickness? padding = null)
        {
            return new Border { Background = Panel, CornerRadius = new CornerRadius(8), Padding = padding ?? new Thickness(12, 9, 12, 9), Child = child };
        }

        public static Button Button(string text, string tooltip = null)
        {
            var b = new Button { Content = text, ToolTip = tooltip, VerticalAlignment = VerticalAlignment.Center };
            b.SetResourceReference(FrameworkElement.StyleProperty, "NavBtn");
            return b;
        }

        public static Button SmallButton(string text, string tooltip = null)
        {
            var b = new Button { Content = text, ToolTip = tooltip, VerticalAlignment = VerticalAlignment.Center };
            b.SetResourceReference(FrameworkElement.StyleProperty, "SmallBtn");
            return b;
        }

        public static void SetOn(Button b, bool on)
        {
            b.BorderBrush = on ? Accent : Edge;
            b.Background  = on ? AccentSoft : Brushes.Transparent;
        }

        // ─── A menu on the left, one panel on the right ───────────────────────

        public static Grid SideMenu(UIElement menu, UIElement content)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(216) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(menu);
            Grid.SetColumn(content, 2);
            g.Children.Add(content);
            return g;
        }

        public static RadioButton MenuItem(string title, string group, TextBlock state)
        {
            var line = new DockPanel();
            if (state != null) { DockPanel.SetDock(state, Dock.Right); line.Children.Add(state); }
            line.Children.Add(T(title, 14, Text));
            var b = new RadioButton { Content = line, GroupName = group, Margin = new Thickness(0, 0, 0, 4) };
            b.SetResourceReference(FrameworkElement.StyleProperty, "SideMenuItem");
            return b;
        }

        public static UIElement MenuLine() { return new Border { Height = 1, Background = HeaderBg, Margin = new Thickness(12, 8, 12, 8) }; }

        public static TextBlock MenuLabel(string text)
        {
            var t = T(text, 12, Muted);
            t.Margin = new Thickness(12, 4, 0, 6);
            return t;
        }

        /// <summary>Clickable tags of the menu: { key, text, colour, tooltip }. None lit = everything is shown.</summary>
        public static void MenuTags(Panel menu, IEnumerable<string[]> tags, HashSet<string> chosen, Action changed)
        {
            var wrap = new WrapPanel { Margin = new Thickness(12, 0, 0, 8) };
            Action refresh = () =>
            {
                foreach (Border b in wrap.Children) b.Opacity = chosen.Count == 0 || chosen.Contains((string)b.Tag) ? 1 : 0.3;
            };
            foreach (var tag in tags)
            {
                var key = tag[0];
                var b = Badge(tag[1], tag[2], 12);
                b.Tag = key;
                b.Padding = new Thickness(9, 3, 9, 3);
                b.Margin = new Thickness(0, 0, 5, 5);
                b.Cursor = Cursors.Hand;
                b.ToolTip = tag[3];
                b.MouseLeftButtonDown += (s, e) => { if (!chosen.Remove(key)) chosen.Add(key); refresh(); changed(); };
                wrap.Children.Add(b);
            }
            refresh();
            menu.Children.Add(wrap);
        }

        /// <summary>An on/off switch of the menu.</summary>
        public static void MenuSwitch(Panel menu, string text, string tip, bool on, Action<bool> set)
        {
            var line = new DockPanel { Margin = new Thickness(12, 4, 4, 4), ToolTip = tip, Background = Brushes.Transparent };
            var sw = new System.Windows.Controls.Primitives.ToggleButton { IsChecked = on, VerticalAlignment = VerticalAlignment.Center };
            sw.SetResourceReference(FrameworkElement.StyleProperty, "SwitchToggle");
            sw.Click += (s, e) => set(sw.IsChecked == true);
            DockPanel.SetDock(sw, Dock.Right);
            line.Children.Add(sw);
            line.Children.Add(T(text, 13));
            menu.Children.Add(line);
        }

        /// <summary>The title of a panel, a fact about it (never an explanation: that is the help's), and what goes at its right end.</summary>
        public static UIElement PanelTitle(string title, string subtitle, UIElement end, string help = null)
        {
            var line = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            if (end != null) { DockPanel.SetDock(end, Dock.Right); line.Children.Add(end); }
            var text = new StackPanel();
            var name = new StackPanel { Orientation = Orientation.Horizontal };
            name.Children.Add(T(title, 18, Text, FontWeights.SemiBold));
            if (help != null) name.Children.Add(HelpMark(help));
            text.Children.Add(name);
            if (!string.IsNullOrEmpty(subtitle)) text.Children.Add(new TextBlock { Text = subtitle, FontSize = 13, Foreground = Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            line.Children.Add(text);
            return line;
        }

        /// <summary>What a page says when it has nothing to show: what is missing, then what to do.</summary>
        public static TextBlock Empty(string text)
        {
            return new TextBlock { Text = text, FontSize = 13, Foreground = Muted, TextWrapping = TextWrapping.Wrap, MaxWidth = 700, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(12, 20, 12, 20) };
        }

        /// <summary>A titled card added to a panel; returns where its rows go.</summary>
        public static StackPanel Section(Panel host, string title, string help)
        {
            var rows = new StackPanel();
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            head.Children.Add(T(title, 14, Text, FontWeights.SemiBold));
            if (help != null) head.Children.Add(HelpMark(help));
            rows.Children.Add(head);
            var c = Card(rows, new Thickness(16, 12, 16, 12));
            c.Margin = new Thickness(0, 0, 0, 12);
            host.Children.Add(c);
            return rows;
        }

        /// <summary>A setting: its name, its control, and what goes at the right end. Same columns everywhere.</summary>
        public static void Row(Panel card, string label, string help, UIElement control, UIElement end)
        {
            var g = new Grid { MinHeight = 34 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 440 });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var name = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            name.Children.Add(T(label, 13, Text));
            if (help != null) name.Children.Add(HelpMark(help));
            g.Children.Add(name);
            Grid.SetColumn(control, 1);
            g.Children.Add(control);
            if (end != null) { Grid.SetColumn(end, 2); g.Children.Add(end); }
            card.Children.Add(g);
        }

        public static FrameworkElement HelpMark(string text)
        {
            var mark = new Border
            {
                Width = 16, Height = 16, CornerRadius = new CornerRadius(8), BorderBrush = Faint, BorderThickness = new Thickness(1), Background = Brushes.Transparent,
                Margin = new Thickness(7, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Help,
                Child = new TextBlock { Text = "?", FontSize = 11, Foreground = Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                ToolTip = new ToolTip { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 320, FontSize = 12 } },
            };
            ToolTipService.SetInitialShowDelay(mark, 100);
            ToolTipService.SetShowDuration(mark, 30000);
            return mark;
        }
    }

    /// <summary>Fill of the labels which are not a category (LmuCategoryStyle has those): always under white bold text.</summary>
    internal static class Tags
    {
        public const string Race = "#CC1565B0", Quali = "#CC6A1E8E", Practice = "#CC2E7D32";
        public const string Online = "#FF1F6FB5", Crew = "#FF5E4B8B", Offline = "#FF55585F";
        public const string Tarmac = "#FF55585F", Gravel = "#CC8D5524", Snow = "#FF3F7FA8";   // rally
        public const string Pit = Race, Penalty = Quali, Tyres = Practice, Invalid = "#CCB71C1C", Contact = "#CC5D4037", Unknown = "#CC424242";
    }
}
