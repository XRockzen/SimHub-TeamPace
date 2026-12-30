using System;

namespace User.TeamPace
{
    /// <summary>The categories of Assetto Corsa Rally: their name in the game, one colour per group.</summary>
    internal static class RallyCategoryStyle
    {
        public static string GetShortName(string carClass)
        {
            switch (carClass ?? "")
            {
                case "":         return "?";
                case "WR20Evo1": return "WR Evo1";
                case "WR20Evo2": return "WR Evo2";
                default:         return carClass.Replace('_', ' ');   // A8_Evo2
            }
        }

        public static string GetBg(string carClass)
        {
            var c = carClass ?? "";
            if (c.StartsWith("WR", StringComparison.Ordinal))    return "#CC6A1E8E";
            if (c == "Rally4")                                   return "#CC00695C";
            if (c.StartsWith("Rally", StringComparison.Ordinal)) return "#CC2E7D32";
            if (c.StartsWith("H", StringComparison.Ordinal))     return "#CC8D5524";   // groups 2 and 4
            if (c.StartsWith("B", StringComparison.Ordinal))     return "#CCB71C1C";
            if (c == "S")                                        return "#CCAD1457";
            if (c.StartsWith("A", StringComparison.Ordinal) || c == "K11") return "#CC1565B0";
            return Tags.Unknown;
        }
    }
}
