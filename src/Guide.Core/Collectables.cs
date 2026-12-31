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

        /// <summary>masks, spools or tools; set when the list is read.</summary>
        [JsonIgnore]
        public string Kind;

        /// <summary>Where it lies in its room, to put a dot on it.</summary>
        public double? X, Y;

        /// <summary>Room name and object name the save remembers it by.</summary>
        public List<List<string>> Saved;

        /// <summary>
        /// What has to hold before the game offers it (a shop good, a reward), asked the same way
        /// as <see cref="Saved"/>; null when it is there from the start.
        /// </summary>
        public List<List<string>> Needs;

        public bool IsOffered(Func<string, string, bool> isSet) =>
            Needs == null || Needs.All(item => isSet(item[0], item[1]));

        /// <summary>True when any one of the saved objects means it is taken; else all of them.</summary>
        public bool Any;

        public bool IsTaken(Func<string, string, bool> isSet) =>
            Any ? Saved.Any(item => isSet(item[0], item[1])) : Saved.All(item => isSet(item[0], item[1]));
    }

    /// <summary>The collectibles the guide can send the player to, by kind.</summary>
    public sealed class Collectables
    {
        public const string Masks_ = "masks", Spools_ = "spools", Tools_ = "tools";

        /// <summary>Stands in the saved list for "ask the game's list of tools", which has no room.</summary>
        public const string ToolScene = "@tool";

        /// <summary>Stands in the saved list for "ask the save's own yes/no flag of this name".</summary>
        public const string FlagScene = "@flag";

        /// <summary>
        /// One way to ask whether something is taken: tools by name, purchases and rewards by the
        /// save's flag, or a number of the save's being at least so much ("field>=2"), the rest by
        /// room and object.
        /// </summary>
        public static Func<string, string, bool> Route(Func<string, string, bool> isSet, Func<string, bool> ownsTool,
            Func<string, bool> flag, Func<string, bool> questDone = null, Func<string, object> read = null) =>
            (scene, name) => scene == ToolScene ? ownsTool(name)
                : scene == FlagScene ? name.Contains(">=") ? read != null && SaveEvents.Holds(name, read) : flag(name)
                : scene == QuestScene ? questDone != null && questDone(name)
                : isSet(scene, name);

        /// <summary>Stands in the saved list for "ask whether the save has this quest finished".</summary>
        public const string QuestScene = "@quest";

        /// <summary>Every kind the list can hold, in the order the menu shows them.</summary>
        public static readonly string[] Kinds = { Masks_, Spools_, Tools_ };

        private sealed class Data
        {
#pragma warning disable CS0649 // filled by the JSON deserializer
            public List<Shard> Masks, Spools, Tools;
#pragma warning restore CS0649
        }

        public IReadOnlyList<Shard> Masks { get; }
        public IReadOnlyList<Shard> Spools { get; }
        public IReadOnlyList<Shard> Tools { get; }

        private Collectables(List<Shard> masks, List<Shard> spools, List<Shard> tools)
        {
            Masks = masks;
            Spools = spools;
            Tools = tools;
        }

        public IReadOnlyList<Shard> Of(string kind) =>
            kind == Masks_ ? Masks : kind == Spools_ ? Spools : kind == Tools_ ? Tools
                : throw new ArgumentException("Unknown kind " + kind);

        public static Collectables Load(string json)
        {
            Data data;
            try { data = JsonConvert.DeserializeObject<Data>(json); }
            catch (JsonException error) { throw new FormatException(error.Message, error); }
            // Masks are always there; the other kinds may be missing from an older list.
            if (data?.Masks == null) throw new FormatException("Incomplete collectibles: no masks");
            var lists = new[] { (Masks_, data.Masks), (Spools_, data.Spools ?? new List<Shard>()),
                (Tools_, data.Tools ?? new List<Shard>()) };
            foreach (var (kind, list) in lists)
            {
                var broken = list.FirstOrDefault(shard => shard == null || shard.Id == null || shard.Node == null
                    || shard.Saved == null || shard.Saved.Count == 0
                    || shard.Saved.Concat(shard.Needs ?? new List<List<string>>())
                        .Any(item => item == null || item.Count != 2));
                if (list.Contains(null) || broken != null)
                    throw new FormatException("Incomplete collectibles: " + kind + " " + broken?.Id);
                foreach (var shard in list) shard.Kind = kind;
            }

            return new Collectables(data.Masks, data.Spools ?? new List<Shard>(), data.Tools ?? new List<Shard>());
        }
    }

    /// <summary>Which collectibles the guide is taking the player to, and which the save has.</summary>
    public sealed class Collect
    {
        private readonly Collectables items;
        private readonly Func<string, string, bool> isSet;
        private readonly string[] kinds;

        /// <summary>The kinds to take the player to; none given means all of them.</summary>
        public Collect(Collectables items, Func<string, string, bool> isSet, params string[] kinds)
        {
            this.items = items;
            this.isSet = isSet;
            this.kinds = kinds.Length == 0 ? Collectables.Kinds : kinds;
        }

        /// <summary>What of the chosen kinds the save does not have yet.</summary>
        public IEnumerable<Shard> Pending() =>
            kinds.SelectMany(kind => items.Of(kind)).Where(shard => !shard.IsTaken(isSet));

        /// <summary>False while the game does not offer it yet: still missing, but no place to go to.</summary>
        public bool IsOffered(Shard shard) => shard.IsOffered(isSet);

        /// <summary>Taken and total for each kind, to leave a trace in the play report.</summary>
        public IDictionary<string, (int Taken, int Total)> Counts() =>
            Collectables.Kinds.ToDictionary(kind => kind,
                kind => (items.Of(kind).Count(shard => shard.IsTaken(isSet)), items.Of(kind).Count));
    }
}
