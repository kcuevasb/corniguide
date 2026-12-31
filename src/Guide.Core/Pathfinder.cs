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
            return new Reach(graph, fromNode, have, avoid).To(toNode);
        }

        /// <summary>Events the player could do from here, numbered in a feasible order.</summary>
        internal static Dictionary<string, int> Obtainable(Graph graph, string fromNode, ISet<string> have,
            ISet<string> avoid, ISet<string> walls)
        {
            var order = new Dictionary<string, int>();
            var known = new HashSet<string>(have);
            bool grew;
            do
            {
                grew = false;
                var reached = Explore(graph, fromNode, known, walls);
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

        /// <summary>The edge that first leads into each area that can be reached; null for the start.</summary>
        internal static Dictionary<string, Edge> Explore(Graph graph, string fromNode, ISet<string> have,
            ISet<string> walls)
        {
            var cameBy = new Dictionary<string, Edge> { [fromNode] = null };
            var queue = new Queue<string>();
            queue.Enqueue(fromNode);
            while (queue.Count > 0)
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
    }
}
