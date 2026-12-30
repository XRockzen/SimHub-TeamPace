using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace User.TeamPace
{
    /// <summary>
    /// The games TeamPace follows. Each has its own database, team files, drivers and pages: only one
    /// is shown at a time. The choice is hidden while a single game has something to show.
    /// </summary>
    internal static class Games
    {
        public const string Lmu = "lmu", Rally = "acr";

        public class Game
        {
            public string Id, Name, Short;
            public int SteamId;

            private bool _looked;
            private ImageSource _icon;

            /// <summary>The icon Steam installed for the game on this PC; null when the game is not there.</summary>
            public ImageSource Icon
            {
                get
                {
                    if (!_looked) { _looked = true; _icon = ReadIcon(SteamId); }
                    return _icon;
                }
            }
        }

        private static readonly Game[] All = { 
            new Game { Id = Lmu,   Name = "Le Mans Ultimate",    Short = "LMU", SteamId = 2399420 },
            new Game { Id = Rally, Name = "Assetto Corsa Rally", Short = "ACR", SteamId = 3917090 }
        };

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

        // The logos belong to the games: read from this PC, never shipped with the plugin
        private static ImageSource ReadIcon(int steamId)
        {
            try
            {
                string path;
                using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (var key = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App " + steamId))
                    path = key == null ? null : key.GetValue("DisplayIcon") as string;
                if (path == null || !File.Exists(path)) return null;
                using (var f = File.OpenRead(path))
                {
                    var frames = BitmapDecoder.Create(f, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.OrderBy(x => x.PixelWidth).ThenBy(x => x.Format.BitsPerPixel).ToList();
                    int width = (frames.Find(x => x.PixelWidth >= 48) ?? frames.Last()).PixelWidth;
                    var frame = frames.Last(x => x.PixelWidth == width);
                    if (frame.CanFreeze) frame.Freeze();
                    return frame;
                }
            }
            catch (Exception ex) { RallyStore.Warn("icon", ex); return null; }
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
