using System.Collections.Generic;
using System.Linq;

namespace Guide.Core
{
    /// <summary>
    /// Keeps what can be reached from the last areas asked about, with the routes found. A
    /// route depends only on the map, the two areas, what the player can do and what is
    /// avoided, so there is no need to search again while those stay the same.
    /// </summary>
    public sealed class RouteCache
    {
        // A refresh asks from a few areas at most, each with or without some avoided events.
        private const int Kept = 16;

        private readonly Dictionary<string, Reach> reaches = new Dictionary<string, Reach>();

        public Route Find(Graph onGraph, string fromNode, string toNode, ISet<string> can, ISet<string> avoid = null)
        {
            var key = (avoid == null ? "" : string.Join("\n", avoid.OrderBy(id => id, System.StringComparer.Ordinal)))
                + "\t" + fromNode;
            if (!reaches.TryGetValue(key, out var reach) || !reach.Holds(onGraph, can))
            {
                if (reaches.Count >= Kept) reaches.Clear();
                reaches[key] = reach = new Reach(onGraph, fromNode, can, avoid);
            }

            return reach.To(toNode);
        }
    }
}
