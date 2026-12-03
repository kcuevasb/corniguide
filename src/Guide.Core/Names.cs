using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Guide.Core
{
    /// <summary>
    /// Swaps the English proper names in a phrase for the ones the game shows. Only the keys
    /// are kept here; the words are read from the game while it runs.
    /// </summary>
    public static class Names
    {
        private static readonly string[] Keys = @"
            Moss Mother|Journal|NAME_MOSSBONE_MOTHER
            Bell Beast|Journal|NAME_BONE_BEAST
            Lost Lace|Journal|NAME_LOST_LACE
            Lace|Journal|NAME_LACE
            Fourth Chorus|Journal|NAME_SONG_GOLEM
            Widow|Journal|NAME_SPINNER_BOSS
            Last Judge|Journal|NAME_LAST_JUDGE
            Cogwork Dancers|Journal|NAME_CLOCKWORK_DANCER
            Grand Mother Silk|Journal|NAME_SILK_BOSS
            Silkspear|UI|INV_NAME_SKILL_THROW
            Swift Step|UI|INV_NAME_SKILL_SPRINT
            Drifter's Cloak|UI|INV_NAME_DRESS_BROLLY
            Cling Grip|UI|INV_NAME_WALLJUMP
            Ruined Chapel|Map Zones|BONECHURCH
            Mosshome|Map Zones|MOSSTOWN
            Bellhart|Map Zones|BELLTOWN
            Bilewater|Map Zones|SWAMP
            Blasted Steps|Map Zones|JUDGE_STEPS
            Bone Bottom|Map Zones|BONETOWN
            Choral Chambers|Map Zones|HIGH_HALLS
            Cogwork Core|Map Zones|COG_CORE
            Deep Docks|Map Zones|DOCKS
            Far Fields|Map Zones|WILDS
            Grand Gate|Map Zones|FRONT_GATE
            Greymoor|Map Zones|GREYMOOR
            High Halls|Map Zones|HANG
            Hunter's March|Map Zones|HUNTERS_NEST
            Memorium|Map Zones|ARBORIUM
            Moss Grotto|Map Zones|MOSS_CAVE
            Mount Fay|Map Zones|PEAK
            Putrified Ducts|Map Zones|AQUEDUCT
            Sands of Karak|Map Zones|RED_CORAL_GORGE
            Shellwood|Map Zones|SHELLWOOD_THICKET
            Sinner's Road|Map Zones|DUSTPENS
            The Abyss|Map Zones|ABYSS
            The Cradle|Map Zones|CRADLE
            The Marrow|Map Zones|PATH_OF_BONE
            The Slab|Map Zones|THE_SLAB
            Underworks|Map Zones|UNDERSTORE
            Verdania|Map Zones|CLOVER
            Weavenest Atla|Map Zones|WEAVER_SHRINE
            Whispering Vaults|Map Zones|LIBRARY
            Whiteward|Map Zones|WARD
            Wisp Thicket|Map Zones|WISP
            Wormways|Map Zones|CRAWLSPACE"
            .Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();

        private const string Han = "一-鿿";

        /// <summary>
        /// The game's names, only when it is set to the guide's language: in any other the
        /// phrase would mix two.
        /// </summary>
        public static string Localise(string text, Texts texts, string gameCode, Func<string, string, string> game) =>
            gameCode != null && gameCode.StartsWith(texts.Code, StringComparison.OrdinalIgnoreCase)
                ? Localise(text, game)
                : text;

        /// <summary>
        /// <paramref name="game"/> takes a sheet and a key and gives the game's text, or null.
        /// A name the game cannot give stays in English.
        /// </summary>
        public static string Localise(string text, Func<string, string, string> game)
        {
            if (string.IsNullOrEmpty(text)) return text;
            foreach (var entry in Keys)
            {
                var parts = entry.Split('|');
                // Whole words only: "Lace" is also part of "Place".
                var name = "(?<![A-Za-z])" + Regex.Escape(parts[0]) + "(?![A-Za-z])";
                if (!Regex.IsMatch(text, name, RegexOptions.IgnoreCase)) continue;
                var own = game(parts[1], parts[2]);
                if (string.IsNullOrWhiteSpace(own) || own.StartsWith("!!", StringComparison.Ordinal)) continue;
                own = Regex.Replace(own.Replace("<br>", " "), @"\s+", " ").Trim();
                text = Regex.Replace(text, name, match => own, RegexOptions.IgnoreCase);
            }

            // Chinese takes no spaces between its own characters.
            return Regex.Replace(text, "(?<=[" + Han + "]) (?=[" + Han + "])", "");
        }
    }
}
