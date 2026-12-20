using System;
using System.IO;
using System.Reflection;

namespace User.TeamPace
{
    /// <summary>
    /// TeamPace is built against LiteDB 4.1.4, which SimHub shipped until its December 2026
    /// update (it now ships LiteDB 5, whose API and file format differ). A copy of LiteDB 4.1.4
    /// is embedded in the plugin DLL and handed to .NET only when the exact 4.1.4 assembly
    /// cannot be found: an older SimHub still loads its own copy, a newer one loads ours next to
    /// its LiteDB 5 (strong-named assemblies of different versions coexist). The database
    /// format stays the same for every teammate either way.
    /// </summary>
    internal static class EmbeddedLiteDb
    {
        private const string Resource = "User.TeamPace.LiteDB.4.1.4.dll";
        private static readonly object Gate = new object();
        private static bool _hooked;
        private static Assembly _loaded;

        public static void Hook()
        {
            lock (Gate)
            {
                if (_hooked) return;
                _hooked = true;
                AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            }
        }

        private static Assembly Resolve(object sender, ResolveEventArgs args)
        {
            AssemblyName wanted;
            try { wanted = new AssemblyName(args.Name); }
            catch { return null; }
            if (!string.Equals(wanted.Name, "LiteDB", StringComparison.OrdinalIgnoreCase)) return null;
            if (wanted.Version != null && wanted.Version.Major != 4) return null;   // not ours

            lock (Gate)
            {
                if (_loaded != null) return _loaded;
                foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var n = a.GetName();
                    if (n.Name == "LiteDB" && n.Version == new Version(4, 1, 4, 0)) return _loaded = a;
                }
                try
                {
                    using (var s = typeof(EmbeddedLiteDb).Assembly.GetManifestResourceStream(Resource))
                    {
                        if (s == null) return null;
                        var bytes = new byte[s.Length];
                        int read = 0;
                        while (read < bytes.Length)
                        {
                            int r = s.Read(bytes, read, bytes.Length - read);
                            if (r <= 0) break;
                            read += r;
                        }
                        _loaded = Assembly.Load(bytes);
                    }
                    try { SimHub.Logging.Current.Info("[TeamPace] LiteDB 4.1.4 chargée depuis le plugin (SimHub fournit une autre version)"); }
                    catch { }
                    return _loaded;
                }
                catch (Exception ex)
                {
                    try { SimHub.Logging.Current.Error("[TeamPace] Impossible de charger LiteDB 4.1.4 embarquée : " + ex.Message); }
                    catch { }
                    return null;
                }
            }
        }
    }
}
