using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Guide.Core;
using Xunit;

public class RealGraphTests
{
    private const string Start = "moss-grotto/moss-grotto-center#rock-bottom";

    private static string DataFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "data", "graph.json"))) folder = folder.Parent;
        return Path.Combine(folder.FullName, "data");
    }

    private static Graph Load() => Graph.Load(File.ReadAllText(Path.Combine(DataFolder(), "graph.json")));

    [Fact]
    public void FromTheStartBoneBottomIsBehindTheMossMother()
    {
        var graph = Load();
        var target = graph.NodesIn("Bonetown").First().Id;
        var route = Pathfinder.Find(graph, Start, target, new HashSet<string>());
        Assert.NotNull(route);
        Assert.Equal("event:mapper/c1c40522-825e-4744-a8c8-a6ea83f47f32", route.PendingEventId);
    }

    [Fact]
    public void AgainstTheClosedArenaWallInTheMarrowYouAreStillOutside()
    {
        // The spot from the player's log where the guide pointed through the wall.
        const string outside = "the-marrow/the-marrow-entrance#left-of-gauntlet";
        Assert.Equal(outside, Load().NodeAt("Bone_01", 82.3, 26, outside, new HashSet<string>()));
    }

    [Fact]
    public void ClimbingOverTheMarrowLavaTheNeedleNeverPointsBackDown()
    {
        // Above the floor area but not yet in the next one: the needle pointed at the gap below.
        var graph = Load();
        var steps = ObjectiveList.Load(File.ReadAllText(Path.Combine(DataFolder(), "objectives.json")));
        Func<string, object> save = field => field == "defeatedMossMother" ? (object)true : null;
        var guidance = Navigator.Compute(graph, steps, save, 0, "Bone_02", 95, 31,
            "the-marrow/the-marrow-lava-intro#ground-right", new HashSet<string>());
        Assert.Equal("Bone_03", guidance.ExitScene);
        Assert.True(guidance.TargetX < 95, "should lead left, was " + guidance.TargetX);
        Assert.True(guidance.TargetY > 31, "should lead up, was " + guidance.TargetY);
    }

    [Fact]
    public void EveryStepIsReachableInOrder()
    {
        var graph = Load();
        var steps = ObjectiveList.Load(File.ReadAllText(Path.Combine(DataFolder(), "objectives.json")));
        var done = new HashSet<string>();
        Func<string, object> save = field => done.Contains(field);
        var from = Start;
        var unreachable = new List<string>();
        foreach (var step in steps.Steps)
        {
            if (Pathfinder.Find(graph, from, step.Node, steps.Abilities(save)) == null) unreachable.Add(step.Id);
            done.Add(step.Done.Field);
            from = step.Node;
        }
        // Known gap: the graph only crosses one Blasted Steps ledge with later abilities.
        Assert.Equal("last-judge", string.Join(", ", unreachable));
    }

    // The Act 2 route before it becomes objectives: the save field of each step and the
    // map node where the game's own scene reads it. The Clawline step stops at the room's
    // door: the map enters the statue itself only with Clawline or Faydown Cloak.
    private static readonly (string Field, string Node)[] ActTwo =
    {
        ("visitedEnclave", "choral-chambers/songclave#base"),
        ("defeatedCogworkDancers", "cogwork-core/cog-dancers#bossarena"),
        ("hasHarpoonDash", "underworks/underworks-clawline-room#main-side-door"),
        ("hasDoubleJump", "mount-fay/fayforn#fayforn"),
        ("HasMelodyLibrarian", "whispering-vaults/whispering-vaults-bench#cardinius"),
        ("HasMelodyArchitect", "cogwork-core/cogwork-core-architect-s-melody#melody-puzzle"),
        ("HasMelodyConductor", "high-halls/high-halls-conductor#room"),
        ("UnlockedMelodyLift", "cogwork-core/cog-dancers#bossarena"),
        ("CompletedEndings", "the-cradle/act2-gms-arena#arena")
    };

    // Walks like a player who obeys the guide: does each thing it asks for on the way, and
    // keeps it done. False when it runs out of known route.
    private static bool Follow(Graph graph, ref string from, string to, ISet<string> have)
    {
        while (true)
        {
            var route = Pathfinder.Find(graph, from, to, have);
            if (route == null) return false;
            if (route.PendingEventId == null) break;
            from = graph.Events.First(e => e.Id == route.PendingEventId).Node;
            Assert.True(have.Add(route.PendingEventId), "asked twice: " + route.PendingEventId);
        }
        from = to;
        return true;
    }

    [Fact]
    public void TheGuideWalksEveryActTwoPointInOrderFromTheLastJudge()
    {
        var graph = Load();
        var steps = ObjectiveList.Load(File.ReadAllText(Path.Combine(DataFolder(), "objectives.json")));
        var done = new HashSet<string>(steps.Steps.Select(step => step.Done.Field)) { "act2Started" };
        Func<string, object> save = field => done.Contains(field);
        var have = new HashSet<string>();
        var from = steps.Steps.Last().Node;
        var lost = new List<string>();
        foreach (var (field, node) in ActTwo)
        {
            Assert.True(graph.Node(node) != null, "not on the map: " + node);
            have.UnionWith(steps.Abilities(save));
            if (!Follow(graph, ref from, node, have))
            {
                lost.Add(field);
                from = node;
            }
            done.Add(field);
        }
        // Known gaps. The map enters the Clawline room, door included, only with Faydown
        // Cloak, yet climbs to the cloak only with Clawline. And it leaves the cloak's spot
        // for the Vaults only through the Slab Entrance Switch on the far side, which a
        // real player's save may already hold (it is in save_events.json).
        Assert.Equal("hasHarpoonDash, HasMelodyLibrarian", string.Join(", ", lost));
    }

    // Exits logged by the plugin inside the real game for the first room.
    [Fact]
    public void FirstRouteLeavesThroughAnExitTheGameReallyHas()
    {
        var route = Pathfinder.Find(Load(), Start, "moss-grotto/ruined-chapel#boss-arena", new HashSet<string>());
        Assert.Contains(route.NextExitScene, new[] { "Tut_01b", "Tut_02", "Tut_03", "Bonetown" });
    }
}
