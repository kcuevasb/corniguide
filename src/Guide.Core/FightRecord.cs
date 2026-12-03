using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Guide.Core
{
    /// <summary>
    /// How often the player has died at each fight, for each save slot. Kept by the mod: the
    /// game's save is never written.
    /// </summary>
    public sealed class FightRecord
    {
        /// <summary>Deaths from which the guide offers a way round.</summary>
        public const int Limit = 5;

        private readonly Dictionary<int, Dictionary<string, int>> slots;

        private FightRecord(Dictionary<int, Dictionary<string, int>> slots) => this.slots = slots;

        public static FightRecord Empty() => new FightRecord(new Dictionary<int, Dictionary<string, int>>());

        public static FightRecord Load(string json)
        {
            Dictionary<int, Dictionary<string, int>> read;
            try
            {
                read = JsonConvert.DeserializeObject<Dictionary<int, Dictionary<string, int>>>(json);
            }
            catch (JsonException error)
            {
                throw new FormatException("Not a record of deaths: " + error.Message, error);
            }

            if (read == null || read.ContainsValue(null)) throw new FormatException("Not a record of deaths");
            return new FightRecord(read);
        }

        public string ToJson() => JsonConvert.SerializeObject(slots);

        /// <summary>Counts one more death and returns how many there are now.</summary>
        public int Add(int slot, string eventId)
        {
            if (!slots.TryGetValue(slot, out var fights)) slots[slot] = fights = new Dictionary<string, int>();
            fights.TryGetValue(eventId, out var deaths);
            return fights[eventId] = deaths + 1;
        }

        public bool TooHard(int slot, string eventId) =>
            slots.TryGetValue(slot, out var fights) && fights.TryGetValue(eventId, out var deaths) && deaths >= Limit;
    }
}
