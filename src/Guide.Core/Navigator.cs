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

        /// <summary>A fight on the way that is proving too hard and has a way round it.</summary>
        public string OfferEventId;

        /// <summary>Where to put a dot on the collectible, when it lies in this room.</summary>
        public double? MarkX, MarkY;

        /// <summary>True while the route goes round a fight the player chose to leave.</summary>
        public bool Avoiding;

        /// <summary>boss, bell, ability, lever or lock; null when there is nothing to do.</summary>
        public string Emblem;

        /// <summary>What this plan was made from: the room, the goal and what was open and avoided then.</summary>
        internal string Scene, Goal;
        internal ISet<string> Have, Left;

        /// <summary>True when there is an exit or a spot to point at.</summary>
        public bool HasTarget => ExitScene != null || TargetX.HasValue;
    }

    public static class Navigator
    {
        public static Guidance Compute(Graph graph, ObjectiveList objectives, Func<string, object> read, int offset,
            string scene, double x, double y, string lastNode, ISet<string> markedDone, Texts texts = null,
            RouteCache routes = null, Func<string, bool> tough = null, ISet<string> avoid = null,
            Collect collect = null, Guidance previous = null)
        {
            texts = texts ?? Texts.Spanish;
            // Collecting replaces the story: the goal is picked below, once the position is known.
            var step = collect == null ? objectives.Current(read, offset) : null;
            if (collect == null && step == null) return new Guidance { What = texts.Complete, Where = "" };

            var guidance = new Guidance
            {
                What = step?.WhatIn(texts), Where = step?.WhereIn(texts), Emblem = step?.Kind
            };
            var have = objectives.Abilities(read);
            have.UnionWith(markedDone);
            guidance.Node = graph.NodeAt(scene, x, y, lastNode, have);
            Route From(string node, string to, ISet<string> without) => routes != null
                ? routes.Find(graph, node, to, have, without)
                : Pathfinder.Find(graph, node, to, have, without);
            Route Search(string to, ISet<string> without)
            {
                var found = From(guidance.Node, to, without);
                // A jump can put the position in an area the map has no way on from: while the
                // one just left is still close, keep guiding from there.
                if (found == null && guidance.Node != lastNode && graph.Near(lastNode, scene, x, y))
                {
                    found = From(lastNode, to, without);
                    if (found != null) guidance.Node = lastNode;
                }

                // Some ledges have no way off in the map at all. The player got there from
                // somewhere in this room, so guide from the nearest area that leads there.
                if (found == null && !graph.EdgesFrom(guidance.Node).Any())
                {
                    foreach (var before in graph.Before(guidance.Node, x, y))
                    {
                        found = From(before, to, without);
                        if (found == null) continue;
                        guidance.Node = before;
                        break;
                    }
                }

                return found;
            }

            if (collect != null)
            {
                var shard = Nearest(collect, Search, texts, guidance);
                if (shard == null) return guidance;
                step = shard.Step;
                if (shard.Scene == scene && shard.X.HasValue && shard.Y.HasValue)
                {
                    guidance.MarkX = shard.X;
                    guidance.MarkY = shard.Y;
                }
                guidance.What = step.What;
                guidance.Where = step.Where;
                guidance.Emblem = step.Kind;
            }

            var left = new HashSet<string>(avoid ?? Enumerable.Empty<string>());
            left.ExceptWith(have);
            var route = left.Count > 0 ? Search(step.Node, left) : null;
            guidance.Avoiding = route != null;
            // With no way round any more, guide through the fight again.
            if (route == null)
            {
                left.Clear();
                route = Search(step.Node, left);
            }

            if (route == null)
            {
                guidance.Where = texts.NoRoute;
                return guidance;
            }

            // Something worth doing before the fight ahead takes the goal's place for now.
            var goal = step.Node;
            var detour = Before(graph, objectives, read, guidance.Node, route, goal, have, left,
                (to, without) => From(guidance.Node, to, without));
            if (detour != null)
            {
                step = detour;
                route = From(guidance.Node, step.Node, left);
                guidance.What = step.WhatIn(texts);
                guidance.Where = step.WhereIn(texts);
                guidance.Emblem = step.Kind;
                guidance.MarkX = guidance.MarkY = null;
            }

            route = Kept(graph, previous, route, scene, step.Node, have, left, to => From(guidance.Node, to, left)) ?? route;
            guidance.Scene = scene;
            guidance.Goal = step.Node;
            guidance.Have = have;
            guidance.Left = left;

            var pending = graph.Events.FirstOrDefault(e => e.Id == route.PendingEventId);
            var here = pending != null && graph.Node(pending.Node)?.Scene == scene;
            // On the way to a detour the panel keeps saying why to go: nothing else explains it.
            if (pending != null && (detour == null || here))
            {
                guidance.PendingEventId = pending.Id;
                guidance.What = string.Format(texts.Before, PendingText(pending.Kind, texts),
                    here ? texts.Here : InArea(pending.Node, texts));
                guidance.Emblem = PendingEmblem(pending.Kind);
                guidance.Where = string.Format(texts.Then, step.WhatIn(texts));
                if (tough != null && IsFight(pending.Kind) && tough(pending.Id)
                    && From(guidance.Node, goal, new HashSet<string>(left) { pending.Id }) != null)
                    guidance.OfferEventId = pending.Id;
            }

            // How far it is, in rooms: only when nothing has to be done first.
            if (collect != null && route.PendingEventId == null)
            {
                var rooms = route.Path.Count(edge => edge.ExitScene != null);
                guidance.What += " · " + (rooms == 0 ? texts.InThisRoom
                    : rooms == 1 ? texts.OneRoomLeft : string.Format(texts.RoomsLeft, rooms));
            }

            guidance.ExitScene = route.NextExitScene;
            Aim(graph, route, x, y, guidance);
            return guidance;
        }

        /// <summary>
        /// The step to take before the fight the route leads to, or null for none. Only with an
        /// open way to its door: a detour is no reason to open one, nor to climb out of the arena.
        /// </summary>
        private static Step Before(Graph graph, ObjectiveList objectives, Func<string, object> read, string node,
            Route route, string goal, ISet<string> have, ISet<string> left, Func<string, ISet<string>, Route> find)
        {
            var room = graph.Node(node)?.Scene;
            foreach (var detour in objectives.Detours)
            {
                if (have.Contains(detour.Before)) continue;
                var step = detour.Current(read);
                if (step == null) continue;

                var ahead = route;
                if (detour.Steps.Any(each => graph.Node(each.Node)?.Scene == room))
                {
                    // Already there: what this place itself asks for hides the fight ahead.
                    var past = new HashSet<string>(have);
                    past.UnionWith(graph.Events.Where(e => graph.Node(e.Node)?.Scene == room).Select(e => e.Id));
                    ahead = Pathfinder.Find(graph, node, goal, past, left);
                }
                else
                {
                    var door = route.PendingEventId == detour.Before ? find(detour.Door, left) : null;
                    if (door == null || door.PendingEventId != null) continue;
                }

                if (ahead?.PendingEventId == detour.Before && find(step.Node, left) != null) return step;
            }

            return null;
        }

        /// <summary>
        /// The way to what the last plan wanted done first, or null to go with the new plan. Two
        /// plans about as long would otherwise swap with every step across a room, and the needle
        /// with them. It holds only in the same room, with nothing changed, by the same exit.
        /// </summary>
        private static Route Kept(Graph graph, Guidance previous, Route route, string scene, string goal,
            ISet<string> have, ISet<string> left, Func<string, Route> find)
        {
            if (previous?.PendingEventId == null || route.PendingEventId == null
                || previous.PendingEventId == route.PendingEventId || previous.Scene != scene || previous.Goal != goal
                || !previous.Have.SetEquals(have) || !previous.Left.SetEquals(left)) return null;
            var same = find(graph.Events.First(e => e.Id == previous.PendingEventId).Node);
            if (same == null || same.PendingEventId != null || same.NextExitScene != previous.ExitScene) return null;
            return new Route
            {
                NextExitScene = same.NextExitScene, ExitNodeId = same.ExitNodeId,
                PendingEventId = previous.PendingEventId, Path = same.Path
            };
        }

        /// <summary>
        /// False inside a memory the map does not know: a story sequence with nowhere to
        /// guide to, where "no known route" would only mislead.
        /// </summary>
        public static bool Guides(Graph graph, string scene) =>
            !scene.StartsWith("Memory_", StringComparison.Ordinal) || graph.NodesIn(scene).Any();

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
            var passageX = Onward(x, left, right, next.X.Value);
            var passageY = Onward(y, bottom, top, next.Y.Value);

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

        /// <summary>
        /// Where to head on one axis: the middle of what the two areas share. Once past that
        /// middle on the way to the next area, never back: within the shared stretch when
        /// there is one, on towards the next area across a gap.
        /// </summary>
        private static double Onward(double hero, double low, double high, double next)
        {
            var middle = (low + high) / 2;
            if (low <= high)
            {
                if (next > high && hero > middle) return Math.Min(hero, high);
                if (next < low && hero < middle) return Math.Max(hero, low);
                return middle;
            }

            if (next > middle && hero > middle) return Math.Max(next, hero);
            if (next < middle && hero < middle) return Math.Min(next, hero);
            return middle;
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

        /// <summary>
        /// The mask shard the fewest steps away; null, with the answer in the guidance, when
        /// none is left or none can be reached with what the player can do.
        /// </summary>
        private static Picked Nearest(Collect collect, Func<string, ISet<string>, Route> search, Texts texts,
            Guidance guidance)
        {
            Shard best = null;
            var bestCost = int.MaxValue;
            var pending = false;
            foreach (var shard in collect.Pending())
            {
                pending = true;
                if (!collect.IsOffered(shard)) continue;
                var route = search(shard.Node, new HashSet<string>());
                if (route == null) continue;
                // Fewest rooms to cross first, as the panel says, then fewest areas; one that
                // needs a story event done first comes after any that is open now.
                var cost = route.Path.Count(edge => edge.ExitScene != null) * 1000 + route.Path.Count
                    + (route.PendingEventId != null ? 1000000 : 0);
                if (cost >= bestCost) continue;
                best = shard;
                bestCost = cost;
            }

            if (best == null)
            {
                guidance.What = pending ? texts.NothingInReach : texts.NothingLeft;
                // The list only holds what has a known room, so running out is not the game running out.
                guidance.Where = pending ? "" : texts.NotAllListed;
                return null;
            }

            return new Picked
            {
                Scene = best.Scene, X = best.X, Y = best.Y,
                Step = new Step
                {
                    Id = best.Id, What = NameOf(best.Kind, texts), Where = Place(best.Node, texts).Trim(),
                    Node = best.Node, Kind = "ability"
                }
            };
        }

        private static string NameOf(string kind, Texts texts) =>
            kind == Collectables.Spools_ ? texts.SpoolFragment : kind == Collectables.Tools_ ? texts.Tool : texts.MaskShard;

        private sealed class Picked
        {
            public Step Step;
            public string Scene;
            public double? X, Y;
        }

        /// <summary>The kinds of event the player can die at again and again.</summary>
        public static bool IsFight(string kind) => kind == "boss" || kind == "miniboss" || kind == "gauntlet";

        /// <summary>True when the pending event is a fight that happens in this room.</summary>
        public static bool FightHere(Graph graph, string pendingEventId, string scene) =>
            graph.Events.Any(e => e.Id == pendingEventId && IsFight(e.Kind) && graph.Node(e.Node)?.Scene == scene);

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

        private static string PendingText(string kind, Texts texts)
        {
            switch (kind)
            {
                case "boss":
                case "miniboss": return texts.Boss;
                case "switch": return texts.Lever;
                case "lock": return texts.Lock;
                case "blockade": return texts.Blockade;
                case "gauntlet": return texts.Fight;
                default: return texts.Something;
            }
        }

        /// <summary>" en The Marrow" for a node of that region; empty when the id names none.</summary>
        private static string InArea(string node, Texts texts)
        {
            var slash = node.IndexOf('/');
            return slash < 0 ? "" : string.Format(texts.InArea, Spelled(node.Substring(0, slash)));
        }

        /// <summary>
        /// The exact place of an area: its zone, its room and the spot within the room, as the
        /// map names them; "zone/room#spot" becomes "Zone: Room, Spot".
        /// </summary>
        private static string Place(string node, Texts texts)
        {
            var slash = node.IndexOf('/');
            if (slash < 0) return "";
            var zone = Spelled(node.Substring(0, slash));
            var rest = node.Substring(slash + 1);
            var hash = rest.IndexOf('#');
            var room = Spelled(hash < 0 ? rest : rest.Substring(0, hash));
            var spot = hash < 0 ? "" : Spelled(rest.Substring(hash + 1));
            return string.Format(texts.InArea, zone + ": " + room + (spot == "" ? "" : ", " + spot));
        }

        /// <summary>An id written with hyphens as the words a person reads.</summary>
        private static string Spelled(string id)
        {
            var words = id.Split('-').Where(word => word != "")
                .Select(word => word == "s" ? "'s" : char.ToUpperInvariant(word[0]) + word.Substring(1));
            // Ids spell a possessive as its own part: hunter-s-march.
            return string.Join(" ", words).Replace(" 's", "'s");
        }
    }
}
