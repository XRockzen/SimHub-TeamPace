using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// The "Stratégie" tab, laid out as the Overlay one: on the left the team's plan and a menu,
    /// on the right one panel. Course: the race, its rules and drivers. Déroulé: the stints on a
    /// timeline (drag a stop to move it, drop a driver on a stint), the stop picked, then all of
    /// them. Données mesurées: what the plan is computed from, each value replaceable by hand.
    /// Analyse de course: a race that was run, against the plan and the other cars.
    /// </summary>
    internal class StrategyView : UserControl
    {
        private static StrategyPlan _plan;   // the plan being edited, kept while browsing
        private static string _tab = "plan"; // setup, plan, data, race
        private static string _raceId;       // race shown in the analysis
        private static int _selectedStop = -1;   // -10 and -11: stops 0 and 1, around the qualifying
        private static StrategyPlan _savedPlan;  // the plan _savedState is about
        private static string _savedState;       // its content when it was opened or saved
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly Brush StopBrush = Ui.Frozen(Color.FromRgb(0xFF, 0xC8, 0x57));

        private readonly List<DriverView> _drivers;
        private StrategyEngine.Measures _measures;
        private StrategyEngine.Simulation _sim;
        private List<StrategyPlan> _plans = new List<StrategyPlan>();
        private readonly StackPanel _menu = new StackPanel(), _body = new StackPanel();
        private readonly ColumnDefinition _width = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
        private readonly ScrollViewer _scroll;
        private readonly ComboBox _planBox = new ComboBox { Height = 28, FontSize = 13, MaxDropDownHeight = 420 };
        private readonly TextBlock _planState = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 8, 2, 0) };
        private readonly TextBlock _setupState = Ui.T("", 12, Ui.Muted), _stopsState = Ui.T("", 12, Ui.Muted), _dataState = Ui.T("", 12, Ui.Amber);
        private string _saveError;
        private bool _building;

        public StrategyView(List<DriverView> drivers, string circuit, string classLabel)
        {
            _drivers = drivers;
            if (_plan == null) _plan = StrategyPlan.Default();
            _plan.Normalize();
            if (circuit != null && (circuit != _plan.Circuit || classLabel != _plan.ClassLabel))
            {
                // Another circuit: the team's latest plan for it, else a fresh one
                var saved = StrategyEngine.SavedPlans().Where(p => p.Circuit == circuit && p.ClassLabel == classLabel).OrderByDescending(p => p.UpdatedUtc).FirstOrDefault();
                if (saved != null) { _plan = saved; _plan.Normalize(); }
                else { _plan = StrategyPlan.Default(); _plan.Circuit = circuit; _plan.ClassLabel = classLabel; }
            }
            if (_plan.Circuit == null) PickDefaultCircuit();
            if (_plan.Drivers.Count == 0) foreach (var d in drivers) _plan.Drivers.Add(d.Name);

            var bounded = new Grid();
            bounded.ColumnDefinitions.Add(_width);
            bounded.Children.Add(_body);
            _scroll = new ScrollViewer { Content = bounded, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 8, 0) };
            Content = Ui.SideMenu(_menu, _scroll);

            BuildMenu();
            RefreshPlans();
            Remeasure();
        }

        private void PickDefaultCircuit()
        {
            LmuSessionRecord last = null;
            foreach (var d in _drivers) foreach (var s in d.Sessions) if (last == null || s.SessionDate > last.SessionDate) last = s;
            if (last != null) { _plan.Circuit = last.TrackDisplayName; _plan.ClassLabel = LmuCategoryStyle.GetShortName(last.CarClass); }
        }

        private void Remeasure()
        {
            _measures = _plan.Circuit == null ? null : StrategyEngine.Measure(_drivers, _plan.Circuit, _plan.ClassLabel, _plan.TankL);
            Rebuild();
        }

        private void Later(Action a) { Dispatcher.BeginInvoke(a); }

        /// <summary>The plan computed again, the menu and the open panel refreshed.</summary>
        private void Rebuild()
        {
            _building = true;
            _sim = null;
            if (_measures != null)
            {
                StrategyEngine.ApplyOverrides(_measures, _plan);
                _sim = StrategyEngine.Simulate(_plan, _measures, false);
            }
            RefreshMenu();
            _width.MaxWidth = _tab == "setup" || _tab == "data" ? 860 : double.PositiveInfinity;
            _body.Children.Clear();
            if (_tab == "setup") Setup();
            else if (_measures == null)
            {
                _body.Children.Add(Ui.PanelTitle("Stratégie", "Choisissez d'abord un circuit dans « Course ».", null));
            }
            else if (_tab == "race") Race();
            else if (_tab == "data") Data();
            else Stints();
            _building = false;
        }

        // ─── Menu: the team's plan, then the panels ───────────────────────────

        private void BuildMenu()
        {
            // Made once: a click on a button must not be lost because leaving a box refreshes the view
            var plan = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
            _planBox.ToolTip = "Plans de l'équipe, enregistrés dans le dossier d'équipe";
            _planBox.SelectionChanged += (s, e) =>
            {
                var item = _planBox.SelectedItem as ComboBoxItem;
                if (_building || item == null || item.Tag == null) return;
                var p = (StrategyPlan)item.Tag;
                p.Normalize();
                Later(() => Use(p));
            };
            plan.Children.Add(_planBox);
            var buttons = new UniformGrid { Rows = 1, Margin = new Thickness(0, 8, 0, 0) };
            var save = Ui.SmallButton("Enregistrer", "Enregistre le plan dans le dossier d'équipe : chaque coéquipier le retrouve dans la liste");
            save.Margin = new Thickness(0, 0, 4, 0);
            save.HorizontalAlignment = HorizontalAlignment.Stretch;
            Ui.SetOn(save, true);
            save.Click += (s, e) => { Keyboard.ClearFocus(); SavePlan(); };
            var fresh = Ui.SmallButton("Nouveau", "Commence un plan vide pour ce circuit");
            fresh.Margin = new Thickness(4, 0, 0, 0);
            fresh.HorizontalAlignment = HorizontalAlignment.Stretch;
            fresh.Click += (s, e) =>
            {
                var p = StrategyPlan.Default();
                p.Circuit = _plan.Circuit; p.ClassLabel = _plan.ClassLabel;
                foreach (var d in _drivers) p.Drivers.Add(d.Name);
                p.Normalize();
                Use(p);
            };
            buttons.Children.Add(save);
            buttons.Children.Add(fresh);
            plan.Children.Add(buttons);
            plan.Children.Add(_planState);
            _menu.Children.Add(plan);

            Item("Course", "setup", _setupState);
            Item("Déroulé", "plan", _stopsState);
            Item("Données mesurées", "data", _dataState);
            _menu.Children.Add(Ui.MenuLine());
            Item("Analyse de course", "race", null);
        }

        private void Item(string title, string tab, TextBlock state)
        {
            var b = Ui.MenuItem(title, "StrategyMenu", state);
            b.IsChecked = tab == _tab;
            b.Checked += (s, e) => { _tab = tab; _scroll.ScrollToTop(); Rebuild(); };
            _menu.Children.Add(b);
        }

        private void RefreshMenu()
        {
            _setupState.Text = string.Format(_plan.DurationMin % 60 == 0 ? "{0} h" : "{0}h{1:00}", _plan.DurationMin / 60, _plan.DurationMin % 60);
            bool ok = _sim != null && _sim.Stints.Count > 0;
            _stopsState.Text = !ok ? "" : _sim.Stops.Count + (_sim.Stops.Count > 1 ? " arrêts" : " arrêt");
            _stopsState.Foreground = _sim != null && _sim.Warnings.Count > 0 ? Ui.Amber : Ui.Muted;
            int n = _plan.Overrides.Count;
            _dataState.Text = n == 0 ? "" : n + (n > 1 ? " modifiées" : " modifiée");

            if (_savedPlan != _plan) { _savedPlan = _plan; _savedState = State(); }
            bool saved = Saved, changed = _savedState != State();
            _planState.Foreground = _saveError != null || changed ? Ui.Amber : Ui.Muted;
            _planState.Text = _saveError != null ? _saveError
                : !saved ? "Pas encore enregistré"
                : changed ? "Modifications non enregistrées" + (!string.IsNullOrEmpty(_plan.Author) && _plan.Author != LmuSessionStore.PlayerName ? ". Enregistrer remplace la version de l'équipe (" + _plan.Author + ")." : "")
                : string.Format("Enregistré par {0} le {1:dd/MM à HH:mm}", string.IsNullOrEmpty(_plan.Author) ? "?" : _plan.Author, _plan.UpdatedUtc.ToLocalTime());
        }

        private static string State() { return Newtonsoft.Json.JsonConvert.SerializeObject(_plan); }

        private bool Saved { get { return !string.IsNullOrEmpty(_plan.Id) && _plans.Exists(p => p.Id == _plan.Id); } }

        /// <summary>The list of plans read again, the one being edited selected.</summary>
        private void RefreshPlans()
        {
            bool was = _building;
            _building = true;
            _plans = StrategyEngine.SavedPlans();
            _planBox.Items.Clear();
            if (!Saved) _planBox.Items.Add(new ComboBoxItem { Content = string.IsNullOrEmpty(_plan.Id) ? "Nouveau plan" : _plan.Id });
            foreach (var p in _plans)
            {
                var item = new ComboBoxItem { Tag = p, Content = p.Id };
                var circuit = p.Circuit;
                TrackPreview.Attach(item, () => circuit, p.ClassLabel);
                _planBox.Items.Add(item);
            }
            _planBox.SelectedItem = _planBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => i.Tag != null && ((StrategyPlan)i.Tag).Id == _plan.Id) ?? _planBox.Items[0];
            _building = was;
        }

        private void Use(StrategyPlan plan)
        {
            _plan = plan;
            _selectedStop = -1;
            _saveError = null;
            RefreshPlans();
            Remeasure();
        }

        private void SavePlan()
        {
            if (string.IsNullOrWhiteSpace(_plan.Id)) _plan.Id = string.Format("{0} · {1} h", _plan.Circuit, _plan.DurationMin / 60.0);
            _saveError = StrategyEngine.Save(_plan) ? null : "Enregistré sur ce PC seulement : dossier d'équipe introuvable";
            _savedPlan = null;
            RefreshPlans();
            Rebuild();
        }

        // ═══ Course ═══════════════════════════════════════════════════════════

        private void Setup()
        {
            _body.Children.Add(Ui.PanelTitle("Course", "La course à préparer. Les relais et les arrêts en sont calculés dans « Déroulé ».", null));

            var c = Ui.Section(_body, "Plan", null);
            var name = Box(_plan.Id ?? "", double.NaN);
            OnEdit(name, v => { _plan.Id = v.Trim(); return true; }, () => { RefreshPlans(); Rebuild(); });
            Button del = null;
            if (Saved)
            {
                del = Ui.SmallButton("Supprimer", "Supprime ce plan pour toute l'équipe");
                del.Margin = new Thickness(12, 0, 0, 0);
                bool sure = false;
                del.Click += (s, e) =>
                {
                    if (!sure) { sure = true; del.Content = "Supprimer pour toute l'équipe ?"; del.Foreground = Ui.Red; return; }
                    StrategyEngine.Delete(_plan.Id);
                    _plan.Id = null;
                    RefreshPlans();
                    Later(Rebuild);
                };
                del.LostKeyboardFocus += (s, e) => { sure = false; del.Content = "Supprimer"; del.ClearValue(ForegroundProperty); };
            }
            Ui.Row(c, "Nom", "Sous un autre nom, Enregistrer crée un nouveau plan et garde l'ancien.", name, del);

            c = Ui.Section(_body, "Course", null);
            var circuits = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in _drivers)
                foreach (var s in d.Sessions) circuits.Add(s.TrackDisplayName + "|" + LmuCategoryStyle.GetShortName(s.CarClass));
            var cb = new ComboBox { Height = 28, FontSize = 13, MaxDropDownHeight = 420, VerticalAlignment = VerticalAlignment.Center };
            Circuits.Fill(cb, circuits, null);
            Circuits.Choose(cb, _plan.Circuit + "|" + _plan.ClassLabel);
            cb.SelectionChanged += (s, e) =>
            {
                if (_building || cb.SelectedItem == null) return;
                var parts = Circuits.Chosen(cb).Split('|');
                _plan.Circuit = parts[0]; _plan.ClassLabel = parts[1];
                _plan.Overrides.Clear();
                Later(Remeasure);
            };
            Ui.Row(c, "Circuit et catégorie", null, cb, null);
            Field(c, "Durée", null, string.Format("{0}:{1:00}", _plan.DurationMin / 60, _plan.DurationMin % 60), "h:mm", v =>
            {
                var p = v.Split(':');
                int h, m = 0;
                if (!int.TryParse(p[0], out h) || (p.Length > 1 && !int.TryParse(p[1], out m)) || h * 60 + m <= 0) return false;
                _plan.DurationMin = h * 60 + m;
                return true;
            });
            Field(c, "Heure de départ", "Pour afficher l'heure de chaque arrêt. Vide : le temps de course.", _plan.StartClock ?? "", "ex. 20:00", v =>
            {
                TimeSpan at;
                if (v.Trim().Length == 0) { _plan.StartClock = ""; return true; }
                if (!StrategyPlan.TryClock(v, out at)) return false;
                _plan.StartClock = at.ToString(@"hh\:mm");   // the only form older versions read
                return true;
            });
            Field(c, "Qualif", "Temps passé en piste en qualif. Ses pneus (arrêt 0) s'usent pendant la qualif ; l'arrêt 1 met ceux du départ de la course. Vide : pas de qualif.",
                  Optional(_plan.QualiMin), "min en piste", v => Whole(v, n => _plan.QualiMin = n));

            c = Ui.Section(_body, "Voiture et règles", null);
            Field(c, "Réservoir", null, _plan.TankL.ToString(Inv), "L", v => { double n; if (!double.TryParse(v.Replace(',', '.'), NumberStyles.Float, Inv, out n) || n < 1) return false; _plan.TankL = n; return true; }, Remeasure);
            Field(c, "Pneus disponibles", "Pour la qualif et la course, ceux du départ compris : 20 pneus font 5 trains.", _plan.TyresAvailable.ToString(), "pneus", v => { int n; if (!int.TryParse(v, out n) || n < 4) return false; _plan.TyresAvailable = n; return true; });
            Field(c, "Relais maximum", "Vide : selon le réservoir et l'énergie.", Optional(_plan.MaxStintMin), "min", v => Whole(v, n => _plan.MaxStintMin = n));
            Field(c, "Conduite minimum", "Temps que chaque pilote doit conduire. Vide : pas de règle.", Optional(_plan.MinDriveMin), "min par pilote", v => Whole(v, n => _plan.MinDriveMin = n));

            c = Ui.Section(_body, "Pilotes", "Ceux qui participent à la course, parmi les pilotes affichés en haut de la fenêtre.");
            var team = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            foreach (var d in _drivers)
            {
                var key = d.Name;
                var label = new StackPanel { Orientation = Orientation.Horizontal };
                label.Children.Add(new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(4.5), Background = d.Brush, Margin = new Thickness(0, 1, 7, 0), VerticalAlignment = VerticalAlignment.Center });
                label.Children.Add(Ui.T(key, 13, Ui.Text));
                var chip = new ToggleButton { Content = label, IsChecked = _plan.Drivers.Contains(key), Margin = new Thickness(0, 0, 6, 6) };
                chip.SetResourceReference(StyleProperty, "ChipToggle");
                chip.Click += (s, e) =>
                {
                    _plan.Drivers.Remove(key);
                    if (chip.IsChecked == true) _plan.Drivers.Add(key);
                    Later(Rebuild);
                };
                team.Children.Add(chip);
            }
            c.Children.Add(team);
            MissingDrivers(c);
        }

        private void MissingDrivers(Panel host)
        {
            foreach (var n in _plan.Drivers)
                if (!_drivers.Exists(d => d.Name == n)) host.Children.Add(Warning(string.Format("{0} fait partie de ce plan mais n'est pas affiché : ajoutez-le avec « + Ajouter un pilote… » pour l'inclure.", n)));
        }

        private static string Optional(int n) { return n > 0 ? n.ToString() : ""; }

        private static bool Whole(string text, Action<int> set)
        {
            int n = 0;
            if (text.Trim().Length > 0 && (!int.TryParse(text.Trim(), out n) || n < 0)) return false;
            set(n);
            return true;
        }

        private void Field(Panel card, string label, string help, string value, string unit, Func<string, bool> apply, Action then = null)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var box = Box(value, 70);
            OnEdit(box, apply, then ?? Rebuild);
            line.Children.Add(box);
            line.Children.Add(Ui.T("  " + unit, 13, Ui.Muted));
            Ui.Row(card, label, help, line, null);
        }

        // ═══ Déroulé ══════════════════════════════════════════════════════════

        private void Stints()
        {
            var sim = _sim;
            _body.Children.Add(Ui.PanelTitle("Déroulé", string.Format("{0} · {1} · {2}", Circuits.Name(_plan.Circuit), _plan.ClassLabel, _setupState.Text), sim.Stints.Count > 0 ? Figures(sim) : null));
            MissingDrivers(_body);
            if (sim.Stints.Count == 0)
            {
                foreach (var x in sim.Warnings) _body.Children.Add(Warning(x));
                return;
            }
            bool exists = _selectedStop >= 0 ? _selectedStop < sim.Stops.Count : _selectedStop <= -10 && sim.Quali != null;
            if (!exists) _selectedStop = sim.Stops.Count > 0 ? 0 : sim.Quali != null ? -10 : -1;

            foreach (var x in sim.Warnings) _body.Children.Add(Warning(x));
            _body.Children.Add(Timeline(sim));
            if (_selectedStop == -1) { _body.Children.Add(Ui.T("Aucun arrêt nécessaire.", 13, Ui.Muted)); return; }
            _body.Children.Add(_selectedStop >= 0 ? StopPanel(sim, _selectedStop) : PrePanel(sim, -10 - _selectedStop));
            _body.Children.Add(StopTable(sim));
        }

        private UIElement Figures(StrategyEngine.Simulation sim)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal };
            Action<string, string> add = (value, label) =>
            {
                var f = new StackPanel { Margin = new Thickness(28, 0, 0, 0) };
                f.Children.Add(Ui.T(value, 20, Ui.Text, FontWeights.SemiBold));
                f.Children.Add(Ui.T(label, 12, Ui.Muted));
                p.Children.Add(f);
            };
            add(sim.Laps.ToString(), "tours");
            add(sim.Stops.Count.ToString(), sim.Stops.Count > 1 ? "arrêts" : "arrêt");
            add(Duration(sim.PitLoss), "aux stands");
            add(string.Format("{0} / {1}", sim.TyresUsed, _plan.TyresAvailable), "pneus utilisés");
            return p;
        }

        // ─── Timeline: stints and stops, edited in place ──────────────────────

        private class Block { public Border Box; public StrategyEngine.StintPlan Stint; public int FirstLap; }

        private UIElement Timeline(StrategyEngine.Simulation sim)
        {
            var panel = new StackPanel();
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            var chips = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var k in _plan.Drivers)
            {
                var d = _drivers.Find(x => x.Name == k);
                if (d == null) continue;
                double time; sim.Driving.TryGetValue(k, out time);
                var chip = new Border
                {
                    BorderBrush = d.Brush, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11), Padding = new Thickness(10, 2, 10, 2),
                    Margin = new Thickness(6, 0, 0, 0), Background = Ui.Tint(d.Brush, 40), Cursor = Cursors.SizeAll,
                    Child = Ui.T(d.Name + "  ·  " + Fmt.TotalTime(TimeSpan.FromSeconds(time)), 12.5, Brushes.White, FontWeights.SemiBold), ToolTip = "Son temps de conduite. Glissez ce pilote sur un relais pour qu'il le prenne.",
                };
                var driverName = d.Name;
                chip.MouseMove += (s, e) => { if (e.LeftButton == MouseButtonState.Pressed) DragDrop.DoDragDrop(chip, driverName, DragDropEffects.Copy); };
                chips.Children.Add(chip);
            }
            DockPanel.SetDock(chips, Dock.Right);
            head.Children.Add(chips);
            var name0 = new StackPanel { Orientation = Orientation.Horizontal };
            name0.Children.Add(Ui.T("Relais", 14, Ui.Text, FontWeights.SemiBold));
            name0.Children.Add(Ui.HelpMark("Glissez un arrêt pour le changer de tour, cliquez dessus pour le régler. Glissez un pilote sur un relais, ou cliquez sur le relais, pour changer qui conduit."));
            head.Children.Add(name0);
            panel.Children.Add(head);

            // Hour ticks
            var ticks = new Grid { Margin = new Thickness(0, 0, 0, 3) };
            double total = Math.Max(1, sim.Finish);
            int hours = (int)Math.Floor(total / 3600);
            double used = 0;
            for (int h = 0; h <= hours; h++)
            {
                double w = h < hours ? 3600 : total - hours * 3600;
                ticks.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, w), GridUnitType.Star) });
                var t = Ui.T(w >= total / 40 ? h + " h" : "", 11.5, Ui.Faint);   // no room at the very end
                Grid.SetColumn(t, h);
                ticks.Children.Add(t);
                used += w;
            }
            panel.Children.Add(ticks);

            var line = new Grid { Height = 66 };
            var blocks = new List<Block>();
            int firstLap = 1;
            if (sim.Quali != null)
            {
                // Stop 0, the qualifying, stop 1: before the hours of the race
                ticks.Margin = new Thickness(QualiWidth + 60, 0, 0, 3);
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
                line.Children.Add(PreMarker(sim, 0, 0));
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(QualiWidth) });
                line.Children.Add(QualiBlock(sim, 1));
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
                line.Children.Add(PreMarker(sim, 1, 2));
            }
            for (int i = 0; i < sim.Stints.Count; i++)
            {
                var st = sim.Stints[i];
                var d = _drivers.Find(x => x.Name == st.Driver);
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(1, st.End - st.Start), GridUnitType.Star) });
                var col = line.ColumnDefinitions.Count - 1;
                var before = i > 0 ? sim.Stops[i - 1] : sim.Quali != null ? sim.Quali.Stop1 : null;
                string tyres = before == null ? "pneus neufs"
                             : before.Wheels == 0 ? (i == 0 ? "pneus de la qualif" : "mêmes pneus")
                             : StrategyEngine.WheelsLabel(before.Wheels) + (before.Tyres > 1 ? " neufs" : " neuf");
                var text = new StackPanel { Margin = new Thickness(9, 6, 6, 6) };
                text.Children.Add(Ui.T(d != null ? d.Name : st.Driver, 13.5, Brushes.White, FontWeights.Bold));
                text.Children.Add(Ui.T(string.Format("T{0}–T{1} · {2}", firstLap, firstLap + st.Laps - 1, Fmt.TotalTime(TimeSpan.FromSeconds(st.End - st.Start))), 12, Brushes.White));
                text.Children.Add(Ui.T(tyres, 11.5, Ui.Frozen(Color.FromArgb(220, 255, 255, 255))));
                var box = new Border
                {
                    Background = d != null ? d.Brush : Brushes.Gray, Child = text, AllowDrop = true, ClipToBounds = true,
                    CornerRadius = new CornerRadius(i == 0 && sim.Quali == null ? 6 : 0, i == sim.Stints.Count - 1 ? 6 : 0, i == sim.Stints.Count - 1 ? 6 : 0, i == 0 && sim.Quali == null ? 6 : 0),
                    ToolTip = string.Format("Relais {0} : {1} tours, de {2} à {3}\nClic : choisir le pilote · ou glisser un pilote dessus", i + 1, st.Laps, Clock(st.Start), Clock(st.End)),
                    Cursor = Cursors.Hand,
                };
                int stint = i;
                box.Drop += (s, e) =>
                {
                    var name = e.Data.GetData(typeof(string)) as string;
                    if (name != null) SetDriver(sim, stint, name);
                };
                box.MouseLeftButtonUp += (s, e) =>
                {
                    var menu = new ContextMenu();
                    foreach (var k in _plan.Drivers)
                    {
                        var dv = _drivers.Find(x => x.Name == k);
                        if (dv == null) continue;
                        var item = new MenuItem { Header = dv.Name, IsChecked = dv.Name == st.Driver };
                        var nm = dv.Name;
                        item.Click += (a, b) => SetDriver(sim, stint, nm);
                        menu.Items.Add(item);
                    }
                    menu.PlacementTarget = box;
                    menu.IsOpen = true;
                };
                Grid.SetColumn(box, col);
                line.Children.Add(box);
                blocks.Add(new Block { Box = box, Stint = st, FirstLap = firstLap });
                firstLap += st.Laps;

                if (i < sim.Stops.Count)
                {
                    line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
                    line.Children.Add(StopMarker(sim, i, blocks, line, line.ColumnDefinitions.Count - 1));
                }
            }
            panel.Children.Add(line);
            var c = Ui.Card(panel, new Thickness(16, 12, 16, 14));
            c.Margin = new Thickness(0, 0, 0, 12);
            return c;
        }

        private const double QualiWidth = 150;

        /// <summary>The qualifying on the timeline: its driver (click or drop one on it) and its laps.</summary>
        private UIElement QualiBlock(StrategyEngine.Simulation sim, int col)
        {
            var q = sim.Quali;
            var d = _drivers.Find(x => x.Name == q.Driver);
            var text = new StackPanel { Margin = new Thickness(9, 6, 6, 6) };
            text.Children.Add(Ui.T(d != null ? d.Name : q.Driver, 13.5, Brushes.White, FontWeights.Bold));
            text.Children.Add(Ui.T(string.Format("Qualif · ≈ {0} tours", q.Laps), 12, Brushes.White));
            text.Children.Add(Ui.T(q.Stop0.Wheels == StrategyEngine.AllWheels ? "pneus neufs" : StrategyEngine.WheelsLabel(q.Stop0.Wheels) + " neufs", 11.5, Ui.Frozen(Color.FromArgb(220, 255, 255, 255))));
            var brush = d != null ? d.Brush : (SolidColorBrush)Brushes.Gray;
            var box = new Border
            {
                Background = Ui.Tint(brush, 110),
                Child = text, AllowDrop = true, ClipToBounds = true, CornerRadius = new CornerRadius(6, 0, 0, 6), Cursor = Cursors.Hand,
                BorderBrush = brush, BorderThickness = new Thickness(1),
                ToolTip = string.Format("Qualif : {0} min en piste, ≈ {1} tours\nL'usure de ces pneus est reportée sur le départ de la course (arrêt 1)\nClic : choisir le pilote · ou glisser un pilote dessus", _plan.QualiMin, q.Laps),
            };
            box.Drop += (s, e) =>
            {
                var name = e.Data.GetData(typeof(string)) as string;
                if (name != null) { _plan.QualiDriver = name; Later(Rebuild); }
            };
            box.MouseLeftButtonUp += (s, e) =>
            {
                var menu = new ContextMenu();
                foreach (var k in _plan.Drivers)
                {
                    var dv = _drivers.Find(x => x.Name == k);
                    if (dv == null) continue;
                    var item = new MenuItem { Header = dv.Name, IsChecked = dv.Name == q.Driver };
                    var nm = dv.Name;
                    item.Click += (a, b) => { _plan.QualiDriver = nm; Later(Rebuild); };
                    menu.Items.Add(item);
                }
                menu.PlacementTarget = box;
                menu.IsOpen = true;
            };
            Grid.SetColumn(box, col);
            return box;
        }

        /// <summary>Stop 0 (before the qualifying) or 1 (before the race): click to set its tyres.</summary>
        private UIElement PreMarker(StrategyEngine.Simulation sim, int number, int col)
        {
            bool selected = _selectedStop == -10 - number;
            var marker = new Border
            {
                Background = selected ? StopBrush : Ui.Frozen(Color.FromRgb(0x1B, 0x1C, 0x20)), BorderBrush = StopBrush,
                BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(4), Cursor = Cursors.Hand,
                Child = new TextBlock { Text = number.ToString(), FontWeight = FontWeights.Bold, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                                        Foreground = selected ? Ui.Frozen(Color.FromRgb(0x22, 0x23, 0x28)) : StopBrush },
                ToolTip = number == 0 ? "Arrêt 0 · pneus de la qualif\nClic pour le régler" : "Arrêt 1 · pneus du départ de la course\nClic pour le régler",
            };
            marker.MouseLeftButtonUp += (s, e) => { _selectedStop = -10 - number; Later(Rebuild); e.Handled = true; };
            Grid.SetColumn(marker, col);
            return marker;
        }

        private void SetDriver(StrategyEngine.Simulation sim, int stint, string name)
        {
            var list = new List<string>();
            for (int k = 0; k < sim.Stints.Count; k++) list.Add(sim.Stints[k].Driver);
            list[stint] = name;
            _plan.StintDrivers = list;
            Later(Rebuild);
        }

        /// <summary>A stop between two stints: click to select it, drag it to move it to another lap.</summary>
        private UIElement StopMarker(StrategyEngine.Simulation sim, int index, List<Block> blocks, Grid line, int col)
        {
            var stop = sim.Stops[index];
            bool selected = index == _selectedStop;
            var label = new TextBlock { Text = (index + sim.FirstStop).ToString(), FontWeight = FontWeights.Bold, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                                        Foreground = selected ? Ui.Frozen(Color.FromRgb(0x22, 0x23, 0x28)) : StopBrush };
            var marker = new Border
            {
                Background = selected ? StopBrush : Ui.Frozen(Color.FromRgb(0x1B, 0x1C, 0x20)), BorderBrush = StopBrush,
                BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(4), Child = label, Cursor = Cursors.SizeWE,
                ToolTip = string.Format(Inv, "Arrêt {0} · T{1} · {2}{3}\nGlisser pour le déplacer · clic pour le régler", index + sim.FirstStop, stop.Lap, Clock(stop.At), stop.LapChosen ? " · déplacé à la main" : ""),
            };
            Grid.SetColumn(marker, col);

            Point origin = new Point();
            bool dragging = false;
            int target = stop.Lap;
            marker.MouseLeftButtonDown += (s, e) => { origin = e.GetPosition(line); dragging = false; marker.CaptureMouse(); e.Handled = true; };
            marker.MouseMove += (s, e) =>
            {
                if (!marker.IsMouseCaptured) return;
                var pos = e.GetPosition(line);
                if (!dragging && Math.Abs(pos.X - origin.X) < 4) return;
                dragging = true;
                target = LapAt(blocks, line, pos.X);
                label.Text = "T" + target;
                label.FontSize = 10;
            };
            marker.MouseLeftButtonUp += (s, e) =>
            {
                if (!marker.IsMouseCaptured) return;
                marker.ReleaseMouseCapture();
                if (dragging && target > 0 && target != stop.Lap) MoveStop(index, target);
                _selectedStop = index;
                Later(Rebuild);
                e.Handled = true;
            };
            return marker;
        }

        /// <summary>The lap under a horizontal position of the timeline.</summary>
        private static int LapAt(List<Block> blocks, Grid line, double x)
        {
            Block last = null;
            foreach (var b in blocks)
            {
                var left = b.Box.TranslatePoint(new Point(0, 0), line).X;
                if (x < left && last != null) return last.FirstLap + last.Stint.Laps - 1;
                if (x >= left && x <= left + b.Box.ActualWidth)
                {
                    double frac = (x - left) / Math.Max(1, b.Box.ActualWidth);
                    return Math.Max(1, b.FirstLap + (int)Math.Round(frac * b.Stint.Laps) - 1);
                }
                last = b;
            }
            return last != null ? last.FirstLap + last.Stint.Laps - 1 : 0;
        }

        /// <summary>A stop moved to another lap (-1: where the tank says); the following ones find their place again from there.</summary>
        private void MoveStop(int index, int lap)
        {
            while (_plan.StopLaps.Count <= index) _plan.StopLaps.Add(-1);
            _plan.StopLaps[index] = lap;
            if (lap > 0) for (int k = index + 1; k < _plan.StopLaps.Count; k++) if (_plan.StopLaps[k] > 0 && _plan.StopLaps[k] <= lap) _plan.StopLaps[k] = -1;
        }

        // ─── The stop picked ──────────────────────────────────────────────────

        /// <summary>Settings on the left, the tyres on the right.</summary>
        private static UIElement StopCard(string title, string note, StackPanel rows, FrameworkElement tyres)
        {
            var p = new StackPanel();
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var right = Ui.T(note, 13, Ui.Muted);
            DockPanel.SetDock(right, Dock.Right);
            head.Children.Add(right);
            head.Children.Add(Ui.T(title, 14, Ui.Text, FontWeights.SemiBold));
            p.Children.Add(head);
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 520 });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            g.Children.Add(rows);
            tyres.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(tyres, 1);
            g.Children.Add(tyres);
            p.Children.Add(g);
            return new Border { Background = Ui.Panel, CornerRadius = new CornerRadius(7), Padding = new Thickness(16, 12, 16, 14), Margin = new Thickness(0, 0, 0, 12),
                                BorderBrush = StopBrush, BorderThickness = new Thickness(3, 0, 0, 0), Child = p };
        }

        private UIElement StopPanel(StrategyEngine.Simulation sim, int i)
        {
            var s = sim.Stops[i];
            var rows = new StackPanel();
            var lap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var box = Box(s.Lap.ToString(), 60);
            box.HorizontalContentAlignment = HorizontalAlignment.Right;
            if (s.LapChosen) { box.BorderBrush = Ui.Amber; box.FontWeight = FontWeights.Bold; }
            OnEdit(box, v =>
            {
                int n = -1;
                if (v.Trim().Length > 0 && (!int.TryParse(v.Trim(), out n) || n < 1)) return false;
                MoveStop(i, n);
                return true;
            }, Rebuild);
            lap.Children.Add(box);
            if (s.LapChosen) lap.Children.Add(Auto("Revenir au tour automatique", () => MoveStop(i, -1)));
            lap.Children.Add(Ui.T("   vers " + Clock(s.At), 12.5, Ui.Muted));
            Ui.Row(rows, "Tour", "Vous pouvez aussi glisser l'arrêt sur la frise. Vide : le plus tard possible.", lap, null);
            Ui.Row(rows, sim.EnergyMode ? "Énergie en sortie" : "Essence en sortie", "Le niveau demandé dans le menu des stands de LMU. Vide : le plein, ou juste ce qu'il faut pour finir au dernier arrêt.",
                   LevelBox(i, s, i == sim.Stops.Count - 1, sim.EnergyMode), null);
            Ui.Row(rows, "Pilote suivant", null, DriverBox(s.NextDriver, name => SetDriver(sim, i + 1, name)), null);
            return StopCard("Arrêt " + (i + sim.FirstStop), string.Format(Inv, "immobilisé {0:0} s  ·  {1:0} s perdues, voie des stands comprise", s.Stopped, s.Lost), rows, TyrePicker(s, true, w =>
            {
                while (_plan.StopWheels.Count <= i) _plan.StopWheels.Add(-1);
                while (_plan.StopTyres.Count <= i) _plan.StopTyres.Add(-1);
                _plan.StopWheels[i] = w;
                _plan.StopTyres[i] = w < 0 ? -1 : StrategyEngine.Count(w);   // read by older versions
                Later(Rebuild);
            }));
        }

        /// <summary>Stop 0 (the qualifying tyres) or stop 1 (the tyres the race starts on).</summary>
        private UIElement PrePanel(StrategyEngine.Simulation sim, int n)
        {
            var q = sim.Quali;
            var s = n == 0 ? q.Stop0 : q.Stop1;
            var rows = new StackPanel();
            if (n == 0)
            {
                Ui.Row(rows, "Pilote de la qualif", null, DriverBox(q.Driver, name => { _plan.QualiDriver = name; Later(Rebuild); }), null);
                Ui.Row(rows, "Qualif", null, Ui.T(string.Format("{0} min, environ {1} tours", _plan.QualiMin, q.Laps), 13, Ui.Muted), null);
            }
            else
            {
                Ui.Row(rows, "Pilote du départ", null, DriverBox(s.NextDriver, name => SetDriver(sim, 0, name)), null);
                Ui.Row(rows, sim.EnergyMode ? "Énergie" : "Essence", null, Ui.T(sim.EnergyMode ? "100 % au départ" : "plein au départ", 13, Ui.Muted), null);
            }
            string note = n == 1 ? string.Format(Inv, "usure en fin de qualif : {0:0} % au plus", s.WearIn.Max()) : s.Tyres > 0 ? string.Format("{0} pneu{1} du stock", s.Tyres, s.Tyres > 1 ? "s" : "") : "aucun pneu du stock";
            return StopCard(n == 0 ? "Arrêt 0, avant la qualif" : "Arrêt 1, avant la course", note, rows, TyrePicker(s, n == 1, w =>
            {
                if (n == 0) _plan.QualiWheels = w; else _plan.GridWheels = w;
                Later(Rebuild);
            }));
        }

        private ComboBox DriverBox(string current, Action<string> set)
        {
            var cb = new ComboBox { Height = 28, Width = 220, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            foreach (var k in _plan.Drivers) if (_drivers.Exists(d => d.Name == k)) cb.Items.Add(k);
            cb.SelectedItem = current;
            cb.SelectionChanged += (s, e) => { if (!_building && cb.SelectedItem != null) set((string)cb.SelectedItem); };
            return cb;
        }

        private TextBlock Auto(string tip, Action reset)
        {
            var t = Ui.T("  auto", 12, Ui.Link);
            t.Cursor = Cursors.Hand;
            t.ToolTip = tip;
            t.MouseLeftButtonDown += (s, e) => { reset(); Later(Rebuild); e.Handled = true; };
            return t;
        }

        // ─── All the stops, one line each ─────────────────────────────────────

        private UIElement StopTable(StrategyEngine.Simulation sim)
        {
            var table = new StackPanel();
            var widths = new[] { 0.8, 0.9, 1.0, 1.0, 1.4, 2.0, 0.9 };
            Func<string[], int, Border> row = (cells, key) =>
            {
                bool head = key == -1, on = key == _selectedStop && !head;
                var g = new Grid { MinHeight = head ? 28 : 32 };
                for (int i = 0; i < cells.Length; i++)
                {
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(widths[i], GridUnitType.Star) });
                    var d = i == 5 && !head ? _drivers.Find(x => x.Name == cells[i]) : null;
                    var t = Ui.T(cells[i], head ? 12 : 13, head ? Ui.Faint : d != null ? Ui.Light(d.Brush) : i == 0 && on ? StopBrush : Ui.Text, i == 0 && !head ? FontWeights.Bold : FontWeights.Normal);
                    t.Margin = new Thickness(i == 0 ? 16 : 8, 0, i == cells.Length - 1 ? 16 : 8, 0);
                    if (i == cells.Length - 1) t.HorizontalAlignment = HorizontalAlignment.Right;
                    Grid.SetColumn(t, i);
                    g.Children.Add(t);
                }
                var b = new Border { Child = g, Background = on ? Ui.Selected : head ? Ui.HeaderBg : Brushes.Transparent, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1) };
                if (head) return b;
                b.Cursor = Cursors.Hand;
                if (!on) { b.MouseEnter += (s, e) => b.Background = Ui.Hover; b.MouseLeave += (s, e) => b.Background = Brushes.Transparent; }
                b.MouseLeftButtonUp += (s, e) => { if (_selectedStop != key) { _selectedStop = key; Later(Rebuild); } };
                return b;
            };
            table.Children.Add(row(new[] { "Arrêt", "Tour", ClockGiven ? "Heure" : "Temps", sim.EnergyMode ? "Énergie" : "Essence", "Pneus", "Pilote suivant", "Perdu" }, -1));
            string unit = sim.EnergyMode ? " %" : " L";
            if (sim.Quali != null)
            {
                table.Children.Add(row(new[] { "0", "qualif", "", "", StrategyEngine.WheelsLabel(sim.Quali.Stop0.Wheels), sim.Quali.Driver, "" }, -10));
                table.Children.Add(row(new[] { "1", "départ", "", "", StrategyEngine.WheelsLabel(sim.Quali.Stop1.Wheels), sim.Quali.Stop1.NextDriver, "" }, -11));
            }
            for (int i = 0; i < sim.Stops.Count; i++)
            {
                var s = sim.Stops[i];
                table.Children.Add(row(new[] { (i + sim.FirstStop).ToString(), s.Lap.ToString(), Clock(s.At), s.Level.ToString("0", Inv) + unit, StrategyEngine.WheelsLabel(s.Wheels), s.NextDriver, s.Lost.ToString("0", Inv) + " s" }, i));
            }
            return new Border { Background = Ui.Panel, CornerRadius = new CornerRadius(7), Child = table, ClipToBounds = true };
        }

        private static bool ClockGiven { get { TimeSpan t; return StrategyPlan.TryClock(_plan.StartClock, out t); } }

        private static readonly string[] WheelNames = { "Avant gauche", "Avant droit", "Arrière gauche", "Arrière droit" };
        private static readonly Brush NewTyre = Ui.Frozen(Color.FromRgb(0x42, 0xA5, 0xF5));

        /// <summary>
        /// The car seen from above: each tyre coloured by what is left of it when the car comes
        /// in; a click changes it or keeps it (blue = new tyre). "auto" goes back to the automatic
        /// choice: an axle is changed when one of its tyres would pass the limit in the next stint.
        /// </summary>
        private FrameworkElement TyrePicker(StrategyEngine.StopPlan s, bool showWear, Action<int> set)
        {
            var panel = new StackPanel();
            var g = new Grid { HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var w in new[] { 40.0, 8, 24, 8, 40 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
            foreach (var h in new[] { 22.0, 8, 22 }) g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(h) });
            var body = new Border { CornerRadius = new CornerRadius(8, 8, 5, 5), Background = Ui.Frozen(Color.FromArgb(20, 255, 255, 255)),
                                    BorderBrush = Ui.Frozen(Color.FromArgb(51, 255, 255, 255)), BorderThickness = new Thickness(1), Margin = new Thickness(0, -2, 0, -2) };
            Grid.SetColumn(body, 2); Grid.SetRowSpan(body, 3);
            g.Children.Add(body);
            foreach (var row in new[] { 0, 2 })
            {
                var axle = new Border { Height = 2, Background = Ui.Frozen(Color.FromArgb(51, 255, 255, 255)), VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(axle, 1); Grid.SetColumnSpan(axle, 3); Grid.SetRow(axle, row);
                g.Children.Add(axle);
            }
            for (int c = 0; c < 4; c++)
            {
                int bit = 1 << c;
                bool on = (s.Wheels & bit) != 0;
                double worn = s.WearIn != null ? s.WearIn[c] : 0;
                var color = WearColor(worn);
                var tyre = new Border
                {
                    CornerRadius = new CornerRadius(3), Cursor = Cursors.Hand, Margin = new Thickness(on ? 0 : 1),
                    Background = on ? NewTyre : new SolidColorBrush(Color.FromArgb(showWear ? (byte)230 : (byte)60, color.R, color.G, color.B)),
                    BorderBrush = on ? Brushes.White : Brushes.Transparent, BorderThickness = new Thickness(on ? 1.5 : 0),
                    ToolTip = string.Format(Inv, "{0}{1}\nClic : {2}", WheelNames[c],
                        showWear ? string.Format(Inv, " · reste {0:0} % à l'arrivée (usé à {1:0} %)", 100 - worn, worn) : "",
                        on ? "garder ce pneu" : "le changer"),
                };
                tyre.MouseLeftButtonDown += (snd, e) => { set(s.Wheels ^ bit); e.Handled = true; };
                Grid.SetRow(tyre, c < 2 ? 0 : 2);
                Grid.SetColumn(tyre, c % 2 == 0 ? 1 : 3);
                g.Children.Add(tyre);
                var label = Ui.T(on ? "neuf" : showWear ? string.Format(Inv, "{0:0} %", 100 - worn) : "—", 12, on ? NewTyre : showWear ? new SolidColorBrush(color) : Ui.Faint, on ? FontWeights.SemiBold : FontWeights.Normal);
                label.VerticalAlignment = VerticalAlignment.Center;
                label.HorizontalAlignment = c % 2 == 0 ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                label.Margin = c % 2 == 0 ? new Thickness(0, 0, 6, 0) : new Thickness(6, 0, 0, 0);
                Grid.SetRow(label, c < 2 ? 0 : 2);
                Grid.SetColumn(label, c % 2 == 0 ? 0 : 4);
                g.Children.Add(label);
            }
            panel.Children.Add(g);
            var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            foot.Children.Add(Ui.T(StrategyEngine.WheelsLabel(s.Wheels), 12, Ui.Text));
            if (s.TyresChosen)
            {
                var reset = Ui.T("  · auto", 12, Ui.Link);
                reset.Cursor = Cursors.Hand;
                reset.ToolTip = "Revenir au choix automatique";
                reset.MouseLeftButtonDown += (snd, e) => { set(-1); e.Handled = true; };
                foot.Children.Add(reset);
            }
            else foot.Children.Add(Ui.T("  · auto", 12, Ui.Faint));
            panel.Children.Add(foot);
            return panel;
        }

        /// <summary>Green while the tyre is fresh, amber halfway to the limit, coral past it.</summary>
        private static Color WearColor(double worn)
        {
            double k = Math.Max(0, Math.Min(1, worn / StrategyEngine.WearLimit));
            var green = Color.FromRgb(0x4C, 0xAF, 0x7D); var amber = Color.FromRgb(0xF2, 0xB1, 0x3C); var coral = Color.FromRgb(0xEF, 0x6C, 0x5A);
            Func<Color, Color, double, Color> mix = (a, b, t) => Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
            return k < 0.5 ? mix(green, amber, k * 2) : mix(amber, coral, (k - 0.5) * 2);
        }

        /// <summary>
        /// The level asked for when leaving the pits (virtual energy %, litres without it), as in
        /// LMU's pit menu. Empty = automatic: full, or just what the last stint needs.
        /// </summary>
        private FrameworkElement LevelBox(int stop, StrategyEngine.StopPlan s, bool last, bool energy)
        {
            string unit = energy ? "%" : "L";
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var box = Box(string.Format(Inv, "{0:0}", s.Level), 60);
            box.HorizontalContentAlignment = HorizontalAlignment.Right;
            box.ToolTip = string.Format("Vide = automatique : {0}.", last ? "juste ce qu'il faut jusqu'au drapeau" : "le plein");
            if (s.FuelChosen) { box.FontWeight = FontWeights.Bold; box.BorderBrush = Ui.Amber; }
            OnEdit(box, text =>
            {
                text = text.Replace("%", "").Replace("L", "").Replace(',', '.').Trim();
                double v = -1;
                if (text.Length > 0 && (!double.TryParse(text, NumberStyles.Float, Inv, out v) || v < 0)) return false;
                while (_plan.StopLevel.Count <= stop) _plan.StopLevel.Add(-1);
                _plan.StopLevel[stop] = v;
                return true;
            }, Rebuild);
            row.Children.Add(box);
            row.Children.Add(Ui.T(" " + unit, 13, Ui.Muted));
            if (s.FuelChosen)
            {
                var reset = Ui.T("  auto", 12, Ui.Link);
                reset.Cursor = Cursors.Hand;
                reset.ToolTip = "Revenir au niveau automatique";
                reset.MouseLeftButtonDown += (snd, e) =>
                {
                    if (stop < _plan.StopLevel.Count) _plan.StopLevel[stop] = -1;
                    Later(Rebuild);
                    e.Handled = true;
                };
                row.Children.Add(reset);
            }
            var added = Ui.T(string.Format(Inv, "   +{0:0} {1} à l'arrêt", energy ? s.EnergyPct : s.FuelL, unit), 12.5, Ui.Muted);
            if (energy) added.ToolTip = string.Format(Inv, "Environ {0:0} L d'essence", s.FuelL);
            row.Children.Add(added);
            return row;
        }

        // ═══ Analyse de course ════════════════════════════════════════════════

        /// <summary>Races run on this circuit and category by the displayed drivers, one per race.</summary>
        private List<LmuSessionRecord> Races()
        {
            var list = new List<LmuSessionRecord>();
            foreach (var d in _drivers)
                foreach (var s in d.Sessions)
                {
                    if (!s.IsRace || s.TrackDisplayName != _plan.Circuit || LmuCategoryStyle.GetShortName(s.CarClass) != _plan.ClassLabel) continue;
                    if (s.TotalLaps == 0 && s.CarLaps == 0) continue;   // joined but never drove
                    if (list.Exists(x => SessionMatch.Same(x, s))) continue;
                    list.Add(s);
                }
            list.Sort((a, b) => b.SessionDate.CompareTo(a.SessionDate));
            return list;
        }

        private static string RaceLabel(LmuSessionRecord r)
        {
            var row = new LmuSessionRow { Record = r };
            return string.Format("{0:dd/MM · HH:mm} · {1} · {2} tours", r.SessionDate, row.Position, r.CarLaps > 0 ? r.CarLaps : r.TotalLaps);
        }

        private void Race()
        {
            var races = Races();
            if (races.Count == 0)
            {
                _body.Children.Add(Ui.PanelTitle("Analyse de course", "Aucune course sur ce circuit dans cette catégorie pour les pilotes affichés.", null));
                return;
            }
            var race = races.FirstOrDefault(r => r.FileId == _raceId) ?? races.FirstOrDefault(r => _drivers.Exists(d => { var m = d.FindMatch(r); return m != null && m.FileId == _raceId; })) ?? races[0];
            _raceId = race.FileId;

            var pick = new ComboBox { Width = 320, Height = 28, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
            foreach (var r in races) pick.Items.Add(new ComboBoxItem { Content = RaceLabel(r), Tag = r });
            foreach (ComboBoxItem it in pick.Items) if (it.Tag == race) pick.SelectedItem = it;
            pick.SelectionChanged += (s, e) =>
            {
                if (_building) return;
                _raceId = ((LmuSessionRecord)((ComboBoxItem)pick.SelectedItem).Tag).FileId;
                Later(Rebuild);
            };
            _body.Children.Add(Ui.PanelTitle("Analyse de course", "Une course courue, comparée au plan ouvert et aux autres voitures.", pick));
            _body.Children.Add(new RaceReviewView(_drivers, race, _plan));
        }

        // ═══ Données mesurées ═════════════════════════════════════════════════

        private void Data()
        {
            _body.Children.Add(Ui.PanelTitle("Données mesurées", "Relevées sur les séances de l'équipe. Tapez une valeur pour la remplacer (en jaune), effacez-la pour revenir à la mesure.", null));
            var drivers = _measures.Drivers.FindAll(d => _plan.Drivers.Contains(d.Driver.Name));

            var c = Ui.Section(_body, "Par pilote", null);
            if (drivers.Count == 0) c.Children.Add(Ui.T("Choisissez au moins un pilote dans « Course ».", 13, Ui.Muted));
            else
            {
                Func<List<FrameworkElement>, UIElement> line = cells =>
                {
                    var p = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
                    foreach (var x in cells) { x.Width = 116; x.Margin = new Thickness(0, 2, 12, 2); p.Children.Add(x); }
                    return p;
                };
                Wide(c, "", null, line(drivers.Select(d => (FrameworkElement)Ui.T(d.Driver.Name, 13, Ui.Light(d.Driver.Brush), FontWeights.SemiBold)).ToList()));
                foreach (var p in StrategyEngine.DriverParams)
                {
                    var help = string.Join("\n", drivers.Select(d => d.Driver.Name + " : " + (d.Values[p].Overridden ? "modifié à la main" : d.Values[p].Source)));
                    Wide(c, StrategyEngine.Label(p), Unit(p), help, line(drivers.Select(d => ValueBox(p, d.Driver.Name, d.Values[p])).ToList()));
                }
            }

            c = Ui.Section(_body, "Aux stands", null);
            foreach (var p in StrategyEngine.TeamParams)
            {
                var v = _measures.Team[p];
                var help = v.Overridden ? "modifié à la main" : v.Source;
                if (p == StrategyEngine.FuelRate && drivers.Count > 0)
                {
                    double ve = drivers[0].Values[StrategyEngine.Energy].Value, fuel = drivers[0].Values[StrategyEngine.Fuel].Value;
                    if (ve > 0 && fuel > 0) help += string.Format(Inv, "\nEnviron {0:0.0} % d'énergie par seconde ({1} : {2:0.00} L par %)", v.Value / (fuel / ve), drivers[0].Driver.Name, fuel / ve);
                }
                var box = ValueBox(p, "", v);
                box.Width = 116;
                Wide(c, StrategyEngine.Label(p), Unit(p), help, box);
            }
        }

        private static void Wide(Panel card, string label, string help, UIElement control) { Wide(card, label, null, help, control); }

        /// <summary>A line of measures: its name and unit, the values, where they come from under the "?".</summary>
        private static void Wide(Panel card, string label, string unit, string help, UIElement control)
        {
            var g = new Grid { MinHeight = 34 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var name = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            name.Children.Add(Ui.T(label, 13, Ui.Text));
            if (unit != null) name.Children.Add(Ui.T("  " + unit, 12, Ui.Faint));
            if (!string.IsNullOrEmpty(help)) name.Children.Add(Ui.HelpMark(help));
            g.Children.Add(name);
            Grid.SetColumn(control, 1);
            g.Children.Add(control);
            card.Children.Add(g);
        }

        private static string Unit(string p)
        {
            switch (p)
            {
                case StrategyEngine.Pace:        return null;
                case StrategyEngine.Degradation: return "s/tour";
                case StrategyEngine.Fuel:        return "L/tour";
                case StrategyEngine.Energy:
                case StrategyEngine.Wear:        return "%/tour";
                case StrategyEngine.FuelRate:    return "L/s";
                case StrategyEngine.TyreLife:    return "tours";
                default:                         return "s";
            }
        }

        /// <summary>A measured value; typing replaces it, emptying the box restores the measure.</summary>
        private FrameworkElement ValueBox(string param, string driverKey, StrategyValue v)
        {
            var box = Box(Editable(param, v.Value), 116);
            box.HorizontalAlignment = HorizontalAlignment.Left;
            box.Foreground = v.Overridden ? Ui.Amber : v.Measured ? Ui.Text : Ui.Muted;
            if (v.Overridden) box.BorderBrush = Ui.Amber;
            box.ToolTip = (v.Overridden ? "Modifié à la main : " : v.Measured ? "Mesuré : " : "Valeur par défaut : ") + StrategyEngine.Format(param, v.Value);
            OnEdit(box, text =>
            {
                double value = 0;
                if (text.Trim().Length > 0 && !TryParse(param, text.Trim(), out value)) return false;
                _plan.Overrides.RemoveAll(o => o.Param == param && o.DriverName == driverKey);
                if (text.Trim().Length > 0) _plan.Overrides.Add(new StrategyOverride { Param = param, DriverName = driverKey, Value = value });
                return true;
            }, Remeasure);
            return box;
        }

        private static string Editable(string param, double v)
        {
            if (param == StrategyEngine.Pace) return Fmt.LapSec(v);
            if (double.IsNaN(v)) return "";
            if (param == StrategyEngine.TyreLife || param == StrategyEngine.LaneLoss || param == StrategyEngine.Tyres4 || param == StrategyEngine.StopReal) return v.ToString("0", Inv);
            return v.ToString(param == StrategyEngine.Degradation ? "0.000" : "0.00", Inv);
        }

        private static bool TryParse(string param, string text, out double v)
        {
            text = text.Replace(',', '.');
            if (param == StrategyEngine.Pace && text.Contains(":"))
            {
                var p = text.Split(':');
                double m, s;
                v = 0;
                if (!double.TryParse(p[0], NumberStyles.Float, Inv, out m) || !double.TryParse(p[1], NumberStyles.Float, Inv, out s)) return false;
                v = m * 60 + s;
                return v > 0;
            }
            return double.TryParse(text, NumberStyles.Float, Inv, out v) && v >= 0;
        }

        // ─── Small widgets ────────────────────────────────────────────────────

        /// <summary>Race time, or the clock time when a start time is given.</summary>
        private string Clock(double raceSec)
        {
            TimeSpan start;
            if (StrategyPlan.TryClock(_plan.StartClock, out start))
                return (start + TimeSpan.FromSeconds(raceSec)).ToString(@"hh\:mm");
            var t = TimeSpan.FromSeconds(Math.Max(0, raceSec));
            return string.Format("{0}h{1:00}", (int)t.TotalHours, t.Minutes);
        }

        private static string Duration(double sec)
        {
            var t = TimeSpan.FromSeconds(Math.Abs(sec));
            return t.TotalMinutes >= 1 ? string.Format("{0}:{1:00}", (int)t.TotalMinutes, t.Seconds) : string.Format("{0} s", t.Seconds);
        }

        private static UIElement Warning(string text)
        {
            return new TextBlock { Text = "⚠ " + text, Foreground = Ui.Amber, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        }

        private static TextBox Box(string text, double width)
        {
            return new TextBox { Text = text, Width = width, Height = 26, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, 
                                 Background = Ui.Frozen(Color.FromArgb(60, 0, 0, 0)), Foreground = Ui.Text, CaretBrush = Brushes.White, Padding = new Thickness(4, 0, 4, 0), BorderBrush = Ui.Frozen(Color.FromArgb(70, 255, 255, 255)) };
        }

        /// <summary>Applies what was typed when the box is left or Enter pressed; red when it can't be read, nothing when unchanged.</summary>
        private void OnEdit(TextBox box, Func<string, bool> apply, Action then)
        {
            var known = box.Text;
            var border = box.BorderBrush;
            Action commit = () =>
            {
                if (box.Text == known) { box.BorderBrush = border; return; }
                if (!apply(box.Text)) { box.BorderBrush = Ui.Red; return; }
                known = box.Text;
                Later(then);
            };
            box.LostKeyboardFocus += (s, e) => commit();
            box.KeyDown += (s, e) => { if (e.Key == Key.Enter) commit(); };
        }
    }
}
