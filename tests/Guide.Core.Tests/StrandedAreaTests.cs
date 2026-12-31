using System;
using System.Collections.Generic;
using System.IO;
using Guide.Core;
using Xunit;

// Faults from the owner's play in Hunter's March and the Deep Docks.
public class StrandedAreaTests
{
    // A ledge the map only lets you leave with a dash, just above the floor you walk on, as in
    // the early pathway of Hunter's March.
    private static readonly Graph Ledge = Graph.Load(@"{
      ""nodes"":[
        {""id"":""floor"",""scene"":""S"",""x"":50,""y"":5,""w"":100,""h"":10},
        {""id"":""ledge"",""scene"":""S"",""x"":50,""y"":15,""w"":16,""h"":10},
        {""id"":""goal"",""scene"":""T"",""x"":5,""y"":5,""w"":10,""h"":10},
        {""id"":""island"",""scene"":""S"",""x"":300,""y"":15,""w"":16,""h"":10}],
      ""edges"":[
        {""from"":""floor"",""to"":""ledge"",""exitScene"":null,""any"":[[]]},
        {""from"":""floor"",""to"":""goal"",""exitScene"":""T"",""any"":[[]]}],
      ""events"":[]}");

    private static readonly ObjectiveList Objectives = ObjectiveList.Load(
        @"{""steps"":[{""id"":""s"",""kind"":""boss"",""node"":""goal"",""what"":""Beat it"",""where"":""There"",""done"":{""field"":""x"",""equals"":true}}]}");

    private static Guidance At(double x, double y, string lastNode) =>
        Navigator.Compute(Ledge, Objectives, field => false, 0, "S", x, y, lastNode, new HashSet<string>());

    [Fact]
    public void JumpingIntoALedgeWithNoWayOnKeepsGuidingFromTheFloor()
    {
        var guidance = At(50, 13, "floor");

        Assert.Equal("floor", guidance.Node);
        Assert.Equal("T", guidance.ExitScene);
    }

    [Theory]
    [InlineData(300, 15, "floor")] // too far from it, and nothing leads there
    public void OtherwiseItSaysThereIsNoRoute(double x, double y, string lastNode) =>
        Assert.Null(At(x, y, lastNode).ExitScene);

    // From the player's log: ledges the map lets you onto and never off again, where the panel
    // said there was nothing within reach until they stepped off.
    [Fact]
    public void WhereTheMapHasNoWayOffItGuidesFromTheAreaThatLeadsThere()
    {
        var graph = Graph.Load(@"{
          ""nodes"":[
            {""id"":""far"",""scene"":""S"",""x"":10,""y"":5,""w"":10,""h"":10},
            {""id"":""floor"",""scene"":""S"",""x"":50,""y"":5,""w"":20,""h"":10},
            {""id"":""perch"",""scene"":""S"",""x"":50,""y"":40,""w"":10,""h"":10},
            {""id"":""goal"",""scene"":""T""}],
          ""edges"":[
            {""from"":""far"",""to"":""perch"",""exitScene"":null,""any"":[[]]},
            {""from"":""floor"",""to"":""perch"",""exitScene"":null,""any"":[[]]},
            {""from"":""floor"",""to"":""goal"",""exitScene"":""T"",""any"":[[]]}],
          ""events"":[]}");

        var guidance = Navigator.Compute(graph, Objectives, field => false, 0, "S", 50, 40, "perch", new HashSet<string>());

        Assert.Equal("floor", guidance.Node);
        Assert.Equal("T", guidance.ExitScene);
    }

    private static Graph Real()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "data", "graph.json"))) folder = folder.Parent;
        return Graph.Load(File.ReadAllText(Path.Combine(folder.FullName, "data", "graph.json")));
    }

    // The owner climbed this with nothing, on the way to Hunter's March.
    [Fact]
    public void FromTheLowerSpireTheWayToHuntersMarchGoesUp()
    {
        var route = Pathfinder.Find(Real(), "deep-docks/deep-docks-spire-lower#top-right-entrance-path",
            "hunter-s-march/hunters-march-deep-docks-passage#right-of-gauntlet",
            new HashSet<string> { "event:mapper/5547eafe-ea61-43c7-8628-60c6d09c2426" });

        Assert.Equal("Bone_East_04", route.NextExitScene);
        Assert.Null(route.PendingEventId);
    }
}
