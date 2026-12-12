using System.Collections.Generic;
using System.Linq;

namespace Guide.Core
{
    /// <summary>
    /// Keeps the last route for each set of avoided events. A route depends only on the map,
    /// the two areas, what the player can do and what is avoided, so there is no need to
    /// search again while those stay the same.
    /// </summary>
    public sealed class RouteCache
    {
        private sealed class Entry
        {
            public Graph Graph;
            public string From, To;
            public HashSet<string> Have;
            public Route Route;
        }

        // One for each set of avoided events and target: a refresh may ask about many.
        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

        public Route Find(Graph onGraph, string fromNode, string toNode, ISet<string> can, ISet<string> avoid = null)
        {
            var key = (avoid == null ? "" : string.Join("\n", avoid.OrderBy(id => id, System.StringComparer.Ordinal)))
                + "\t" + fromNode + "\t" + toNode;
            if (entries.TryGetValue(key, out var kept) && onGraph == kept.Graph && fromNode == kept.From
                && toNode == kept.To && kept.Have.SetEquals(can))
                return kept.Route;
            var route = Pathfinder.Find(onGraph, fromNode, toNode, can, avoid);
            if (entries.Count >= 64) entries.Clear();
            // A copy: the caller may go on changing its own set.
            entries[key] = new Entry
            {
                Graph = onGraph, From = fromNode, To = toNode, Have = new HashSet<string>(can), Route = route
            };
            return route;
        }
    }
}
