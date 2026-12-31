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
    public void OnTheLineBetweenTwoAreasTheNeedleDoesNotFlipWithEveryStep()
    {
        // From the player's log: at (94, 37) in the Greymoor patio the area flipped between two
        // neighbours as the height changed by a hair, and the needle jumped with it.
        const string climb = "greymoor/greymoor-towers-patio#steep-climb";
        const string entrance = "greymoor/greymoor-towers-patio#east-tower-entrance";
        var graph = Load();
        var have = new HashSet<string>();

        // Up into the area above is quick; a clear drop takes it back down.
        Assert.Equal(entrance, graph.NodeAt("Greymoor_05", 94, 37, climb, have));
        Assert.Equal(climb, graph.NodeAt("Greymoor_05", 94, 34, entrance, have));
        // A hair lower, still in the upper area: it does not drop back to the lower one.
        Assert.Equal(entrance, graph.NodeAt("Greymoor_05", 94, 36.8, entrance, have));
        Assert.Equal(entrance, graph.NodeAt("Greymoor_05", 94, 37.2, entrance, have));
        // Well inside the upper area, it still moves into it.
        Assert.Equal(entrance, graph.NodeAt("Greymoor_05", 94, 41, climb, have));
    }

    [Fact]
    public void OnTheEdgeBetweenTwoAreasSideBySideTheNeedleStaysWithTheOneYouAreIn()
    {
        // From the player's log: at (136, 33) in Greymoor_08 the area flipped between the two
        // that meet at x 135.7, and the needle between 116 and 162.
        const string left = "greymoor/greymoor-entry-to-bellhart#top-section";
        const string right = "greymoor/greymoor-entry-to-bellhart#top-right-section";
        var graph = Load();
        var have = new HashSet<string>();

        Assert.Equal(left, graph.NodeAt("Greymoor_08", 135.9, 33, left, have));
        Assert.Equal(right, graph.NodeAt("Greymoor_08", 135.5, 33, right, have));
        // Well past the edge it does change.
        Assert.Equal(right, graph.NodeAt("Greymoor_08", 150, 33, left, have));
        Assert.Equal(left, graph.NodeAt("Greymoor_08", 120, 33, right, have));
    }

    // From the player's log: in lower Mosshome two ways to Cling Grip are about as long, one by
    // the Bone Bottom elevator and one through the Marrow, and every hop near the right exit
    // picked the other one, turning the needle round.
    private const string Elevator = "event:mapper/78a43552-af47-46b1-8640-9ff7987e0ba7";

    private static Guidance InMosshome(ISet<string> done, double x, double y, Guidance previous, string scene = "Bone_11")
    {
        var steps = ObjectiveList.Load(File.ReadAllText(Path.Combine(DataFolder(), "objectives.json")));
        var fields = new HashSet<string>(steps.Steps.TakeWhile(step => step.Id != "cling-grip")
            .Where(step => step.Done?.Field != null).Select(step => step.Done.Field));
        return Navigator.Compute(Load(), steps, field => fields.Contains(field) ? (object)true : null, 0,
            scene, x, y, previous?.Node, done, previous: previous);
    }

    private static HashSet<string> MarrowDone() => new HashSet<string>
    {
        "event:mapper/000e80a3-01f6-489b-a94e-1c17082fa07f", // map shop lower platform
        "event:mapper/0c3b8290-4a7a-4f73-8fb3-c42021e8f701", // chain platform
        "event:mapper/36a6ad70-207b-4d6f-8d02-a15ddead23a3", // shaft door
        "event:mapper/574d23bf-912a-4671-94f7-2ece83b31a0b", // jail pathway platform
        "event:mapper/b8ddafea-d9a6-4f03-b2d5-d888577a481c", // entrance gauntlet
        "event:mapper/f4772359-62b9-43df-aa68-6162da70fb50"  // Sherma's door
    };

    [Fact]
    public void HoppingAboutARoomDoesNotSwapOnePlanForAnotherAsLong()
    {
        var done = MarrowDone();
        var floor = InMosshome(done, 101, 4, null);
        Assert.Equal(Elevator, floor.PendingEventId);
        // Alone, the ledge by the right exit would choose the other way.
        Assert.NotEqual(Elevator, InMosshome(done, 110, 10, null).PendingEventId);

        var ledge = InMosshome(done, 110, 10, floor);
        var back = InMosshome(done, 114, 4, ledge);

        Assert.EndsWith("#lower-right-exit", ledge.Node);
        Assert.Equal((Elevator, "Aspid_01"), (ledge.PendingEventId, ledge.ExitScene));
        Assert.Equal((Elevator, "Aspid_01"), (back.PendingEventId, back.ExitScene));
    }

    [Fact]
    public void ThePlanIsMadeAfreshOnceItIsDoneOrYouLeaveTheRoom()
    {
        var done = MarrowDone();
        var floor = InMosshome(done, 101, 4, null);

        var elsewhere = InMosshome(done, 0, 11, floor, "Bone_04");
        Assert.Equal(InMosshome(done, 0, 11, null, "Bone_04").PendingEventId, elsewhere.PendingEventId);

        done.Add(Elevator);
        Assert.NotEqual(Elevator, InMosshome(done, 110, 10, floor).PendingEventId);
    }

    private const string Moorwing = "event:mapper/4127289c-12aa-4bb2-84ca-ef581aa3941c";

    // From the player's log: Moorwing beat them again and again in Greymoor_08 while the guide
    // only spoke of a lever further on. The map had put the fight where it moves after the Citadel.
    [Fact]
    public void MoorwingIsAnnouncedInTheRoomWhereItIsFought()
    {
        var before = InMosshome(new HashSet<string>(), 58, 5, null, "Greymoor_08");
        Assert.Equal(Moorwing, before.PendingEventId);
        Assert.True(Navigator.FightHere(Load(), Moorwing, "Greymoor_08"));

        var after = InMosshome(new HashSet<string> { Moorwing }, 58, 5, null, "Greymoor_08");
        Assert.NotEqual(Moorwing, after.PendingEventId);
        Assert.Equal("Belltown_06", after.ExitScene);
    }

    [Fact]
    public void TheWayPastMoorwingIsFreeOnceTheCaravanTookItsPlace()
    {
        var caravan = new HashSet<string>(Load().Events.Where(e => e.Label == "flea caravan move to greymoor").Select(e => e.Id));
        Assert.Single(caravan);
        Assert.NotEqual(Moorwing, InMosshome(caravan, 58, 5, null, "Greymoor_08").PendingEventId);
    }

    [Fact]
    public void GoingDownTheRightOfGreymoor08DoesNotWaitForTheAirstream()
    {
        // The player went down there on every visit while the guide still asked for it.
        var above = InMosshome(new HashSet<string> { Moorwing }, 118, 31, null, "Greymoor_08");
        Assert.EndsWith("#top-section", above.Node);
        Assert.Equal("Belltown_06", above.ExitScene);
    }

    // From the player's log: with the lever pulled, the guide went on asking for it.
    [Theory]
    [InlineData("weavenest atla power activation", "Weave_12", "weaver_lift_power_chamber")]
    [InlineData("reach bone bottom", "@flag", "visitedBoneBottom")]
    [InlineData("Savage Beastfly Boss Fight", "@flag", "defeatedBoneFlyerGiant")]
    [InlineData("event:mapper/39f82c50-7dd7-4822-9716-b60617c2d4d2", "@flag", "ant04_battleCompleted")]
    public void WhatThePlayerAlreadyDidIsReadFromTheSave(string labelOrId, string scene, string name)
    {
        var events = SaveEvents.Load(File.ReadAllText(Path.Combine(DataFolder(), "save_events.json")));
        var done = events.Done((room, item) => room == scene && item == name, field => scene == "@flag" && field == name);

        Assert.Contains(Load().Events.Single(e => e.Label == labelOrId || e.Id == labelOrId).Id, done);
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
        foreach (var step in steps.Steps.Take(ActOneSteps))
        {
            if (Pathfinder.Find(graph, from, step.Node, steps.Abilities(save)) == null) unreachable.Add(step.Id);
            done.Add(step.Done.Field);
            from = step.Node;
        }
        Assert.Empty(unreachable);
    }

    private static ObjectiveList Objectives() =>
        ObjectiveList.Load(File.ReadAllText(Path.Combine(DataFolder(), "objectives.json")));

    private const int ActOneSteps = 15;
    private const int ActTwoSteps = 9;

    [Fact]
    public void ASaveAlreadyInActTwoIsNotSentBackToActOneFights()
    {
        var steps = Objectives();
        var abilities = steps.Steps.Take(ActOneSteps).Where(step => step.Kind == "ability")
            .Select(step => step.Done.Field);
        var done = new HashSet<string>(abilities) { "act2Started" };

        Assert.Equal("songclave", steps.Current(field => done.Contains(field), 0).Id);
    }

    [Fact]
    public void ActTwoListsItsNineStepsAfterTheLastJudge() => Assert.Equal(
        "songclave cogwork-dancers clawline faydown-cloak vaultkeeper-melody architect-melody "
            + "conductor-melody threefold-melody grand-mother-silk",
        string.Join(" ", Objectives().Steps.Skip(ActOneSteps).Take(ActTwoSteps).Select(step => step.Id)));

    [Fact]
    public void ActThreeListsItsSevenStepsLast() => Assert.Equal(
        "silk-soar elegy heart-woods heart-might heart-wild red-memory lost-lace",
        string.Join(" ", Objectives().Steps.Skip(ActOneSteps + ActTwoSteps).Select(step => step.Id)));

    // Everything of Acts 1 and 2, and an ending that is not the last one.
    private static Dictionary<string, object> FinishedActTwo()
    {
        var save = Objectives().Steps.Take(ActOneSteps + ActTwoSteps)
            .ToDictionary(step => step.Done.Field, step => (object)true);
        save["act2Started"] = true;
        save["CompletedEndings"] = 4;
        return save;
    }

    private static Func<string, object> Reading(Dictionary<string, object> save) =>
        field => save.TryGetValue(field, out var value) ? value : null;

    [Fact]
    public void ActThreeIsNotAskedBeforeItStarts() =>
        Assert.Null(Objectives().Current(Reading(FinishedActTwo()), 0));

    [Fact]
    public void AnActThreeSaveStartsAtSilkSoarWhateverActTwoLeftUnread()
    {
        var save = new Dictionary<string, object> { ["act2Started"] = true, ["blackThreadWorld"] = true };
        foreach (var step in Objectives().Steps.Take(ActOneSteps).Where(step => step.Kind == "ability"))
            save[step.Done.Field] = true;

        Assert.Equal("silk-soar", Objectives().Current(Reading(save), 0).Id);
    }

    [Fact]
    public void TheConjoinedHeartCountsForOneOfTheThree()
    {
        var save = FinishedActTwo();
        foreach (var field in new[] { "blackThreadWorld", "hasSuperJump", "hasNeedolinMemoryPowerup",
            "CollectedHeartClover", "CollectedHeartFlower", "CollectedHeartCoral" })
            save[field] = true;

        Assert.Equal("red-memory", Objectives().Current(Reading(save), 0).Id);
        save["CompletedRedMemory"] = true;
        Assert.Equal("lost-lace", Objectives().Current(Reading(save), 0).Id);
        save["CompletedEndings"] = 4 | 8;
        Assert.Null(Objectives().Current(Reading(save), 0));
    }

    [Fact]
    public void TheGuideWalksEveryActThreeStepFromTheBoneBottomBellway()
    {
        var graph = Load();
        var steps = Objectives();
        var save = FinishedActTwo();
        // Widow's Needolin: read from the save, though no step is done by that field.
        save["hasNeedolin"] = true;
        // Silk Hearts of the Bell Beast and of Lace in The Cradle.
        save["silkRegenMax"] = 2;
        // An Act 3 player already opened what Acts 1 and 2 led them through.
        var have = new HashSet<string>(steps.Abilities(Reading(save)));
        var from = steps.Steps[0].Node;
        foreach (var step in steps.Steps.Take(ActOneSteps + ActTwoSteps))
        {
            Follow(graph, ref from, step.Node, have);
            from = step.Node;
        }
        save["blackThreadWorld"] = true;
        // Act 3 wakes in Songclave and leaves it by Bellway, which the map does not model.
        from = "bone-bottom/bone-bottom-bellway#room";
        var lost = new List<string>();
        foreach (var step in steps.Steps.Skip(ActOneSteps + ActTwoSteps))
        {
            Assert.True(graph.Node(step.Node) != null, "not on the map: " + step.Node);
            have.UnionWith(steps.Abilities(Reading(save)));
            if (!Follow(graph, ref from, step.Node, have))
            {
                lost.Add(step.Id);
                from = step.Node;
            }
            save[step.Done.Field] = true;
        }
        Assert.Equal("", string.Join(", ", lost));
    }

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
    public void TheGuideWalksEveryActTwoStepInOrderFromTheLastJudge()
    {
        var graph = Load();
        var steps = Objectives();
        var actOne = steps.Steps.Take(ActOneSteps).ToList();
        var done = new HashSet<string>(actOne.Select(step => step.Done.Field)) { "act2Started" };
        Func<string, object> save = field => field == "CompletedEndings"
            ? (object)(done.Contains(field) ? 1 : 0) : done.Contains(field);
        var have = new HashSet<string>();
        var from = actOne.Last().Node;
        var lost = new List<string>();
        foreach (var step in steps.Steps.Skip(ActOneSteps).Take(ActTwoSteps))
        {
            Assert.True(graph.Node(step.Node) != null, "not on the map: " + step.Node);
            have.UnionWith(steps.Abilities(save));
            if (!Follow(graph, ref from, step.Node, have))
            {
                lost.Add(step.Id);
                from = step.Node;
            }
            done.Add(step.Done.Field);
        }
        // Known gaps. The map enters the Clawline room, door included, only with Faydown
        // Cloak, yet climbs to the cloak only with Clawline. And it leaves the cloak's spot
        // for the Vaults only through the Slab Entrance Switch on the far side, which a
        // real player's save may already hold (it is in save_events.json).
        Assert.Equal("clawline, vaultkeeper-melody", string.Join(", ", lost));
    }

    // Exits logged by the plugin inside the real game for the first room.
    [Fact]
    public void FirstRouteLeavesThroughAnExitTheGameReallyHas()
    {
        var route = Pathfinder.Find(Load(), Start, "moss-grotto/ruined-chapel#boss-arena", new HashSet<string>());
        Assert.Contains(route.NextExitScene, new[] { "Tut_01b", "Tut_02", "Tut_03", "Bonetown" });
    }
}
