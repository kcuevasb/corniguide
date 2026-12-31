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
            Reaper|Titles|CHAPEL_REAPER_MAIN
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
            Drowned Depths|Map Zones|KELP_FOREST
            Storm Cursed Gamorga|Fast Travel|BAY_LOCATION_BLUEISLAND
            Saltbreak Manor|Fast Travel|BAY_LOCATION_MANSION
            Sharpshoal Reef|Fast Travel|BAY_LOCATION_REEF
            The Pillars|Fast Travel|BAY_LOCATION_PILLARS
            Clambite Cove|Fast Travel|BAY_LOCATION_CLAM
            The Salty Shell|Fast Travel|BAY_LOCATION_TAVERN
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

        // Built once: there are more names than .NET's small cache of recent patterns holds.
        // Whole words only: "Lace" is also part of "Place".
        private static readonly (string Name, Regex Pattern, string Sheet, string Key)[] Entries = Keys
            .Select(line => line.Split('|'))
            .Select(parts => (parts[0], new Regex("(?<![A-Za-z])" + Regex.Escape(parts[0]) + "(?![A-Za-z])",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), parts[1], parts[2]))
            .ToArray();

        private static readonly Regex Spaces = new Regex(@"\s+");

        private static readonly Regex HanSpace = new Regex("(?<=[" + Han + "]) (?=[" + Han + "])");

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
            foreach (var (name, pattern, sheet, key) in Entries)
            {
                // The plain look first costs nothing for the many names a phrase lacks.
                if (text.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0 || !pattern.IsMatch(text)) continue;
                var own = game(sheet, key);
                if (string.IsNullOrWhiteSpace(own) || own.StartsWith("!!", StringComparison.Ordinal)) continue;
                own = Spaces.Replace(own.Replace("<br>", " "), " ").Trim();
                text = pattern.Replace(text, match => own);
            }

            // Chinese takes no spaces between its own characters.
            return HanSpace.Replace(text, "");
        }
    }
}
