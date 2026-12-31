using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Guide.Core
{
    public sealed class Node
    {
        public string Id;
        public string Scene;
        public double? X;
        public double? Y;
        public double? W;
        public double? H;

        public bool HasArea => X.HasValue && Y.HasValue && W.HasValue && H.HasValue;

        /// <summary>Distance from a position to this area; zero inside it.</summary>
        public double DistanceTo(double x, double y)
        {
            var dx = Math.Max(0, Math.Abs(x - X.Value) - (W ?? 0) / 2);
            var dy = Math.Max(0, Math.Abs(y - Y.Value) - (H ?? 0) / 2);
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }

    public sealed class Edge
    {
        public string From;
        public string To;
        public string ExitScene;
        public List<List<string>> Any;

        public bool IsOpen(ISet<string> have) => Any.Any(clause => clause.All(have.Contains));
    }

    /// <summary>Something done once in the world (boss, lever) that opens edges.</summary>
    public sealed class StoryEvent
    {
        public string Id;
        public string Node;
        public string Kind;
        public string Label;
        public List<List<string>> Any;

        public bool IsOpen(ISet<string> have) => Any.Any(clause => clause.All(have.Contains));
    }

    public sealed class Graph
    {
#pragma warning disable CS0649 // filled by the JSON deserializer
        private sealed class Data
        {
            public List<Node> Nodes;
            public List<Edge> Edges;
            public List<StoryEvent> Events;
        }
#pragma warning restore CS0649

        private readonly Dictionary<string, Node> nodes;
        private readonly ILookup<string, Node> byScene;
        private readonly ILookup<string, Edge> bySource;

        public IReadOnlyList<StoryEvent> Events { get; }

        private Graph(Data data)
        {
            Events = data.Events ?? new List<StoryEvent>();
            nodes = data.Nodes.ToDictionary(node => node.Id);
            byScene = data.Nodes.ToLookup(node => node.Scene);
            bySource = data.Edges.ToLookup(edge => edge.From);
        }

        public static Graph Load(string json) => new Graph(JsonConvert.DeserializeObject<Data>(json));

        public Node Node(string id) => id != null && nodes.TryGetValue(id, out var node) ? node : null;

        public IEnumerable<Node> NodesIn(string scene) => byScene[scene];

        public IEnumerable<Edge> EdgesFrom(string nodeId) => bySource[nodeId];

        /// <summary>Areas of the same room that lead straight into this one, the nearest first.</summary>
        public IEnumerable<string> Before(string nodeId, double x, double y) =>
            byScene[Node(nodeId)?.Scene ?? ""]
                .Where(node => node.Id != nodeId && bySource[node.Id].Any(edge => edge.To == nodeId))
                .OrderBy(node => node.X.HasValue && node.Y.HasValue ? node.DistanceTo(x, y) : double.MaxValue)
                .Select(node => node.Id).ToList();

        /// <summary>
        /// Some floors lie on the line between two areas, with the player a hair below it,
        /// so look this far above the position first.
        /// </summary>
        private const double FloorSlack = 1;

        /// <summary>How far outside the last area still counts as inside it, so a boundary does not flip.</summary>
        private const double StayMargin = 0.5;

        /// <summary>True when the area of the inner node lies wholly inside the outer one.</summary>
        private static bool Holds(Node outer, Node inner) =>
            inner.HasArea
            && inner.X.Value - inner.W.Value / 2 >= outer.X.Value - outer.W.Value / 2
            && inner.X.Value + inner.W.Value / 2 <= outer.X.Value + outer.W.Value / 2
            && inner.Y.Value - inner.H.Value / 2 >= outer.Y.Value - outer.H.Value / 2
            && inner.Y.Value + inner.H.Value / 2 <= outer.Y.Value + outer.H.Value / 2;

        private static Node SmallestAt(IEnumerable<Node> placed, double x, double y) =>
            placed.Where(node => node.HasArea && node.DistanceTo(x, y) <= 0)
                .OrderBy(node => node.W.Value * node.H.Value)
                .FirstOrDefault();

        /// <summary>
        /// Between areas the last one still counts this close to it, about a long jump; beyond
        /// that the player has gone somewhere else.
        /// </summary>
        private const double Remembered = 20;

        /// <summary>
        /// Area boxes are rough and may meet inside a wall: this close to the previous area,
        /// do not move into one whose only way in is still closed.
        /// </summary>
        private const double WallSlack = 3;

        /// <summary>
        /// Area of a scene the position is in: the smallest one containing it, else the last
        /// known one while it is near, else the closest. Null when it cannot be told.
        /// </summary>
        public string NodeAt(string scene, double x, double y, string lastNode, ISet<string> have = null)
        {
            var found = NodeUnder(scene, x, y, lastNode);
            if (have == null || found == lastNode || Node(lastNode)?.Scene != scene) return found;
            var ways = EdgesFrom(lastNode).Where(edge => edge.To == found).ToList();
            var closed = ways.Count > 0 && !ways.Any(edge => edge.IsOpen(have));
            var last = Node(lastNode);
            return closed && last.X.HasValue && last.Y.HasValue && last.DistanceTo(x, y) <= WallSlack ? lastNode : found;
        }

        /// <summary>Whether an area of the scene is still close enough to count as just left.</summary>
        public bool Near(string nodeId, string scene, double x, double y)
        {
            var node = Node(nodeId);
            return node?.Scene == scene && node.X.HasValue && node.Y.HasValue && node.DistanceTo(x, y) <= Remembered;
        }

        private string NodeUnder(string scene, double x, double y, string lastNode)
        {
            var candidates = byScene[scene].ToList();
            var placed = candidates.Where(node => node.X.HasValue && node.Y.HasValue).ToList();
            var inside = SmallestAt(placed, x, y + FloorSlack) ?? SmallestAt(placed, x, y);
            // On the line between two areas the height changes by a hair with every step: going up
            // into the area above is quick, but going back down needs a clear margin, or the area
            // (and the needle with it) flips back and forth. An area inside the last one is still entered.
            var last = placed.FirstOrDefault(node => node.Id == lastNode);
            if (last != null && inside != null && inside.Id != lastNode && last.HasArea
                && last.DistanceTo(x, y + 2 * FloorSlack) <= StayMargin && !Holds(last, inside))
                return last.Id;
            if (inside != null) return inside.Id;
            if (candidates.Any(node => node.Id == lastNode
                && (!node.X.HasValue || !node.Y.HasValue || node.DistanceTo(x, y) <= Remembered))) return lastNode;
            var closest = placed.OrderBy(node => node.DistanceTo(x, y)).FirstOrDefault();
            if (closest != null) return closest.Id;
            return candidates.Count == 1 ? candidates[0].Id : null;
        }
    }
}
