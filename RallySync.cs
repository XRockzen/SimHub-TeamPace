using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace User.TeamPace
{
    /// <summary>
    /// Keeps the rally results up to date: the game's save after every finish, the teammates' files
    /// through the team folder. Each game has its own files there, an older TeamPace ignores these.
    /// </summary>
    internal static class RallySync
    {
        public const string Extension = ".acr.db";
        public const string GameName = "AssettoCorsaRally";   // SimHub's

        private static FileSystemWatcher _watcher;
        private static Timer _soon, _team;
        private static string _recordings;
        private static readonly object Busy = new object();

        /// <summary>New results were imported or received, raised on a background thread.</summary>
        public static event Action Changed;

        /// <summary>First import and team exchange, then after every save of the game (blocking).</summary>
        public static void Start(string pluginsDataPath)
        {
            _recordings = Path.Combine(pluginsDataPath, "MotionRecords", GameName, "RecordsIndex.json");
            Refresh();
            _soon = new Timer(_ => Refresh(), null, Timeout.Infinite, Timeout.Infinite);
            Watch();
            _team = new Timer(_ => { if (_watcher == null) Watch(); if (Pull() > 0) Tell(); }, null, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
        }

        public static void Stop()
        {
            if (_watcher != null) _watcher.Dispose();
            if (_soon != null) _soon.Dispose();
            if (_team != null) _team.Dispose();
        }

        private static void Watch()
        {
            if (!Directory.Exists(RallySave.Folder)) return;
            try
            {
                _watcher = new FileSystemWatcher(RallySave.Folder, RallySave.FileName);
                // The game writes it in several goes: read once it has settled
                FileSystemEventHandler later = (s, e) => _soon.Change(2500, Timeout.Infinite);
                _watcher.Changed += later; _watcher.Created += later;
                _watcher.Renamed += (s, e) => _soon.Change(2500, Timeout.Infinite);
                _watcher.EnableRaisingEvents = true;
            }
            catch (Exception ex) { RallyStore.Warn("watch", ex); _watcher = null; }
        }

        /// <summary>Reads the save, then exchanges with the team. Returns an error message, or null.</summary>
        public static string Refresh()
        {
            string error = null;
            lock (Busy)
            {
                try { Import(); }
                catch (Exception ex) { RallyStore.Warn("import", ex); error = "sauvegarde du jeu illisible"; }
                Pull();
                if (LmuTeamSync.IsConfigured && RallyStore.Sessions(null).Count > 0) error = Export() ?? error;
            }
            Tell();
            return error;
        }

        private static void Tell()
        {
            NotificationService.CheckRally();
            var h = Changed;
            if (h != null) h();
        }

        public static int Import()
        {
            if (!RallySave.Exists) return 0;
            RallySave.Content save = null;
            for (int attempt = 0; save == null; attempt++)
            {
                try { save = RallySave.Read(); }
                catch (IOException) { if (attempt == 3) throw; Thread.Sleep(700); }
            }
            if (save.Doubtful > 0) SimHub.Logging.Current.Warn(string.Format("[TeamPace] Rally save: {0} entries not understood, left out", save.Doubtful));
            int n = RallyStore.Merge(save, Recordings());
            if (n > 0) SimHub.Logging.Current.Info(string.Format("[TeamPace] Rally import: {0} sessions added or completed", n));
            return n;
        }

        /// <summary>SimHub's own motion recordings, when it makes some: they tell which stage was shown before TeamPace followed the game.</summary>
        private static List<RallySeen> Recordings()
        {
            var list = new List<RallySeen>();
            try
            {
                if (_recordings == null || !File.Exists(_recordings)) return list;
                foreach (var r in (JArray)JObject.Parse(File.ReadAllText(_recordings))["Records"])
                {
                    var s = r["Summary"];
                    if (s == null || string.IsNullOrEmpty((string)s["TrackCode"]) || s["TrackLengthMeters"] == null || s["TrackLengthMeters"].Type == JTokenType.Null) continue;
                    var start = s["Start"].ToObject<DateTimeOffset>().UtcDateTime;
                    list.Add(new RallySeen { Name = (string)s["TrackCode"], LengthM = (double)s["TrackLengthMeters"], FromTicks = start.Ticks, ToTicks = start.AddSeconds((double)s["DurationSeconds"]).Ticks });
                }
            }
            catch (Exception ex) { RallyStore.Warn("recordings", ex); }
            return list;
        }

        // ─── Team ─────────────────────────────────────────────────────────────

        public static string Export()
        {
            RallyStore.SetSetting("PlayerName", LmuSessionStore.PlayerName);   // tells whose file it is
            return LmuTeamSync.Publish(Extension, RallyStore.CopyTo);
        }

        private static int Pull()
        {
            int n = LmuTeamSync.Pull(Extension);
            if (n > 0) RallyStore.Touch();
            return n;
        }

        public static List<TeamDriver> GetDrivers() { return LmuTeamSync.GetDrivers(Extension); }

        // ─── Live ─────────────────────────────────────────────────────────────

        private static RallySeen _seen;
        private static int _nextTick;
        private static long _savedTicks;

        /// <summary>Notes the stage SimHub shows, once a second (called on every frame).</summary>
        public static void Follow(GameReaderCommon.GameData data)
        {
            int tick = Environment.TickCount;
            if (tick - _nextTick < 0 || data.NewData == null) return;
            _nextTick = tick + 1000;
            var name = data.NewData.TrackCode;
            if (string.IsNullOrEmpty(name)) name = data.NewData.TrackName;
            double length = data.NewData.TrackLength;
            if (string.IsNullOrEmpty(name) || length < 50) return;
            long now = DateTime.UtcNow.Ticks;
            if (_seen == null || _seen.Name != name || Math.Abs(_seen.LengthM - length) > 1 || now - _seen.ToTicks > TimeSpan.FromMinutes(2).Ticks)
            {
                _seen = new RallySeen { Name = name, LengthM = length, Kind = data.NewData.SessionTypeName ?? "", FromTicks = now };
                _savedTicks = 0;
            }
            _seen.ToTicks = now;
            if (now - _savedTicks < TimeSpan.FromSeconds(30).Ticks) return;
            _savedTicks = now;
            var s = _seen;
            Task.Run(() => RallyStore.AddSeen(s));   // never a write in SimHub's loop
        }
    }
}
