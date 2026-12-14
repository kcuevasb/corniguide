using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Guide.Core
{
    /// <summary>One fish the game lets the player catch: its item id and where its name is kept.</summary>
    public sealed class FishEntry
    {
        public string Id;
        public string Sheet;
        public string Key;

        /// <summary>Where it is caught and with which lure (standard, lava or lifeblood); empty when unknown.</summary>
        public string Zone = "", Lure = "";

        /// <summary>The game's own region for it and where the text of its hint is kept; empty when unknown.</summary>
        public string Region = "", HintSheet = "", HintKey = "";
    }

    /// <summary>How many fish the save has, and which it lacks.</summary>
    public sealed class FishCount
    {
        public int Caught { get; }
        public int Total { get; }
        public IReadOnlyList<FishEntry> Missing { get; }

        public FishCount(int caught, int total, IReadOnlyList<FishEntry> missing)
        {
            Caught = caught;
            Total = total;
            Missing = missing;
        }
    }

    /// <summary>The fish of the game, read from data/fish.json.</summary>
    public sealed class FishList
    {
        private sealed class Data
        {
#pragma warning disable CS0649 // filled by the JSON deserializer
            public List<FishEntry> Fish;
#pragma warning restore CS0649
        }

        public IReadOnlyList<FishEntry> Fish { get; }

        private static readonly System.Text.RegularExpressions.Regex Tags =
            new System.Text.RegularExpressions.Regex("<[^>]*>|\\s+");

        /// <summary>A hint of the game as one plain line: its line-break tags become spaces.</summary>
        public static string CleanHint(string text) => Tags.Replace(text ?? "", " ").Trim();

        private FishList(List<FishEntry> fish) => Fish = fish;

        public static FishList Load(string json)
        {
            Data data;
            try { data = JsonConvert.DeserializeObject<Data>(json); }
            catch (JsonException error) { throw new FormatException(error.Message, error); }
            if (data?.Fish == null || data.Fish.Any(f => f == null || f.Id == null || f.Sheet == null || f.Key == null))
                throw new FormatException("Incomplete fish list");
            return new FishList(data.Fish);
        }

        /// <summary>Counts every fish, whatever lure it needs.</summary>
        public FishCount Count(Func<string, bool> has) => Count(has, lure => true);

        /// <summary>
        /// Counts the fish the player can try for: those whose lure is owned, and any already caught.
        /// </summary>
        /// <param name="has">True when the save has the fish with this item id.</param>
        /// <param name="ownsLure">True for "standard", "lava" or "lifeblood" when the player has that lure.</param>
        public FishCount Count(Func<string, bool> has, Func<string, bool> ownsLure)
        {
            var reachable = Fish.Where(fish => has(fish.Id) || ownsLure(fish.Lure == "" ? "standard" : fish.Lure)).ToList();
            var missing = reachable.Where(fish => !has(fish.Id)).ToList();
            return new FishCount(reachable.Count - missing.Count, reachable.Count, missing);
        }
    }
}
