using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace User.TeamPace
{
    /// <summary>
    /// The laps of one driver's session with what was recorded live, and the figures computed on
    /// the counted ones (the checked laps).
    /// </summary>
    internal class SessionLaps
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public readonly DriverView Driver;
        public readonly LmuSessionRecord Session;
        public readonly List<AnalysisLapRow> Rows = new List<AnalysisLapRow>();

        /// <summary>Raised when the counted laps change, the figures being up to date.</summary>
        public event Action Changed;

        // The whole session
        public string Theoretical, TheoreticalTip;   // null without enough sectors
        public int Invalid;
        public string RaceControlTip;
        public bool HasFuel, HasVe, HasTyres, HasPits, HasHeart;
        public List<CarStop> CarStops;   // shared car's race: the car's stops this driver came in for

        // The counted laps
        public int Counted;
        public long Average, Best;       // ticks, 0 = none
        public double Sigma = double.NaN, Spread;
        public double FuelPerLap, VePerLap;
        public string FuelUnit;
        public double[] Wear;            // per lap: front left, front right, rear left, rear right
        public List<PitItem> Pits = new List<PitItem>();

        public class PitItem
        {
            public int Lap;
            public double Loss;      // seconds, NaN unknown
            public int Tyres;        // tyres changed, -1 unknown
            public string Detail;
        }

        public SessionLaps(DriverView driver, LmuSessionRecord session)
        {
            Driver = driver; Session = session;
            var r = session;
            var laps = LmuSessionStore.GetLapsForSession(r.FileId, Driver.DbPath);
            MergeLiveData(r, laps, Driver.DbPath);
            ReconstructInvalidTimes(laps);

            // Theoretical best = best S1 + best S2 + best S3 of valid laps, each with its lap
            float theo = 0f;
            float b1 = float.MaxValue, b2 = float.MaxValue, b3 = float.MaxValue;
            int l1 = 0, l2 = 0, l3 = 0;
            foreach (var l in laps)
            {
                if (l.IsValid && l.S1 > 0 && l.S1 < b1) { b1 = l.S1; l1 = l.LapNum; }
                if (l.IsValid && l.S2 > 0 && l.S2 < b2) { b2 = l.S2; l2 = l.LapNum; }
                if (l.IsValid && l.S3 > 0 && l.S3 < b3) { b3 = l.S3; l3 = l.LapNum; }
            }
            bool hasTheo = b1 < float.MaxValue && b2 < float.MaxValue && b3 < float.MaxValue;
            if (hasTheo) theo = b1 + b2 + b3;
            Theoretical = theo > 0 ? Fmt.LapSec(theo) : null;
            TheoreticalTip = hasTheo
                ? string.Format(Inv, "Meilleurs secteurs des tours valides\n\nS1   {0}   tour {1}\nS2   {2}   tour {3}\nS3   {4}   tour {5}",
                    Fmt.LapSec(b1), l1, Fmt.LapSec(b2), l2, Fmt.LapSec(b3), l3)
                : null;

            bool hasVe = false, hasTire = false;
            string prevCompound = null;
            LmuLapRecord prevLap = null;
            foreach (var l in laps)
            {
                bool tireChanged = (prevCompound != null && !string.IsNullOrEmpty(l.FrontCompound) &&
                                    l.FrontCompound != prevCompound) ||
                                   (l.LivePit != null && l.LivePit.TyresChanged);
                bool rhythm = l.IsValid && !l.IsPitLap && l.LapNum > 1 &&
                              (prevLap == null || !prevLap.IsPitLap);
                // Out lap: after a pit stop, or the first lap when leaving the garage
                bool outLap = !l.IsPitLap &&
                              ((prevLap != null && prevLap.IsPitLap) ||
                               (prevLap == null && !l.IsValid && l.ElapsedTime < 1f));
                var row = new AnalysisLapRow
                {
                    Lap         = l,
                    TireChanged = tireChanged,
                    IsOutLap    = outLap,
                    IsRhythmLap = rhythm,
                    IsChecked   = rhythm,
                };
                if (l.HasLive)
                {
                    row.WearLapFL = l.LiveWearFL; row.WearLapFR = l.LiveWearFR;
                    row.WearLapRL = l.LiveWearRL; row.WearLapRR = l.LiveWearRR;
                }
                else if (prevLap != null)
                {
                    // XML stores remaining fraction at lap end: wear = drop vs. previous lap
                    row.WearLapFL = WearDrop(prevLap.TireWearFL, l.TireWearFL);
                    row.WearLapFR = WearDrop(prevLap.TireWearFR, l.TireWearFR);
                    row.WearLapRL = WearDrop(prevLap.TireWearRL, l.TireWearRL);
                    row.WearLapRR = WearDrop(prevLap.TireWearRR, l.TireWearRR);
                }
                prevLap = l;
                if (row.HasVe) hasVe = true;
                if (row.HasTireData) hasTire = true;
                if (row.HasHeart) HasHeart = true;
                row.PropertyChanged += (s, ev) => { if (ev.PropertyName == "IsChecked") OnChecked(); };
                Rows.Add(row);
                if (!string.IsNullOrEmpty(l.FrontCompound)) prevCompound = l.FrontCompound;
            }

            HasVe    = hasVe;
            HasTyres = hasTire;
            foreach (var row in Rows)
            {
                if (row.FuelUsed != "—") HasFuel = true;
                if (row.IsPitLap) HasPits = true;
            }
            ReadRaceControl();
            // A shared car's race: the car's stops (found the same way as in the "Course" tab),
            // those this driver came in for, with the whole cost (the out-lap is the teammate's)
            if (r.IsRace && r.IsCrew)
            {
                try
                {
                    var field = LmuSessionStore.GetField(r.FileId, Driver.DbPath) ?? TeamRaceStore.FieldFor(r);
                    var car = field != null ? field.Cars.Find(c => c.IsUs) : null;
                    if (car != null)
                    {
                        var own = new HashSet<int>();
                        foreach (var row in Rows) own.Add(row.LapNum);
                        CarStops = RaceFieldAnalysis.Run(car).Stops.FindAll(st => own.Contains(st.Lap));
                        HasPits = true;
                    }
                }
                catch (Exception ex) { SimHub.Logging.Current.Warn("[TeamPace] Car stops: " + ex.Message); }
            }
            Recalc();
        }

        /// <summary>What race control wrote during the session.</summary>
        private void ReadRaceControl()
        {
            int invalid = 0, warnings = 0, noAction = 0, contacts = 0;
            var penalties = new List<string>();
            foreach (var row in Rows)
            {
                if (row.IsTrackInvalidated) invalid++;
                warnings += row.Lap.LimitsWarning;
                noAction += row.Lap.LimitsNoAction;
                contacts += row.Lap.Contacts;
                if (!string.IsNullOrEmpty(row.Lap.Penalty))
                    penalties.Add(string.Format(Inv, "tour {0} : {1}", row.LapNum, row.Lap.Penalty));
            }
            Invalid = invalid;
            var tip = new List<string>
            {
                string.Format(Inv, "{0} tour(s) invalidé(s) : coupure ou sortie de piste", invalid),
                string.Format(Inv, "{0} avertissement(s) limites de piste", warnings),
                string.Format(Inv, "{0} dépassement(s) des limites sans conséquence", noAction),
                string.Format(Inv, "{0} contact(s)", contacts),
            };
            if (penalties.Count > 0) { tip.Add(""); tip.Add("Pénalités :"); tip.AddRange(penalties); }
            tip.Add("");
            tip.Add("Les tours de stand et de sortie du garage ne sont pas comptés.");
            RaceControlTip = string.Join("\n", tip);
        }

        // ─── Counted laps ─────────────────────────────────────────────────────

        private bool _several;

        private void OnChecked() { if (!_several) Recalc(); }

        /// <summary>Chooses the counted laps at once.</summary>
        public void Count(Func<AnalysisLapRow, bool> which)
        {
            _several = true;
            foreach (var row in Rows) row.IsChecked = which(row);
            _several = false;
            Recalc();
        }

        private void Recalc()
        {
            var sel = Rows.FindAll(x => x.IsChecked);
            Counted = sel.Count;
            UpdateHighlights(sel);

            var times = sel.FindAll(x => x.IsValid && x.Lap.LapTimeTicks > 0).ConvertAll(x => x.Lap.LapTimeTicks);
            Average = times.Count > 0 ? times.Sum() / times.Count : 0;
            Best    = times.Count > 0 ? times.Min() : 0;
            Spread  = times.Count > 0 ? TimeSpan.FromTicks(times.Max() - Best).TotalSeconds : 0;
            Sigma   = double.NaN;
            if (times.Count > 1)
            {
                double mean = TimeSpan.FromTicks(Average).TotalSeconds, sq = 0;
                foreach (var t in times) { double d = TimeSpan.FromTicks(t).TotalSeconds - mean; sq += d * d; }
                Sigma = Math.Sqrt(sq / (times.Count - 1));
            }

            // Litres when live data exists, otherwise % of tank from the XML.
            // Pit laps are excluded: refuelling makes their consumption meaningless.
            bool litres = sel.Exists(x => x.HasLiveFuel);
            var fuel = sel.FindAll(x => !x.IsPitLap).ConvertAll(x => litres ? x.Lap.LiveFuelUsedL : x.Lap.FuelUsed * 100f).FindAll(x => x > 0);
            FuelPerLap = fuel.Count > 0 ? fuel.Average() : 0;
            FuelUnit = litres ? "L" : "%";
            var energy = sel.FindAll(x => !x.IsPitLap && x.Lap.VirtualEnergyUsed > 0).ConvertAll(x => x.Lap.VirtualEnergyUsed * 100f);
            VePerLap = energy.Count > 0 ? energy.Average() : 0;
            Wear = new[] { WearPerLap(sel, x => x.WearLapFL), WearPerLap(sel, x => x.WearLapFR), WearPerLap(sel, x => x.WearLapRL), WearPerLap(sel, x => x.WearLapRR) };
            UpdatePits(sel);

            var h = Changed;
            if (h != null) h();
        }

        private void UpdateHighlights(List<AnalysisLapRow> sel)
        {
            long best = long.MaxValue;
            float b1 = float.MaxValue, b2 = float.MaxValue, b3 = float.MaxValue;
            foreach (var row in sel)
            {
                if (!row.IsValid) continue;
                var l = row.Lap;
                if (l.LapTimeTicks > 0)
                {
                    if (l.LapTimeTicks < best)  best  = l.LapTimeTicks;
                }
                if (l.S1 > 0 && l.S1 < b1) b1 = l.S1;
                if (l.S2 > 0 && l.S2 < b2) b2 = l.S2;
                if (l.S3 > 0 && l.S3 < b3) b3 = l.S3;
            }
            foreach (var row in Rows)
            {
                var l = row.Lap;
                bool on = row.IsChecked && row.IsValid;
                row.SetHighlights(
                    on && l.LapTimeTicks == best,
                    on && l.S1 > 0 && l.S1 == b1,
                    on && l.S2 > 0 && l.S2 == b2,
                    on && l.S3 > 0 && l.S3 == b3);
            }
        }

        private static double WearPerLap(List<AnalysisLapRow> rows, Func<AnalysisLapRow, float> wear)
        {
            float sum = 0f; int cnt = 0;
            foreach (var row in rows) { float w = wear(row); if (w > 0) { sum += w; cnt++; } }
            return cnt > 0 ? sum / cnt : double.NaN;
        }

        // Measured when captured live, otherwise estimated from lap times:
        // (in-lap + out-lap) minus twice the average green-flag lap.
        private void UpdatePits(List<AnalysisLapRow> sel)
        {
            long refSum = 0; int refCnt = 0;
            foreach (var row in sel)
                if (row.IsValid && !row.IsPitLap && row.Lap.LapTimeTicks > 0) { refSum += row.Lap.LapTimeTicks; refCnt++; }
            double refSec = refCnt > 0 ? TimeSpan.FromTicks(refSum / refCnt).TotalSeconds : 0;

            var items = new List<PitItem>();
            if (CarStops != null)
            {
                foreach (var st in CarStops)
                {
                    var row = Rows.FirstOrDefault(x => x.LapNum == st.Lap);
                    var p = row != null ? row.Lap.LivePit : null;
                    var parts = new List<string> { string.Format(Inv, "Tour {0}  ·  temps perdu {1:0} s", st.Lap, st.Loss) };
                    if (st.Swap != null) parts.Add("relais " + st.Swap.From + " → " + st.Swap.To);
                    if (p != null)
                    {
                        parts.Add(string.Format(Inv, "voie {0:F1} s  ·  arrêt {1:F1} s", p.LaneSec, p.StoppedSec));
                        if (p.FuelAddedL > 0.5) parts.Add(string.Format(Inv, "+{0:F1} L", p.FuelAddedL));
                        if (p.TyresCount > 0) parts.Add(p.TyresCount == 1 ? "1 pneu" : p.TyresCount + " pneus");
                    }
                    items.Add(new PitItem { Lap = st.Lap, Loss = st.Loss, Tyres = -1, Detail = string.Join("\n", parts) });
                }
            }
            for (int i = 0; i < Rows.Count && CarStops == null; i++)
            {
                var row = Rows[i];
                if (!row.IsPitLap) continue;
                double loss = double.NaN;
                double inLap = Duration(row.Lap);
                if (refSec > 0 && inLap > 0)
                {
                    loss = inLap - refSec;
                    // The out-lap counts only when it is a real lap that follows (a return to the
                    // garage cuts it short; on a shared car the next lap may be another stint)
                    bool next = i + 1 < Rows.Count && !Rows[i + 1].IsPitLap && Rows[i + 1].LapNum == row.LapNum + 1;
                    double outLap = next ? Duration(Rows[i + 1].Lap) : 0;
                    if (outLap > refSec * 0.85) loss += outLap - refSec;
                }
                var parts = new List<string> { "Tour " + row.LapNum + (double.IsNaN(loss) ? "" : string.Format(Inv, "  ·  temps perdu ≈ {0:0.0} s", loss)) };
                var p = row.Lap.LivePit;
                if (p != null)
                {
                    parts.Add(string.Format(Inv, "voie {0:F1} s  ·  arrêt {1:F1} s", p.LaneSec, p.StoppedSec));
                    if (p.FuelAddedL > 0.5) parts.Add(string.Format(Inv, "+{0:F1} L", p.FuelAddedL));
                    if (p.TyresCount > 0) parts.Add(p.TyresCount == 1 ? "1 pneu" : p.TyresCount + " pneus");
                    else if (p.TyresChanged) parts.Add("pneus changés");
                }
                else parts.Add("détail non capturé (SimHub fermé)");
                items.Add(new PitItem { Lap = row.LapNum, Loss = loss, Tyres = p != null ? (p.TyresCount > 0 ? p.TyresCount : p.TyresChanged ? 4 : 0) : -1, Detail = string.Join("\n", parts) });
            }
            Pits = items;
        }

        /// <summary>Official time, or the rebuilt one for laps LMU did not time (pit laps).</summary>
        private static double Duration(LmuLapRecord l)
        {
            if (l.LapTimeTicks > 0) return l.LapTime.TotalSeconds;
            return l.ReconstructedTicks > 0 ? TimeSpan.FromTicks(l.ReconstructedTicks).TotalSeconds : 0;
        }

        // ─── Live data merge ──────────────────────────────────────────────────

        private static float WearDrop(float prev, float cur)
        {
            if (prev <= 0 || cur <= 0 || cur > prev) return 0f;
            return (prev - cur) * 100f;
        }

        // The session start written by LMU is not the real green flag: it is off by a few
        // minutes, differently for each driver. Laps are therefore matched on lap number, and
        // when several captured laps share a number (another session in the window), the one
        // closest to the session's typical clock offset wins.
        internal static int MergeLiveData(LmuSessionRecord r, List<LmuLapRecord> laps, string dbPath)
        {
            if (r.BlockStartUtc == DateTime.MinValue || laps.Count == 0) return 0;

            float lastEt = 0f;
            foreach (var l in laps) if (l.ElapsedTime > lastEt) lastEt = l.ElapsedTime;
            var from = r.BlockStartUtc.AddMinutes(-15);
            var to   = r.BlockStartUtc.AddSeconds(lastEt).AddMinutes(15);

            var live = LmuSessionStore.GetLiveLaps(from, to, dbPath);
            var pits = LmuSessionStore.GetLivePits(from, to, dbPath);
            if (live.Count == 0 && pits.Count == 0) return 0;

            Func<LmuLapRecord, long> xmlStart = l => r.BlockStartUtc.AddSeconds(l.ElapsedTime).Ticks;

            var offsets = new List<long>();
            foreach (var l in laps)
                foreach (var s in live)
                    if (s.LapNum == l.LapNum) offsets.Add(s.StartUtcTicks - xmlStart(l));
            if (offsets.Count == 0) return 0;
            offsets.Sort();
            long median = offsets[offsets.Count / 2];

            int matched = 0;
            foreach (var l in laps)
            {
                LmuLiveLap best = null;
                long bestGap = long.MaxValue;
                foreach (var s in live)
                {
                    if (s.LapNum != l.LapNum) continue;
                    long gap = Math.Abs(s.StartUtcTicks - xmlStart(l) - median);
                    if (gap < bestGap) { bestGap = gap; best = s; }
                }
                if (best != null) { ApplyLive(l, best); matched++; }
            }

            // A pit entry makes its lap an in-lap. Lap 1 is never one: in practice and qualifying
            // you start in the garage, and leaving it is recorded as a pit-lane passage.
            long maxPitGap = TimeSpan.FromMinutes(10).Ticks;
            foreach (var p in pits)
            {
                if (IsGarageExit(p, live)) continue;
                foreach (var l in laps)
                {
                    if (l.LapNum != p.LapNum || l.LapNum <= 1 || l.LivePit != null) continue;
                    if (Math.Abs(p.EntryUtcTicks - xmlStart(l) - median) > maxPitGap) continue;
                    l.LivePit = p;
                    l.IsPitLap = true;
                    break;
                }
            }
            return matched;
        }

        /// <summary>
        /// Escape → garage ends the lap and puts the car back in the lane; driving out is a lane
        /// passage, not a stop. Captures made before v2.6 have no flag: such a passage starts at
        /// the very instant a new lap starts, with nothing serviced.
        /// </summary>
        private static bool IsGarageExit(LmuLivePit p, List<LmuLiveLap> live)
        {
            if (p.FromGarage) return true;
            if (p.FuelAddedL > 0.5 || p.TyresChanged) return false;
            long tolerance = TimeSpan.FromSeconds(2).Ticks;
            foreach (var s in live)
                if (Math.Abs(s.StartUtcTicks - p.EntryUtcTicks) < tolerance) return true;
            return false;
        }

        /// <summary>
        /// LMU gives no time for invalidated laps, but each lap carries its start time:
        /// an invalid lap lasted until the next lap started.
        /// </summary>
        private static void ReconstructInvalidTimes(List<LmuLapRecord> laps)
        {
            for (int i = 0; i + 1 < laps.Count; i++)
            {
                var l = laps[i];
                if (l.IsValid || l.ReconstructedTicks > 0) continue;
                // A lap starting at session opening includes the time spent in the garage
                if (l.ElapsedTime < 1f) continue;
                // Shared car: the next lap in the list may be the next stint of this driver
                if (laps[i + 1].LapNum != l.LapNum + 1) continue;
                double sec = laps[i + 1].ElapsedTime - l.ElapsedTime;
                if (sec > 10 && sec < 3600) l.ReconstructedTicks = TimeSpan.FromSeconds(sec).Ticks;
            }
        }

        private static void ApplyLive(LmuLapRecord l, LmuLiveLap s)
        {
            l.HasLive        = true;
            l.Live           = s;
            l.LiveFuelUsedL  = (float)s.FuelUsedL;
            l.LiveFuelLevelL = (float)s.FuelLevelL;
            l.LiveWearFL     = (float)s.WearFL;
            l.LiveWearFR     = (float)s.WearFR;
            l.LiveWearRL     = (float)s.WearRL;
            l.LiveWearRR     = (float)s.WearRR;
            // InPitLane is also true for out-laps (lap started in the lane): pit laps come
            // from the XML flag and from captured pit entries, not from this.
        }
    }
}
