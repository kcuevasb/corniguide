using System.Collections.Generic;
using Guide.Core;
using Xunit;

public class WaypointTests
{
    // floor spans x 0..100 y 0..10; ramp x 50..90 y 10..30; top x 0..100 y 30..50.
    // The exit is up on top, so the way there goes right, through the ramp.
    private const string Json = @"{""nodes"":[
        {""id"":""floor"",""scene"":""Shaft"",""x"":50,""y"":5,""w"":100,""h"":10},
        {""id"":""ramp"",""scene"":""Shaft"",""x"":70,""y"":20,""w"":40,""h"":20},
        {""id"":""top"",""scene"":""Shaft"",""x"":50,""y"":40,""w"":100,""h"":20},
        {""id"":""vault"",""scene"":""Vault"",""x"":null,""y"":null}],
      ""edges"":[
        {""from"":""floor"",""to"":""ramp"",""exitScene"":null,""any"":[[]]},
        {""from"":""ramp"",""to"":""top"",""exitScene"":null,""any"":[[]]},
        {""from"":""top"",""to"":""vault"",""exitScene"":""Vault"",""any"":[[]]}]}";

    private static Guidance At(double x, double y, string json = Json, string target = "vault")
    {
        var list = ObjectiveList.Load(@"{""steps"":[{""id"":""a"",""what"":""Entra"",""where"":""Cripta"",""node"":""" + target
            + @""",""done"":{""field"":""fa"",""equals"":true}}]}");
        return Navigator.Compute(Guide.Core.Graph.Load(json), list, field => false, 0, "Shaft", x, y, null, new HashSet<string>());
    }

    [Fact]
    public void PointsAtThePassageToTheNextAreaNotAtTheExit()
    {
        var guidance = At(10, 5);
        Assert.False(guidance.UseDoor);
        Assert.Equal((70.0, 10.0), (guidance.TargetX.Value, guidance.TargetY.Value));
        Assert.Equal("Vault", guidance.ExitScene);
    }

    [Fact]
    public void AtThePassageItPointsIntoTheNextArea()
    {
        var guidance = At(70, 9);
        Assert.Equal((70.0, 20.0), (guidance.TargetX.Value, guidance.TargetY.Value));
    }

    [Fact]
    public void UsesTheDoorWhenTheNextStepLeavesTheRoom()
    {
        var guidance = At(10, 40);
        Assert.True(guidance.UseDoor);
        Assert.Equal((50.0, 40.0), (guidance.TargetX.Value, guidance.TargetY.Value));
    }

    [Fact]
    public void SkipsAnAreaWithoutBounds()
    {
        var json = Json.Replace(@"""x"":70,""y"":20,""w"":40,""h"":20", @"""x"":null,""y"":null");
        var guidance = At(10, 5, json);
        Assert.False(guidance.UseDoor);
        Assert.Equal((50.0, 20.0), (guidance.TargetX.Value, guidance.TargetY.Value));
    }

    [Fact]
    public void PointsAtTheGoalAreaWhenAlreadyInIt()
    {
        var guidance = At(10, 40, target: "top");
        Assert.False(guidance.UseDoor);
        Assert.Equal((50.0, 40.0), (guidance.TargetX.Value, guidance.TargetY.Value));
    }
}
