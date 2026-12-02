using System.Collections.Generic;
using Guide.Core;
using Xunit;

public class PathfinderTests
{
    // Through B takes three edges, through D and E takes four; the vault is gated.
    private const string Json = @"{
      ""nodes"": [
        {""id"":""start"",""scene"":""A"",""x"":0,""y"":0},
        {""id"":""ledge"",""scene"":""A"",""x"":50,""y"":0},
        {""id"":""b"",""scene"":""B"",""x"":null,""y"":null},
        {""id"":""goal"",""scene"":""C"",""x"":null,""y"":null},
        {""id"":""d"",""scene"":""D"",""x"":null,""y"":null},
        {""id"":""e"",""scene"":""E"",""x"":null,""y"":null},
        {""id"":""vault"",""scene"":""F"",""x"":null,""y"":null},
        {""id"":""f"",""scene"":""G"",""x"":null,""y"":null}
      ],
      ""edges"": [
        {""from"":""start"",""to"":""d"",""exitScene"":""D"",""any"":[[]]},
        {""from"":""d"",""to"":""e"",""exitScene"":""E"",""any"":[[]]},
        {""from"":""e"",""to"":""f"",""exitScene"":""G"",""any"":[[]]},
        {""from"":""f"",""to"":""goal"",""exitScene"":""C"",""any"":[[]]},
        {""from"":""start"",""to"":""ledge"",""exitScene"":null,""any"":[[]]},
        {""from"":""ledge"",""to"":""b"",""exitScene"":""B"",""any"":[[]]},
        {""from"":""b"",""to"":""goal"",""exitScene"":""C"",""any"":[[]]},
        {""from"":""goal"",""to"":""vault"",""exitScene"":""F"",""any"":[[""dash"",""cloak""],[""harpoon""]]}
      ]}";

    private static readonly Graph Graph = Guide.Core.Graph.Load(Json);

    private static Route Find(string from, string to, params string[] have) =>
        Pathfinder.Find(Graph, from, to, new HashSet<string>(have));

    [Fact]
    public void PicksShortestRoute()
    {
        var route = Find("start", "goal");
        Assert.Equal("B", route.NextExitScene);
        Assert.Equal("ledge", route.ExitNodeId);
    }

    [Fact]
    public void IgnoresEdgeWithMissingAbility() => Assert.Null(Find("goal", "vault", "dash"));

    [Fact]
    public void AnyAlternativeUnlocksTheEdge()
    {
        Assert.Equal("F", Find("goal", "vault", "harpoon").NextExitScene);
        Assert.Equal("F", Find("goal", "vault", "dash", "cloak").NextExitScene);
    }

    [Fact]
    public void TargetInSameRoomHasNoExit()
    {
        var route = Find("start", "ledge");
        Assert.Null(route.NextExitScene);
        Assert.Equal("ledge", route.ExitNodeId);
    }

    [Fact]
    public void UnknownSceneGivesNoNode() => Assert.Null(Graph.NodeAt("Cog_11", 0, 0, null));

    [Fact]
    public void NodeAtPicksTheNearestArea() => Assert.Equal("ledge", Graph.NodeAt("A", 40, 1, "start"));

    [Fact]
    public void NodeAtUsesArrivalWhenTheSceneHasNoBounds()
    {
        Assert.Equal("b", Graph.NodeAt("B", 0, 0, "b"));
        Assert.Equal("b", Graph.NodeAt("B", 0, 0, null));
    }

    // Hall -> gate needs the door event; its lever sits behind a boss.
    private const string Story = @"{
      ""nodes"": [
        {""id"":""hall"",""scene"":""Hall"",""x"":null,""y"":null},
        {""id"":""gate"",""scene"":""Gate"",""x"":null,""y"":null},
        {""id"":""arena"",""scene"":""Arena"",""x"":null,""y"":null},
        {""id"":""lever"",""scene"":""Lever"",""x"":null,""y"":null}
      ],
      ""edges"": [
        {""from"":""hall"",""to"":""gate"",""exitScene"":""Gate"",""any"":[[""event:door""]]},
        {""from"":""hall"",""to"":""arena"",""exitScene"":""Arena"",""any"":[[]]},
        {""from"":""arena"",""to"":""lever"",""exitScene"":""Lever"",""any"":[[""event:boss""]]},
        {""from"":""arena"",""to"":""hall"",""exitScene"":""Hall"",""any"":[[]]},
        {""from"":""lever"",""to"":""arena"",""exitScene"":""Arena"",""any"":[[]]}
      ],
      ""events"": [
        {""id"":""event:door"",""node"":""lever"",""kind"":""switch"",""label"":""lever"",""any"":[[]]},
        {""id"":""event:boss"",""node"":""arena"",""kind"":""boss"",""label"":""boss"",""any"":[[]]}
      ]}";

    private static Route InStory(string from, params string[] have) =>
        Pathfinder.Find(Guide.Core.Graph.Load(Story), from, "gate", new HashSet<string>(have));

    [Fact]
    public void LeadsToTheEarliestStoryStepFirst()
    {
        var route = InStory("hall");
        Assert.Equal("event:boss", route.PendingEventId);
        Assert.Equal("Arena", route.NextExitScene);
    }

    [Fact]
    public void LeadsToTheNextStoryStepOnceTheFirstIsDone()
    {
        var route = InStory("arena", "event:boss");
        Assert.Equal("event:door", route.PendingEventId);
        Assert.Equal("Lever", route.NextExitScene);
    }

    [Fact]
    public void GoesStraightWhenTheDoorIsKnownOpen()
    {
        var route = InStory("hall", "event:door");
        Assert.Null(route.PendingEventId);
        Assert.Equal("Gate", route.NextExitScene);
    }

    [Fact]
    public void GivesUpWhenTheStoryStepCannotBeReached()
    {
        var graph = Guide.Core.Graph.Load(Story.Replace(@"""node"":""lever""", @"""node"":""gate"""));
        Assert.Null(Pathfinder.Find(graph, "hall", "gate", new HashSet<string>()));
    }
}
