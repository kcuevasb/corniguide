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

    // Exits logged by the plugin inside the real game for the first room.
    [Fact]
    public void FirstRouteLeavesThroughAnExitTheGameReallyHas()
    {
        var route = Pathfinder.Find(Load(), Start, "moss-grotto/ruined-chapel#boss-arena", new HashSet<string>());
        Assert.Contains(route.NextExitScene, new[] { "Tut_01b", "Tut_02", "Tut_03", "Bonetown" });
    }
}
