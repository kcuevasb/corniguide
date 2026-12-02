using System.Collections.Generic;

namespace Guide.Core
{
    public sealed class Route
    {
        /// <summary>Scene behind the next exit to take; null when the target is in this room.</summary>
        public string NextExitScene;

        /// <summary>Node the exit leaves from, or the target node when there is no exit.</summary>
        public string ExitNodeId;
    }

    public static class Pathfinder
    {
        /// <summary>Breadth-first search over open edges; null when the target is unreachable.</summary>
        public static Route Find(Graph graph, string fromNode, string toNode, ISet<string> have)
        {
            if (graph.Node(fromNode) == null || graph.Node(toNode) == null) return null;
            var cameBy = new Dictionary<string, Edge> { [fromNode] = null };
            var queue = new Queue<string>();
            queue.Enqueue(fromNode);
            while (queue.Count > 0 && !cameBy.ContainsKey(toNode))
            {
                foreach (var edge in graph.EdgesFrom(queue.Dequeue()))
                {
                    if (cameBy.ContainsKey(edge.To) || !edge.IsOpen(have)) continue;
                    cameBy[edge.To] = edge;
                    queue.Enqueue(edge.To);
                }
            }
            if (!cameBy.ContainsKey(toNode)) return null;

            // Walking back, the last exit seen is the first one on the way.
            var route = new Route { ExitNodeId = toNode };
            for (var edge = cameBy[toNode]; edge != null; edge = cameBy[edge.From])
            {
                if (edge.ExitScene == null) continue;
                route.NextExitScene = edge.ExitScene;
                route.ExitNodeId = edge.From;
            }
            return route;
        }
    }
}
