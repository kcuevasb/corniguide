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

        /// <param name="has">True when the save has the fish with this item id.</param>
        public FishCount Count(Func<string, bool> has)
        {
            var missing = Fish.Where(fish => !has(fish.Id)).ToList();
            return new FishCount(Fish.Count - missing.Count, Fish.Count, missing);
        }
    }
}
