using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Guide.Core
{
    /// <summary>
    /// Turns a room needs before its exit is in sight, written by hand from play reports. The map
    /// knows such a room as one piece, so the straight line to the exit can go through a wall.
    /// </summary>
    public sealed class Passages
    {
        private sealed class Turn
        {
            [JsonProperty("scene")] public string Scene = null;
            [JsonProperty("exits")] public List<string> Exits = null;
            [JsonProperty("x")] public double[] X = null;
            [JsonProperty("y")] public double[] Y = null;
            [JsonProperty("aim")] public double[] Aim = null;

            public bool Complete =>
                Scene != null && Exits != null && X?.Length == 2 && Y?.Length == 2 && Aim?.Length == 2;
        }

        private readonly List<Turn> turns;

        private Passages(List<Turn> turns) => this.turns = turns;

        public static Passages Empty { get; } = new Passages(new List<Turn>());

        public static Passages Load(string json)
        {
            List<Turn> turns;
            try { turns = JsonConvert.DeserializeObject<List<Turn>>(json); }
            catch (JsonException error) { throw new FormatException(error.Message, error); }
            if (turns == null) throw new FormatException("No passages.");
            if (turns.Any(turn => turn == null || !turn.Complete)) throw new FormatException("Incomplete passage.");
            return new Passages(turns);
        }

        /// <summary>
        /// Where to aim from a spot of a room on the way to an exit, or null to aim at the exit.
        /// The first turn whose area holds the spot wins.
        /// </summary>
        public (double X, double Y)? Aim(string scene, string exit, double x, double y)
        {
            var turn = turns.FirstOrDefault(t => t.Scene == scene && t.Exits.Contains(exit)
                && x >= t.X[0] && x <= t.X[1] && y >= t.Y[0] && y <= t.Y[1]);
            return turn == null ? ((double, double)?)null : (turn.Aim[0], turn.Aim[1]);
        }
    }
}
