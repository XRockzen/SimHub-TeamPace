using LiteDB;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace User.TeamPace
{
    /// <summary>A stage as SimHub showed it at some time: tells the name, version and length of the stages added to the game.</summary>
    public class RallySeen
    {
        public int    Id        { get; set; }
        public string Name      { get; set; }
        public double LengthM   { get; set; }
        public string Kind      { get; set; }
        public long   FromTicks { get; set; }   // UTC
        public long   ToTicks   { get; set; }
    }

    /// <summary>The sessions of Assetto Corsa Rally, in their own database: nothing is shared with the one of Le Mans Ultimate.</summary>
    internal static class RallyStore
    {
        private static readonly object Lock = new object();
        private static string _path;
        private static int _version;

        public static string OwnDbPath { get { return _path; } }
        public static int DataVersion { get { return _version; } }
        public static void Touch() { System.Threading.Interlocked.Increment(ref _version); }

        public static void Init(string dataDir)
        {
            _path = Path.Combine(dataDir, "acr_sessions.db");
            lock (Lock) Cache.Clear();
            Touch();
        }

        private static LiteDatabase Open() { return new LiteDatabase(string.Format("Filename={0}", _path)); }

        // ─── Settings ─────────────────────────────────────────────────────────

        public static string GetSetting(string key)
        {
            if (_path == null || !File.Exists(_path)) return "";
            lock (Lock)
            {
                try
                {
                    using (var db = Open())
                    {
                        var row = db.GetCollection("settings").FindOne(Query.EQ("_id", new BsonValue("config")));
                        return row != null && row.ContainsKey(key) ? row[key].AsString : "";
                    }
                }
                catch (Exception ex) { Warn("settings", ex); return ""; }
            }
        }

        public static void SetSetting(string key, string value)
        {
            if (_path == null) return;
            lock (Lock)
            {
                try
                {
                    using (var db = Open())
                    {
                        var col = db.GetCollection("settings");
                        var row = col.FindOne(Query.EQ("_id", new BsonValue("config")));
                        if (row == null) { row = new BsonDocument(); row["_id"] = new BsonValue("config"); }
                        row[key] = new BsonValue(value ?? "");
                        col.Upsert(row);
                    }
                }
                catch (Exception ex) { Warn("settings", ex); }
            }
        }

        // ─── Reading ──────────────────────────────────────────────────────────

        private class Cached { public int Version; public List<RallySession> Sessions; }
        private static readonly Dictionary<string, Cached> Cache = new Dictionary<string, Cached>(StringComparer.OrdinalIgnoreCase);

        /// <summary>A driver's sessions, newest first, without the runs which are not times of their stage. Null: the own ones.</summary>
        public static List<RallySession> Sessions(string dbPath)
        {
            var path = string.IsNullOrEmpty(dbPath) ? _path : dbPath;
            if (path == null || !File.Exists(path)) return new List<RallySession>();
            lock (Lock)
            {
                Cached c;
                if (Cache.TryGetValue(path, out c) && c.Version == _version) return c.Sessions;
                var list = new List<RallySession>();
                try { list = ReadAll(path); }
                catch (Exception ex) { Warn("read", ex); }
                list = RallyRules.Usable(list);
                list.Sort((a, b) => b.StartTicks.CompareTo(a.StartTicks));
                Cache[path] = new Cached { Version = _version, Sessions = list };
                return list;
            }
        }

        private static List<RallySession> ReadAll(string path)
        {
            using (var db = new LiteDatabase(string.Format("Filename={0};ReadOnly=true", path)))
                return db.GetCollection<RallySession>("sessions").FindAll().Where(s => s.Runs != null && s.Runs.Count > 0 && !string.IsNullOrEmpty(s.StageId)).ToList();
        }

        public static void CopyTo(string dest) { lock (Lock) File.Copy(_path, dest, true); }

        // ─── What SimHub shows while driving ──────────────────────────────────

        public static void AddSeen(RallySeen seen)
        {
            if (_path == null) return;
            lock (Lock)
            {
                try
                {
                    using (var db = Open())
                    {
                        var col = db.GetCollection<RallySeen>("seen");
                        if (seen.Id == 0) col.Insert(seen); else col.Update(seen);
                        var old = col.FindAll().OrderByDescending(x => x.FromTicks).Skip(300).ToList();
                        foreach (var x in old) col.Delete(x.Id);
                    }
                }
                catch (Exception ex) { Warn("seen", ex); }
            }
        }

        // ─── Import ───────────────────────────────────────────────────────────

        /// <summary>Adds what the save has and the database does not. Nothing already known is ever lost. Returns the sessions added or completed.</summary>
        public static int Merge(RallySave.Content save, List<RallySeen> recordings)
        {
            if (_path == null) return 0;
            lock (Lock)
            {
                var changed = new HashSet<RallySession>();
                var removed = new List<RallySession>();
                using (var db = Open())
                {
                    var col = db.GetCollection<RallySession>("sessions");
                    var all = col.FindAll().ToList();
                    foreach (var s in save.Sessions)
                    {
                        var known = all.Find(x => x.Id == s.Id) ?? all.Find(x => x.StageId == s.StageId && x.Runs.Exists(r => s.Runs.Exists(n => n.Same(r) && (x.FromRecord || n.Index == r.Index))));
                        if (known != null && known.FromRecord) { all.Remove(known); removed.Add(known); known = null; }
                        if (known == null) { all.Add(s); changed.Add(s); continue; }
                        foreach (var r in s.Runs)
                        {
                            var same = known.Runs.Find(x => x.Index == r.Index && x.Same(r));
                            if (same == null) { known.Runs.Add(r); changed.Add(known); }
                            else if (same.ClassId == null && r.ClassId != null) { same.ClassId = r.ClassId; changed.Add(known); }
                        }
                        known.Runs.Sort((a, b) => a.Index.CompareTo(b.Index));
                    }
                    foreach (var record in save.Records)
                    {
                        var r = record.Runs[0]; RallyRun same = null; RallySession where = null;
                        foreach (var x in all)
                            if (x.StageId == record.StageId && (same = x.Runs.Find(n => n.Same(r))) != null) { where = x; break; }
                        if (same == null) { all.Add(record); changed.Add(record); }
                        else if (same.FinishTicks == 0)
                        {
                            same.FinishTicks = r.FinishTicks; same.Weather = r.Weather; same.ClassId = r.ClassId;
                            same.TotalMs = r.TotalMs; same.PenaltyMs = r.PenaltyMs; same.Sectors = r.Sectors;   // to the millisecond
                            changed.Add(where);
                        }
                    }

                    var seen = db.GetCollection<RallySeen>("seen").FindAll().ToList();
                    if (recordings != null) seen.AddRange(recordings);
                    all.Sort((a, b) => a.StartTicks.CompareTo(b.StartTicks));
                    for (int i = 0; i < all.Count; i++)
                        if (Recognize(all[i], i + 1 < all.Count ? all[i + 1].StartTicks : long.MaxValue, seen)) changed.Add(all[i]);

                    foreach (var s in removed) { changed.Remove(s); col.Delete(s.Id); }
                    foreach (var s in changed) col.Upsert(s);
                }
                if (changed.Count > 0) Touch();
                return changed.Count;
            }
        }

        /// <summary>Finds what SimHub showed during the session: the version and length of a home-made stage are only there.</summary>
        private static bool Recognize(RallySession s, long next, List<RallySeen> seen)
        {
            if (!string.IsNullOrEmpty(s.SeenName) || RallyStages.IsKnown(s.StageId)) return false;
            long margin = TimeSpan.FromMinutes(3).Ticks;
            long from = s.StartTicks - margin, to = next == long.MaxValue ? next : next - 1;
            foreach (var r in s.Runs) if (r.FinishTicks > 0 && !s.FromRecord) to = Math.Max(Math.Min(to, r.FinishTicks + margin), s.StartTicks);
            if (s.FromRecord) { from = s.StartTicks - TimeSpan.FromMinutes(45).Ticks; to = s.StartTicks; }
            RallySeen best = null;
            foreach (var x in seen)
            {
                string region, name, version;
                if (x.ToTicks < from || x.FromTicks > to || !RallyStages.Split(x.Name, s.StageId, out region, out name, out version)) continue;
                if (best == null || (s.FromRecord ? x.FromTicks > best.FromTicks : x.FromTicks < best.FromTicks)) best = x;
            }
            if (best == null) return false;
            s.SeenName = best.Name; s.LengthM = best.LengthM;
            return true;
        }

        internal static void Warn(string what, Exception ex) { SimHub.Logging.Current.Warn("[TeamPace] Rally " + what + ": " + ex.Message); }
    }

    /// <summary>Which runs count, and what they count for.</summary>
    internal static class RallyRules
    {
        private const double TopAverage = 55;   // m/s: 200 km/h of average, never reached on a stage

        // Names and lengths learnt from any driver's sessions, for the sessions SimHub did not see
        private static readonly Dictionary<string, RallySession> Learnt = new Dictionary<string, RallySession>();

        /// <summary>
        /// Without the times which are not those of the stage: a home-made stage is tried on a piece of
        /// it before it is whole, under the same name in the save.
        /// </summary>
        public static List<RallySession> Usable(List<RallySession> sessions)
        {
            var sectors = new Dictionary<string, int>();
            lock (Learnt)
                foreach (var s in sessions)
                {
                    RallySession l;
                    if (s.LengthM > 0 && !string.IsNullOrEmpty(s.SeenName) && (!Learnt.TryGetValue(s.StageId, out l) || s.LengthM > l.LengthM)) Learnt[s.StageId] = s;
                    foreach (var r in s.Runs) { int n; sectors.TryGetValue(s.StageId, out n); sectors[s.StageId] = Math.Max(n, r.Sectors.Count); }
                }
            var kept = new List<RallySession>();
            foreach (var s in sessions)
            {
                RallySession l; lock (Learnt) Learnt.TryGetValue(s.StageId, out l);
                var stage = Stage(s);
                double longest = stage.Home ? (l != null ? l.LengthM : 0) : stage.Km * 1000;
                if (stage.Home && s.LengthM > 0 && s.LengthM < longest / 2) continue;
                s.Runs.RemoveAll(r => r.DrivenMs() <= 0 || r.DrivenMs() / 1000.0 < longest / TopAverage || r.Sectors.Count < sectors[s.StageId]);
                if (s.Runs.Count > 0) kept.Add(s);
            }
            return kept;
        }

        public static RallyStage Stage(RallySession s)
        {
            if (!string.IsNullOrEmpty(s.SeenName)) return RallyStages.Of(s.StageId, s.SeenName, s.LengthM);
            RallySession l; lock (Learnt) Learnt.TryGetValue(s.StageId, out l);
            var own = RallyStages.Of(s.StageId, null, 0);
            if (l == null || !own.Home) return own;
            // The name is known from another session, not the version this one was run on
            var named = RallyStages.Of(s.StageId, l.SeenName, l.LengthM);
            own.Name = named.Name; own.Region = named.Region; own.Km = named.Km;
            return own;
        }

        /// <summary>The best run in a category, penalties included.</summary>
        public static RallyRun Best(RallySession s, string classId = null)
        {
            RallyRun best = null;
            foreach (var r in s.Runs) if ((string.IsNullOrEmpty(classId) || r.ClassId == classId) && (best == null || r.TotalMs < best.TotalMs)) best = r;
            return best;
        }

        /// <summary>Two drivers on the same stage at the same time.</summary>
        public static bool Together(RallySession a, RallySession b)
        {
            return a.StageId == b.StageId && !a.FromRecord && !b.FromRecord && Math.Abs(a.StartTicks - b.StartTicks) <= TimeSpan.FromMinutes(3).Ticks && Stage(a).Key == Stage(b).Key;
        }

        public static List<RallyBest> Bests(List<RallySession> sessions)
        {
            var map = new Dictionary<string, RallyBest>();
            foreach (var s in sessions)
            {
                var stage = Stage(s);
                foreach (var r in s.Runs)
                {
                    var key = stage.Key + "|" + RallyCategoryStyle.GetShortName(r.ClassId);
                    RallyBest b;
                    if (!map.TryGetValue(key, out b)) map[key] = b = new RallyBest { Key = key, Stage = stage, ClassId = r.ClassId };
                    b.Count++;
                    if (b.Run == null || r.TotalMs < b.Run.TotalMs) { b.Run = r; b.Session = s; }
                }
            }
            return new List<RallyBest>(map.Values);
        }
    }

    /// <summary>A driver's record on a stage in a category.</summary>
    internal class RallyBest
    {
        public string Key;
        public RallyStage Stage;
        public string ClassId;
        public RallyRun Run;
        public RallySession Session;
        public int Count;   // finished runs
    }
}
