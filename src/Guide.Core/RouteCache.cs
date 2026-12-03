using System.Collections.Generic;

namespace Guide.Core
{
    /// <summary>
    /// Keeps the last route. A route depends only on the map, the two areas and what the
    /// player can do, so there is no need to search again while those stay the same.
    /// </summary>
    public sealed class RouteCache
    {
        private Graph graph;
        private string from, to;
        private HashSet<string> have;
        private Route route;

        public Route Find(Graph onGraph, string fromNode, string toNode, ISet<string> can)
        {
            if (onGraph == graph && fromNode == from && toNode == to && have.SetEquals(can)) return route;
            graph = onGraph;
            from = fromNode;
            to = toNode;
            // A copy: the caller may go on changing its own set.
            have = new HashSet<string>(can);
            route = Pathfinder.Find(onGraph, fromNode, toNode, can);
            return route;
        }
    }
}
