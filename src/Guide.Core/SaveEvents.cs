using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Guide.Core
{
    /// <summary>
    /// Which objects the game remembers for each event of the map: levers pulled, walls
    /// broken, fights won. Each object is a room name and its name there; the room "@flag"
    /// stands for a field of the save itself, set, or at least a number ("field>=1").
    /// </summary>
    public sealed class SaveEvents
    {
        public const string FlagScene = "@flag";

        private readonly Dictionary<string, List<List<string>>> table;

        private SaveEvents(Dictionary<string, List<List<string>>> table) => this.table = table;

        public static SaveEvents Load(string json)
        {
            Dictionary<string, List<List<string>>> table;
            try { table = JsonConvert.DeserializeObject<Dictionary<string, List<List<string>>>>(json); }
            catch (JsonException error) { throw new FormatException(error.Message, error); }
            if (table == null) throw new FormatException("No events.");
            var broken = table.FirstOrDefault(pair => pair.Value == null || pair.Value.Count == 0
                || pair.Value.Any(item => item == null || item.Count != 2));
            if (broken.Key != null) throw new FormatException("Incomplete event: " + broken.Key);
            return new SaveEvents(table);
        }

        /// <summary>
        /// Events already done. Every object of an event has to be set: when in doubt the
        /// guide asks again rather than sending the player through a closed wall.
        /// </summary>
        public ISet<string> Done(Func<string, string, bool> isSet, Func<string, object> read = null) =>
            new HashSet<string>(table
                .Where(pair => pair.Value.All(item => item[0] == FlagScene
                    ? read != null && Holds(item[1], read) : isSet(item[0], item[1])))
                .Select(pair => pair.Key));

        internal static bool Holds(string flag, Func<string, object> read)
        {
            var parts = flag.Split(new[] { ">=" }, StringSplitOptions.None);
            var value = read(parts[0]);
            return parts.Length == 1 ? true.Equals(value)
                : value != null && Convert.ToDouble(value) >= int.Parse(parts[1]);
        }
    }
}
