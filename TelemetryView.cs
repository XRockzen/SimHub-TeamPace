using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace User.TeamPace
{
    /// <summary>
    /// Lap telemetry comparison on one circuit: up to four laps (any driver, any session),
    /// overlaid on lap distance, with the time gap to the first lap, a track map and the values
    /// under the cursor.
    /// </summary>
    internal class TelemetryView : UserControl
    {
        public const int MaxSlots = 4;

        /// <summary>What a slot shows: a driver, optionally a session, optionally a lap (0 = best).</summary>
        public class Preset
        {
            public string DriverKey;
            public string SessionFileId;   // null = every session on the circuit
            public int    LapNum;
        }

        private class Slot
        {
            public DriverView Driver;
            public string     SessionKey;   // null = all sessions
            public TeleLapRef Lap;
            public Color      Color;
            public TeleTrace  Trace;
            public string     Note;
            public float[]    Heart;   // BPM at each point of the trace, null without a watch
        }

        private static bool _heatMap = true;   // the first lap with a heart rate coloured by it on the map
        private bool _hasHeart;

        private class Item
        {
            public object Value;
            public string Text;
            public override string ToString() { return Text; }
        }

        private static readonly string[] ExtraColors = { "#FFFFC857", "#FFEC6FAD", "#FF4DD0E1", "#FFB0BEC5" };
        private static readonly HashSet<TeleChannel> VisibleNormal = new HashSet<TeleChannel>(TelemetryChart.Channels);
        // Under the large map there is room for fewer curves: the pedals, speed and gap first
        private static readonly HashSet<TeleChannel> VisibleLarge = new HashSet<TeleChannel>
            { TeleChannel.Delta, TeleChannel.Speed, TeleChannel.Throttle, TeleChannel.Brake, TeleChannel.Gear };
        private static HashSet<TeleChannel> Visible { get { return _large ? VisibleLarge : VisibleNormal; } }
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private readonly List<DriverView> _drivers;
        private readonly string _circuit;
        private readonly List<Preset> _presets;   // kept in sync with the slots (owned by the nav state)
        private readonly Dictionary<string, List<TeleLapRef>> _laps = new Dictionary<string, List<TeleLapRef>>();
        private readonly List<Slot> _slots = new List<Slot>();

        /// <summary>What the page adds to the menu: the curves shown.</summary>
        public readonly StackPanel Menu = new StackPanel();
        private readonly Button _add = Ui.Button("+ Ajouter un tour");
        private readonly TelemetryChart _chart = new TelemetryChart();
        private readonly TrackMap _map = new TrackMap();
        private readonly Border _mapHost = new Border
        {
            Background = Ui.Panel, CornerRadius = new CornerRadius(7),
            Padding = new Thickness(4),
        };
        private readonly TextBlock _mapHint = new TextBlock
        {
            FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromArgb(128, 255, 255, 255)),
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
        };
        private readonly Grid _center = new Grid();
        private readonly StackPanel _side = new StackPanel { Margin = new Thickness(12, 0, 0, 0) };
        private readonly ScrollViewer _sideScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        private readonly StackPanel _cornerPanel = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        private readonly Grid _readout = new Grid { Margin = new Thickness(0, 0, 0, 6) };   // values under the cursor, above the curves
        private readonly DockPanel _chartHost = new DockPanel();
        private readonly Button _btnLarge = new Button { Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        private static bool _large;   // kept while browsing laps
        private TrackModel _model;
        private readonly List<Border> _cornerRows = new List<Border>();
        private readonly TextBlock _empty = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Opacity = 0.6, FontStyle = FontStyles.Italic,
            Margin = new Thickness(0, 30, 0, 0), HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 560,
            TextAlignment = TextAlignment.Center,
        };
        private bool _building;

        public TelemetryView(List<DriverView> drivers, string circuit, List<Preset> presets,
                             double zoomFrom = double.NaN, double zoomTo = double.NaN)
        {
            _drivers = drivers;
            _circuit = circuit;
            _presets = presets;

            foreach (var d in drivers) _laps[d.Key] = TelemetryService.GetLaps(d, circuit);
            foreach (var p in presets)
            {
                if (_slots.Count >= MaxSlots) break;
                var d = drivers.Find(x => x.Key == p.DriverKey);
                if (d != null) _slots.Add(CreateSlot(d, p));
            }
            if (_slots.Count == 0 && drivers.Count > 0) _slots.Add(CreateSlot(drivers[0], new Preset()));

            _model = BuildModel();
            Content = BuildLayout();
            _chart.CursorMoved += d => { _map.SetCursor(d); UpdateReadout(d); HighlightCorner(d); };
            _chart.ViewChanged += () => _map.SetView(_chart.ViewStart, _chart.ViewEnd);
            _map.DistanceClicked += ZoomOnCorner;
            _map.HoverDistance   += d => _chart.SetCursor(d);
            _map.ZoomRequested   += (d, f) => _chart.ZoomAt(d, f);
            Reload(false);
            if (!double.IsNaN(zoomFrom) && !double.IsNaN(zoomTo))
                Dispatcher.BeginInvoke(new Action(() => _chart.SetView(zoomFrom, zoomTo)), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        // ─── Slots ────────────────────────────────────────────────────────────

        private Slot CreateSlot(DriverView d, Preset p)
        {
            var slot = new Slot { Driver = d };
            var laps = _laps[d.Key];
            if (!string.IsNullOrEmpty(p.SessionFileId))
            {
                slot.SessionKey = "S|" + p.SessionFileId;
                if (!laps.Exists(l => l.SessionKey == slot.SessionKey))
                {
                    slot.SessionKey = null;
                    slot.Note = "session sans télémétrie : meilleur tour du circuit";
                }
            }
            slot.Lap = p.LapNum > 0 && slot.SessionKey != null
                ? laps.Find(l => l.SessionKey == slot.SessionKey && l.LapNum == p.LapNum)
                : null;
            if (slot.Lap == null) slot.Lap = BestLap(laps, slot.SessionKey);
            return slot;
        }

        private static TeleLapRef BestLap(List<TeleLapRef> laps, string sessionKey)
        {
            TeleLapRef best = null, fallback = null;
            foreach (var l in laps)
            {
                if (sessionKey != null && l.SessionKey != sessionKey) continue;
                if (l.IsClean && (best == null || l.LapSec < best.LapSec)) best = l;
                if (l.Lap.IsComplete && (fallback == null || l.LapSec < fallback.LapSec)) fallback = l;
            }
            return best ?? fallback;
        }

        private void AssignColors()
        {
            var used = new HashSet<string>();
            foreach (var s in _slots)
            {
                string hex = s.Driver.ColorHex;
                if (used.Contains(hex))
                    foreach (var c in ExtraColors) if (!used.Contains(c)) { hex = c; break; }
                used.Add(hex);
                s.Color = (Color)ColorConverter.ConvertFromString(hex);
            }
        }

        private void SyncPresets()
        {
            _presets.Clear();
            foreach (var s in _slots)
                _presets.Add(new Preset
                {
                    DriverKey     = s.Driver.Key,
                    SessionFileId = s.Lap != null && s.SessionKey != null && s.Lap.Session != null ? s.Lap.Session.FileId : null,
                    LapNum        = s.Lap != null && s.SessionKey != null ? s.Lap.LapNum : 0,
                });
        }

        // ─── Track model ──────────────────────────────────────────────────────

        private TrackModel BuildModel()
        {
            var known = new List<TeleLapRef>();
            foreach (var kv in _laps) known.AddRange(kv.Value);
            return TelemetryService.TrackModelFor(_circuit, known);
        }

        // ─── Layout ───────────────────────────────────────────────────────────

        private UIElement BuildLayout()
        {
            var root = new DockPanel();

            _add.Click += (s, e) =>
            {
                _slots.Add(CreateSlot(_slots.Count > 0 ? _slots[0].Driver : _drivers[0], new Preset()));
                _open = _slots[_slots.Count - 1];   // straight to choosing it
                Reload(true);
            };
            var title = Ui.PanelTitle("Télémétrie", null, _add);
            DockPanel.SetDock(title, Dock.Top);
            root.Children.Add(title);

            // Map header: what the map does and the enlarge button, right on top of it
            var mapHeader = new DockPanel { Margin = new Thickness(4, 2, 2, 4) };
            DockPanel.SetDock(_btnLarge, Dock.Right);
            mapHeader.Children.Add(_btnLarge);
            mapHeader.Children.Add(_mapHint);
            var mapDock = new DockPanel();
            DockPanel.SetDock(mapHeader, Dock.Top);
            mapDock.Children.Add(mapHeader);
            mapDock.Children.Add(_map);
            _mapHost.Child = mapDock;
            _side.Children.Add(_cornerPanel);
            DockPanel.SetDock(_readout, Dock.Top);
            _chartHost.Children.Add(_readout);
            _chartHost.Children.Add(_chart);
            _sideScroll.Content = _side;
            root.Children.Add(_center);

            _btnLarge.SetResourceReference(StyleProperty, "SmallBtn");
            _btnLarge.Click += (s, e) => { _large = !_large; ApplyLayout(); };

            BuildMenu();
            ApplyLayout();
            return root;
        }

        /// <summary>
        /// Normal: curves with the map in the side column. Large map: the map takes the top of the
        /// screen, the curves stay below it, still synchronised.
        /// </summary>
        private void ApplyLayout()
        {
            _center.Children.Clear();
            _center.RowDefinitions.Clear();
            _center.ColumnDefinitions.Clear();
            _side.Children.Remove(_mapHost);

            _center.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _center.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(310) });
            var scroll = _sideScroll;
            Grid.SetColumn(scroll, 1);
            Grid.SetRowSpan(scroll, 1);

            if (_large)
            {
                _center.RowDefinitions.Add(new RowDefinition { Height = new GridLength(3, GridUnitType.Star) });
                _center.RowDefinitions.Add(new RowDefinition { Height = new GridLength(2, GridUnitType.Star), MinHeight = 200 });
                _mapHost.Height = double.NaN;
                _mapHost.Margin = new Thickness(0, 0, 0, 8);
                _center.Children.Add(_mapHost);
                Grid.SetRow(_chartHost, 1); Grid.SetRow(_empty, 1);
                Grid.SetRowSpan(scroll, 2);
            }
            else
            {
                _mapHost.Height = 290;
                _mapHost.Margin = new Thickness(0);
                _side.Children.Insert(0, _mapHost);
                Grid.SetRow(_chartHost, 0); Grid.SetRow(_empty, 0);
            }
            _center.Children.Add(_chartHost);
            _center.Children.Add(_empty);
            _center.Children.Add(scroll);

            _map.IsLarge = _large;
            _map.InvalidateVisual();
            BuildMenu();
            _chart.SetVisible(VisibleList());
            _btnLarge.Content = _large ? "⤡ Réduire" : "⤢ Agrandir";
            _mapHint.Text = "Carte";
        }

        private void ZoomOnCorner(double dist)
        {
            var c = _model != null ? _model.CornerAt(dist) : null;
            if (c != null) _chart.SetView(c.Start - 120, c.End + 60);
            else _chart.SetView(dist - 150, dist + 150);
        }

        private void BuildMenu()
        {
            Menu.Children.Clear();
            Menu.Children.Add(Ui.MenuLine());
            Menu.Children.Add(Ui.MenuLabel("Courbes"));
            foreach (var c in TelemetryChart.Channels)
            {
                var channel = c;
                if (c == TeleChannel.Heart && !_hasHeart) continue;
                Ui.MenuSwitch(Menu, TelemetryChart.Title(c).Split(' ')[0], null, Visible.Contains(c), on =>
                {
                    if (on) Visible.Add(channel); else Visible.Remove(channel);
                    _chart.SetVisible(VisibleList());
                });
            }
            if (!_hasHeart) return;
            // The heart rate on the map, in place of the lap's colour
            Menu.Children.Add(Ui.MenuLine());
            Ui.MenuSwitch(Menu, "Cardio sur la carte", "Colore le premier tour avec cardio selon le BPM : vert calme, rouge tendu", _heatMap, on => { _heatMap = on; Reload(true); });
        }

        private List<TeleChannel> VisibleList()
        {
            var list = new List<TeleChannel>();
            foreach (var c in TelemetryChart.Channels)
                if (Visible.Contains(c) && (c != TeleChannel.Heart || _hasHeart)) list.Add(c);   // no empty heart lane
            return list;
        }

        private Slot _open;   // the lap being chosen: its lists are under its line

        /// <summary>Under a lap's line: whose lap, which session, which lap.</summary>
        private UIElement BuildChoice(Slot slot)
        {
            _building = true;
            var grid = new Grid { Margin = new Thickness(8, 2, 8, 8) };
            foreach (var w in new[] { 1.0, 2.2, 1.6 }) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w, GridUnitType.Star) });

            // Driver
            var cbDriver = Combo(0);
            foreach (var d in _drivers) cbDriver.Items.Add(new Item { Value = d, Text = d.DbPath == null ? d.Name + " (moi)" : d.Name });
            cbDriver.SelectedIndex = _drivers.IndexOf(slot.Driver);
            cbDriver.SelectionChanged += (s, e) =>
            {
                if (_building) return;
                slot.Driver = (DriverView)((Item)cbDriver.SelectedItem).Value;
                slot.SessionKey = null; slot.Note = null;
                slot.Lap = BestLap(_laps[slot.Driver.Key], null);
                Reload(true);
            };
            grid.Children.Add(cbDriver);

            var laps = _laps[slot.Driver.Key];

            // Session
            var cbSession = Combo(1);
            cbSession.Items.Add(new Item { Value = null, Text = "Toutes les sessions  ·  meilleurs tours" });
            var sessions = new List<TeleLapRef>();
            var seen = new HashSet<string>();
            foreach (var l in laps) if (seen.Add(l.SessionKey)) sessions.Add(l);
            sessions.Sort((a, b) => b.Date.CompareTo(a.Date));
            int selSession = 0;
            foreach (var s in sessions)
            {
                var best = BestLap(laps, s.SessionKey);
                int count = laps.FindAll(l => l.SessionKey == s.SessionKey).Count;
                cbSession.Items.Add(new Item
                {
                    Value = s.SessionKey,
                    Text = string.Format("{0}  ·  {1} tours{2}", s.SessionLabel, count,
                                         best != null ? "  ·  " + Fmt.LapSec(best.LapSec) : ""),
                });
                if (s.SessionKey == slot.SessionKey) selSession = cbSession.Items.Count - 1;
            }
            cbSession.SelectedIndex = selSession;
            cbSession.SelectionChanged += (s, e) =>
            {
                if (_building || cbSession.SelectedItem == null) return;
                slot.SessionKey = (string)((Item)cbSession.SelectedItem).Value;
                slot.Note = null;
                slot.Lap = BestLap(_laps[slot.Driver.Key], slot.SessionKey);
                Reload(true);
            };
            grid.Children.Add(cbSession);

            // Lap
            var cbLap = Combo(2);
            var lapItems = LapItems(laps, slot.SessionKey);
            int selLap = -1;
            foreach (var it in lapItems)
            {
                cbLap.Items.Add(it);
                if (it.Value == slot.Lap) selLap = cbLap.Items.Count - 1;
            }
            cbLap.SelectedIndex = selLap;
            cbLap.IsEnabled = lapItems.Count > 0;
            cbLap.SelectionChanged += (s, e) =>
            {
                if (_building || cbLap.SelectedItem == null) return;
                slot.Lap = (TeleLapRef)((Item)cbLap.SelectedItem).Value;
                slot.Note = null;
                Reload(true);
            };
            grid.Children.Add(cbLap);

            _building = false;
            return grid;
        }

        private static ComboBox Combo(int column)
        {
            var cb = new ComboBox { Height = 26, FontSize = 12, Margin = new Thickness(column == 0 ? 0 : 8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                                    MaxDropDownHeight = 420 };
            Grid.SetColumn(cb, column);
            return cb;
        }

        /// <summary>
        /// One session: every lap in order, flagged. All sessions: clean laps from the fastest
        /// (a full history would be thousands of laps).
        /// </summary>
        private static List<Item> LapItems(List<TeleLapRef> laps, string sessionKey)
        {
            var items = new List<Item>();
            if (sessionKey == null)
            {
                var clean = laps.FindAll(l => l.IsClean);
                clean.Sort((a, b) => a.LapSec.CompareTo(b.LapSec));
                for (int i = 0; i < clean.Count && i < 300; i++)
                {
                    var l = clean[i];
                    items.Add(new Item
                    {
                        Value = l,
                        Text = string.Format("{0}{1}   T{2} · {3}", Fmt.LapSec(l.LapSec), i == 0 ? " ★" : "", l.LapNum, l.SessionLabel),
                    });
                }
                return items;
            }
            var list = laps.FindAll(l => l.SessionKey == sessionKey);
            list.Sort((a, b) => a.LapNum.CompareTo(b.LapNum));
            var best = BestLap(laps, sessionKey);
            foreach (var l in list)
            {
                var remark = l.Remark;
                string time = remark == "invalide" ? "(" + Fmt.LapSec(l.LapSec) + ")" : Fmt.LapSec(l.LapSec);
                items.Add(new Item
                {
                    Value = l,
                    Text = string.Format("T{0,-3}  {1}{2}{3}", l.LapNum, time, l == best ? "  ★" : "",
                                         remark != null ? "   " + remark : ""),
                });
            }
            return items;
        }

        // ─── Data ─────────────────────────────────────────────────────────────

        private void Reload(bool keepView)
        {
            AssignColors();
            SyncPresets();

            var traces = new List<TelemetryChart.Trace>();
            foreach (var s in _slots)
            {
                s.Trace = null;
                if (s.Lap == null) continue;
                try { s.Trace = TelemetryService.LoadTrace(s.Lap); }
                catch (Exception ex)
                {
                    SimHub.Logging.Current.Warn("[TeamPace] Trace load: " + ex.Message);
                    continue;
                }
                // The heart rate recorded live on that lap, along the trace
                s.Heart = null;
                try { s.Heart = HeartData.AlongTrace(HeartData.ForLap(s.Lap), s.Trace); }
                catch (Exception ex) { SimHub.Logging.Current.Warn("[TeamPace] Heart rate on the trace: " + ex.Message); }
                traces.Add(new TelemetryChart.Trace { Data = s.Trace, Color = s.Color, Heart = s.Heart });
            }
            bool heart = traces.Exists(t => t.Heart != null);
            if (heart != _hasHeart) { _hasHeart = heart; BuildMenu(); }

            // Time gap to the first lap, at each of its points
            if (traces.Count > 0)
            {
                var reference = traces[0].Data;
                for (int k = 1; k < traces.Count; k++)
                {
                    var other = traces[k].Data;
                    var delta = new float[reference.N];
                    for (int i = 0; i < reference.N; i++)
                    {
                        double t = other.TimeAt(reference.DistAt(i));
                        delta[i] = double.IsNaN(t) ? float.NaN : (float)(t - reference.Time[i]);
                    }
                    traces[k].Delta = delta;
                }
            }

            bool any = false;
            foreach (var kv in _laps) any |= kv.Value.Count > 0;
            _empty.Visibility = traces.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            _empty.Text = any
                ? "Cliquez sur un nom ci-dessus pour choisir un tour."
                : "Aucune télémétrie sur ce circuit pour les pilotes affichés.\n\nLMU enregistre la télémétrie de chaque relais : cliquez sur « ⟳ Tout mettre à jour » " +
                  "pour l'extraire et récupérer celle de vos coéquipiers. Elle est aussi extraite automatiquement à la fin de chaque session.";
            _chart.Visibility = traces.Count == 0 ? Visibility.Hidden : Visibility.Visible;

            _chart.SetData(traces, VisibleList(), keepView);
            _chart.SetTrack(_model);

            var lines = new List<TrackMap.Line>();
            double length = _model != null ? _model.Length : 0;
            bool heated = false;
            foreach (var s in _slots)
            {
                if (s.Trace == null) continue;
                var line = MapLine(s);
                if (_heatMap && !heated && s.Heart != null)
                {
                    // Coloured by the heart rate, between its own lowest and highest values
                    line.Heat = s.Heart;
                    line.HeatLo = double.MaxValue; line.HeatHi = double.MinValue;
                    foreach (var v in s.Heart) if (!float.IsNaN(v)) { line.HeatLo = Math.Min(line.HeatLo, v); line.HeatHi = Math.Max(line.HeatHi, v); }
                    heated = true;
                }
                lines.Add(line);
                if (_model == null) length = Math.Max(length, s.Trace.DistAt(s.Trace.N - 1));
            }
            _map.SetData(_model, lines, length);
            _map.SetView(_chart.ViewStart, _chart.ViewEnd);
            UpdateCorners();
            BuildReadout();
        }

        /// <summary>Lap line on the map: centre line + lateral offset when the track model allows it.</summary>
        private TrackMap.Line MapLine(Slot s)
        {
            var t = s.Trace;
            var line = new TrackMap.Line { Color = s.Color, Trace = t, X = new double[t.N], Y = new double[t.N] };
            for (int i = 0; i < t.N; i++)
            {
                if (_model != null && t.HasLateral) _model.Position(t.DistAt(i), t.Lateral[i], out line.X[i], out line.Y[i]);
                else { line.X[i] = t.X[i]; line.Y[i] = t.Y[i]; }
            }
            TrackMap.FindMarkers(t, out line.BrakeIdx, out line.GasIdx);
            return line;
        }

        // ─── Corners ──────────────────────────────────────────────────────────

        /// <summary>
        /// Time gained or lost on the reference in each corner: the lap is split halfway between
        /// corners, so the corner times add up to the lap gap.
        /// </summary>
        private void UpdateCorners()
        {
            _cornerPanel.Children.Clear();
            _cornerRows.Clear();
            var refSlot = _slots.Count > 0 && _slots[0].Trace != null ? _slots[0] : null;
            if (_model == null || _model.Corners.Count == 0 || refSlot == null) return;

            var others = _slots.FindAll(x => x != refSlot && x.Trace != null);
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0, 0, 6) };
            head.Children.Add(Ui.T("Virages", 14, Ui.Text, FontWeights.SemiBold));
            head.Children.Add(Ui.HelpMark(others.Count > 0 ? "Temps gagné (vert) ou perdu (rouge) face au premier tour. Clic sur un virage : zoom." : "Temps de passage. Clic sur un virage : zoom."));
            _cornerPanel.Children.Add(head);

            var sectors = _model.CornerSectors();
            for (int i = 0; i < _model.Corners.Count; i++)
            {
                var c = _model.Corners[i];
                double a = sectors[i].Key, b = Math.Min(sectors[i].Value, refSlot.Trace.DistAt(refSlot.Trace.N - 1));
                foreach (var o in others) b = Math.Min(b, o.Trace.DistAt(o.Trace.N - 1));
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
                foreach (var o in (others.Count > 0 ? others : new List<Slot> { refSlot }))
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                grid.Children.Add(new TextBlock
                {
                    Text = string.Format(Inv, "{0}  {1}  {2:0}°", c.Name, c.Left ? "gauche" : "droite", c.Angle),
                    FontSize = 12, Foreground = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
                });
                int col = 1;
                double tr = refSlot.Trace.TimeAt(b) - refSlot.Trace.TimeAt(a);
                foreach (var o in (others.Count > 0 ? others : new List<Slot> { refSlot }))
                {
                    var cell = new TextBlock { FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right };
                    if (o == refSlot)
                    {
                        cell.Text = double.IsNaN(tr) ? "—" : string.Format(Inv, "{0:0.00} s", tr);
                        cell.Foreground = new SolidColorBrush(o.Color);
                    }
                    else
                    {
                        double to = o.Trace.TimeAt(b) - o.Trace.TimeAt(a);
                        double gap = to - tr;
                        cell.Text = double.IsNaN(gap) ? "—" : string.Format(Inv, "{0}{1:0.00}", gap >= 0 ? "+" : "−", Math.Abs(gap));
                        cell.Foreground = new SolidColorBrush(double.IsNaN(gap) ? Color.FromArgb(120, 255, 255, 255)
                                          : gap > 0.02 ? Color.FromRgb(0xEF, 0x9A, 0x9A)
                                          : gap < -0.02 ? Color.FromRgb(0x66, 0xBB, 0x6A) : Color.FromArgb(200, 255, 255, 255));
                        cell.ToolTip = o.Driver.Name + " · T" + o.Lap.LapNum;
                    }
                    Grid.SetColumn(cell, col++);
                    grid.Children.Add(cell);
                }

                var row = new Border
                {
                    Child = grid, Padding = new Thickness(6, 2, 6, 2), CornerRadius = new CornerRadius(3), Cursor = Cursors.Hand,
                    Background = Brushes.Transparent, Tag = c,
                    ToolTip = string.Format(Inv, "{0} : de {1:0} à {2:0} m, rayon mini ≈ {3:0} m  ·  clic : zoom", c.Name, c.Start, c.End, c.MinRadius),
                };
                var corner = c;
                row.MouseLeftButtonDown += (sender, e) => { _chart.SetView(corner.Start - 120, corner.End + 60); e.Handled = true; };
                _cornerRows.Add(row);
                _cornerPanel.Children.Add(row);
            }
        }

        private void HighlightCorner(double dist)
        {
            var current = double.IsNaN(dist) || _model == null ? null : _model.CornerAt(dist);
            foreach (var row in _cornerRows)
                row.Background = row.Tag == current ? new SolidColorBrush(Color.FromArgb(36, 255, 200, 87)) : Brushes.Transparent;
        }

        // ─── The laps, and the values under the mouse ─────────────────────────

        private static readonly string[] Heads = { "Écart", "Vitesse", "Rapport", "Accél.", "Frein", "Volant", "Régime", "Placement", "Cardio" };
        private static readonly double[] HeadWidths = { 86, 86, 64, 64, 64, 68, 72, 88, 70 };
        private static readonly int[] DropOrder = { 6, 5, 7, 2, 8, 4, 3 };   // the values that go away when the room is short
        private readonly Dictionary<Slot, TextBlock[]> _values = new Dictionary<Slot, TextBlock[]>();
        private TextBlock _where;

        /// <summary>One line per lap: its name (a click opens its lists), then the values under the mouse.</summary>
        private void BuildReadout()
        {
            _readout.Children.Clear();
            _readout.RowDefinitions.Clear();
            _values.Clear();
            if (_readout.ColumnDefinitions.Count == 0)
            {
                for (int c = 0; c < Heads.Length + 2; c++) _readout.ColumnDefinitions.Add(new ColumnDefinition());
                _readout.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
                _readout.ColumnDefinitions[Heads.Length + 1].Width = new GridLength(30);
                _readout.SizeChanged += (s, e) => FitReadout();
            }
            FitReadout();
            _add.Visibility = _slots.Count < MaxSlots ? Visibility.Visible : Visibility.Collapsed;

            _readout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var bg = new Border { Background = Ui.Panel, CornerRadius = new CornerRadius(7) };
            Grid.SetColumnSpan(bg, Heads.Length + 2);
            _readout.Children.Add(bg);
            _where = Ui.T("", 12, Ui.Muted);
            AddCell(_where, 0, 0);
            for (int c = 0; c < Heads.Length; c++) AddCell(Right(Ui.T(Heads[c], 12, Ui.Faint)), 0, c + 1);

            int row = 1;
            foreach (var slot in _slots)
            {
                var s = slot;
                _readout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                AddCell(NameOf(s), row, 0);
                var vals = new TextBlock[Heads.Length];
                for (int k = 0; k < Heads.Length; k++) AddCell(Right(vals[k] = Ui.T("", 15, Ui.Text, FontWeights.SemiBold)), row, k + 1);
                _values[s] = vals;
                if (_slots.Count > 1)
                {
                    var remove = new TextBlock { Text = "✕", FontSize = 12, Foreground = Ui.Faint, Cursor = Cursors.Hand, ToolTip = "Retirer ce tour", HorizontalAlignment = HorizontalAlignment.Center };
                    remove.MouseLeftButtonDown += (snd, e) => { _slots.Remove(s); Reload(true); e.Handled = true; };
                    AddCell(remove, row, Heads.Length + 1);
                }
                row++;
                if (_open != s) continue;
                _readout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var choice = BuildChoice(s);
                Grid.SetRow(choice, row); Grid.SetColumnSpan(choice, Heads.Length + 2);
                _readout.Children.Add(choice);
                row++;
            }
            Grid.SetRowSpan(bg, row);
            UpdateReadout(double.NaN);
        }

        private static TextBlock Right(TextBlock t) { t.HorizontalAlignment = HorizontalAlignment.Right; return t; }

        private void FitReadout()
        {
            var hidden = new HashSet<int>();
            if (!_hasHeart) hidden.Add(8);
            double need = 250;
            for (int k = 0; k < Heads.Length; k++) if (!hidden.Contains(k)) need += HeadWidths[k];
            foreach (var k in DropOrder)
                if (_readout.ActualWidth > 0 && need > _readout.ActualWidth && hidden.Add(k)) need -= HeadWidths[k];
            for (int k = 0; k < Heads.Length; k++) _readout.ColumnDefinitions[k + 1].Width = new GridLength(hidden.Contains(k) ? 0 : HeadWidths[k]);
        }

        private FrameworkElement NameOf(Slot s)
        {
            var brush = Ui.Frozen(s.Color);
            var line = new DockPanel { LastChildFill = false };
            var arrow = Ui.T(_open == s ? "▴" : "▾", 12, Ui.Muted);
            arrow.Margin = new Thickness(8, 0, 0, 0);
            var text = Ui.T(s.Driver.Name + (s.Lap != null ? "  ·  " + Fmt.LapSec(s.Lap.LapSec) + "  ·  tour " + s.Lap.LapNum
                : _laps[s.Driver.Key].Count == 0 ? "  ·  aucune télémétrie" : "  ·  aucun tour"), 13, brush, FontWeights.SemiBold);
            line.Children.Add(text);
            DockPanel.SetDock(arrow, Dock.Left);
            line.Children.Add(arrow);
            var name = new Border
            {
                BorderBrush = brush, BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(8, 3, 4, 3), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = line,
                ToolTip = (s.Lap != null ? s.Lap.SessionLabel + (s.Lap.Remark != null ? "  ·  " + s.Lap.Remark : "") + "\n" : "") + (string.IsNullOrEmpty(s.Note) ? "" : s.Note + "\n") + "Clic : choisir un autre tour",
            };
            name.MouseLeftButtonDown += (snd, e) => { _open = _open == s ? null : s; BuildReadout(); e.Handled = true; };
            return name;
        }

        private void UpdateReadout(double dist)
        {
            if (_where == null) return;
            bool cursor = !double.IsNaN(dist);
            _where.Text = cursor ? string.Format(Inv, "À {0:0} m", dist) : "";
            var reference = _slots.Find(x => x.Trace != null);
            foreach (var kv in _values)
            {
                var s = kv.Key;
                var t = s.Trace;
                var vals = new string[Heads.Length];
                double gap = double.NaN;
                if (t != null && cursor && dist >= t.FirstDist && dist <= t.DistAt(t.N - 1))
                {
                    int i = t.IndexAt(dist);
                    gap = t.TimeAt(dist) - reference.Trace.TimeAt(dist);
                    vals[1] = string.Format(Inv, "{0:0} km/h", t.Speed[i]);
                    vals[2] = t.Gear[i] < 0 ? "R" : t.Gear[i] == 0 ? "N" : t.Gear[i].ToString(Inv);
                    vals[3] = string.Format(Inv, "{0:0} %", t.Throttle[i]);
                    vals[4] = string.Format(Inv, "{0:0} %", t.Brake[i]);
                    vals[5] = string.Format(Inv, "{0:+0;-0;0} %", t.Steer[i]);
                    vals[6] = string.Format(Inv, "{0:0}", t.Rpm[i]);
                    if (t.HasLateral) vals[7] = string.Format(Inv, "{0:0.0} m {1}", Math.Abs(t.Lateral[i]), t.Lateral[i] > 0 ? "dr." : "g.");
                    if (s.Heart != null && !float.IsNaN(s.Heart[i])) vals[8] = string.Format(Inv, "♥ {0:0}", s.Heart[i]);
                }
                else if (t != null && !cursor)
                {
                    // Over the whole lap
                    gap = s.Lap.LapSec - reference.Lap.LapSec;
                    float top = 0;
                    for (int i = 0; i < t.N; i++) top = Math.Max(top, t.Speed[i]);
                    vals[1] = string.Format(Inv, "max {0:0}", top);
                    if (s.Heart != null)
                    {
                        float hmax = 0;
                        foreach (var v in s.Heart) if (!float.IsNaN(v)) hmax = Math.Max(hmax, v);
                        vals[8] = string.Format(Inv, "max {0:0}", hmax);
                    }
                }
                if (s == reference) vals[0] = _slots.Count > 1 ? "réf." : "";
                else if (!double.IsNaN(gap)) vals[0] = string.Format(Inv, "{0}{1:0.000}", gap >= 0 ? "+" : "−", Math.Abs(gap));
                kv.Value[0].Foreground = s == reference ? Ui.Muted : gap > 0 ? Ui.Red : Ui.Green;
                for (int k = 0; k < Heads.Length; k++) kv.Value[k].Text = vals[k] ?? "";
            }
        }

        private void AddCell(FrameworkElement e, int row, int col)
        {
            e.Margin = new Thickness(col == 0 ? 8 : 4, row == 0 ? 6 : 2, 4, 4);
            e.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(e, row); Grid.SetColumn(e, col);
            _readout.Children.Add(e);
        }
    }
}
