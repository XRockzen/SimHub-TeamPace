using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace User.TeamPace
{
    /// <summary>A rally stage as it is shown and compared. Home-made stages have versions: each official one is a stage of its own.</summary>
    internal class RallyStage
    {
        public string Key;       // what times are grouped by: the game's id, and the version of a home-made stage
        public string Name, Version, Region, Country;
        public double Km;        // 0 = unknown
        public string Surface;   // "T" tarmac, "G" gravel, "S" snow, null = unknown
        public bool Home;        // added to the game, not one of its own stages
        public bool Comparable;  // drivers are compared on it: every stage of the game, the official versions of the home-made ones

        public string Title { get { return Name + (Version != null ? " " + Version : ""); } }
    }

    /// <summary>
    /// The stages, cars and categories of Assetto Corsa Rally. The save only knows their internal
    /// names; this list comes from the game's own tables (names, lengths and surfaces).
    /// </summary>
    internal static class RallyStages
    {
        // id | name | km | region | country | surface
        private const string Table = @"
AlsaceS2MunsterFullReverse|Vallée de Munster Descente|10.3|Alsace|FR|T
AlsaceS2MunsterFullForward|Vallée de Munster Montée|10.3|Alsace|FR|T
AlsaceS2MunsterShort1Reverse|Forêt de Munster|6.8|Alsace|FR|T
AlsaceS2MunsterShort1Forward|Luttenbach près Munster|7.0|Alsace|FR|T
AlsaceS2MunsterShort2Reverse|Col du petit Ballon|5.6|Alsace|FR|T
AlsaceS2MunsterShort2Forward|Sommet de Munster|5.3|Alsace|FR|T
AlsaceS4SaverneFullForward|Forêt de Saverne|9.1|Alsace|FR|T
AlsaceS4SaverneFullReverse|Steigenbach|8.9|Alsace|FR|T
AlsaceS4SaverneShort1Forward|Obersteigen|4.6|Alsace|FR|T
AlsaceS4SaverneShort1Reverse|La traversée de La Mossig|4.6|Alsace|FR|T
WelesS4HafrenSouthFullForward|Afon Bidno - Severn|4.8|Pays de Galles|GB|G
WelesS4HafrenSouthFullReverse|Severn - Afon Bidno|4.8|Pays de Galles|GB|G
WelesS3HafrenNorthFullForward|Cwmbiga - Afon Biga|11.3|Pays de Galles|GB|G
WelesS3HafrenNorthFullReverse|Afon Biga - Cwmbiga|11.0|Pays de Galles|GB|G
WelesS3HafrenNorthCut1Forward|Cwmbiga - Fedw Fain|6.1|Pays de Galles|GB|G
WelesS3HafrenNorthCut1Reverse|Fedw Fain - Cwmbiga|6.1|Pays de Galles|GB|G
WelesS3HafrenNorthCut2Forward|Banc Gwyn - Afon Biga|5.4|Pays de Galles|GB|G
WelesS3HafrenNorthCut2Reverse|Afon Biga - Banc Gwyn|5.4|Pays de Galles|GB|G
LivignoTestTrack01FullForward|Circuit de Livigno|0.9|Livigno|IT|S
LivignoTestTrack01FullReverse|Circuit de Livigno inverse|0.9|Livigno|IT|S
MonteCarloS1BolleneFullForward|La Bollène-Vésubie - Peïra Cava|18.2|Monte-Carlo|MC|T
MonteCarloS1BolleneFullReverse|Peïra Cava - La Bollène-Vésubie|18.2|Monte-Carlo|MC|T
MonteCarloS1BolleneCut1Forward|La Bollène-Vésubie - Turini|11.8|Monte-Carlo|MC|T
MonteCarloS1BolleneCut1Reverse|Turini - La Bollène-Vésubie|11.8|Monte-Carlo|MC|T
MonteCarloS1BolleneCut2Forward|Turini - Peïra Cava|6.3|Monte-Carlo|MC|T
MonteCarloS1BolleneCut2Reverse|Peïra Cava - Turini|6.3|Monte-Carlo|MC|T
MonteCarloS1BolleneCut3Forward|Pra d'Alart|5.2|Monte-Carlo|MC|T
MonteCarloS1BolleneCut3Reverse|Sommet de Turini|5.3|Monte-Carlo|MC|T
MonteCarloS2SisteronFullForward|Sisteron - St. Geniez|13.1|Monte-Carlo|MC|T
MonteCarloS2SisteronFullReverse|St. Geniez - Sisteron|13.1|Monte-Carlo|MC|T
MonteCarloS2SisteronCut1Forward|Sisteron - Mézien|7.2|Monte-Carlo|MC|T
MonteCarloS2SisteronCut1Reverse|Mézien - Sisteron|7.2|Monte-Carlo|MC|T
MonteCarloS2SisteronCut2Forward|Mézien - St. Geniez|5.2|Monte-Carlo|MC|T
MonteCarloS2SisteronCut2Reverse|St. Geniez - Mézien|5.2|Monte-Carlo|MC|T
GreeceS4LoutrakiFullForward|Loutraki - Aghii Theodori|10.2|Grèce|GR|G
GreeceS4LoutrakiFullReverse|Aghii Theodori - Loutraki|10.2|Grèce|GR|G
GreeceS4LoutrakiCut1Forward|New Loutraki|4.9|Grèce|GR|G
GreeceS4LoutrakiCut1Reverse|New Loutraki inverse|4.9|Grèce|GR|G
GreeceS4LoutrakiCut2Forward|Aghii Theodori|5.8|Grèce|GR|G
GreeceS4LoutrakiCut2Reverse|Aghii Theodori inverse|5.7|Grèce|GR|G
GreeceS3ElatiaFullForward|Elatia - Zeli|11.6|Grèce|GR|G
GreeceS3ElatiaFullReverse|Zeli - Elatia|11.7|Grèce|GR|G
GreeceS3ElatiaCut1Forward|Elatia|4.9|Grèce|GR|G
GreeceS3ElatiaCut1Reverse|Elatia inverse|6.2|Grèce|GR|G
GreeceS3ElatiaCut2Forward|Zeli|5.5|Grèce|GR|G
GreeceS3ElatiaCut2Reverse|Zeli inverse|5.5|Grèce|GR|G
SwedenS1VargasenFullForward|Vargåsvägen|18.8|Suède|SE|S
SwedenS1VargasenFullReverse|Ransbysätter|18.8|Suède|SE|S
SwedenS1VargasenCut1Forward|Vargåsvägen Est|12.2|Suède|SE|S
SwedenS1VargasenCut1Reverse|Ransbysätter Est|12.1|Suède|SE|S
SwedenS1VargasenCut2Forward|Vargåsvägen Ouest|11.9|Suède|SE|S
SwedenS1VargasenCut2Reverse|Ransbysätter Ouest|12.1|Suède|SE|S
SwedenS1VargasenCut3Forward|Vargåsvägen Sud|10.6|Suède|SE|S
SwedenS1VargasenCut3Reverse|Ransbysätter Sud|10.6|Suède|SE|S
SwedenS3FredriksbergFullForward|Yxtjärnshöjden|12.2|Suède|SE|S
SwedenS3FredriksbergFullReverse|Gravendal|12.2|Suède|SE|S
SwedenS3FredriksbergCut1Forward|Yxtjärnshöjden Ouest|7.2|Suède|SE|S
SwedenS3FredriksbergCu1Reverse|Gravendal Ouest|7.2|Suède|SE|S
SwedenS3FredriksbergCut2Forward|Yxtjärnshöjden Est|6.7|Suède|SE|S
SwedenS3FredriksbergCut2Reverse|Gravendal Est|6.6|Suède|SE|S";

        private static readonly Dictionary<string, RallyStage> Known = Load();

        private static Dictionary<string, RallyStage> Load()
        {
            var map = new Dictionary<string, RallyStage>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in Table.Split('\n'))
            {
                var c = line.Trim().Split('|');
                if (c.Length < 6) continue;
                map[c[0]] = new RallyStage { Key = c[0], Name = c[1], Km = double.Parse(c[2], CultureInfo.InvariantCulture), Region = c[3], Country = c[4], Surface = c[5], Comparable = true };
            }
            return map;
        }

        /// <summary>The stage of a session; its displayed name, seen while driving, tells the version of a home-made one.</summary>
        public static RallyStage Of(string id, string seenName, double seenLengthM)
        {
            RallyStage s;
            if (Known.TryGetValue(id ?? "", out s)) return s;
            var core = Core(id);
            // "WelesS4…", "GreeceS3…": a stage the game added since, not a home-made one
            bool home = !Regex.IsMatch(id ?? "", @"^[A-Z][A-Za-z]+S\d+[A-Z]");
            string name, region, version;
            Split(seenName, id, out region, out name, out version);
            if (name == null)
            {
                name = Regex.Replace(Regex.Replace(core, @"^[A-Z][A-Za-z]+?S\d+(?=[A-Z])", ""), "(?<=[a-z])(?=[A-Z])", " ");
                var v = Regex.Match(name, @"^(.+?) ?V(\d+)$");
                if (v.Success && v.Groups[2].Value != "0") { name = v.Groups[1].Value; version = "V" + v.Groups[2].Value; }
            }
            if (!home) version = null;
            return new RallyStage
            {
                Key = id + (version != null ? "|" + version : ""), Name = name, Version = version, Region = region, Km = seenLengthM / 1000,
                Home = home, Country = home ? "HOME" : null, Comparable = !home || version != null,
            };
        }

        /// <summary>A stage of the game: its id says everything.</summary>
        public static bool IsKnown(string id) { return Known.ContainsKey(id ?? ""); }

        /// <summary>The id without what every stage has: "StCroixAcrlocalFullForward" gives "StCroix".</summary>
        private static string Core(string id)
        {
            var s = Regex.Replace(id ?? "", @"(Full|Short\d*|Cut\d*|Cu\d)?(Forward|Reverse)$", "");
            return Regex.Replace(s, @"(?<=.)Acrl?o?c?a?l?.*$", "");
        }

        /// <summary>
        /// SimHub shows "region name version" ("Alsace Obersteigen"): the name is what the id begins
        /// with. Nothing is found when the name belongs to another stage.
        /// </summary>
        public static bool Split(string seen, string id, out string region, out string name, out string version)
        {
            region = name = version = null;
            if (string.IsNullOrWhiteSpace(seen)) return false;
            var text = seen.Trim();
            var v = Regex.Match(text, @"^(.+?)[\s\-·(]*\bV\s?(\d+)((?:\.\d+)*)\)?$", RegexOptions.IgnoreCase);
            string official = null;
            if (v.Success)
            {
                text = v.Groups[1].Value.Trim();
                // V1, V2, V2.0 are official; V0.2 or V1.3 is a try
                if (int.Parse(v.Groups[2].Value) > 0 && Regex.IsMatch(v.Groups[3].Value, @"^(\.0+)*$")) official = "V" + int.Parse(v.Groups[2].Value);
            }
            var core = Squash(Core(id));
            var words = text.Split(' ');
            for (int i = 0; i < words.Length && core.Length >= 3; i++)
            {
                var rest = string.Join(" ", words, i, words.Length - i);
                var flat = Squash(rest);
                if (flat.Length < 3 || !flat.StartsWith(core, StringComparison.Ordinal) && !core.StartsWith(flat, StringComparison.Ordinal)) continue;
                name = rest; version = official;
                if (i > 0) region = string.Join(" ", words, 0, i);
                return true;
            }
            return false;
        }

        private static string Squash(string s)
        {
            var b = new StringBuilder();
            foreach (var c in s.Normalize(NormalizationForm.FormD))
                if (char.IsLetterOrDigit(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c));
            return b.ToString();
        }

        public static string SurfaceName(string s) { return s == "T" ? "Asphalte" : s == "G" ? "Terre" : s == "S" ? "Neige" : null; }
        public static string SurfaceBg(string s) { return s == "T" ? Tags.Tarmac : s == "G" ? Tags.Gravel : s == "S" ? Tags.Snow : Tags.Unknown; }

        // ─── Cars ─────────────────────────────────────────────────────────────

        // What the internal name begins with, the usual name: the longest first when two begin alike
        private static readonly string[][] Cars =
        {
            new[] { "AlfaRomeo", "Alfa Romeo GTA 1300" },   new[] { "Alpine", "Alpine A110" },                new[] { "Audi", "Audi Quattro Gr.4" },
            new[] { "Citroen", "Citroën Xsara WRC" },       new[] { "Fiat124", "Fiat 124 Abarth" },           new[] { "Fiat131", "Fiat 131 Abarth" },
            new[] { "HyundaiI20", "Hyundai i20 Rally2" },   new[] { "LanciaDeltaS4Evo", "Lancia Delta S4 Evo2" }, new[] { "LanciaDeltaS4", "Lancia Delta S4" },
            new[] { "LanciaDelta", "Lancia Delta Integrale" }, new[] { "LanciaFulvia", "Lancia Fulvia HF" },  new[] { "LanciaRally037", "Lancia 037 Evo2" },
            new[] { "LanciaStratos", "Lancia Stratos HF" }, new[] { "Mini", "Mini Cooper S" },                new[] { "Peugeot206", "Peugeot 206 WRC" },
            new[] { "Peugeot208", "Peugeot 208 Rally4" },   new[] { "Peugeot306", "Peugeot 306 Maxi" },       new[] { "Skoda", "Škoda Fabia RS Rally2" },
            new[] { "Subaru", "Subaru Impreza S3" },        new[] { "Volkswagen", "VW Polo GTI R5" },
        };

        public static string CarName(string id)
        {
            id = id ?? "";
            foreach (var c in Cars) if (id.StartsWith(c[0], StringComparison.OrdinalIgnoreCase)) return c[1];
            return Regex.Replace(id, "(?<=[a-z0-9])(?=[A-Z])", " ");
        }

        public static string WeatherName(string id)
        {
            switch ((id ?? "").Replace("EWeatherType::", ""))
            {
                case "WT_CLEAR":        return "Dégagé";
                case "WT_LIGHT_CLOUDS": return "Quelques nuages";
                case "WT_HEAVY_CLOUDS": return "Couvert";
                case "WT_LIGHT_FOG":    return "Brume";
                case "WT_HEAVY_FOG":    return "Brouillard";
                case "WT_LIGHT_RAIN":   return "Pluie légère";
                case "WT_HEAVY_RAIN":   return "Forte pluie";
                case "WT_STORM":        return "Orage";
                case "WT_LIGHT_SNOW":   return "Neige légère";
                case "WT_HEAVY_SNOW":   return "Forte neige";
                case "WT_BLIZZARD":     return "Blizzard";
                default:                return null;
            }
        }
    }
}
