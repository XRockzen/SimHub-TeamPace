using System;
using System.Collections.Generic;

namespace User.TeamPace
{
    /// <summary>What the career pages add up from a driver's sessions.</summary>
    internal static class CareerStats
    {
        /// <summary>Driving time of a session: finish time, or best lap × laps as a proxy.</summary>
        public static TimeSpan SessionDuration(LmuSessionRecord s)
        {
            // A shared car's race time is the whole car's: each driver drove his share of the laps
            if (s.FinishTime.Ticks > 0 && s.IsCrew && s.CarLaps > 0)
                return TimeSpan.FromTicks(s.FinishTime.Ticks * Math.Min(s.TotalLaps, s.CarLaps) / s.CarLaps);
            if (s.FinishTime.Ticks > 0) return s.FinishTime;
            if (s.BestLapTime.Ticks > 0 && s.TotalLaps > 0)
                return TimeSpan.FromTicks(s.BestLapTime.Ticks * s.TotalLaps);
            return TimeSpan.Zero;
        }

        public static List<ActivityLap> BuildActivity(List<LmuSessionRecord> sessions)
        {
            var list = new List<ActivityLap>();
            foreach (var s in sessions)
            {
                if (s.SessionDate == DateTime.MinValue) continue;
                var dur = SessionDuration(s);
                if (dur <= TimeSpan.Zero) continue;
                list.Add(new ActivityLap { TrackName = s.TrackDisplayName, Date = s.SessionDate, LapTime = dur });
            }
            return list;
        }

        public static List<LmuCircuitBestRow> BuildCircuitRows(List<LmuSessionRecord> sessions)
        {
            var bests = new Dictionary<string, LmuSessionRecord>();
            var time  = new Dictionary<string, TimeSpan>();
            foreach (var s in sessions)
            {
                var key = s.TrackDisplayName + "|" + LmuCategoryStyle.GetShortName(s.CarClass);
                var dur = SessionDuration(s);
                if (dur > TimeSpan.Zero)
                {
                    TimeSpan t; time.TryGetValue(key, out t);
                    time[key] = t + dur;
                }
                if (s.BestLapTime.Ticks <= 0) continue;
                LmuSessionRecord cur;
                if (!bests.TryGetValue(key, out cur) || s.BestLapTime.Ticks < cur.BestLapTime.Ticks)
                    bests[key] = s;
            }

            var rows = new List<LmuCircuitBestRow>();
            foreach (var kv in bests)
            {
                var s = kv.Value;
                var car = s.CarType ?? "";
                TimeSpan total; time.TryGetValue(kv.Key, out total);
                rows.Add(new LmuCircuitBestRow
                {
                    Circuit        = s.TrackDisplayName,
                    CarClassLabel  = LmuCategoryStyle.GetShortName(s.CarClass),
                    CarClassBg     = LmuCategoryStyle.GetBg(s.CarClass),
                    CarClassBorder = LmuCategoryStyle.GetBorder(s.CarClass),
                    CarClassThick  = LmuCategoryStyle.GetBorderThickness(s.CarClass),
                    BestLap        = s.BestLapFormatted,
                    BestTicks      = s.BestLapTime.Ticks,
                    Voiture        = car.Length > 18 ? car.Substring(0, 17) + "…" : car,
                    Date           = s.SessionDate != DateTime.MinValue ? s.SessionDate.ToString("dd/MM/yy") : "",
                    TotalTime      = Fmt.TotalTime(total),
                    TotalTimeTicks = total.Ticks,
                });
            }
            rows.Sort((a, b) =>
            {
                int c = string.Compare(a.Circuit, b.Circuit, StringComparison.OrdinalIgnoreCase);
                return c != 0 ? c : string.Compare(a.CarClassLabel, b.CarClassLabel, StringComparison.OrdinalIgnoreCase);
            });
            return rows;
        }
    }
}
