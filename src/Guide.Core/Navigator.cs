using System;
using System.Collections.Generic;
using System.Linq;

namespace Guide.Core
{
    /// <summary>What the overlay has to show right now.</summary>
    public sealed class Guidance
    {
        public string What;
        public string Where;
        public string Node;
        public string PendingEventId;
        public string ExitScene;
        public double? TargetX;
        public double? TargetY;

        /// <summary>True when there is an exit or a spot to point at.</summary>
        public bool HasTarget => ExitScene != null || TargetX.HasValue;
    }

    public static class Navigator
    {
        public const string NoRoute = "Sin ruta conocida";

        public static Guidance Compute(Graph graph, ObjectiveList objectives, Func<string, object> read, int offset,
            string scene, double x, double y, string arrivedNode, ISet<string> markedDone)
        {
            var step = objectives.Current(read, offset);
            if (step == null) return new Guidance { What = "Acto 1 completado", Where = "" };

            var guidance = new Guidance { What = step.What, Where = step.Where };
            guidance.Node = graph.NodeAt(scene, x, y, arrivedNode);
            var have = objectives.Abilities(read);
            have.UnionWith(markedDone);
            var route = Pathfinder.Find(graph, guidance.Node, step.Node, have);
            if (route == null)
            {
                guidance.Where = NoRoute;
                return guidance;
            }

            if (route.PendingEventId != null)
            {
                guidance.PendingEventId = route.PendingEventId;
                guidance.What = PendingText(graph.Events.First(e => e.Id == route.PendingEventId).Kind);
                guidance.Where = "Para: " + step.What;
            }

            var spot = graph.Node(route.ExitNodeId);
            guidance.ExitScene = route.NextExitScene;
            guidance.TargetX = spot.X;
            guidance.TargetY = spot.Y;
            return guidance;
        }

        /// <summary>Node of the new scene that the previous node leads into, if any.</summary>
        public static string Arrival(Graph graph, string previousNode, string scene) =>
            previousNode == null ? null
                : graph.EdgesFrom(previousNode).Select(edge => edge.To)
                    .FirstOrDefault(to => graph.Node(to).Scene == scene);

        private static string PendingText(string kind)
        {
            switch (kind)
            {
                case "boss":
                case "miniboss": return "Antes: derrota al jefe";
                case "switch": return "Antes: activa la palanca";
                case "lock": return "Antes: abre la cerradura";
                case "blockade": return "Antes: rompe el bloqueo";
                case "gauntlet": return "Antes: supera el combate";
                default: return "Antes: completa algo aquí";
            }
        }
    }
}
