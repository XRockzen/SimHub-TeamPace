using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// The pitwall, for the teammate who follows the race in the session while another drives:
    /// the stint under way, the fuel, the next stop as recalculated at each lap and what to set
    /// in the pit menu for it (driver, level, tyres), the stops after, the last laps.
    /// His own SimHub reads the car he is watching: no link between the computers is needed.
    /// </summary>
    internal class PitwallView : OverlayCanvas
    {
        public const double W = OverlaySettings.PitWidth, H = OverlaySettings.PitHeight;

        public PitwallView() : base(W, H) { }

        private static string Lap(double s) { return double.IsNaN(s) || s <= 0 ? "—" : Fmt.LapSec(s); }

        /// <summary>Everything drawn, from the race or made up for the preview.</summary>
        private class Data
        {
            public string Plan, Driver, Error;
            public int Done, StintLaps, LiveLap = -1;
            public double TimeLeft = double.NaN, StintTime = double.NaN, LastLap = double.NaN, Pace = double.NaN, PlannedPace = double.NaN;
            public double Fuel, PerLap = double.NaN, Tank = 100;
            public bool PerLapMeasured, Energy, FuelEstimated;
            public List<StrategyEngine.StopPlan> Stops = new List<StrategyEngine.StopPlan>();
            public int FirstNumber;
            public int PlanLap;   // lap of the next stop in the original plan, when the live plan moved it
            public double[] Recent = new double[0];
        }

        private static Data Collect()
        {
            var d = new Data();
            var race = OverlayService.Race;
            if (OverlayService.Demo && (race == null || race.Sim == null)) return Demo();
            if (race == null || race.Sim == null) { d.Error = "Pas de plan pour ce circuit : créez-en un dans l'onglet Stratégie."; return d; }
            if (race.Error != null) { d.Error = race.Error; return d; }
            var sim = OverlayService.LiveSim ?? race.Sim;
            d.Plan = race.Plan.Id;
            d.Done = OverlayService.Lap - 1;
            d.LiveLap = OverlayService.LiveSim != null ? OverlayService.LiveLap : -1;
            d.TimeLeft = OverlayService.SessionLeft > 0 ? OverlayService.SessionLeft : double.NaN;
            d.Driver = OverlayService.Spectating && OverlayService.CarDriver.Length > 0 ? OverlayService.CarDriver
                     : OverlayService.LiveSim != null && OverlayService.LiveSim.Stints.Count > 0 ? OverlayService.LiveSim.Stints[0].Driver : race.DriverOf(OverlayService.RaceStops);
            d.FuelEstimated = OverlayService.FuelEstimated;
            d.PlannedPace = race.PaceOf(d.Driver);
            d.StintLaps = OverlayService.StintLaps;
            double rt = OverlayService.RaceTime;
            d.StintTime = double.IsNaN(rt) ? double.NaN : rt - OverlayService.StintStart;
            d.Recent = OverlayService.RecentLaps;
            d.LastLap = d.Recent.Length > 0 ? d.Recent[d.Recent.Length - 1] : OverlayService.Spectating ? OverlayService.CarLastLap : double.NaN;
            d.Pace = OverlayService.LivePace;
            d.Fuel = OverlayService.Fuel;
            d.Tank = Math.Max(1, race.Plan.TankL);
            d.PerLapMeasured = !double.IsNaN(OverlayService.LiveFuel);
            d.PerLap = d.PerLapMeasured ? OverlayService.LiveFuel : race.FuelPerLap;
            d.Energy = sim.EnergyMode;
            int j = sim.Stops.FindIndex(st => st.Lap > d.Done);
            // The original plan, not recalculated yet: the next stop is the one after those made
            if (sim == race.Sim && OverlayService.RaceStops > 0 && OverlayService.IsRace) j = OverlayService.RaceStops < sim.Stops.Count ? Math.Max(j, OverlayService.RaceStops) : -1;
            if (j >= 0)
            {
                for (int k = j; k < sim.Stops.Count; k++) d.Stops.Add(sim.Stops[k]);
                d.FirstNumber = j + sim.FirstStop;
                int b = d.FirstNumber - race.Sim.FirstStop;
                if (sim != race.Sim && b >= 0 && b < race.Sim.Stops.Count && race.Sim.Stops[b].Lap != d.Stops[0].Lap) d.PlanLap = race.Sim.Stops[b].Lap;
            }
            return d;
        }

        private static Data Demo()
        {
            var d = new Data
            {
                Plan = "6 h de São Paulo", Driver = "Alex", Done = 41, StintLaps = 12, LiveLap = 41, TimeLeft = 3 * 3600 + 22 * 60,
                StintTime = 19 * 60 + 12, LastLap = 96.21, Pace = 96.05, PlannedPace = 95.9, Fuel = 52, PerLap = 3.12, PerLapMeasured = true, Tank = 100,
                Energy = true, FirstNumber = 4, PlanLap = 58, Recent = new[] { 96.4, 95.98, 96.1, 96.02, 96.31, 95.87, 96.05, 96.21 },
            };
            d.Stops.Add(new StrategyEngine.StopPlan { Lap = 57, At = 2 * 3600 + 32 * 60, Level = 100, EnergyPct = 93, FuelL = 89, Wheels = StrategyEngine.FL | StrategyEngine.FR, Tyres = 2, NextDriver = "Sam" });
            d.Stops.Add(new StrategyEngine.StopPlan { Lap = 86, At = 3 * 3600 + 20 * 60, Level = 100, EnergyPct = 95, FuelL = 91, Wheels = StrategyEngine.AllWheels, Tyres = 4, NextDriver = "Alex" });
            d.Stops.Add(new StrategyEngine.StopPlan { Lap = 115, At = 4 * 3600 + 8 * 60, Level = 64, EnergyPct = 58, FuelL = 55, Wheels = 0, Tyres = 0, NextDriver = "Sam" });
            return d;
        }

        protected override void OnRender(DrawingContext dc)
        {
            Panel(dc, OverlaySettings.Current.Opacity, 12);
            var d = Collect();
            if (d.Error != null) { Fit(dc, d.Error, W / 2, H / 2 + 6, 18, W - 60, Muted, false, 2); return; }

            // One line on top: where the race stands, and what the figures below are worth
            double hw = T(dc, "Tour " + d.Done, 18, 27, 18, White, true);
            if (!double.IsNaN(d.TimeLeft)) T(dc, "reste " + Clock(d.TimeLeft), 18 + hw + 14, 27, 18, Muted);
            if (EditMode) Pill(dc, "Glissez pour placer · coin : dimensions", W / 2, 7, Amber, Dark);
            Fit(dc, (d.Plan ?? "") + (d.LiveLap >= 0 ? "  ·  recalculé au tour " + d.LiveLap : "  ·  plan d'origine"), W - 18, 27, 15, 290, Muted, false, 1);

            const double gap = 10, top = 40, h1 = 122, top2 = top + h1 + gap;
            double cw = (W - 24 - 3 * gap) / 4;
            for (int k = 0; k < 4; k++) Box(dc, 12 + k * (cw + gap), top, cw, h1);
            double room = cw - 28;
            var next = d.Stops.Count > 0 ? d.Stops[0] : null;
            int toGo = next != null ? Math.Max(0, next.Lap - d.Done) : 0;

            // 1. The next stop, as recalculated
            double x = 26;
            T(dc, next != null ? "Arrêt " + d.FirstNumber : "Dernier relais", x, top + 23, 15, Muted);
            if (next != null)
            {
                double w = T(dc, toGo.ToString(), x, top + 78, 56, toGo <= 1 ? Red : toGo <= 3 ? Amber : White, true);
                T(dc, toGo > 1 ? "tours" : "tour", x + w + 7, top + 78, 18, Muted);
                Fit(dc, string.Format("tour {0} · vers {1}", next.Lap, Clock(next.At)) + (d.PlanLap > 0 ? " · prévu " + d.PlanLap : ""), x, top + 107, 15, room, d.PlanLap > 0 ? Amber : Muted);
            }
            else Fit(dc, "Jusqu'au drapeau", x, top + 70, 26, room, White, true);

            // 2. What to set in the pit menu for it
            x += cw + gap;
            T(dc, "À préparer", x, top + 23, 15, Muted);
            if (next != null)
            {
                Fit(dc, next.NextDriver, x, top + 54, 24, room - 56, Amber, true);
                T(dc, d.Energy ? next.Level.ToString("0", Fr) + " %" : "+" + next.FuelL.ToString("0", Fr) + " L", x, top + 83, 24, White, true);
                T(dc, StrategyEngine.WheelsLabel(next.Wheels), x, top + 107, 15, Muted);
                Car(dc, x + room - 46, top + 34, 1.05, next.Wheels);
            }
            else T(dc, "—", x, top + 70, 26, Faint, true);

            // 3. Fuel
            x += cw + gap;
            T(dc, d.FuelEstimated ? "Essence estimée" : "Essence", x, top + 23, 15, d.FuelEstimated ? Amber : Muted);
            T(dc, double.IsNaN(d.Fuel) ? "—" : d.Fuel.ToString("0", Fr) + " L", x + room, top + 25, 22, White, true, 1);
            bool known = toGo > 0 && !double.IsNaN(d.Fuel) && !double.IsNaN(d.PerLap) && d.PerLap > 0;
            double margin = known ? d.Fuel / d.PerLap - toGo : double.NaN;
            Gauge(dc, x, top + 38, room, 12, d.Fuel / d.Tank, known ? toGo * d.PerLap / d.Tank : double.NaN, known ? MarginBrush(margin) : Blue);
            if (known)
            {
                double w = T(dc, Signed(margin, "0.0").Replace('.', ','), x, top + 83, 26, MarginBrush(margin), true);
                T(dc, "tour de marge", x + w + 7, top + 83, 15, Muted);
            }
            if (!double.IsNaN(d.PerLap) && d.PerLap > 0)
                Fit(dc, double.IsNaN(d.Fuel) ? "connue au prochain arrêt" : string.Format(Fr, "{0:0.00} L/tour {1}", d.PerLap, d.PerLapMeasured ? "mesurés" : "prévus"), x, top + 107, 15, room, Muted);

            // 4. The stint under way
            x += cw + gap;
            T(dc, "Au volant", x, top + 23, 15, Muted);
            Fit(dc, d.Driver ?? "—", x, top + 54, 24, room, White, true);
            T(dc, Lap(d.LastLap), x, top + 83, 22, double.IsNaN(d.PlannedPace) || double.IsNaN(d.LastLap) ? White : PaceBrush(d.LastLap, d.PlannedPace), true);
            T(dc, "prévu " + Lap(d.PlannedPace), x + room, top + 83, 15, Muted, false, 1);
            Fit(dc, d.StintLaps < 0 || double.IsNaN(d.StintTime) ? "relais commencé avant vous"
                  : string.Format("{0} tour{1} · {2}", d.StintLaps, d.StintLaps > 1 ? "s" : "", Fmt.TotalTime(TimeSpan.FromSeconds(d.StintTime))), x, top + 107, 15, room, Muted);

            // The two stops after the next one, in columns, and the last laps
            double h2 = H - 12 - top2, half = 2 * cw + gap;
            Box(dc, 12, top2, half, h2);
            Box(dc, 12 + half + gap, top2, half, h2);
            x = 26;
            for (int k = 1; k < d.Stops.Count && k <= 2; k++)
            {
                var st = d.Stops[k];
                double y = top2 + 7 + (k - 1) * 30;
                Badge(dc, (d.FirstNumber + k).ToString(), x, y, 24, Track, White);
                T(dc, "tour " + st.Lap, x + 36, y + 17.5, 16, Muted);
                Fit(dc, st.NextDriver, x + 108, y + 17.5, 16, 128, White, true);
                T(dc, d.Energy ? st.Level.ToString("0", Fr) + " %" : "+" + st.FuelL.ToString("0", Fr) + " L", x + 296, y + 17.5, 16, White, false, 1);
                T(dc, StrategyEngine.WheelsLabel(st.Wheels), x + half - 28, y + 17.5, 16, Muted, false, 1);
            }
            if (d.Stops.Count <= 1) T(dc, d.Stops.Count == 1 ? "Dernier arrêt, puis jusqu'au drapeau" : "Plus d'arrêt prévu", x, top2 + 38, 16, Muted);

            x = 26 + half + gap;
            for (int k = 0; k < d.Recent.Length && k < 8; k++)
                T(dc, Lap(d.Recent[k]), x + (k % 4) * (half - 28) / 4, top2 + 25 + (k / 4) * 29, 18, double.IsNaN(d.PlannedPace) ? White : PaceBrush(d.Recent[k], d.PlannedPace), true);
            if (d.Recent.Length == 0) T(dc, "Les derniers tours s'affichent ici pendant la course", x, top2 + 38, 16, Muted);
        }

        private static Brush PaceBrush(double lap, double planned) { return lap <= planned + 0.2 ? Green : lap <= planned + 1 ? Amber : Red; }

        private static void Box(DrawingContext dc, double x, double y, double w, double h) { dc.DrawRoundedRectangle(CardFill, null, new Rect(x, y, w, h), 8, 8); }
    }
}
