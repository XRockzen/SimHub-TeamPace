using System;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// The race band, drawn by hand at 760 × 150 (scaled by its host): one page at a time, chosen
    /// with the wheel buttons. Made to be read at a glance: one large figure per page, no title.
    /// The rail on the left says which page is shown; what button B does shows for a moment when
    /// it changes something. Everything comes from <see cref="OverlayService"/>.
    /// </summary>
    internal class OverlayView : OverlayCanvas
    {
        public const double W = OverlaySettings.BaseWidth, H = OverlaySettings.BaseHeight;
        private const double L = 26, R = W - 18, Top = 14, Bottom = H - 14;   // the room of the pages

        private static readonly Brush Gas = Green, Brk = Red, GasFill = B(30, 0x4C, 0xD0, 0x7D), BrkFill = B(80, 0xFF, 0x6B, 0x5E), RailOff = B(50, 255, 255, 255), AmberSoft = B(40, 0xFF, 0xC8, 0x57);
        private static readonly Pen GasPen = P(Gas, 2.5), BrkPen = P(Brk, 2.5), GhostGas = P(B(150, 0xFF, 0xFF, 0xFF), 1.8, true), GhostBrk = P(B(190, 0xFF, 0xB0, 0xA8), 1.8, true);
        private static readonly Pen GridPen = P(B(22, 255, 255, 255), 1);

        private readonly List<Point> _a = new List<Point>(), _b = new List<Point>(), _c = new List<Point>(), _d = new List<Point>();

        /// <summary>The page to show whatever the session, for the preview of the settings; -1: the one being driven.</summary>
        public int PreviewPage = -1;

        public OverlayView() : base(W, H) { }

        protected override void OnRender(DrawingContext dc)
        {
            var s = OverlaySettings.Current;
            Panel(dc, s.Opacity, 12);
            var page = (OverlayPage)(PreviewPage >= 0 ? PreviewPage : Math.Max(0, OverlayService.CurrentPage));
            Rail(dc, s, page);
            switch (page)
            {
                case OverlayPage.Telemetry: Telemetry(dc, s); break;
                case OverlayPage.Coaching:  Coaching(dc, s); break;
                case OverlayPage.Race:      Race(dc); break;
                default:                    Plan(dc); break;
            }
            if (EditMode) Pill(dc, PlaceHint, W / 2, 6, Amber, Dark);
            else Notice(dc, s, page);
        }

        // ─── Common ───────────────────────────────────────────────────────────

        /// <summary>One segment per page of the session, the current one lit.</summary>
        private void Rail(DrawingContext dc, OverlaySettings s, OverlayPage page)
        {
            int n = 0;
            for (int p = 0; p < 4; p++) if (InRail(s, p)) n++;
            if (n < 2) return;
            double h = (Bottom - Top - (n - 1) * 5) / n, y = Top;
            for (int p = 0; p < 4; p++)
            {
                if (!InRail(s, p)) continue;
                dc.DrawRoundedRectangle(p == (int)page ? Blue : RailOff, null, new Rect(9, y, 4, h), 2, 2);
                y += h + 5;
            }
        }

        private bool InRail(OverlaySettings s, int p) { return PreviewPage >= 0 || s.Shows(OverlayService.Session, (OverlayPage)p); }

        private int _wasPage = -1;
        private bool _wasGhost, _wasVoice;
        private string _wasReference, _notice;
        private double _noticeEnd = double.NegativeInfinity;

        /// <summary>For two seconds after a wheel button: the page, or what button B just changed.</summary>
        private void Notice(DrawingContext dc, OverlaySettings s, OverlayPage page)
        {
            if (PreviewPage >= 0) return;
            string reference = s.Reference + "|" + s.ReferenceDriver;
            if (_wasPage >= 0)
            {
                string text = _wasPage != (int)page ? OverlaySettings.PageName(page) + "  ·  B : " + (page == OverlayPage.Telemetry ? "fantôme" : page == OverlayPage.Coaching ? "voix" : page == OverlayPage.Race ? "arrêt suivant" : "référence")
                            : _wasGhost != s.Ghost ? (s.Ghost ? "Fantôme affiché" : "Fantôme masqué")
                            : _wasVoice != s.Voice ? (s.Voice ? "Voix activée" : "Voix coupée")
                            : _wasReference != reference ? OverlaySettings.ReferenceName(s.Reference, s.ReferenceDriver)
                            : null;
                if (text != null) { _notice = text; _noticeEnd = OverlayService.Now + 2; }
            }
            _wasPage = (int)page; _wasGhost = s.Ghost; _wasVoice = s.Voice; _wasReference = reference;
            if (OverlayService.Now < _noticeEnd) Pill(dc, _notice, W / 2, H - 34, Blue, White);
        }

        private void Center(DrawingContext dc, string text) { Fit(dc, text, (L + R) / 2, 81, 17, R - L, Muted, false, 2); }

        // ─── 1. Telemetry ─────────────────────────────────────────────────────

        private void Telemetry(DrawingContext dc, OverlaySettings s)
        {
            const double x0 = L, cw = 430;
            Func<double, double> yv = v => Bottom - 2 - Math.Max(0, Math.Min(100, v)) / 100 * (Bottom - Top - 4);
            dc.DrawLine(GridPen, new Point(x0, yv(100)), new Point(x0 + cw, yv(100)));
            dc.DrawLine(GridPen, new Point(x0, yv(0)), new Point(x0 + cw, yv(0)));

            // The last seconds, newest on the right; one point per pixel at most
            _a.Clear(); _b.Clear(); _c.Clear(); _d.Clear();
            double now = OverlayService.Now, win = s.WindowSec, lastX = double.MaxValue;
            int head = OverlayService.Head, count = OverlayService.Count;
            for (int k = 0; k < count; k++)
            {
                int i = (head - 1 - k + OverlayService.Cap) % OverlayService.Cap;
                double age = now - OverlayService.RingT[i];
                if (age > win || age < -1) break;
                double x = x0 + cw * (1 - Math.Max(0, age) / win);
                if (lastX - x < 1 && k > 0) continue;
                lastX = x;
                _a.Add(new Point(x, yv(OverlayService.RingThr[i])));
                _b.Add(new Point(x, yv(OverlayService.RingBrk[i])));
                _c.Add(new Point(x, yv(OverlayService.RingGThr[i])));
                _d.Add(new Point(x, yv(OverlayService.RingGBrk[i])));
            }
            bool ghost = s.Ghost && (OverlayService.Reference != null || OverlayService.Demo);
            Poly(dc, _a, GasPen, GasFill, yv(0));
            Poly(dc, _b, BrkPen, BrkFill, yv(0));
            if (ghost)
            {
                Poly(dc, _c, GhostGas, null, 0);
                Poly(dc, _d, GhostBrk, null, 0);
            }

            // Pedals, gear, speed. Numbers calm down (smoothed, shown 4 times a second), as on a dashboard
            Smooth();
            Pedal(dc, 470, OverlayService.Brake, Brk);
            Pedal(dc, 488, OverlayService.Throttle, Gas);
            string speed = double.IsNaN(_sSpeed) ? "—" : _sSpeed.ToString("0", Fr);
            if (!ghost)
            {
                // Without the ghost: the car only, nothing compared
                T(dc, OverlayService.Gear, 560, 111, 100, White, true, 2);
                T(dc, speed, R, 96, 58, White, true, 1);
                T(dc, "km/h", R, 118, 16, Muted, false, 1);
                return;
            }

            const double gx = 552;
            T(dc, OverlayService.Gear, gx, 76, 74, White, true, 2);
            T(dc, speed, gx, 112, 27, White, true, 2);
            double ds = _sSpeed - _sRefSpeed;
            if (OverlayService.RefGear > 0 && OverlayService.RefGear.ToString() != OverlayService.Gear) T(dc, "réf. en " + OverlayService.RefGear, gx, 133, 15, Amber, true, 2);
            else if (!double.IsNaN(ds)) T(dc, Math.Abs(ds) < 1.5 ? "= réf." : Signed(ds, "0") + " km/h", gx, 133, 15, Math.Abs(ds) < 1.5 ? Muted : ds > 0 ? Green : Red, true, 2);

            // Right: the gap over the lap, large, then the corner's
            const double dx = 606;
            if (OverlayService.Reference == null && !OverlayService.Demo) return;
            T(dc, double.IsNaN(_sDelta) ? "—" : Signed(_sDelta, "0.00"), R, 62, 50, GapBrush(_sDelta), true, 1);
            DeltaBar(dc, dx, 78, R - dx, _sDelta);
            if (!double.IsNaN(_sCorner))
            {
                Badge(dc, _shownCorner.ToString(), dx, 104, 30, Track, White);
                T(dc, Signed(_sCorner, "0.00"), R, 130, 30, GapBrush(_sCorner), true, 1);
            }
        }

        private static void Pedal(DrawingContext dc, double x, double v, Brush b)
        {
            dc.DrawRoundedRectangle(Track, null, new Rect(x, Top, 12, Bottom - Top), 4, 4);
            double f = Math.Max(0, Math.Min(100, v)) / 100 * (Bottom - Top);
            if (f > 0.5) dc.DrawRoundedRectangle(b, null, new Rect(x, Bottom - f, 12, f), 4, 4);
        }

        /// <summary>From the middle: left and green when ahead, right and red when behind, one second at the ends.</summary>
        private static void DeltaBar(DrawingContext dc, double x, double y, double w, double v)
        {
            dc.DrawRoundedRectangle(Track, null, new Rect(x, y, w, 10), 5, 5);
            double mid = x + w / 2;
            if (!double.IsNaN(v))
            {
                double f = Math.Min(1, Math.Abs(v)) * w / 2;
                if (f > 0.5) dc.DrawRoundedRectangle(v <= 0 ? Green : Red, null, new Rect(v <= 0 ? mid - f : mid, y, f, 10), Math.Min(5, f / 2), 5);
            }
            dc.DrawRectangle(White, null, new Rect(mid - 1, y - 3, 2, 16));
        }

        // ─── Calm numbers: smoothed over about half a second, redrawn 4 times a second ─────

        private double _last = double.NaN, _nextShow;
        private double _fDelta = double.NaN, _fCorner = double.NaN, _fSpeed = double.NaN, _fRefSpeed = double.NaN;
        private double _sDelta = double.NaN, _sCorner = double.NaN, _sSpeed = double.NaN, _sRefSpeed = double.NaN;
        private int _corner = -1, _shownCorner;

        private void Smooth()
        {
            double now = OverlayService.Now;
            double dt = double.IsNaN(_last) ? 1 : Math.Max(0, Math.Min(1, now - _last));
            _last = now;
            _fDelta = Ema(_fDelta, OverlayService.Delta, dt, 0.6);
            if (OverlayService.CornerNumber != _corner) { _corner = OverlayService.CornerNumber; _fCorner = double.NaN; }   // a new corner starts from its own gap
            _fCorner = Ema(_fCorner, OverlayService.CornerDelta, dt, 0.6);
            _fSpeed = Ema(_fSpeed, OverlayService.Speed, dt, 0.2);
            _fRefSpeed = Ema(_fRefSpeed, OverlayService.RefSpeed, dt, 0.2);
            if (now < _nextShow) return;
            _nextShow = now + 0.25;
            _sDelta = _fDelta; _sCorner = _fCorner; _sSpeed = _fSpeed; _sRefSpeed = _fRefSpeed; _shownCorner = _corner;
        }

        private static double Ema(double filtered, double value, double dt, double tau)
        {
            if (double.IsNaN(value)) return double.NaN;
            if (double.IsNaN(filtered)) return value;
            return filtered + (value - filtered) * (1 - Math.Exp(-dt / tau));
        }

        private static void Poly(DrawingContext dc, List<Point> pts, Pen pen, Brush fill, double baseY)
        {
            if (pts.Count < 2) return;
            if (fill != null)
            {
                var area = new StreamGeometry();
                using (var c = area.Open())
                {
                    c.BeginFigure(new Point(pts[0].X, baseY), true, true);
                    c.PolyLineTo(pts, false, false);
                    c.LineTo(new Point(pts[pts.Count - 1].X, baseY), false, false);
                }
                area.Freeze();
                dc.DrawGeometry(fill, null, area);
            }
            var line = new StreamGeometry();
            using (var c = line.Open())
            {
                c.BeginFigure(pts[0], false, false);
                c.PolyLineTo(pts, true, true);
            }
            line.Freeze();
            dc.DrawGeometry(null, pen, line);
        }

        // ─── 2. Coaching ──────────────────────────────────────────────────────

        private const double BadgeSize = 84, CX = L + BadgeSize + 20;   // the corner, then what to do there

        private void Coaching(DrawingContext dc, OverlaySettings s)
        {
            var focus = OverlayService.Focus;
            if (focus.Count == 0)
            {
                Center(dc, OverlayService.Reference == null ? OverlayService.Status : "Pas de virage à travailler : il faut 3 tours propres avec télémétrie ici.");
                return;
            }
            var ap = OverlayService.Approach;
            var bi = OverlayService.Bilan;
            var nx = OverlayService.Next;
            double by = (H - BadgeSize) / 2;
            if (ap != null)
            {
                // One thing to do, and how far away: nothing else while braking comes up
                Badge(dc, ap.Corner.Number.ToString(), L, by, BadgeSize, Amber, Dark);
                double left = OverlayService.ApproachLeft, ann = s.AnnounceMeters;
                double dw = left > 0 ? T(dc, left.ToString("0", Fr) + " m", R, 62, 40, Amber, true, 1) : T(dc, "Freine", R, 62, 40, Red, true, 1);
                Fit(dc, ap.Message, CX, 62, 40, R - CX - Math.Max(dw, 110) - 20, White, true);
                double mark = double.IsNaN(ap.LastBrakePoint) || double.IsNaN(ap.RefBrake) ? double.NaN : Math.Max(0, Math.Min(1, 1 - (ap.RefBrake - ap.LastBrakePoint) / ann));
                Gauge(dc, CX, 88, R - CX, 16, 1 - left / ann, mark, left > 0 ? Amber : Red);
                if (!double.IsNaN(mark)) T(dc, "ton dernier freinage", CX + mark * (R - CX) + (mark > 0.5 ? 2 : -2), 130, 15, Muted, false, mark > 0.5 ? 1 : 0);
            }
            else if (bi != null)
            {
                double gap = bi.LastGap;
                Brush color = gap <= 0.02 ? Green : gap < 0.08 ? Amber : Red;
                Badge(dc, bi.Corner.Number.ToString(), L, by, BadgeSize, color, Dark);
                double hw = T(dc, gap <= 0.02 ? "Dans la référence" : Signed(gap, "0.00") + " s", CX, 62, 44, color, true);
                if (bi.Gaps.Count >= 2)
                {
                    double change = gap - bi.Gaps[bi.Gaps.Count - 2];
                    if (Math.Abs(change) >= 0.005)
                        Fit(dc, Math.Abs(change).ToString("0.00", CultureInfo.InvariantCulture) + (change < 0 ? " s de mieux" : " s de moins bien"), CX + hw + 16, 62, 19, 572 - CX - hw - 16, change < 0 ? Green : Red, true);
                }
                var parts = new List<string>();
                if (!double.IsNaN(bi.LastBrakePoint) && !double.IsNaN(bi.RefBrake))
                {
                    double db = bi.LastBrakePoint - bi.RefBrake;
                    parts.Add(Math.Abs(db) < 3 ? "freiné au bon endroit" : string.Format(Fr, "freiné {0:0} m trop {1}", Math.Abs(db), db > 0 ? "tard" : "tôt"));
                }
                if (!double.IsNaN(bi.LastMinSpeed)) parts.Add(string.Format(Fr, "{0:0} km/h à la corde, réf. {1:0}", bi.LastMinSpeed, bi.RefMinSpeed));
                for (int k = 0; k < parts.Count; k++) Fit(dc, parts[k], CX, 94 + k * 24, 18, 572 - CX, White);
                Trend(dc, bi);
            }
            else
            {
                Badge(dc, nx != null ? nx.Corner.Number.ToString() : "—", L, by, BadgeSize, Track, White);
                T(dc, nx != null ? string.Format(Fr, "Dans {0:0} m", OverlayService.NextIn) : "Virage suivant", CX, 62, 36, White, true);
                if (nx != null) Fit(dc, nx.Message, CX, 96, 22, 540 - CX, Amber, true);
                double y = Top;
                foreach (var f in focus) { Corner(dc, f, 572, y, R, f == nx); y += 42; }
            }
        }

        /// <summary>A corner being worked on: its number, its phase and the gap of the last pass.</summary>
        private void Corner(DrawingContext dc, OverlayFocus f, double x, double y, double right, bool current)
        {
            double g = f.LastGap;
            bool done = !double.IsNaN(g) && g <= 0.02;
            if (current) dc.DrawRoundedRectangle(AmberSoft, null, new Rect(x - 6, y - 3, right - x + 12, 40), 8, 8);
            Badge(dc, f.Corner.Number.ToString(), x, y + 2, 30, done ? Green : current ? Amber : Track, done || current ? Dark : White);
            T(dc, f.Phase, x + 40, y + 23, 16, current ? White : Muted);
            T(dc, double.IsNaN(g) ? "—" : done ? "✓" : Signed(g, "0.00"), right, y + 23, 18, done ? Green : current ? Amber : Muted, true, 1);
        }

        private void Trend(DrawingContext dc, OverlayFocus f)
        {
            const double x = 596, foot = 114;
            int n = Math.Min(5, f.Gaps.Count);
            double max = 0.05, step = (R - x) / 5;
            for (int k = 0; k < n; k++) max = Math.Max(max, Math.Abs(f.Gaps[f.Gaps.Count - n + k]));
            for (int k = 0; k < n; k++)
            {
                double g = f.Gaps[f.Gaps.Count - n + k];
                double h = Math.Max(5, Math.Min(1, Math.Abs(g) / max) * (foot - Top - 4));
                dc.PushOpacity(k == n - 1 ? 1 : 0.55);
                dc.DrawRoundedRectangle(g <= 0.02 ? Green : g < 0.08 ? Amber : Red, null, new Rect(x + (5 - n + k) * step, foot - h, step - 7, h), 4, 4);
                dc.Pop();
            }
            T(dc, "derniers passages", (x + R - 7) / 2, 134, 14, Muted, false, 2);
        }

        // ─── 3. Race ──────────────────────────────────────────────────────────

        private void Race(DrawingContext dc)
        {
            var race = OverlayService.Race;
            bool demo = OverlayService.Demo && (race == null || race.Sim == null);
            if (!demo && (race == null || race.Sim == null || race.Error != null))
            {
                Center(dc, race != null && race.Error != null ? race.Error : "Pas de plan pour ce circuit : créez-en un dans l'onglet Stratégie.");
                return;
            }
            int done = OverlayService.Lap - 1;
            StrategyEngine.StopPlan stop = null;
            int number = 0, planLap = 0;
            if (!demo)
            {
                var sim = OverlayService.LiveSim ?? race.Sim;   // recalculated at each lap once the race runs
                int j = sim.Stops.FindIndex(st => st.Lap > done);
                // The original plan, not recalculated yet: the next stop is the one after those made
                if (sim == race.Sim && OverlayService.RaceStops > 0 && OverlayService.IsRace) j = OverlayService.RaceStops < sim.Stops.Count ? Math.Max(j, OverlayService.RaceStops) : -1;
                if (j >= 0)
                {
                    j = Math.Min(sim.Stops.Count - 1, j + OverlayService.StopView);
                    stop = sim.Stops[j];
                    number = j + sim.FirstStop;
                    int b = number - race.Sim.FirstStop;
                    if (sim != race.Sim && b >= 0 && b < race.Sim.Stops.Count) planLap = race.Sim.Stops[b].Lap;
                }
            }
            const double c1 = L, c2 = 216, c3 = 412, c4 = 552;
            foreach (var x in new[] { c2, c3, c4 }) dc.DrawRectangle(Sep, null, new Rect(x - 18, Top + 4, 1, Bottom - Top - 8));

            // 1. Laps to the stop
            int toGo = demo ? 15 : stop != null ? Math.Max(0, stop.Lap - done) : 0;
            if (demo || stop != null)
            {
                T(dc, "Arrêt " + (demo ? 3 : number), c1, 32, 16, Muted);
                double w = T(dc, toGo.ToString(), c1, 98, 70, toGo <= 1 ? Red : toGo <= 3 ? Amber : White, true);
                T(dc, toGo > 1 ? "tours" : "tour", c1 + w + 8, 98, 20, Muted);
                bool moved = planLap > 0 && stop != null && planLap != stop.Lap;
                T(dc, demo ? "tour 29" : moved ? string.Format("tour {0}, prévu {1}", stop.Lap, planLap) : "tour " + stop.Lap, c1, 128, 17, moved ? Amber : Muted);
            }
            else
            {
                T(dc, "Dernier relais", c1, 32, 16, Muted);
                Fit(dc, "Jusqu'au", c1, 74, 32, c2 - c1 - 30, White, true);
                Fit(dc, "drapeau", c1, 108, 32, c2 - c1 - 30, White, true);
            }

            // 2. What is left in the tank and its margin: LMU's virtual energy first
            double ve = OverlayService.Energy, fuel = OverlayService.Fuel;
            bool energy = !demo && !double.IsNaN(ve) && race.Sim.EnergyMode;
            double tank = energy ? 100 : demo ? 100 : Math.Max(1, race.Plan.TankL);
            double left = energy ? ve : fuel;
            double perLap = energy ? OverlayService.LiveEnergy : demo ? 2.8 : !double.IsNaN(OverlayService.LiveFuel) ? OverlayService.LiveFuel : race.FuelPerLap;
            bool guess = !energy && OverlayService.FuelEstimated;
            T(dc, energy ? "Énergie" : guess ? "Essence estimée" : "Essence", c2, 32, 16, guess ? Amber : Muted);
            T(dc, double.IsNaN(left) ? "—" : left.ToString("0", Fr) + (energy ? " %" : " L"), c3 - 36, 33, 22, White, true, 1);
            bool known = !double.IsNaN(left) && !double.IsNaN(perLap) && perLap > 0 && toGo > 0;
            double margin = known ? left / perLap - toGo : double.NaN;
            Gauge(dc, c2, 50, c3 - 36 - c2, 14, left / tank, known ? toGo * perLap / tank : double.NaN, known ? MarginBrush(margin) : Blue);
            if (known)
            {
                T(dc, Signed(margin, "0.0").Replace('.', ','), c2, 108, 36, MarginBrush(margin), true);
                T(dc, "tour de marge", c2, 128, 16, Muted);
            }

            // 3. Against the plan
            double pg = OverlayService.PlanGap;
            T(dc, "Sur le plan", c3, 32, 16, Muted);
            Fit(dc, double.IsNaN(pg) ? "—" : Signed(pg, "0") + " s", c3, 90, 40, c4 - c3 - 30, double.IsNaN(pg) ? Faint : pg <= 0 ? Green : pg < 15 ? Amber : Red, true);
            if (!OverlayService.IsRace) T(dc, "hors course", c3, 128, 16, Muted);

            // 4. The stop: who takes over, the level and the tyres
            if (!demo && stop == null) return;
            int wheels = demo ? StrategyEngine.FL | StrategyEngine.FR : stop.Wheels;
            T(dc, "À l'arrêt", c4, 32, 16, Muted);
            Fit(dc, demo ? "Sam" : stop.NextDriver, c4, 70, 28, R - c4 - 60, Amber, true);
            T(dc, demo ? "100 %" : stop.Level.ToString("0", Fr) + (race.Sim.EnergyMode ? " %" : " L"), c4, 102, 24, White, true);
            T(dc, StrategyEngine.WheelsLabel(wheels), c4, 128, 16, Muted);
            Car(dc, R - 48, 40, 1.1, wheels);
        }

        // ─── 4. Work plan ─────────────────────────────────────────────────────

        private void Plan(DrawingContext dc)
        {
            var focus = OverlayService.Focus;
            var r = OverlayService.Reference;
            if (r == null && !OverlayService.Demo) { Center(dc, OverlayService.Status); return; }
            const double split = 556;
            dc.DrawRectangle(Sep, null, new Rect(split, Top + 4, 1, Bottom - Top - 8));
            if (focus.Count == 0) Fit(dc, "Pas de virage à travailler : il faut 3 tours propres avec télémétrie.", L, 81, 17, split - L - 20, Muted);
            double y = Top + (3 - Math.Min(3, focus.Count)) * 21;
            foreach (var f in focus)
            {
                double first = f.FirstGap, last = f.LastGap;
                bool done = !double.IsNaN(last) && last <= 0.02, next = f == OverlayService.Next;
                Brush b = done ? Green : next ? Amber : White;
                Badge(dc, f.Corner.Number.ToString(), L, y + 3, 32, done ? Green : next ? Amber : Track, done || next ? Dark : White);
                Fit(dc, f.Phase, L + 44, y + 25, 17, 78, next || done ? White : Muted);
                double frac = done ? 1 : f.Gaps.Count >= 2 && first > 0 ? Math.Max(0, Math.Min(1, (first - last) / first)) : 0;
                Gauge(dc, L + 130, y + 13, 226, 12, frac, double.NaN, b);
                T(dc, f.Gaps.Count == 0 ? "à passer" : done ? "acquis" : Math.Max(0, last).ToString("0.00", CultureInfo.InvariantCulture) + " s à prendre", split - 18, y + 25, 17, f.Gaps.Count == 0 ? Muted : b, true, 1);
                y += 42;
            }
            double refLap = r != null ? r.LapSec : 107.32;
            double best = OverlayService.SessionBest, start = OverlayService.SessionFirst;
            const double x = split + 20;
            T(dc, "Meilleur tour", x, 32, 16, Muted);
            Fit(dc, double.IsNaN(best) ? "—" : Signed(best - refLap, "0.00") + " s", x, 80, 42, R - x, double.IsNaN(best) ? Faint : GapBrush(best - refLap), true);
            if (!double.IsNaN(start) && !double.IsNaN(best)) T(dc, start - best > 0.005 ? "gagné " + (start - best).ToString("0.00", CultureInfo.InvariantCulture) + " s" : "premier tour", x, 106, 17, start - best > 0.005 ? Green : Muted, true);
            Fit(dc, r != null ? r.Label : "Idéal de l'équipe", x, 130, 15, R - x, Muted);
        }
    }
}
