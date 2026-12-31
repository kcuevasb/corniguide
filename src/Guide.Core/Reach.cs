using System.Collections.Generic;
using System.Linq;

namespace Guide.Core
{
    /// <summary>
    /// Everywhere the player can get to from one area with what they can do. The searches it
    /// needs are the same for every target, so asking for many targets pays for them once.
    /// </summary>
    internal sealed class Reach
    {
        private readonly Graph graph;
        private readonly string from;
        private readonly HashSet<string> have, avoid, walls;
        private readonly Dictionary<string, Route> routes = new Dictionary<string, Route>();

        // The way into each area, by how many of the pending events count as done.
        private readonly Dictionary<int, Dictionary<string, Edge>> ways = new Dictionary<int, Dictionary<string, Edge>>();
        private readonly Dictionary<string, Edge> open;
        private Dictionary<string, int> order;
        private Dictionary<string, StoryEvent> events;

        /// <summary>Copies the sets: the caller may go on changing its own.</summary>
        public Reach(Graph graph, string from, ISet<string> have, ISet<string> avoid)
        {
            this.graph = graph;
            this.from = from;
            this.have = new HashSet<string>(have);
            this.avoid = new HashSet<string>(avoid ?? Enumerable.Empty<string>());
            walls = new HashSet<string>(graph.Events
                .Where(e => this.avoid.Contains(e.Id) && !have.Contains(e.Id)).Select(e => e.Node));
            open = graph.Node(from) == null ? null : Pathfinder.Explore(graph, from, this.have, walls);
        }

        /// <summary>True while the map and what the player can do are still the ones it was made for.</summary>
        public bool Holds(Graph onGraph, ISet<string> can) => onGraph == graph && have.SetEquals(can);

        /// <summary>See <see cref="Pathfinder.Find"/>.</summary>
        public Route To(string target)
        {
            if (open == null || graph.Node(target) == null) return null;
            if (!routes.TryGetValue(target, out var route)) routes[target] = route = Search(target);
            return route;
        }

        private Route Search(string toNode)
        {
            var path = PathTo(toNode, open);
            if (path != null) return ToRoute(toNode, path, null);

            if (order == null)
            {
                order = Pathfinder.Obtainable(graph, from, have, avoid, walls);
                events = graph.Events.Where(e => order.ContainsKey(e.Id))
                    .GroupBy(e => e.Id).ToDictionary(group => group.Key, group => group.First());
            }

            var target = toNode;
            var limit = order.Count;
            StoryEvent pending = null;
            while (true)
            {
                path = PathTo(target, WaysWith(limit));
                if (path == null) return null;

                // What still blocks: the first closed door on the way, then the event itself.
                var blocked = path.FirstOrDefault(edge => !edge.IsOpen(have))?.Any
                    ?? (pending != null && !pending.IsOpen(have) ? pending.Any : null);
                if (blocked == null) return ToRoute(target, path, pending?.Id);

                // Of the usable alternatives, take the one that can be finished soonest.
                var clause = blocked
                    .Where(c => c.All(t => have.Contains(t) || (order.TryGetValue(t, out var at) && at < limit)))
                    .OrderBy(c => c.Where(t => !have.Contains(t)).Select(t => order[t]).DefaultIfEmpty(-1).Max())
                    .FirstOrDefault();
                var next = clause?.FirstOrDefault(t => !have.Contains(t));
                if (next == null) return null;

                // The limit only goes down, so this always ends.
                limit = order[next];
                pending = events[next];
                target = pending.Node;
            }
        }

        /// <summary>The ways once the first <paramref name="limit"/> pending events are done.</summary>
        private Dictionary<string, Edge> WaysWith(int limit)
        {
            if (ways.TryGetValue(limit, out var found)) return found;
            var known = new HashSet<string>(have);
            known.UnionWith(order.Where(pair => pair.Value < limit).Select(pair => pair.Key));
            return ways[limit] = Pathfinder.Explore(graph, from, known, walls);
        }

        /// <summary>Shortest list of edges to the target; null when there is none.</summary>
        private static List<Edge> PathTo(string target, Dictionary<string, Edge> cameBy)
        {
            if (!cameBy.ContainsKey(target)) return null;
            var path = new List<Edge>();
            for (var edge = cameBy[target]; edge != null; edge = cameBy[edge.From]) path.Add(edge);
            path.Reverse();
            return path;
        }

        private static Route ToRoute(string target, List<Edge> path, string pendingEventId)
        {
            var exit = path.FirstOrDefault(edge => edge.ExitScene != null);
            return new Route
            {
                NextExitScene = exit?.ExitScene,
                ExitNodeId = exit?.From ?? target,
                PendingEventId = pendingEventId,
                Path = path
            };
        }
    }
}
