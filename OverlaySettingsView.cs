using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace User.TeamPace
{
    /// <summary>
    /// The "Overlay" tab. A menu on the left (the race band, the pitwall, the heart, the wheel
    /// buttons), one panel on the right, always built the same way: on/off, preview, settings.
    /// The band's settings follow the page picked above its preview. Explanations stay in the
    /// tooltips of the "?" marks.
    /// </summary>
    internal class OverlaySettingsView : UserControl
    {
        private enum Part { Band, Pitwall, Heart, Buttons }

        // Kept while SimHub runs: the tab is rebuilt each time it is opened
        private static Part _part = Part.Band;
        private static OverlayPage _page = OverlayPage.Telemetry;

        private readonly List<DriverView> _drivers;
        private readonly StackPanel _menu = new StackPanel();
        private readonly StackPanel _panel = new StackPanel();
        private readonly ScrollViewer _scroll;
        private readonly DispatcherTimer _timer;
        private readonly List<Action> _menuSync = new List<Action>(), _panelSync = new List<Action>(), _pageSync = new List<Action>();   // controls <- settings
        private readonly Dictionary<Part, RadioButton> _items = new Dictionary<Part, RadioButton>();
        private List<Action> _sync;   // where the controls being built go
        private OverlayCanvas _preview;
        private bool _syncing;

        public OverlaySettingsView(List<DriverView> drivers)
        {
            _drivers = drivers;

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(216) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(_menu);
            var bounded = new Grid();
            bounded.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 860 });
            bounded.Children.Add(_panel);
            _scroll = new ScrollViewer { Content = bounded, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 8, 0) };
            Grid.SetColumn(_scroll, 2);
            g.Children.Add(_scroll);
            Content = g;

            _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
            _timer.Tick += (s, e) =>
            {
                if (_preview == null) return;
                if (!OverlayService.Live) OverlayService.DemoTick();
                _preview.InvalidateVisual();
                if (_part == Part.Heart) _heartStatus.Text = HeartStatus();
            };
            // The wheel buttons and the mouse wheel over an overlay change the settings too
            Action refresh = () => Dispatcher.BeginInvoke(new Action(Refresh));
            Loaded += (s, e) =>
            {
                _timer.Start();
                OverlayService.StatusChanged += refresh; OverlaySettings.Changed += refresh;
                Refresh();
            };
            Unloaded += (s, e) =>
            {
                _timer.Stop();
                OverlayService.StatusChanged -= refresh; OverlaySettings.Changed -= refresh;
                StopPlacing();
            };
            BuildMenu();
            Open(_part);
        }

        private static OverlaySettings S { get { return OverlaySettings.Current; } }

        private void Changed(bool reference)
        {
            if (_syncing) return;
            OverlaySettings.Save();
            if (reference) OverlayService.RequestReference();
        }

        private void Refresh()
        {
            _syncing = true;
            try
            {
                foreach (var a in _menuSync) a();
                foreach (var a in _panelSync) a();
                foreach (var a in _pageSync) a();
            }
            finally { _syncing = false; }
        }

        private static void StopPlacing()
        {
            if (OverlayService.EditMode) OverlayService.SetEditMode(false);
            if (OverlayService.PitEditMode) OverlayService.SetPitEditMode(false);
            if (OverlayService.HeartEditMode) OverlayService.SetHeartEditMode(false);
        }

        // ─── Menu ─────────────────────────────────────────────────────────────

        private void BuildMenu()
        {
            MenuItem("Bandeau", Part.Band, () => S.Enabled);
            MenuItem("Pitwall", Part.Pitwall, () => S.PitwallEnabled);
            MenuItem("Cœur", Part.Heart, () => S.HeartEnabled);
            _menu.Children.Add(new Border { Height = 1, Background = Ui.HeaderBg, Margin = new Thickness(12, 8, 12, 8) });
            MenuItem("Boutons du volant", Part.Buttons, null);
        }

        private void MenuItem(string title, Part part, Func<bool> on)
        {
            var line = new DockPanel();
            if (on != null)
            {
                var state = Ui.T("", 12);
                DockPanel.SetDock(state, Dock.Right);
                line.Children.Add(state);
                _menuSync.Add(() => { state.Text = on() ? "Activé" : "Désactivé"; state.Foreground = on() ? Ui.Green : Ui.Faint; });
            }
            line.Children.Add(Ui.T(title, 14, Ui.Text));
            var b = new RadioButton { Content = line, GroupName = "OverlayMenu", IsChecked = part == _part, Margin = new Thickness(0, 0, 0, 4) };
            b.SetResourceReference(StyleProperty, "SideMenuItem");
            b.Checked += (s, e) => { StopPlacing(); Open(part); };
            _items[part] = b;
            _menu.Children.Add(b);
        }

        private void Open(Part part)
        {
            _part = part;
            _preview = null;
            _panelSync.Clear();
            _pageSync.Clear();
            _sync = _panelSync;
            _scroll.ScrollToTop();
            _panel.Children.Clear();
            switch (part)
            {
                case Part.Band:    Band(); break;
                case Part.Pitwall: Pitwall(); break;
                case Part.Heart:   HeartPanel(); break;
                default:           Buttons(); break;
            }
            Refresh();
        }

        // ─── The band ─────────────────────────────────────────────────────────

        private void Band()
        {
            Title("Bandeau", "Au-dessus du jeu pendant que vous roulez.", () => S.Enabled, v => S.Enabled = v);

            // The pages, above the preview: the one picked is previewed and set just below
            var tabs = new UniformGrid { Rows = 1, Margin = new Thickness(0, 0, 0, 8) };
            var view = new OverlayView { PreviewPage = (int)_page };
            var card = new StackPanel();
            for (int i = 0; i < 4; i++)
            {
                var page = (OverlayPage)i;
                var body = new StackPanel();
                var name = Ui.T(OverlaySettings.PageName(page), 13.5, Ui.Text, FontWeights.SemiBold);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                var where = Ui.T("", 11.5, Ui.Muted);
                where.HorizontalAlignment = HorizontalAlignment.Center;
                body.Children.Add(name);
                body.Children.Add(where);
                _sync.Add(() => where.Text = Sessions(page));
                var tab = new RadioButton { Content = body, GroupName = "OverlayPages", IsChecked = page == _page, Margin = new Thickness(i == 0 ? 0 : 3, 0, i == 3 ? 0 : 3, 0) };
                tab.SetResourceReference(StyleProperty, "PageTab");
                tab.Checked += (s, e) =>
                {
                    _page = page;
                    view.PreviewPage = (int)page;
                    PageSettings(card);
                    Refresh();
                };
                tabs.Children.Add(tab);
            }
            _panel.Children.Add(tabs);
            Preview(view);
            _panel.Children.Add(card);
            PageSettings(card);

            var r = Card("Tour de référence", "Le tour auquel vous êtes comparé : écart, fantôme, coaching et plan de travail.");
            ComboRow(r, "Comparer à", null, ReferenceOptions(), () => S.Reference + "|" + (S.Reference == "driver" ? S.ReferenceDriver : ""), key =>
            {
                var parts = key.Split('|');
                S.Reference = parts[0]; S.ReferenceDriver = parts[1].Length > 0 ? parts[1] : null;
                Changed(true);
            });
            ComboRow(r, "Circuit", "Choisissez un circuit pour charger sa référence avant de rouler.", CircuitOptions(), () => S.Circuit == null ? "" : S.Circuit + "|" + S.ClassLabel, key =>
            {
                var parts = key.Split('|');
                S.Circuit = parts.Length == 2 ? parts[0] : null; S.ClassLabel = parts.Length == 2 ? parts[1] : null;
                Changed(true);
            });
            var status = new TextBlock { FontSize = 12.5, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            var reload = Ui.SmallButton("Recharger");
            reload.Margin = new Thickness(12, 0, 0, 0);
            reload.Click += (s, e) => OverlayService.RequestReference();
            _sync.Add(() => status.Text = OverlayService.Status);
            Row(r, "État", null, status, reload);

            var d = Card("Position et taille", null);
            Place(d, () => OverlayService.EditMode, OverlayService.SetEditMode);
            SliderRow(d, "Taille", null, 40, 300, () => S.Scale * 100, v => S.Scale = v / 100, v => string.Format("{0:0} %", v), false);
            SliderRow(d, "Opacité du fond", null, 0, 100, () => S.Opacity * 100, v => S.Opacity = v / 100, v => string.Format("{0:0} %", v), false);
            ButtonLink(d);
        }

        /// <summary>The settings of the page previewed, in the same place for the four of them.</summary>
        private void PageSettings(StackPanel host)
        {
            _pageSync.Clear();
            _sync = _pageSync;
            host.Children.Clear();
            var page = _page;
            var c = Card("Page " + OverlaySettings.PageName(page), null, host);

            var chips = new StackPanel { Orientation = Orientation.Horizontal };
            for (int k = 0; k < 3; k++)
            {
                int index = k * 4 + (int)page;
                var chip = new ToggleButton { Content = OverlaySettings.SessionName((SessionKind)k), Margin = new Thickness(0, 0, 6, 0) };
                chip.SetResourceReference(StyleProperty, "ChipToggle");
                chip.Click += (s, e) => { S.SessionPages[index] = chip.IsChecked == true; Changed(false); };
                _sync.Add(() => chip.IsChecked = S.SessionPages[index]);
                chips.Children.Add(chip);
            }
            Row(c, "Afficher en", "Les boutons A et C ne font défiler que les pages de la session en cours.", chips, null);

            switch (page)
            {
                case OverlayPage.Telemetry:
                    SliderRow(c, "Durée des courbes", "Plus elle est courte, plus les courbes défilent vite.", 3, 20, () => S.WindowSec, v => S.WindowSec = Math.Round(v), v => string.Format("{0:0} s", v), false);
                    SwitchRow(c, "Fantôme", "Les pédales du tour de référence, en pointillés. Bouton B pendant la course.", () => S.Ghost, v => S.Ghost = v);
                    break;
                case OverlayPage.Coaching:
                    CornersRow(c);
                    SliderRow(c, "Consigne affichée", "Distance avant le point de freinage de la référence.", 150, 600, () => S.AnnounceMeters, v => S.AnnounceMeters = Math.Round(v / 10) * 10, v => string.Format("{0:0} m avant", v), false);
                    var test = Ui.SmallButton("Tester");
                    test.Margin = new Thickness(12, 0, 0, 0);
                    test.Click += (s, e) => OverlayService.Say("Virage 5 : freine 15 mètres plus tard");
                    SwitchRow(c, "Voix", "La consigne est lue dans la ligne droite d'avant, sur cette page seulement. Bouton B pendant la course.", () => S.Voice, v => S.Voice = v, test);
                    break;
                case OverlayPage.Race:
                    PlanRow(c);
                    break;
                default:
                    CornersRow(c);
                    break;
            }
            _sync = _panelSync;
        }

        private void CornersRow(Panel c)
        {
            SliderRow(c, "Virages travaillés", "Les plus coûteux face à la référence. Réglage commun au Coaching et au Plan de travail.", 1, 3, () => S.CoachCorners, v => S.CoachCorners = (int)Math.Round(v), v => string.Format("{0:0}", v), true);
        }

        private void PlanRow(Panel c)
        {
            var plans = new List<KeyValuePair<string, string>> { Option("", "Automatique : le dernier plan du circuit") };
            foreach (var plan in StrategyEngine.SavedPlans()) plans.Add(Option(plan.Id, plan.Id + "  ·  " + plan.Circuit));
            ComboRow(c, "Plan de stratégie", "Les plans se préparent dans l'onglet Stratégie. Réglage commun à la page Course et au pitwall.", plans, () => S.StrategyPlan ?? "", key =>
            {
                S.StrategyPlan = key.Length > 0 ? key : null;
                Changed(true);
            });
        }

        private static string Sessions(OverlayPage page)
        {
            var names = new List<string>();
            for (int k = 0; k < 3; k++) if (S.Shows((SessionKind)k, page)) names.Add(OverlaySettings.SessionName((SessionKind)k).ToLowerInvariant());
            return names.Count == 3 ? "toujours" : names.Count == 0 ? "jamais" : "en " + string.Join(" et ", names);
        }

        private static List<KeyValuePair<string, string>> ReferenceOptions()
        {
            var options = new List<KeyValuePair<string, string>>
            {
                Option("ideal|", "Idéal de l'équipe (meilleur passage de chaque virage)"),
                Option("mine|", "Mon meilleur tour"),
                Option("team|", "Meilleur tour de l'équipe"),
            };
            foreach (var td in LmuTeamSync.GetDrivers().Skip(1)) options.Add(Option("driver|" + td.Name, "Meilleur tour de " + td.Name));
            return options;
        }

        private List<KeyValuePair<string, string>> CircuitOptions()
        {
            var options = new List<KeyValuePair<string, string>> { Option("", "Automatique : le circuit où vous roulez") };
            var seen = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in _drivers)
                foreach (var s in d.Sessions) seen.Add(s.TrackDisplayName + "|" + LmuCategoryStyle.GetShortName(s.CarClass));
            foreach (var key in seen) options.Add(Option(key, key.Replace("|", "  ·  ")));
            return options;
        }

        // ─── Pitwall ──────────────────────────────────────────────────────────

        private void Pitwall()
        {
            Title("Pitwall", "Pour suivre la course en spectateur pendant qu'un coéquipier roule.", () => S.PitwallEnabled, v => S.PitwallEnabled = v);
            Preview(new PitwallView());
            var c = Card("Course suivie", null);
            PlanRow(c);
            var d = Card("Position et taille", null);
            Place(d, () => OverlayService.PitEditMode, OverlayService.SetPitEditMode, "Glissez-le par son bandeau, redimensionnez-le par son coin.");
            SliderRow(d, "Taille du texte", null, 40, 300, () => S.PitScale * 100, v => S.PitScale = v / 100, v => string.Format("{0:0} %", v), false);
            ButtonLink(d);
        }

        // ─── Heart rate ───────────────────────────────────────────────────────

        private readonly TextBlock _heartStatus = new TextBlock { FontSize = 12.5, Foreground = Ui.Text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };

        private void HeartPanel()
        {
            Title("Cœur", "Votre fréquence cardiaque, avec la montre Da Fit.", () => S.HeartEnabled, v => S.HeartEnabled = v);
            Preview(new HeartView());
            var c = Card("Montre", null);
            var old = _heartStatus.Parent as Panel;   // from the last time this panel was open
            if (old != null) old.Children.Remove(_heartStatus);
            _heartStatus.Text = HeartStatus();
            Row(c, "État", "Le cœur s'affiche dans le jeu dès que le plugin Montre Da Fit est actif.", _heartStatus, null);
            SwitchRow(c, "Partager avec l'équipe", "Votre BPM est enregistré avec chaque tour que vous roulez. Désactivé, il reste sur ce PC.", () => S.ShareHeart, v => S.ShareHeart = v, null, () => LmuTeamSync.ExportAsync());
            var d = Card("Position et taille", null);
            Place(d, () => OverlayService.HeartEditMode, OverlayService.SetHeartEditMode);
            SliderRow(d, "Taille", null, 50, 400, () => S.HeartScale * 100, v => S.HeartScale = v / 100, v => string.Format("{0:0} %", v), false);
            ButtonLink(d);
        }

        private static string HeartStatus()
        {
            return !Heart.Present ? "Plugin Montre Da Fit absent ou désactivé"
                 : Heart.Bpm > 0 ? string.Format("Connectée : {0} bpm (zone {1})", Heart.Bpm, Heart.Zone)
                 : "En attente d'une mesure" + (string.IsNullOrEmpty(Heart.State) ? "" : " (" + Heart.State + ")");
        }

        // ─── Wheel buttons ────────────────────────────────────────────────────

        private void Buttons()
        {
            Title("Boutons du volant", "Cliquez sur le lien d'une ligne, puis appuyez sur le bouton à associer.", null, null);
            var b = Card("Bandeau", null);
            ActionRow(b, "A", "Overlay.PageSuivante", "Page suivante", null);
            ActionRow(b, "B", "Overlay.Action", "Action de la page", "Télémétrie : fantôme. Coaching : voix. Course : arrêt suivant. Plan de travail : changer de référence.");
            ActionRow(b, "C", "Overlay.PagePrecedente", "Page précédente", null);
            ActionRow(b, "D", "Overlay.Afficher", "Masquer / afficher", null);
            ActionRow(Card("Pitwall", null), "P", "Pitwall.Afficher", "Masquer / afficher", null);
            ActionRow(Card("Cœur", null), "♥", "Cardio.Afficher", "Masquer / afficher", null);
        }

        /// <summary>One action with SimHub's own "click to configure" control, as everywhere in SimHub.</summary>
        private static void ActionRow(Panel card, string key, string action, string label, string help)
        {
            string name = typeof(TeamPacePlugin).Name + "." + action;   // SimHub names a plugin's actions after its class
            var line = new DockPanel { MinHeight = 34, Margin = new Thickness(0, 2, 0, 2) };
            var tile = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(5), Background = Ui.Selected, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = key, FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Ui.Amber, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
            DockPanel.SetDock(tile, Dock.Left);
            line.Children.Add(tile);
            var mark = HelpMark(help ?? "");   // its place is kept on every line, so they all align
            if (help == null) mark.Visibility = Visibility.Hidden;
            DockPanel.SetDock(mark, Dock.Right);
            line.Children.Add(mark);
            FrameworkElement editor = null;
            try { editor = new SimHub.Plugins.UI.ControlsEditor { ActionName = name, FriendlyName = label, Foreground = Ui.Text, VerticalAlignment = VerticalAlignment.Center }; }
            catch (Exception ex) { SimHub.Logging.Current.Warn("[TeamPace] Controls editor: " + ex.Message); }
            if (editor == null)
                editor = new TextBlock { FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = Ui.Text, VerticalAlignment = VerticalAlignment.Center, Text = label + " : action « " + name + " » dans Contrôles et événements" };
            line.Children.Add(editor);
            card.Children.Add(line);
        }

        private void ButtonLink(Panel card)
        {
            var b = Ui.SmallButton("Associer");
            b.HorizontalAlignment = HorizontalAlignment.Left;
            b.Click += (s, e) => _items[Part.Buttons].IsChecked = true;
            Row(card, "Boutons du volant", null, b, null);
        }

        // ─── Building blocks ──────────────────────────────────────────────────

        private void Title(string title, string subtitle, Func<bool> get, Action<bool> set)
        {
            var line = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            if (get != null)
            {
                var sw = MakeSwitch(get, v => { set(v); Changed(false); });
                DockPanel.SetDock(sw, Dock.Right);
                line.Children.Add(sw);
                var state = Ui.T("", 13, Ui.Muted);
                state.Margin = new Thickness(12, 0, 10, 0);
                _sync.Add(() => state.Text = get() ? "Activé" : "Désactivé");
                DockPanel.SetDock(state, Dock.Right);
                line.Children.Add(state);
            }
            var text = new StackPanel();
            text.Children.Add(Ui.T(title, 18, Ui.Text, FontWeights.SemiBold));
            text.Children.Add(new TextBlock { Text = subtitle, FontSize = 13, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            line.Children.Add(text);
            _panel.Children.Add(line);
        }

        /// <summary>The overlay at its real size, smaller when the window is narrow.</summary>
        private void Preview(OverlayCanvas view)
        {
            _preview = view;
            _panel.Children.Add(new Border
            {
                Child = new Viewbox { Child = view, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly },
                Background = Ui.Frozen(Color.FromRgb(0x3A, 0x46, 0x54)), Padding = new Thickness(16), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 12),
            });
        }

        private StackPanel Card(string title, string help, Panel host = null)
        {
            var rows = new StackPanel();
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            head.Children.Add(Ui.T(title, 14, Ui.Text, FontWeights.SemiBold));
            if (help != null) head.Children.Add(HelpMark(help));
            rows.Children.Add(head);
            var c = Ui.Card(rows, new Thickness(16, 12, 16, 12));
            c.Margin = new Thickness(0, 0, 0, 12);
            (host ?? _panel).Children.Add(c);
            return rows;
        }

        /// <summary>A setting: its name, its control, and what goes at the right end. Same columns everywhere.</summary>
        private static void Row(Panel card, string label, string help, UIElement control, UIElement end)
        {
            var g = new Grid { MinHeight = 34 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 440 });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var name = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            name.Children.Add(Ui.T(label, 13, Ui.Text));
            if (help != null) name.Children.Add(HelpMark(help));
            g.Children.Add(name);
            Grid.SetColumn(control, 1);
            g.Children.Add(control);
            if (end != null) { Grid.SetColumn(end, 2); g.Children.Add(end); }
            card.Children.Add(g);
        }

        private static FrameworkElement HelpMark(string text)
        {
            var mark = new Border
            {
                Width = 16, Height = 16, CornerRadius = new CornerRadius(8), BorderBrush = Ui.Faint, BorderThickness = new Thickness(1), Background = Brushes.Transparent,
                Margin = new Thickness(7, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Help,
                Child = new TextBlock { Text = "?", FontSize = 10.5, Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                ToolTip = new ToolTip { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 320, FontSize = 12.5 } },
            };
            ToolTipService.SetInitialShowDelay(mark, 100);
            ToolTipService.SetShowDuration(mark, 30000);
            return mark;
        }

        private ToggleButton MakeSwitch(Func<bool> get, Action<bool> set)
        {
            var sw = new ToggleButton { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
            sw.SetResourceReference(StyleProperty, "SwitchToggle");
            sw.Click += (s, e) => set(sw.IsChecked == true);
            _sync.Add(() => sw.IsChecked = get());
            return sw;
        }

        private void SwitchRow(Panel card, string label, string help, Func<bool> get, Action<bool> set, UIElement extra = null, Action after = null)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            line.Children.Add(MakeSwitch(get, v => { set(v); Changed(false); if (after != null) after(); }));
            if (extra != null) line.Children.Add(extra);
            Row(card, label, help, line, null);
        }

        private void SliderRow(Panel card, string label, string help, double min, double max, Func<double> get, Action<double> set, Func<double, string> format, bool reference)
        {
            var value = Ui.T("", 13, Ui.Text);
            value.Width = 90;
            value.Margin = new Thickness(14, 0, 0, 0);
            var slider = new Slider { Minimum = min, Maximum = max, VerticalAlignment = VerticalAlignment.Center };
            slider.ValueChanged += (s, e) => value.Text = format(slider.Value);
            // Saved when the slider is released (or a key moves it), not at every pixel
            slider.PreviewMouseUp += (s, e) => { set(slider.Value); Changed(reference); };
            slider.KeyUp += (s, e) => { if (e.Key == Key.Tab) return; set(slider.Value); Changed(reference); };
            _sync.Add(() =>
            {
                if (slider.IsMouseCaptureWithin) return;   // being dragged
                slider.Value = Math.Max(min, Math.Min(max, get()));
                value.Text = format(slider.Value);
            });
            Row(card, label, help, slider, value);
        }

        private static KeyValuePair<string, string> Option(string key, string text) { return new KeyValuePair<string, string>(key, text); }

        private void ComboRow(Panel card, string label, string help, List<KeyValuePair<string, string>> options, Func<string> get, Action<string> set)
        {
            var cb = new ComboBox { Height = 28, FontSize = 13, MaxDropDownHeight = 400, VerticalAlignment = VerticalAlignment.Center };
            foreach (var o in options) cb.Items.Add(new ComboBoxItem { Content = o.Value, Tag = o.Key });
            _sync.Add(() =>
            {
                if (cb.IsDropDownOpen) return;
                string key = get();
                cb.SelectedItem = cb.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == key) ?? cb.Items[0];
            });
            cb.SelectionChanged += (s, e) =>
            {
                var item = cb.SelectedItem as ComboBoxItem;
                if (!_syncing && item != null) set((string)item.Tag);
            };
            Row(card, label, help, cb, null);
        }

        /// <summary>"Place on screen": how to do it only shows while doing it.</summary>
        private void Place(Panel card, Func<bool> placing, Action<bool> place, string how = "Glissez-le à l'écran, la molette change sa taille.")
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            var b = Ui.SmallButton("");
            var tip = Ui.T(how, 12.5, Ui.Amber);
            tip.Margin = new Thickness(12, 0, 0, 0);
            Action show = () =>
            {
                b.Content = placing() ? "Terminé" : "Placer à l'écran";
                Ui.SetOn(b, placing());
                tip.Visibility = placing() ? Visibility.Visible : Visibility.Collapsed;
            };
            b.Click += (s, e) => { place(!placing()); show(); };
            _sync.Add(show);
            line.Children.Add(b);
            line.Children.Add(tip);
            Row(card, "Position", null, line, null);
        }
    }
}
