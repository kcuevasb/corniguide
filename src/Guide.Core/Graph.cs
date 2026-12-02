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

        /// <summary>The node of a scene nearest to a position; null when it cannot be told.</summary>
        public string NodeAt(string scene, double x, double y, string arrivedNode)
        {
            var candidates = byScene[scene].ToList();
            var nearest = candidates
                .Where(node => node.X.HasValue && node.Y.HasValue)
                .OrderBy(node => (node.X.Value - x) * (node.X.Value - x) + (node.Y.Value - y) * (node.Y.Value - y))
                .FirstOrDefault();
            if (nearest != null) return nearest.Id;
            if (candidates.Any(node => node.Id == arrivedNode)) return arrivedNode;
            return candidates.Count == 1 ? candidates[0].Id : null;
        }
    }
}
