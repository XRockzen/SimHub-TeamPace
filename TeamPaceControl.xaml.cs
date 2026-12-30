using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace User.TeamPace
{
    // ── Converter : "" → Collapsed, non-empty → Visible ─────────────────────
    public class VisibleWhenNotEmptyConverter : IValueConverter
    {
        public static readonly VisibleWhenNotEmptyConverter Instance = new VisibleWhenNotEmptyConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return string.IsNullOrEmpty(value as string) ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        { throw new NotSupportedException(); }
    }

    /// <summary>
    /// Main screen: three tabs (career face to face, history, strategy), a circuit page with
    /// progression, telemetry and work plan, and the session analysis, with a back stack, the
    /// team notifications bell and a folding help per screen.
    /// </summary>
    public partial class TeamPaceControl : UserControl
    {
        private enum Screen { Career, History, Strategy, Circuit, Analysis, Overlay, RallySession }

        private class NavState
        {
            public Screen Screen;
            public CircuitView.Tab Tab;
            public string Circuit;
            public string ClassLabel;
            public Dictionary<string, LmuSessionRecord> Sessions;   // analysis: driver key → session
            public string Title;      // analysis: circuit name
            public string Subtitle;   // analysis: "Course du 20/09/26 · 18:50"
            public string Crumb;      // short label in the breadcrumb
            public string BadgeClass; // raw car class for the title badge
            public List<TelemetryView.Preset> Presets;   // telemetry: laps shown, kept up to date by the view
            public string DriverKey, SessionId, ClassId;   // rally session: whose, which one, the category compared
            public double ZoomFrom = double.NaN, ZoomTo = double.NaN;
        }

        // Kept across control re-creations (SimHub rebuilds the settings page)
        private static readonly List<string> SelectedKeys = new List<string> { "" };
        private static readonly List<string> RallyKeys = new List<string> { "" };   // each game has its own files, so its own drivers
        private static List<string> Keys { get { return Games.IsRally ? RallyKeys : SelectedKeys; } }

        private readonly TeamPacePlugin _plugin;
        private readonly DispatcherTimer _loadTimer;
        private bool _lmuSettingsDirty;
        private bool _helpOpen;

        private List<DriverView> _drivers = new List<DriverView>();
        private NavState _state;
        private readonly Stack<NavState> _back = new Stack<NavState>();

        private readonly HashSet<string> _activeClasses = new HashSet<string>();

        // Content currently shown
        private CareerFaceView _career;
        private bool _populatingDrivers;
        private List<RallyDriver> _rally = new List<RallyDriver>();   // the same drivers, in Assetto Corsa Rally

        public TeamPaceControl(TeamPacePlugin plugin)
        {
            _plugin = plugin;
            InitializeComponent();
            TrackPreview.Attach(TxtPageTitle, () => _state == null || (_state.Screen != Screen.Circuit && _state.Screen != Screen.Analysis) ? null : _state.Circuit, null, System.Windows.Controls.Primitives.PlacementMode.Bottom);

            TxtLmuPlayer.Text = LmuSessionStore.PlayerName  ?? "";
            TxtLmuPath.Text   = LmuSessionStore.ResultsPath ?? "";
            if (string.IsNullOrEmpty(TxtLmuPath.Text))
                TxtLmuPath.Text = LmuXmlParser.AutoDiscoverResultsPath();
            TxtTeamFolder.Text = LmuSessionStore.TeamFolder;
            _lmuSettingsDirty = false;

            // Settings stay open until the player name is known, then fold away
            SetSettingsOpen(string.IsNullOrWhiteSpace(LmuSessionStore.PlayerName));

            // Mouse "back" button and Alt+Left go back, like in a browser
            PreviewMouseDown += (s, e) => { if (e.ChangedButton == MouseButton.XButton1) { GoBack(); e.Handled = true; } };
            PreviewKeyDown   += (s, e) =>
            {
                if (e.Key == Key.System && e.SystemKey == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt)
                { GoBack(); e.Handled = true; }
            };

            RefreshGames();
            RebuildDrivers();
            Navigate(new NavState { Screen = Screen.Career, Crumb = "Carrière" }, false);

            TxtVersion.Text = "TeamPace " + PluginUpdater.Format(PluginUpdater.CurrentVersion);
            Loaded += (s, e) =>
            {
                PluginUpdater.Changed += OnUpdateChanged;
                TelemetryService.StatusChanged += OnTelemetryStatus;
                NotificationService.Arrived += OnNotificationsArrived;
                NotificationService.Changed += OnNotificationsChanged;
                RallySync.Changed += OnRallyChanged;
                Games.Followed += OnGameFollowed;
                if ((string)ColumnsHost.Tag != Games.Current) ShowGame();   // another game was started meanwhile
                RefreshUpdateBanner();
                RefreshBell();
                ShowPendingToasts();
                CheckTeamFolder();
            };
            Unloaded += (s, e) =>
            {
                PluginUpdater.Changed -= OnUpdateChanged;
                TelemetryService.StatusChanged -= OnTelemetryStatus;
                NotificationService.Arrived -= OnNotificationsArrived;
                NotificationService.Changed -= OnNotificationsChanged;
                RallySync.Changed -= OnRallyChanged;
                Games.Followed -= OnGameFollowed;
            };

            _loadTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _loadTimer.Tick += LoadTimer_Tick;
            if (_plugin.IsImporting) _loadTimer.Start();
        }

        private void LoadTimer_Tick(object sender, EventArgs e)
        {
            if (_plugin.IsImporting) return;
            _loadTimer.Stop();
            ReloadData();
        }

        // ═══ Game ═════════════════════════════════════════════════════════════


        /// <summary>The list of games, hidden while there is one only, and what each game has: tabs and settings.</summary>
        private void RefreshGames()
        {
            var games = Games.Available();
            GameButtons.Children.Clear();
            foreach (var g in games) GameButtons.Children.Add(BuildGameButton(g));
            GameBar.Visibility = games.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
            ColumnsHost.Tag = Games.Current;

            var lmu = Games.IsRally ? Visibility.Collapsed : Visibility.Visible;
            BtnTabStrategy.Visibility = BtnTabOverlay.Visibility = LblResults.Visibility = TxtLmuPath.Visibility = TxtLmuStatus.Visibility = lmu;
            LblPlayer.Text = Games.IsRally ? "Votre nom" : "Joueur LMU";
            BtnTabCareer.ToolTip = "Vos records face à ceux des coéquipiers, " + (Games.IsRally ? "spéciale par spéciale" : "circuit par circuit");
            BtnUpdateAll.ToolTip = Games.IsRally ? "Lit les derniers temps du jeu et synchronise l'équipe" : "Importe les nouveaux résultats LMU, extrait la télémétrie et synchronise l'équipe";
            BtnSettings.ToolTip = Games.IsRally ? "Votre nom, dossier d'équipe" : "Nom de joueur, dossier des résultats LMU, dossier d'équipe";
        }

        private void ShowGame()
        {
            RefreshGames();
            RebuildDrivers();
            SetTopStatus("");
            OpenTab(Screen.Career, "Carrière");
        }

        private void TopBar_SizeChanged(object sender, SizeChangedEventArgs e) { if (e.WidthChanged) FitTopBar(); }

        /// <summary>Too narrow for every driver: the buttons on the right keep their symbol only.</summary>
        private void FitTopBar()
        {
            if (TopBar.ActualWidth <= 0) return;
            for (int step = 0; step < 2; step++)
            {
                bool tight = step == 1;
                BtnUpdateAll.Content = tight ? "⟳" : "⟳ Tout mettre à jour";
                BtnSettings.Content = tight ? "⚙" : SettingsPanel.Visibility == Visibility.Visible ? "⚙ Masquer les réglages" : "⚙ Réglages";
                LblDrivers.Visibility = tight ? Visibility.Collapsed : Visibility.Visible;
                CmbAddDriver.Width = tight ? 145 : 165;
                TopBar.UpdateLayout();
                double need = 0;   // of the children: the panel's own size is cut to the room it was given
                foreach (UIElement el in TopLeft.Children) need += el.DesiredSize.Width;
                if (need + TopRight.DesiredSize.Width <= TopBar.ActualWidth) break;
            }
        }

        /// <summary>A game as a tab: its icon, or its initials when it is not installed here.</summary>
        private Button BuildGameButton(Games.Game g)
        {
            bool active = g.Id == Games.Current;
            var b = new Button { Style = (Style)FindResource("TabBtn"), Padding = new Thickness(7, 4, 7, 3), ToolTip = g.Name, Tag = g.Id };
            System.Windows.Automation.AutomationProperties.SetName(b, g.Name);
            if (g.Icon != null)
            {
                var img = new Image { Source = g.Icon, Width = 26, Height = 26, Opacity = active ? 1 : 0.4 };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                b.MouseEnter += (s, e) => img.Opacity = 1;
                b.MouseLeave += (s, e) => img.Opacity = active ? 1 : 0.4;
                b.Content = img;
            }
            else b.Content = new TextBlock { Text = g.Short, FontSize = 14, FontWeight = FontWeights.SemiBold, Height = 26, Padding = new Thickness(0, 3, 0, 0) };
            SetTabActive(b, active);
            b.Click += (s, e) => { if (g.Id == Games.Current) return; Games.Choose(g.Id); ShowGame(); };
            return b;
        }

        private void OnGameFollowed() { Dispatcher.BeginInvoke(new Action(ShowGame)); }

        /// <summary>A stage was finished, or a teammate's times arrived: the page open shows them at once.</summary>
        private void OnRallyChanged()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                RefreshGames();
                if (Games.IsRally && _rallyShown != RallyStore.DataVersion) ReloadData();
            }));
        }

        private int _rallyShown = -1;

        private void OpenRally(RallyDriver driver, RallySession session, string classId)
        {
            Navigate(new NavState { Screen = Screen.RallySession, DriverKey = driver.View.Key, SessionId = session.Id, ClassId = classId, Crumb = "Session du " + session.Date().ToString("dd/MM") }, true);
        }

        private void RenderRally()
        {
            _rallyShown = RallyStore.DataVersion;
            if (_state.Screen == Screen.RallySession)
            {
                var d = _rally.Find(x => x.View.Key == _state.DriverKey);
                var s = d != null ? d.Sessions.Find(x => x.Id == _state.SessionId) : null;
                if (s != null)
                {
                    var stage = RallyRules.Stage(s);
                    int started = s.Runs[s.Runs.Count - 1].Index + 1;
                    SetHeader(stage.Title, s.FromRecord ? s.Date().ToString("dd/MM/yy") : string.Format("{0:dd/MM/yy · HH:mm}  ·  {1} terminé{2}{3}", s.Date(), Fmt.Count(s.Runs.Count, "passage"),
                        s.Runs.Count > 1 ? "s" : "", started > s.Runs.Count ? " sur " + started : ""), null);
                    SetBadge(RallyCategoryStyle.GetShortName(_state.ClassId), RallyCategoryStyle.GetBg(_state.ClassId));
                    Fill(new RallySessionView(_rally, d, s, _state.ClassId));
                    return;
                }
                // Their driver was removed from the page
                _back.Clear();
                _state = new NavState { Screen = Screen.History, Crumb = "Historique" };
                BtnBack.Visibility = Visibility.Collapsed;
            }
            if (_state.Screen == Screen.History)
            {
                SetHeader("Historique", null, null);
                var view = new RallyHistoryView(_rally);
                view.SessionOpened += OpenRally;
                Fill(view);
                return;
            }
            SetHeader("Carrière", null, null);
            var career = new RallyCareerView(_rally);
            career.SessionOpened += OpenRally;
            Fill(career);
        }

        private void ReloadData()
        {
            RebuildDrivers();
            Render();
        }

        // ═══ Drivers ══════════════════════════════════════════════════════════

        private void RebuildDrivers()
        {
            var available = Games.IsRally ? RallySync.GetDrivers() : LmuTeamSync.GetDrivers();
            var byKey = new Dictionary<string, TeamDriver>();
            foreach (var d in available) byKey[d.DbPath ?? ""] = d;

            Keys.RemoveAll(k => !byKey.ContainsKey(k));
            if (Keys.Count == 0) Keys.Add("");

            _drivers = new List<DriverView>();
            for (int i = 0; i < Keys.Count; i++)
                _drivers.Add(new DriverView(byKey[Keys[i]], DriverView.Palette[i % DriverView.Palette.Length]));
            _rally = Games.IsRally ? _drivers.ConvertAll(d => new RallyDriver(d)) : new List<RallyDriver>();

            DriverChips.Children.Clear();
            foreach (var d in _drivers) DriverChips.Children.Add(BuildChip(d));

            _populatingDrivers = true;
            var choices = new List<object>();
            choices.Add(Keys.Count >= DriverView.MaxDrivers ? "4 pilotes maximum" : "+ Ajouter un pilote…");
            foreach (var d in available)
                if (!Keys.Contains(d.DbPath ?? "")) choices.Add(d);
            CmbAddDriver.ItemsSource = choices;
            CmbAddDriver.SelectedIndex = 0;
            CmbAddDriver.IsEnabled = choices.Count > 1 && Keys.Count < DriverView.MaxDrivers;
            // Everyone is already there: nothing to choose (alone, it stays to show that it exists)
            CmbAddDriver.Visibility = CmbAddDriver.IsEnabled || available.Count < 2 ? Visibility.Visible : Visibility.Collapsed;
            FitTopBar();
            _populatingDrivers = false;
        }

        private UIElement BuildChip(DriverView d)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            panel.Children.Add(new Ellipse { Width = 9, Height = 9, Fill = d.Brush, Margin = new Thickness(0, 0, 5, 0),
                                             VerticalAlignment = VerticalAlignment.Center });
            panel.Children.Add(new TextBlock { Text = d.DbPath == null ? d.Name + " (moi)" : d.Name,
                                               FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
            if (_drivers.Count > 1)
            {
                var close = new TextBlock { Text = "  ✕", FontSize = 11, Opacity = 0.6, Cursor = Cursors.Hand,
                                            VerticalAlignment = VerticalAlignment.Center, ToolTip = "Retirer ce pilote" };
                close.MouseLeftButtonDown += (s, e) =>
                {
                    Keys.Remove(d.Key);
                    RebuildDrivers();
                    RefreshForDriverChange();
                    e.Handled = true;
                };
                panel.Children.Add(close);
            }
            return new Border
            {
                Child = panel,
                BorderBrush = d.Brush, BorderThickness = new Thickness(1),
                Background = Ui.Tint(d.Brush, 30),
                CornerRadius = new CornerRadius(11), Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 6, 0),
            };
        }

        private void CmbAddDriver_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_populatingDrivers) return;
            var d = CmbAddDriver.SelectedItem as TeamDriver;
            if (d == null || Keys.Count >= DriverView.MaxDrivers) return;
            Keys.Add(d.DbPath ?? "");
            RebuildDrivers();
            RefreshForDriverChange();
        }

        /// <summary>In an analysis, newly added drivers get their matching session if they have one.</summary>
        private void RefreshForDriverChange()
        {
            if (_state != null && _state.Screen == Screen.Analysis)
            {
                LmuSessionRecord any = null;
                foreach (var s in _state.Sessions.Values) { any = s; break; }
                if (any != null)
                    foreach (var d in _drivers)
                        if (!_state.Sessions.ContainsKey(d.Key))
                        {
                            var m = d.FindMatch(any);
                            if (m != null) _state.Sessions[d.Key] = m;
                        }
            }
            else if (_state != null && _state.Presets != null)
            {
                // Removed drivers lose their laps, added ones get their best lap on the circuit
                _state.Presets.RemoveAll(p => !_drivers.Exists(d => d.Key == p.DriverKey));
                foreach (var d in _drivers)
                    if (!_state.Presets.Exists(p => p.DriverKey == d.Key) && _state.Presets.Count < TelemetryView.MaxSlots)
                        _state.Presets.Add(new TelemetryView.Preset { DriverKey = d.Key });
            }
            Render();
        }

        // ═══ Navigation ═══════════════════════════════════════════════════════

        private void Navigate(NavState state, bool push)
        {
            if (push && _state != null) _back.Push(_state);
            _state = state;
            Render();
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e) { GoBack(); }

        private void GoBack()
        {
            if (_back.Count == 0) return;
            _state = _back.Pop();
            Render();
        }

        /// <summary>Jumps back to the i-th breadcrumb level (0 = root of the stack).</summary>
        private void GoToCrumb(int index)
        {
            var path = new List<NavState>(_back);
            path.Reverse();                       // oldest first
            if (index < 0 || index >= path.Count) return;
            _back.Clear();
            for (int i = 0; i < index; i++) _back.Push(path[i]);
            _state = path[index];
            Render();
        }

        private void OpenTab(Screen screen, string crumb)
        {
            _back.Clear();
            Navigate(new NavState { Screen = screen, Crumb = crumb }, false);
        }

        private void BtnTabCareer_Click(object sender, RoutedEventArgs e)   { OpenTab(Screen.Career, "Carrière"); }
        private void BtnTabHistory_Click(object sender, RoutedEventArgs e)  { OpenTab(Screen.History, "Historique"); }
        private void BtnTabStrategy_Click(object sender, RoutedEventArgs e) { OpenTab(Screen.Strategy, "Stratégie"); }
        private void BtnTabOverlay_Click(object sender, RoutedEventArgs e)  { OpenTab(Screen.Overlay, "Overlay"); }

        private void BtnSettings_Click(object sender, RoutedEventArgs e)
        {
            SetSettingsOpen(SettingsPanel.Visibility != Visibility.Visible);
        }

        private void SetSettingsOpen(bool open)
        {
            SettingsPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            FitTopBar();
        }

        /// <summary>Page title, subtitle, optional category badge and clickable breadcrumb.</summary>
        private void SetHeader(string title, string subtitle, string carClass)
        {
            TxtPageTitle.Text    = title;
            TxtPageSubtitle.Text = subtitle ?? "";
            if (string.IsNullOrEmpty(carClass)) PageBadge.Visibility = Visibility.Collapsed;
            else SetBadge(LmuCategoryStyle.GetShortName(carClass), LmuCategoryStyle.GetBg(carClass));

            BreadcrumbPanel.Children.Clear();
            var path = new List<NavState>(_back);
            path.Reverse();
            BreadcrumbPanel.Visibility = path.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            for (int i = 0; i < path.Count; i++)
            {
                int index = i;
                var link = new TextBlock { Text = path[i].Crumb ?? "…", Style = (Style)FindResource("CrumbLink") };
                link.MouseLeftButtonDown += (s, e) => { GoToCrumb(index); e.Handled = true; };
                BreadcrumbPanel.Children.Add(link);
                BreadcrumbPanel.Children.Add(new TextBlock { Text = "  ›  ", FontSize = 13, Foreground = Ui.Faint });
            }
            BreadcrumbPanel.Children.Add(new TextBlock { Text = _state.Crumb ?? title, FontSize = 13,
                                                         Foreground = Ui.Muted });
        }

        private void SetBadge(string text, string background)
        {
            PageBadge.Visibility = Visibility.Visible;
            PageBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(background));
            TxtPageBadge.Text    = text;
        }

        private void SetTopStatus(string text)
        {
            TxtTopStatus.Text = text ?? "";
            TxtTopStatus.Foreground = TxtTopStatus.Text.StartsWith("⚠") ? Ui.Amber : Ui.Muted;
        }

        private void OpenAnalysis(DriverView driver, LmuSessionRecord session)
        {
            var map = new Dictionary<string, LmuSessionRecord>();
            map[driver.Key] = session;
            foreach (var d in _drivers)
            {
                if (d.Key == driver.Key) continue;
                var m = d.FindMatch(session);
                if (m != null) map[d.Key] = m;
            }
            var when = session.SessionDate != DateTime.MinValue ? session.SessionDate.ToString("dd/MM/yy · HH:mm") : "?";
            Navigate(new NavState
            {
                Screen     = Screen.Analysis,
                Sessions   = map,
                Circuit    = session.TrackDisplayName,
                ClassLabel = LmuCategoryStyle.GetShortName(session.CarClass),
                Title      = Circuits.Name(session.TrackDisplayName),
                Subtitle   = string.Format("{0} du {1}  ·  {2}{3}", session.SessionTypeLong, when, session.Mode.ToLowerInvariant(),
                                           session.IsFullSim ? "" : "  ·  simulation réduite"),
                Crumb      = string.Format("{0} {1}", session.SessionTypeLong,
                                           session.SessionDate != DateTime.MinValue ? session.SessionDate.ToString("dd/MM") : ""),
                BadgeClass = session.CarClass,
            }, true);
        }

        private void OpenCircuit(string circuit, string classLabel, string rawClass, CircuitView.Tab tab, bool push)
        {
            Navigate(new NavState
            {
                Screen = Screen.Circuit, Tab = tab, Circuit = circuit, ClassLabel = classLabel, BadgeClass = rawClass,
                Crumb = Circuits.Name(circuit) + " · " + classLabel,
            }, push);
        }

        // ═══ Rendering ════════════════════════════════════════════════════════

        private void Render()
        {
            if (_state == null) return;
            foreach (var d in _drivers) d.Invalidate();

            ColumnsHost.Children.Clear();
            ColumnsHost.ColumnDefinitions.Clear();
            _career = null;
            HeaderActions.Children.Clear();

            BtnBack.Visibility = _back.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            // The tab the current path started from stays highlighted
            var rootScreen = _back.Count > 0 ? new List<NavState>(_back)[_back.Count - 1].Screen : _state.Screen;
            SetTabActive(BtnTabCareer,   rootScreen == Screen.Career || rootScreen == Screen.Circuit);
            SetTabActive(BtnTabHistory,  rootScreen == Screen.History || rootScreen == Screen.Analysis || rootScreen == Screen.RallySession);
            SetTabActive(BtnTabStrategy, rootScreen == Screen.Strategy);
            SetTabActive(BtnTabOverlay,  rootScreen == Screen.Overlay);

            TxtStatus.Text = "";

            if (Games.IsRally) { RenderRally(); UpdateHelp(); return; }

            switch (_state.Screen)
            {
                case Screen.Career:   RenderCareer();   break;
                case Screen.History:  RenderHistory();  break;
                case Screen.Strategy: RenderStrategy(); break;
                case Screen.Overlay:
                    SetHeader("Overlay", null, null);
                    Fill(new OverlaySettingsView(_drivers));
                    break;
                case Screen.Circuit:  RenderCircuit();  break;
                case Screen.Analysis: RenderAnalysis(); break;
            }
            UpdateHelp();
        }

        private static void SetTabActive(Button b, bool active)
        {
            b.BorderBrush = active
                ? Ui.Accent
                : Brushes.Transparent;
            b.Foreground = active ? Brushes.White : Ui.Muted;
            b.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
        }

        private void Fill(UIElement content)
        {
            ColumnsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnsHost.Children.Add(content);
        }

        // ─── Career ───────────────────────────────────────────────────────────

        private void RenderCareer()
        {
            SetHeader("Carrière", null, null);
            _career = new CareerFaceView(_drivers, _activeClasses);
            _career.CircuitOpened += (circuit, label, raw) => OpenCircuit(circuit, label, raw, CircuitView.Tab.Progress, true);
            Fill(_career);
        }

        // ─── History ──────────────────────────────────────────────────────────

        private void RenderHistory()
        {
            SetHeader("Historique", null, null);
            var view = new HistoryView(_drivers);
            view.SessionOpened += OpenAnalysis;
            Fill(view);
            if (string.IsNullOrEmpty(LmuSessionStore.PlayerName))
                TxtStatus.Text = "Renseignez votre nom de joueur dans les réglages, puis cliquez sur ⟳ Tout mettre à jour";
        }

        // ─── Strategy ─────────────────────────────────────────────────────────

        private void RenderStrategy()
        {
            SetHeader("Stratégie", null, null);
            Fill(new StrategyView(_drivers, _state.Circuit, _state.ClassLabel));
        }

        // ─── Circuit page ─────────────────────────────────────────────────────

        private void RenderCircuit()
        {
            if (_state.BadgeClass == null)
                foreach (var d in _drivers)
                    foreach (var s in d.Sessions)
                        if (s.TrackDisplayName == _state.Circuit && LmuCategoryStyle.GetShortName(s.CarClass) == _state.ClassLabel) { _state.BadgeClass = s.CarClass; break; }
            SetHeader(Circuits.Name(_state.Circuit), null, _state.BadgeClass);
            if (_state.Presets == null)
            {
                _state.Presets = new List<TelemetryView.Preset>();
                foreach (var d in _drivers) _state.Presets.Add(new TelemetryView.Preset { DriverKey = d.Key });
            }
            var state = _state;
            var view = new CircuitView(_drivers, state.Circuit, state.ClassLabel, state.Tab, state.Presets, state.ZoomFrom, state.ZoomTo);
            state.ZoomFrom = state.ZoomTo = double.NaN;   // only on arrival
            view.TabChanged += tab => { state.Tab = tab; UpdateHelp(); };
            view.SessionOpened += OpenAnalysis;
            view.TelemetryRequested += (presets, from, to) => Navigate(new NavState
            {
                Screen = Screen.Circuit, Tab = CircuitView.Tab.Telemetry, Circuit = state.Circuit, ClassLabel = state.ClassLabel,
                BadgeClass = state.BadgeClass, Presets = presets, ZoomFrom = from, ZoomTo = to, Crumb = "Télémétrie",
            }, true);
            Fill(view);
        }

        // ─── Session ──────────────────────────────────────────────────────────

        private void RenderAnalysis()
        {
            SetHeader(_state.Title, _state.Subtitle, _state.BadgeClass);
            var tele = Ui.Button("Télémétrie →", "Les meilleurs tours de la session superposés");
            tele.Click += (s, e) => OpenTelemetryFromAnalysis(null, 0);
            HeaderActions.Children.Add(tele);
            var view = new SessionView(_drivers, _state.Sessions, _state.Circuit, _state.ClassLabel);
            view.LapOpened += (d, lap) => OpenTelemetryFromAnalysis(d.Key, lap);
            view.PageChanged += UpdateHelp;
            Fill(view);
        }

        /// <summary>From a session: each driver's best lap of that session, or the given lap for one driver.</summary>
        private void OpenTelemetryFromAnalysis(string driverKey, int lapNum)
        {
            var presets = new List<TelemetryView.Preset>();
            foreach (var d in _drivers)
            {
                LmuSessionRecord s;
                if (!_state.Sessions.TryGetValue(d.Key, out s)) { presets.Add(new TelemetryView.Preset { DriverKey = d.Key }); continue; }
                var p = new TelemetryView.Preset { DriverKey = d.Key, SessionFileId = s.FileId, LapNum = d.Key == driverKey ? lapNum : 0 };
                if (d.Key == driverKey) presets.Insert(0, p);   // the double-clicked lap is the reference
                else presets.Add(p);
            }
            Navigate(new NavState
            {
                Screen = Screen.Circuit, Tab = CircuitView.Tab.Telemetry, Circuit = _state.Circuit, ClassLabel = _state.ClassLabel,
                BadgeClass = _state.BadgeClass, Presets = presets, Crumb = "Télémétrie",
            }, true);
        }

        private void OnTelemetryStatus()
        {
            Dispatcher.BeginInvoke(new Action(() => SetTopStatus(TelemetryService.Status)));
        }

        // ═══ Aide ═════════════════════════════════════════════════════════════

        private void BtnHelp_Click(object sender, RoutedEventArgs e)
        {
            _helpOpen = !_helpOpen;
            UpdateHelp();
        }

        private void UpdateHelp()
        {
            Ui.SetOn(BtnHelp, _helpOpen);
            HelpPanel.Visibility = _helpOpen ? Visibility.Visible : Visibility.Collapsed;
            TxtHelp.Text = HelpText();
        }

        private string HelpText()
        {
            if (Games.IsRally)
                switch (_state.Screen)
                {
                    case Screen.History:
                        return "Une ligne par session : une spéciale chargée, avec son meilleur temps et le nombre de passages terminés. Double-clic : son résumé, secteur par secteur.\n" +
                               "Le jeu garde ses 10 dernières sessions : TeamPace les enregistre à chaque arrivée, et au démarrage de SimHub.";
                    case Screen.RallySession:
                        return "Le meilleur passage de la session. Les pilotes qui n'y étaient pas sont là avec leur record sur la même spéciale et dans la même catégorie : le plus rapide en vert (★), l'écart des autres en rouge.\n" +
                               "Passages : tous ceux qui ont été terminés, le meilleur temps de chaque secteur en violet.";
                    default:
                        return "Records : une ligne par spéciale et catégorie, pénalités comprises ; le plus rapide en vert (★), l'écart des autres en rouge. Double-clic : la session du record.\n" +
                               "Une spéciale maison se compare entre pilotes quand son nom finit par une version officielle (V1, V2…) ; chaque version a ses records. En essai, chacun ne voit que ses temps.";
                }
            switch (_state.Screen)
            {
                case Screen.Career:
                    return "Records : une ligne par circuit et catégorie, avec le record de chaque pilote ; le plus rapide en vert (★), l'écart des autres en rouge. Les étiquettes de catégorie filtrent le tableau. Double-clic : la page du circuit (progression, télémétrie, plan de travail).\n" +
                           "Bilan et activité : les chiffres clés de chaque pilote, puis ses heures de roulage semaine après semaine. Un clic sur une ligne des records fait aussi ressortir ce circuit dans l'activité.";
                case Screen.History:
                    return "Une ligne par session, groupées par jour. Une session courue par plusieurs pilotes n'occupe qu'une ligne, avec le résultat de chacun. Équipage : la voiture était partagée.\n" +
                           "Double-clic : l'analyse de la session. Les filtres sont à gauche ; les sessions sans tour chronométré sont masquées.";
                case Screen.Strategy:
                    return "À gauche, le plan de l'équipe à ouvrir ou à enregistrer, puis quoi régler. Course : le circuit, la durée, les règles et les pilotes. Déroulé : glissez un arrêt (carré jaune) pour le déplacer, un pilote sur un relais pour qu'il le prenne ; l'arrêt choisi se règle juste dessous.\n" +
                           "Données mesurées : une valeur saisie passe en jaune ; effacez-la pour revenir à la mesure. Analyse de course : une course réelle face au plan, puis toutes les voitures.";
                case Screen.Overlay:
                    return "À gauche, choisissez quoi régler : le bandeau, le pitwall, le cœur ou les boutons du volant. À droite, l'interrupteur, l'aperçu et les réglages ; les « ? » donnent le détail au survol.\n" +
                           "Pour le bandeau, choisissez une page au-dessus de l'aperçu : ses réglages s'affichent dessous. Le jeu doit être en fenêtré ou en plein écran fenêtré.";
                case Screen.Analysis:
                    if (SessionView.CurrentPage == "race")
                        return "Prévu / réel : le plan de l'équipe pour ce circuit face à la course ; un arrêt réel est aussi large que le temps qu'il a coûté. Les arrêts des autres voitures sont repérés au temps perdu (40 s ou plus) : LMU n'écrit ni leur énergie ni leurs pneus.\n" +
                               "Toutes les voitures : clic sur une ligne pour en faire la référence de « Où le temps est parti » ; les cases choisissent les voitures de la courbe d'écarts (plus bas = plus loin du premier) ; survol ou clic sur un nom à droite : sa courbe en évidence.";
                    return "Résumé : les chiffres de chaque pilote ; le meilleur en vert (★), l'écart des autres en rouge. Tour par tour : son meilleur tour en vert, ses meilleurs secteurs en violet" + (_drivers.Count > 1 ? ", et en course l'écart au plus rapide sur le même tour" : "") + ".\n" +
                           "Les tours cochés comptent dans les moyennes ; décochez-en pour les écarter. Double-clic sur un tour : sa télémétrie. Au survol d'un repère (Stand, Invalidé…) : le détail.";
                default:
                    if (_state.Tab == CircuitView.Tab.Progress)
                        return "Une ligne par session, la plus récente en haut : le record de chaque pilote en vert (★), et à quelle distance de son record il était les autres fois. Clic : la session ressort sur la courbe ; double-clic : son analyse.\n" +
                               "Courbe : plus bas = plus rapide, ★ = record, anneau doré = session commune.";
                    if (_state.Tab == CircuitView.Tab.Telemetry)
                        return "Jusqu'à 4 tours superposés ; un clic sur un nom ouvre le choix du pilote, de la session et du tour. Le premier sert de référence pour l'écart (une courbe qui monte = du temps perdu). Les valeurs sous la souris s'affichent au-dessus des courbes.\n" +
                               "Courbes : molette pour zoomer, glisser pour se déplacer, double-clic pour revoir le tour. Carte : clic sur un virage pour zoomer, ⤢ pour l'agrandir. Anneau rouge : début de freinage, anneau vert : remise des gaz.";
                    return "Le tour idéal met bout à bout le meilleur passage de l'équipe dans chaque virage ; il est le même pour tous. Le passage habituel du pilote choisi (40 tours récents et 10 plus rapides) y est comparé virage par virage.\n" +
                           "Chaque virage est découpé en freinage, corde et sortie : la phase qui coûte le plus est expliquée par les mesures qui diffèrent. Un virage irrégulier devient une priorité de régularité.";
            }
        }

        // ═══ Notifications ════════════════════════════════════════════════════

        private void OnNotificationsChanged()
        {
            Dispatcher.BeginInvoke(new Action(RefreshBell));
        }

        private void OnNotificationsArrived(List<TeamNotification> items)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                ShowToasts(items);
                var ids = new HashSet<int>();
                foreach (var x in items) ids.Add(x.Id);
                Task.Run(() => NotificationService.MarkToasted(ids));
                RefreshBell();
            }));
        }

        /// <summary>News that arrived while the plugin page was closed pop up once on opening.</summary>
        private void ShowPendingToasts()
        {
            var pending = NotificationService.All().FindAll(x => !x.Read && !x.Toasted);
            if (pending.Count == 0) return;
            ShowToasts(pending);
            var ids = new HashSet<int>();
            foreach (var x in pending) ids.Add(x.Id);
            Task.Run(() => NotificationService.MarkToasted(ids));
        }

        private void RefreshBell()
        {
            int n = NotificationService.UnreadCount();
            BellBadge.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            TxtBellCount.Text = n > 99 ? "99+" : n.ToString();
            BtnBell.ToolTip = n > 0 ? Fmt.Count(n, "nouveauté") + " de l'équipe" : "Nouveautés de l'équipe";
        }

        private void BtnBell_Click(object sender, RoutedEventArgs e)
        {
            BuildBellList();
            BellPopup.IsOpen = true;
        }

        private void BellPopup_Closed(object sender, EventArgs e)
        {
            Task.Run(() => NotificationService.MarkAllRead());
        }

        private void LnkReadAll_Click(object sender, MouseButtonEventArgs e)
        {
            NotificationService.MarkAllRead();
            BuildBellList();
        }

        private void BuildBellList()
        {
            BellList.Children.Clear();
            var all = NotificationService.All();
            int unread = all.FindAll(x => !x.Read).Count;
            TxtBellTitle.Text = unread > 0 ? "Nouveautés  ·  " + unread + (unread > 1 ? " non lues" : " non lue") : "Nouveautés";
            if (all.Count == 0)
            {
                BellList.Children.Add(new TextBlock { Text = "Rien de neuf pour l'instant.", Margin = new Thickness(14, 4, 14, 14), Foreground = Ui.Muted, FontSize = 13 });
                return;
            }
            foreach (var n in all) BellList.Children.Add(NotificationRow(n, true));
        }

        private static string Icon(string kind)
        {
            switch (kind)
            {
                case "record":    return "★";
                case "retaken":   return "★";
                case "improved":  return "↗";
                case "win":       return "1";
                case "podium":    return "3";
                case "common":    return "⇄";
                default:          return "∿";
            }
        }

        private static Color IconColor(string kind)
        {
            switch (kind)
            {
                case "record":   return Ui.Alert.Color;
                case "retaken":  return Ui.Info.Color;
                case "win":
                case "podium":   return Ui.Green.Color;
                case "common":   return Ui.Amber.Color;
                default:         return Ui.Purple.Color;
            }
        }

        private UIElement NotificationRow(TeamNotification n, bool inList)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
            var icon = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Ui.Frozen(IconColor(n.Kind)), VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock { Text = Icon(n.Kind), FontWeight = FontWeights.Bold, FontSize = 13, Foreground = Ui.Ink,
                                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
            g.Children.Add(icon);
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = n.Title, FontSize = 13, Foreground = Ui.Text, TextWrapping = TextWrapping.Wrap });
            text.Children.Add(new TextBlock
            {
                Text = (n.Detail ?? "") + "  ·  " + Ago(n.CreatedUtc), FontSize = 12, Foreground = Ui.Faint, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0),
            });
            Grid.SetColumn(text, 1);
            g.Children.Add(text);
            var close = new TextBlock { Text = "✕", FontSize = 12, Foreground = Ui.Faint, Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Right,
                                        ToolTip = inList ? "Supprimer" : "Fermer" };
            Grid.SetColumn(close, 2);
            g.Children.Add(close);

            var row = new Border
            {
                Child = g, Padding = new Thickness(14, 9, 12, 9), Cursor = Cursors.Hand,
                Background = inList && !n.Read ? Ui.AccentSoft : Brushes.Transparent,
                BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1),
            };
            close.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                if (inList) { NotificationService.Delete(n.Id); BuildBellList(); }
                else ToastHost.Children.Remove(ToastFor(row));
            };
            row.MouseLeftButtonDown += (s, e) =>
            {
                if (e.Handled) return;
                BellPopup.IsOpen = false;
                OpenNotification(n);
            };
            return row;
        }

        private static FrameworkElement ToastFor(FrameworkElement row)
        {
            FrameworkElement e = row;
            while (e.Parent is FrameworkElement && !(e.Parent is StackPanel && ((StackPanel)e.Parent).Name == "ToastHost")) e = (FrameworkElement)e.Parent;
            return e;
        }

        /// <summary>A notification opens what it is about: the session, or the circuit.</summary>
        private void OpenNotification(TeamNotification n)
        {
            var game = n.Game == Games.Rally ? Games.Rally : Games.Lmu;
            if (game != Games.Current) { Games.Choose(game); ShowGame(); }
            if (Games.IsRally)
            {
                var who = n.DriverKey ?? "";
                if (!Keys.Contains(who) && Keys.Count < DriverView.MaxDrivers) { Keys.Add(who); RebuildDrivers(); }
                var driver = _rally.Find(x => x.View.Key == who);
                var session = driver != null ? driver.Sessions.Find(x => x.Id == n.SessionFileId) : null;
                if (session != null) OpenRally(driver, session, n.ClassLabel);
                return;
            }
            if (!string.IsNullOrEmpty(n.SessionFileId))
            {
                var key = n.DriverKey ?? "";
                if (!SelectedKeys.Contains(key) && SelectedKeys.Count < DriverView.MaxDrivers) { SelectedKeys.Add(key); RebuildDrivers(); }
                var d = _drivers.Find(x => x.Key == key);
                var s = d != null ? d.Sessions.Find(x => x.FileId == n.SessionFileId) : null;
                if (s != null) { OpenAnalysis(d, s); return; }
            }
            if (!string.IsNullOrEmpty(n.Circuit))
                OpenCircuit(n.Circuit, n.ClassLabel, null, CircuitView.Tab.Progress, true);
        }

        /// <summary>Pops the news up at the top right: three at most, the last one sums up the rest.</summary>
        private void ShowToasts(List<TeamNotification> items)
        {
            if (items.Count == 0) return;
            int shown = 0;
            foreach (var n in items)
            {
                if (ToastHost.Children.Count >= 3 || shown == 2 && items.Count > 3) break;
                AddToast(NotificationRow(n, false), IconColor(n.Kind));
                shown++;
            }
            int rest = items.Count - shown;
            if (rest > 0)
            {
                var more = new TextBlock { Text = "+ " + Fmt.Count(rest, "autre nouveauté") + " · ouvrir la liste", FontSize = 13, Foreground = Ui.Link,
                                           Margin = new Thickness(14, 10, 14, 10), Cursor = Cursors.Hand };
                more.MouseLeftButtonDown += (s, e) => { ToastHost.Children.Clear(); BuildBellList(); BellPopup.IsOpen = true; };
                AddToast(more, Ui.Info.Color);
            }
        }

        private void AddToast(UIElement content, Color accent)
        {
            var toast = new Border
            {
                Child = content, Background = Ui.Popup,
                BorderBrush = Ui.Frozen(accent), BorderThickness = new Thickness(4, 1, 1, 1), CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0, 0, 0, 8),
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Opacity = 0.5 },
            };
            ToastHost.Children.Add(toast);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(12) };
            timer.Tick += (s, e) => { timer.Stop(); ToastHost.Children.Remove(toast); };
            timer.Start();
        }

        private static string Ago(DateTime utc)
        {
            var d = DateTime.UtcNow - utc;
            if (d.TotalMinutes < 1) return "à l'instant";
            if (d.TotalHours < 1) return string.Format("il y a {0} min", (int)d.TotalMinutes);
            if (d.TotalDays < 1) return string.Format("il y a {0} h", (int)d.TotalHours);
            return utc.ToLocalTime().ToString("dd/MM HH:mm");
        }

        // ═══ Mise à jour ══════════════════════════════════════════════════════

        private bool _manualCheck;

        private void OnUpdateChanged()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                RefreshUpdateBanner();
                if (!_manualCheck) return;
                _manualCheck = false;
                if (PluginUpdater.LastError != null)
                    TxtStatus.Text = "Vérification impossible : " + PluginUpdater.LastError;
                else if (PluginUpdater.Available == null)
                    TxtStatus.Text = "Vous avez la dernière version (" + PluginUpdater.Format(PluginUpdater.CurrentVersion) + ")";
            }));
        }

        private void RefreshUpdateBanner()
        {
            if (PluginUpdater.PendingRestartVersion != null)
            {
                UpdateBanner.Visibility = Visibility.Visible;
                UpdateButtons.Visibility = Visibility.Collapsed;
                TxtUpdateTitle.Text = "Mise à jour " + PluginUpdater.Format(PluginUpdater.PendingRestartVersion) + " installée";
                TxtUpdateNotes.Text = "Redémarrez SimHub pour l'activer.";
                return;
            }
            var info = PluginUpdater.Available;
            if (info == null || PluginUpdater.Dismissed)
            {
                UpdateBanner.Visibility = Visibility.Collapsed;
                return;
            }
            UpdateBanner.Visibility  = Visibility.Visible;
            UpdateButtons.Visibility = Visibility.Visible;
            BtnUpdateInstall.IsEnabled = true;
            TxtUpdateTitle.Text = string.Format("Mise à jour {0} disponible  (installée : {1})",
                PluginUpdater.Format(info.Version), PluginUpdater.Format(PluginUpdater.CurrentVersion));
            TxtUpdateNotes.Text = string.IsNullOrEmpty(info.Notes) ? "" : info.Notes.Replace("\r", "");
        }

        private void BtnUpdateInstall_Click(object sender, RoutedEventArgs e)
        {
            BtnUpdateInstall.IsEnabled = false;
            TxtUpdateTitle.Text = "Téléchargement et vérification…";
            PluginUpdater.InstallInBackground(error => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (error == null) { RefreshUpdateBanner(); return; }
                BtnUpdateInstall.IsEnabled = true;
                TxtUpdateTitle.Text = "Échec de la mise à jour";
                TxtUpdateNotes.Text = error;
            })));
        }

        private void BtnUpdateNotes_Click(object sender, RoutedEventArgs e)
        {
            var info = PluginUpdater.Available;
            if (info != null && !string.IsNullOrEmpty(info.HtmlUrl))
                try { System.Diagnostics.Process.Start(info.HtmlUrl); } catch { }
        }

        private void BtnUpdateLater_Click(object sender, RoutedEventArgs e)
        {
            PluginUpdater.Dismissed = true;
            RefreshUpdateBanner();
        }

        private void LnkCheckUpdate_Click(object sender, MouseButtonEventArgs e)
        {
            if (!PluginUpdater.IsConfigured)
            {
                TxtStatus.Text = "Mises à jour automatiques non configurées dans cette version";
                return;
            }
            _manualCheck = true;
            PluginUpdater.Dismissed = false;
            TxtStatus.Text = "Recherche de mise à jour…";
            PluginUpdater.CheckInBackground();
        }

        // ═══ LMU config ═══════════════════════════════════════════════════════

        private void TxtLmuPlayer_TextChanged(object sender, TextChangedEventArgs e) { _lmuSettingsDirty = true; }
        private void TxtLmuPath_TextChanged(object sender, TextChangedEventArgs e)   { _lmuSettingsDirty = true; }

        /// <summary>
        /// The one refresh button: new LMU results, telemetry extraction, then team sharing
        /// (own data out, teammates' data in) and the teammates' news.
        /// </summary>
        private void BtnUpdateAll_Click(object sender, RoutedEventArgs e) { UpdateAll(); }

        private void UpdateAll()
        {
            if (_lmuSettingsDirty)
            {
                LmuSessionStore.SaveSettings(TxtLmuPlayer.Text.Trim(), TxtLmuPath.Text.Trim());
                _lmuSettingsDirty = false;
            }
            if (string.IsNullOrWhiteSpace(LmuSessionStore.PlayerName))
            {
                SetSettingsOpen(true);
                SetTopStatus(Games.IsRally ? "Renseignez d'abord votre nom" : "Renseignez d'abord votre nom de joueur LMU");
                return;
            }

            BtnUpdateAll.IsEnabled = false;
            if (Games.IsRally)
            {
                SetTopStatus("Lecture des temps…");
                Task.Run(() =>
                {
                    var error = RallySync.Refresh();
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        BtnUpdateAll.IsEnabled = true;
                        TxtTeamFolder.Text = LmuSessionStore.TeamFolder;
                        SetTopStatus(error != null ? "⚠ " + error : LmuTeamSync.Problem != null ? "⚠ " + LmuTeamSync.Problem
                            : "À jour : " + Fmt.Count(RallyStore.Sessions(null).Count, "session") + (LmuTeamSync.IsConfigured ? "  ·  équipe synchronisée" : ""));
                        ReloadData();
                    }));
                });
                return;
            }
            Action<string> report = text => Dispatcher.BeginInvoke(new Action(() => SetTopStatus(text)));
            Task.Run(() =>
            {
                string teamText = null;
                TelemetryService.Result tele = null;
                try
                {
                    report("Import des résultats LMU…");
                    _plugin.RunLmuImport();

                    tele = TelemetryService.Extract();

                    if (LmuTeamSync.IsConfigured)
                    {
                        report("Synchronisation avec l'équipe…");
                        var error   = LmuTeamSync.Export();
                        int updated = LmuTeamSync.PullTeammates();
                        int traces  = TelemetryService.SyncTeam();
                        int mates   = LmuTeamSync.GetDrivers().Count - 1;
                        teamText = error != null
                            ? "Échec de l'envoi : " + error
                            : string.Format("Envoyé à {0:HH:mm}  ·  {1}{2}{3}", DateTime.Now, Fmt.Count(mates, "coéquipier"),
                                updated > 0 ? string.Format(", {0} mis à jour", updated) : "",
                                traces > 0 ? string.Format(", {0} relais de télémétrie reçus", traces) : "");
                    }
                    else if (LmuTeamSync.Problem != null) teamText = "⚠ " + LmuTeamSync.Problem;
                    TelemetryService.Invalidate();
                    NotificationService.Check();
                }
                catch (Exception ex)
                {
                    teamText = "Erreur : " + ex.Message;
                    SimHub.Logging.Current.Warn("[TeamPace] Update all: " + ex);
                }

                Dispatcher.Invoke(() =>
                {
                    TxtLmuStatus.Text = Fmt.Count(LmuSessionStore.GetSessionCount(), "session");
                    if (teamText != null) TxtTeamStatus.Text = teamText;
                    var parts = new List<string> { TxtLmuStatus.Text };
                    if (tele != null)
                        parts.Add(tele.Error != null ? "télémétrie : " + tele.Error
                                : tele.Laps > 0 ? Fmt.Count(tele.Laps, "tour") + " de télémétrie en plus"
                                : "télémétrie à jour");
                    if (LmuTeamSync.IsConfigured) parts.Add("équipe synchronisée");
                    else if (LmuTeamSync.Problem != null) parts.Add("⚠ équipe non synchronisée : dossier introuvable");
                    TxtTeamFolder.Text = LmuSessionStore.TeamFolder;
                    SetTopStatus("À jour : " + string.Join("  ·  ", parts));
                    BtnUpdateAll.IsEnabled = true;
                    ReloadData();
                });
            });
        }

        // ═══ Équipe (synchro dossier partagé) ═════════════════════════════════

        /// <summary>Says so when the team folder cannot be reached instead of silently not sharing.</summary>
        private void CheckTeamFolder()
        {
            bool ok = LmuTeamSync.IsConfigured;   // also follows a drive letter change
            TxtTeamFolder.Text = LmuSessionStore.TeamFolder;
            if (ok || LmuTeamSync.Problem == null) return;
            TxtTeamStatus.Text = "⚠ " + LmuTeamSync.Problem;
            TxtTeamStatus.Foreground = Ui.Amber;
            SetTopStatus("⚠ " + LmuTeamSync.Problem);
        }

        private void BtnTeamBrowse_Click(object sender, RoutedEventArgs e)
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description  = "Dossier Google Drive partagé avec l'équipe";
                dlg.SelectedPath = LmuSessionStore.TeamFolder;
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                LmuSessionStore.SaveTeamFolder(dlg.SelectedPath);
                TxtTeamFolder.Text = dlg.SelectedPath;
            }
            // The other game shares through the same folder
            if (Games.IsRally) LmuTeamSync.ExportAsync(); else Task.Run(() => RallySync.Refresh());
            UpdateAll();
        }
    }
}
