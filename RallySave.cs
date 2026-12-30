using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace User.TeamPace
{
    /// <summary>One finished run of a stage.</summary>
    public class RallyRun
    {
        public int       Index       { get; set; }   // in the session; a missing number is a run which was not finished
        public string    CarId       { get; set; }
        public string    ClassId     { get; set; }
        public int       TotalMs     { get; set; }   // penalty included
        public int       PenaltyMs   { get; set; }
        public List<int> Sectors     { get; set; }   // ms
        public long      FinishTicks { get; set; }   // UTC, 0 = unknown
        public string    Weather     { get; set; }

        public int DrivenMs() { return TotalMs - PenaltyMs; }

        /// <summary>The same run, read elsewhere in the save (one is in milliseconds, the other in seconds).</summary>
        public bool Same(RallyRun o)
        {
            if (CarId != o.CarId || Sectors.Count != o.Sectors.Count || Math.Abs(TotalMs - o.TotalMs) > 2) return false;
            for (int i = 0; i < Sectors.Count; i++) if (Math.Abs(Sectors[i] - o.Sectors[i]) > 2) return false;
            return true;
        }
    }

    /// <summary>The finished runs of a stage between its loading and the return to the menu.</summary>
    public class RallySession
    {
        public string         Id         { get; set; }
        public string         StageId    { get; set; }
        public string         SeenName   { get; set; }   // as SimHub showed it, for the stages added to the game
        public double         LengthM    { get; set; }   // the same, 0 = unknown
        public long           StartTicks { get; set; }   // UTC
        public bool           FromRecord { get; set; }   // only its best time is known: the game had forgotten the session
        public List<RallyRun> Runs       { get; set; }

        public DateTime Date() { return new DateTime(StartTicks, DateTimeKind.Utc).ToLocalTime(); }
    }

    /// <summary>
    /// Reads the player save of Assetto Corsa Rally: the last sessions with their finished runs, and the
    /// best run per stage and car. The format is not documented: only what adds up is kept, sector
    /// times against the total, dates, counts.
    /// </summary>
    internal static class RallySave
    {
        public const string FileName = "PlayerDataSaveSlot.sav";

        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"acr\Saved\SaveGames");
        public static string FilePath { get { return Path.Combine(Folder, FileName); } }
        public static bool Exists { get { return File.Exists(FilePath); } }

        public class Content
        {
            public List<RallySession> Sessions = new List<RallySession>();
            public List<RallySession> Records  = new List<RallySession>();   // one run each
            public int Doubtful;
        }

        /// <summary>The game may be writing it: read without locking anything.</summary>
        public static Content Read()
        {
            byte[] b;
            using (var f = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var m = new MemoryStream()) { f.CopyTo(m); b = m.ToArray(); }
            return Parse(b);
        }

        public static Content Parse(byte[] b)
        {
            var c = new Content();
            var classes = new Dictionary<string, string>();
            int at = 0;
            while (at < b.Length - 8)
            {
                int p = at; string stage;
                if (!Text(b, ref p, out stage) || !StageId.IsMatch(stage)) { at++; continue; }
                int end;
                if (Records(b, p, stage, c, classes, out end) || Session(b, p, stage, c, out end)) at = end; else at = p;
            }
            foreach (var s in c.Sessions)
                foreach (var r in s.Runs) { string cl; if (classes.TryGetValue(r.CarId, out cl)) r.ClassId = cl; }
            return c;
        }

        private static readonly Regex StageId = new Regex("^[A-Za-z][A-Za-z0-9_]*(Forward|Reverse)$", RegexOptions.CultureInvariant);

        private static bool Session(byte[] b, int p, string stage, Content c, out int end)
        {
            end = p;
            int n;
            if (!Int(b, ref p, out n) || n < 1 || n > 2000) return false;
            var s = new RallySession { StageId = stage, Runs = new List<RallyRun>() };
            int last = -1; bool sure = true;
            for (int i = 0; i < n; i++)
            {
                int index, k; string car;
                if (!Int(b, ref p, out index) || index <= last || index > 100000 || !Text(b, ref p, out car) || !Int(b, ref p, out k) || k < 1 || k > 40) return false;
                last = index;
                var run = new RallyRun { Index = index, CarId = car, Sectors = new List<int>() };
                float before = 0, at = 0;
                for (int j = 0; j < k; j++)
                {
                    int no; float sector;
                    if (!Int(b, ref p, out no) || no != j || !Real(b, ref p, out at) || !Real(b, ref p, out sector) || at < before) return false;
                    if (j == 0 && at != 0 || Math.Abs(at - before - sector) > 0.01f) return false;
                    if (j > 0) { run.Sectors.Add(Ms(sector)); if (sector <= 0) sure = false; }
                    before = at;
                }
                float penalty; long zero;
                if (!Real(b, ref p, out penalty) || penalty < 0 || penalty > 36000 || !Long(b, ref p, out zero)) return false;
                if (zero != 0 || k < 2) sure = false;   // never seen: not understood, not kept
                run.PenaltyMs = Ms(penalty); run.TotalMs = Ms(at) + run.PenaltyMs;
                s.Runs.Add(run);
            }
            long date;
            if (!Long(b, ref p, out date) || !Plausible(date)) return false;
            end = p;
            if (!sure) { c.Doubtful++; return true; }
            s.StartTicks = date;
            s.Id = stage + "@" + date;
            c.Sessions.Add(s);
            return true;
        }

        private static bool Records(byte[] b, int p, string stage, Content c, Dictionary<string, string> classes, out int end)
        {
            end = p;
            int n;
            if (!Int(b, ref p, out n) || n < 1 || n > 500) return false;
            var found = new List<RallySession>();
            for (int i = 0; i < n; i++)
            {
                string car, cls, weather; int total, penalty, k;
                if (!Text(b, ref p, out car) || !Text(b, ref p, out cls) || !Text(b, ref p, out weather) || weather.IndexOf("WT_", StringComparison.Ordinal) < 0) return false;
                if (!Int(b, ref p, out total) || !Int(b, ref p, out penalty) || !Int(b, ref p, out k) || k < 1 || k > 40) return false;
                var run = new RallyRun { CarId = car, ClassId = cls, Weather = weather, TotalMs = total, PenaltyMs = penalty, Sectors = new List<int>() };
                int sum = 0; bool sure = k >= 2 && penalty >= 0;
                for (int j = 0; j < k; j++)
                {
                    int ms;
                    if (!Int(b, ref p, out ms)) return false;
                    if (j == 0 && ms != 0 || j > 0 && ms <= 0) sure = false;
                    if (j > 0) run.Sectors.Add(ms);
                    sum += ms;
                }
                long local;
                if (!Long(b, ref p, out local) || !Plausible(local)) return false;
                classes[car] = cls;
                if (!sure || Math.Abs(total - penalty - sum) > 2) { c.Doubtful++; continue; }
                run.FinishTicks = new DateTime(local, DateTimeKind.Local).ToUniversalTime().Ticks;   // this one is in local time
                found.Add(new RallySession { StageId = stage, Id = stage + "@" + run.FinishTicks, StartTicks = run.FinishTicks, FromRecord = true, Runs = new List<RallyRun> { run } });
            }
            c.Records.AddRange(found);
            end = p;
            return true;
        }

        // ─── Unreal's binary values ───────────────────────────────────────────

        private static int Ms(float seconds) { return (int)Math.Round(seconds * 1000.0); }

        private static bool Plausible(long ticks) { return ticks > new DateTime(2024, 1, 1).Ticks && ticks < DateTime.UtcNow.AddDays(2).Ticks; }

        private static bool Int(byte[] b, ref int p, out int v)
        {
            v = 0;
            if (p + 4 > b.Length) return false;
            v = BitConverter.ToInt32(b, p); p += 4;
            return true;
        }

        private static bool Long(byte[] b, ref int p, out long v)
        {
            v = 0;
            if (p + 8 > b.Length) return false;
            v = BitConverter.ToInt64(b, p); p += 8;
            return true;
        }

        private static bool Real(byte[] b, ref int p, out float v)
        {
            v = 0;
            if (p + 4 > b.Length) return false;
            v = BitConverter.ToSingle(b, p); p += 4;
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }

        private static bool Text(byte[] b, ref int p, out string v)
        {
            v = null;
            if (p + 4 > b.Length) return false;
            int n = BitConverter.ToInt32(b, p);
            if (n < 2 || n > 120 || p + 4 + n > b.Length || b[p + 3 + n] != 0) return false;
            for (int i = p + 4; i < p + 3 + n; i++) if (b[i] < 32 || b[i] > 126) return false;
            v = Encoding.ASCII.GetString(b, p + 4, n - 1);
            p += 4 + n;
            return true;
        }
    }
}
