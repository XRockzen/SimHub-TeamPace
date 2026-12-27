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
        public static readonly Brush Text      = Frozen(Color.FromRgb(0xE8, 0xE9, 0xEC));
        public static readonly Brush Muted     = Frozen(Color.FromArgb(166, 255, 255, 255));
        public static readonly Brush Faint     = Frozen(Color.FromArgb(110, 255, 255, 255));
        public static readonly Brush Panel     = Frozen(Color.FromArgb(14, 255, 255, 255));
        public static readonly Brush HeaderBg  = Frozen(Color.FromArgb(22, 255, 255, 255));
        public static readonly Brush Line      = Frozen(Color.FromArgb(18, 255, 255, 255));
        public static readonly Brush Green     = Frozen(Color.FromRgb(0x66, 0xBB, 0x6A));
        public static readonly Brush Red       = Frozen(Color.FromRgb(0xEF, 0x9A, 0x9A));
        public static readonly Brush Amber     = Frozen(Color.FromRgb(0xFF, 0xC8, 0x57));
        public static readonly Brush Link      = Frozen(Color.FromRgb(0x7F, 0xB6, 0xF0));
        public static readonly Brush Selected  = Frozen(Color.FromArgb(34, 255, 200, 87));
        public static readonly Brush Hover     = Frozen(Color.FromArgb(12, 255, 255, 255));

        public static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        public static Brush Tint(SolidColorBrush b, byte alpha)
        {
            return Frozen(Color.FromArgb(alpha, b.Color.R, b.Color.G, b.Color.B));
        }

        /// <summary>Lighter version of a driver colour, readable as text on the dark background.</summary>
        public static Brush Light(SolidColorBrush b)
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
            return new Border { Background = Panel, CornerRadius = new CornerRadius(7), Padding = padding ?? new Thickness(12, 9, 12, 9), Child = child };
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
            b.BorderBrush = on ? Frozen(Color.FromRgb(0x21, 0x96, 0xF3)) : Frozen(Color.FromArgb(68, 255, 255, 255));
            b.Background  = on ? Frozen(Color.FromArgb(38, 0x21, 0x96, 0xF3)) : Brushes.Transparent;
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
                var b = Badge(tag[1], tag[2], 11.5);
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

        /// <summary>The title of a panel, one line about it, and what goes at its right end.</summary>
        public static UIElement PanelTitle(string title, string subtitle, UIElement end)
        {
            var line = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            if (end != null) { DockPanel.SetDock(end, Dock.Right); line.Children.Add(end); }
            var text = new StackPanel();
            text.Children.Add(T(title, 18, Text, FontWeights.SemiBold));
            if (!string.IsNullOrEmpty(subtitle)) text.Children.Add(new TextBlock { Text = subtitle, FontSize = 13, Foreground = Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            line.Children.Add(text);
            return line;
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
                Child = new TextBlock { Text = "?", FontSize = 10.5, Foreground = Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                ToolTip = new ToolTip { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 320, FontSize = 12.5 } },
            };
            ToolTipService.SetInitialShowDelay(mark, 100);
            ToolTipService.SetShowDuration(mark, 30000);
            return mark;
        }
    }
}
