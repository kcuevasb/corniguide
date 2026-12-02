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

        /// <summary>True when the next step leaves the room, so the exit door is the target.</summary>
        public bool UseDoor;

        /// <summary>boss, bell, ability, lever or lock; null when there is nothing to do.</summary>
        public string Emblem;

        /// <summary>True when there is an exit or a spot to point at.</summary>
        public bool HasTarget => ExitScene != null || TargetX.HasValue;
    }

    public static class Navigator
    {
        public const string NoRoute = "Sin ruta conocida";

        public static Guidance Compute(Graph graph, ObjectiveList objectives, Func<string, object> read, int offset,
            string scene, double x, double y, string lastNode, ISet<string> markedDone)
        {
            var step = objectives.Current(read, offset);
            if (step == null) return new Guidance { What = "Acto 1 completado", Where = "" };

            var guidance = new Guidance { What = step.What, Where = step.Where, Emblem = step.Kind };
            guidance.Node = graph.NodeAt(scene, x, y, lastNode);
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
                var pending = graph.Events.First(e => e.Id == route.PendingEventId);
                var here = graph.Node(pending.Node)?.Scene == scene;
                guidance.What = "Antes: " + PendingText(pending.Kind) + (here ? " aquí" : InArea(pending.Node));
                guidance.Emblem = PendingEmblem(pending.Kind);
                guidance.Where = "Para: " + step.What;
            }

            guidance.ExitScene = route.NextExitScene;
            Aim(graph, route, x, y, guidance);
            return guidance;
        }

        /// <summary>Within this distance of a passage, point past it.</summary>
        private const double Reached = 3;

        /// <summary>
        /// Points at the way into the next area of this room; once the next step leaves the
        /// room, at the exit.
        /// </summary>
        private static void Aim(Graph graph, Route route, double x, double y, Guidance guidance)
        {
            var next = route.Path.TakeWhile(edge => edge.ExitScene == null)
                .Select(edge => graph.Node(edge.To))
                .FirstOrDefault(node => node.X.HasValue && node.Y.HasValue);
            if (next == null)
            {
                var spot = graph.Node(route.ExitNodeId);
                guidance.UseDoor = route.NextExitScene != null;
                guidance.TargetX = spot.X;
                // Walking across an area keeps the player's height: its centre may be mid-air.
                guidance.TargetY = !guidance.UseDoor && spot.HasArea
                    ? Clamp(y, spot.Y.Value - spot.H.Value / 2, spot.Y.Value + spot.H.Value / 2)
                    : spot.Y;
                return;
            }

            guidance.TargetX = next.X;
            guidance.TargetY = next.Y;
            var current = graph.Node(guidance.Node);
            if (!current.HasArea || !next.HasArea) return;

            Shared(current.X.Value, current.W.Value, next.X.Value, next.W.Value, out var left, out var right);
            Shared(current.Y.Value, current.H.Value, next.Y.Value, next.H.Value, out var bottom, out var top);
            var passageX = (left + right) / 2;
            var passageY = (bottom + top) / 2;

            // Areas side by side are crossed walking, so stay at the player's height.
            var sideways = top > bottom && top - bottom > right - left;
            if (sideways) passageY = Clamp(y, bottom, top);

            if ((passageX - x) * (passageX - x) + (passageY - y) * (passageY - y) <= Reached * Reached)
            {
                if (sideways) guidance.TargetY = passageY;
                return;
            }

            guidance.TargetX = passageX;
            guidance.TargetY = passageY;
        }

        /// <summary>Stretch two areas share on one axis; low is above high when there is a gap.</summary>
        private static void Shared(double centreA, double sizeA, double centreB, double sizeB, out double low, out double high)
        {
            low = Math.Max(centreA - sizeA / 2, centreB - sizeB / 2);
            high = Math.Min(centreA + sizeA / 2, centreB + sizeB / 2);
        }

        private static double Clamp(double value, double low, double high) => Math.Max(low, Math.Min(high, value));

        /// <summary>Node of the new scene that the previous node leads into, if any.</summary>
        public static string Arrival(Graph graph, string previousNode, string scene) =>
            previousNode == null ? null
                : graph.EdgesFrom(previousNode).Select(edge => edge.To)
                    .FirstOrDefault(to => graph.Node(to).Scene == scene);

        private static string PendingEmblem(string kind)
        {
            switch (kind)
            {
                case "boss":
                case "miniboss":
                case "gauntlet": return "boss";
                case "switch": return "lever";
                case "lock":
                case "blockade": return "lock";
                default: return "ability";
            }
        }

        private static string PendingText(string kind)
        {
            switch (kind)
            {
                case "boss":
                case "miniboss": return "jefe";
                case "switch": return "palanca";
                case "lock": return "cerradura";
                case "blockade": return "bloqueo";
                case "gauntlet": return "combate";
                default: return "algo pendiente";
            }
        }

        /// <summary>" en The Marrow" for a node of that region; empty when the id names none.</summary>
        private static string InArea(string node)
        {
            var slash = node.IndexOf('/');
            return slash < 0 ? "" : " en " + string.Join(" ",
                node.Substring(0, slash).Split('-').Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1)));
        }

        /// <summary>
        /// Events the player must have done to walk from one area through another into a third.
        /// Nothing when they only went back the way they came, which proves nothing.
        /// </summary>
        public static IEnumerable<string> Passed(Graph graph, string cameFrom, string through, string to)
        {
            if (cameFrom == null || through == null || cameFrom == to) return Enumerable.Empty<string>();
            var ways = graph.EdgesFrom(through).Where(edge => edge.To == to).SelectMany(edge => edge.Any).ToList();
            if (ways.Count == 0) return Enumerable.Empty<string>();
            return graph.Events.Select(e => e.Id).Distinct().Where(id => ways.All(way => way.Contains(id))).ToList();
        }
    }
}
