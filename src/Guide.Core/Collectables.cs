using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Guide.Core
{
    /// <summary>One collectible the game saves on its own: a place on the map and its object.</summary>
    public sealed class Shard
    {
        public string Id;
        public string Scene;
        public string Node;

        /// <summary>Where it lies in its room, to put a dot on it.</summary>
        public double? X, Y;

        /// <summary>Room name and object name the save remembers it by; all must be set.</summary>
        public List<List<string>> Saved;
    }

    /// <summary>The collectibles the guide can send the player to, by kind.</summary>
    public sealed class Collectables
    {
        private sealed class Data
        {
#pragma warning disable CS0649 // filled by the JSON deserializer
            public List<Shard> Masks;
#pragma warning restore CS0649
        }

        public IReadOnlyList<Shard> Masks { get; }

        private Collectables(List<Shard> masks) => Masks = masks;

        public static Collectables Load(string json)
        {
            Data data;
            try { data = JsonConvert.DeserializeObject<Data>(json); }
            catch (JsonException error) { throw new FormatException(error.Message, error); }
            var broken = data?.Masks?.FirstOrDefault(shard => shard == null || shard.Id == null || shard.Node == null
                || shard.Saved == null || shard.Saved.Count == 0
                || shard.Saved.Any(item => item == null || item.Count != 2));
            if (data?.Masks == null || data.Masks.Contains(null) || broken != null)
                throw new FormatException("Incomplete collectibles: " + broken?.Id);
            return new Collectables(data.Masks);
        }
    }

    /// <summary>Which collectibles the guide is taking the player to, and which the save has.</summary>
    public sealed class Collect
    {
        private readonly Collectables items;
        private readonly Func<string, string, bool> isSet;

        public Collect(Collectables items, Func<string, string, bool> isSet)
        {
            this.items = items;
            this.isSet = isSet;
        }

        /// <summary>The mask shards the save does not have yet.</summary>
        public IEnumerable<Shard> PendingMasks() =>
            items.Masks.Where(shard => !shard.Saved.All(item => isSet(item[0], item[1])));
    }
}
