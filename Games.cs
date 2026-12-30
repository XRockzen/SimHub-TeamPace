using System;
using System.Collections.Generic;

namespace User.TeamPace
{
    /// <summary>
    /// The games TeamPace follows. Each has its own database, team files, drivers and pages: only one
    /// is shown at a time. The list is hidden while a single game has something to show.
    /// </summary>
    internal static class Games
    {
        public const string Lmu = "lmu", Rally = "acr";

        public class Game
        {
            public string Id, Name;
            public override string ToString() { return Name; }
        }

        private static readonly Game[] All = { new Game { Id = Lmu, Name = "LMU" }, new Game { Id = Rally, Name = "AC Rally" } };

        private static string _current;
        private static string _running;

        /// <summary>Another game was started: its pages are to be shown (raised on SimHub's thread).</summary>
        public static event Action Followed;

        public static string Current { get { return _current ?? (_current = RallyStore.GetSetting("Game") == Rally ? Rally : Lmu); } }
        public static bool IsRally { get { return Current == Rally; } }

        /// <summary>The games with something to show; the current one is always among them.</summary>
        public static List<Game> Available()
        {
            bool rally = RallySave.Exists || RallySync.GetDrivers().Count > 1 || RallyStore.Sessions(null).Count > 0;
            bool lmu = !rally || LmuSessionStore.GetSessionCount() > 0 || LmuTeamSync.GetDrivers().Count > 1 || !string.IsNullOrEmpty(LmuSessionStore.ResultsPath);
            var list = new List<Game>();
            foreach (var g in All) if (g.Id == Rally ? rally : lmu) list.Add(g);
            if (!list.Exists(g => g.Id == Current)) _current = list[0].Id;
            return list;
        }

        public static void Choose(string id)
        {
            if (id == Current) return;
            _current = id;
            RallyStore.SetSetting("Game", id);
        }

        /// <summary>The game being played is the one shown, from its start on; the choice stays free afterwards.</summary>
        public static void Follow(string simHubName)
        {
            if (simHubName == _running) return;
            _running = simHubName;
            var id = simHubName == "LMU" ? Lmu : simHubName == RallySync.GameName ? Rally : null;
            if (id == null || id == Current) return;
            _current = id;
            System.Threading.Tasks.Task.Run(() => RallyStore.SetSetting("Game", id));
            var h = Followed;
            if (h != null) h();
        }
    }
}
