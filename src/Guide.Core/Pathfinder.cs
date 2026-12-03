using System.Collections.Generic;
using System.Linq;

namespace Guide.Core
{
    public sealed class Route
    {
        /// <summary>Scene behind the next exit to take; null when the target is in this room.</summary>
        public string NextExitScene;

        /// <summary>Node the exit leaves from, or the target node when there is no exit.</summary>
        public string ExitNodeId;

        /// <summary>Story event to do first; null when the way is already open.</summary>
        public string PendingEventId;

        /// <summary>Every edge from here to the target, in walking order.</summary>
        public List<Edge> Path;
    }

    public static class Pathfinder
    {
        /// <summary>
        /// Route to the target. When only unfinished story events block it, route to the
        /// earliest one that has to be done. Null when the target cannot be reached.
        /// The events in <paramref name="avoid"/> are not done, nor their areas entered.
        /// </summary>
        public static Route Find(Graph graph, string fromNode, string toNode, ISet<string> have,
            ISet<string> avoid = null)
        {
            if (graph.Node(fromNode) == null || graph.Node(toNode) == null) return null;
            var walls = new HashSet<string>(avoid == null ? Enumerable.Empty<string>()
                : graph.Events.Where(e => avoid.Contains(e.Id) && !have.Contains(e.Id)).Select(e => e.Node));
            var path = Search(graph, fromNode, toNode, have, walls);
            if (path != null) return ToRoute(toNode, path, null);

            var order = Obtainable(graph, fromNode, have, avoid, walls);
            var events = graph.Events.Where(e => order.ContainsKey(e.Id))
                .GroupBy(e => e.Id).ToDictionary(group => group.Key, group => group.First());
            var target = toNode;
            var limit = order.Count;
            StoryEvent pending = null;
            while (true)
            {
                var known = new HashSet<string>(have);
                known.UnionWith(order.Where(pair => pair.Value < limit).Select(pair => pair.Key));
                path = Search(graph, fromNode, target, known, walls);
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

        /// <summary>Events the player could do from here, numbered in a feasible order.</summary>
        private static Dictionary<string, int> Obtainable(Graph graph, string fromNode, ISet<string> have,
            ISet<string> avoid, ISet<string> walls)
        {
            var order = new Dictionary<string, int>();
            var known = new HashSet<string>(have);
            bool grew;
            do
            {
                grew = false;
                var reached = Explore(graph, fromNode, null, known, walls);
                foreach (var e in graph.Events)
                {
                    if (known.Contains(e.Id) || avoid != null && avoid.Contains(e.Id)
                        || !reached.ContainsKey(e.Node) || !e.IsOpen(known)) continue;
                    order[e.Id] = order.Count;
                    known.Add(e.Id);
                    grew = true;
                }
            } while (grew);
            return order;
        }

        private static Dictionary<string, Edge> Explore(Graph graph, string fromNode, string toNode, ISet<string> have,
            ISet<string> walls)
        {
            var cameBy = new Dictionary<string, Edge> { [fromNode] = null };
            var queue = new Queue<string>();
            queue.Enqueue(fromNode);
            while (queue.Count > 0 && (toNode == null || !cameBy.ContainsKey(toNode)))
            {
                foreach (var edge in graph.EdgesFrom(queue.Dequeue()))
                {
                    if (cameBy.ContainsKey(edge.To) || walls.Contains(edge.To) || !edge.IsOpen(have)) continue;
                    cameBy[edge.To] = edge;
                    queue.Enqueue(edge.To);
                }
            }
            return cameBy;
        }

        /// <summary>Shortest list of edges to the target; null when there is none.</summary>
        private static List<Edge> Search(Graph graph, string fromNode, string toNode, ISet<string> have,
            ISet<string> walls)
        {
            var cameBy = Explore(graph, fromNode, toNode, have, walls);
            if (!cameBy.ContainsKey(toNode)) return null;
            var path = new List<Edge>();
            for (var edge = cameBy[toNode]; edge != null; edge = cameBy[edge.From]) path.Add(edge);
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
