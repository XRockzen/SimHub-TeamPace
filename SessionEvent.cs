using System;
using System.Collections.Generic;

namespace User.TeamPace
{
    /// <summary>A session as run by the displayed drivers: one row whoever took part in it.</summary>
    internal class SessionEvent
    {
        public LmuSessionRecord[] Sessions;   // per displayed driver, null when not there
        public LmuSessionRecord Any;
        public DateTime Date;
        public int Count;

        /// <summary>Every driver's sessions merged, newest first: a session matching another driver's joins its row.</summary>
        public static List<SessionEvent> Merge(List<DriverView> drivers, Func<LmuSessionRecord, bool> keep)
        {
            var all = new List<KeyValuePair<int, LmuSessionRecord>>();
            for (int i = 0; i < drivers.Count; i++)
                foreach (var s in drivers[i].Sessions)
                    if (keep == null || keep(s)) all.Add(new KeyValuePair<int, LmuSessionRecord>(i, s));
            all.Sort((a, b) => b.Value.SessionDate.CompareTo(a.Value.SessionDate));

            var events = new List<SessionEvent>();
            foreach (var kv in all)
            {
                SessionEvent target = null;
                // Only recent rows can match (sessions within a few minutes)
                for (int k = events.Count - 1; k >= 0 && k >= events.Count - 40; k--)
                    if (events[k].Sessions[kv.Key] == null && SessionMatch.Same(events[k].Any, kv.Value)) { target = events[k]; break; }
                if (target == null)
                {
                    target = new SessionEvent { Sessions = new LmuSessionRecord[drivers.Count], Any = kv.Value, Date = kv.Value.SessionDate };
                    events.Add(target);
                }
                target.Sessions[kv.Key] = kv.Value;
                target.Count++;
            }
            return events;
        }

        public bool IsEmpty
        {
            get
            {
                foreach (var s in Sessions) if (s != null && s.TotalLaps > 0 && s.BestLapTime.Ticks > 0) return false;
                return true;
            }
        }

        /// <summary>The first displayed driver who took part.</summary>
        public int FirstDriver { get { return Array.FindIndex(Sessions, s => s != null); } }

        /// <summary>The crew when the car was shared ("Amaury Marin 75 · Pascal Marin 51"), else null.</summary>
        public string Crew
        {
            get
            {
                foreach (var s in Sessions) if (s != null && !string.IsNullOrEmpty(s.TeamDrivers)) return s.TeamDrivers;
                return null;
            }
        }

        public string Mode { get { return Crew != null ? "Équipage" : Any.IsOnline ? "En ligne" : "Hors ligne"; } }
    }
}
