using System.Collections.Generic;
using Guide.Core;
using Xunit;

// Measures of the lower spire in Deep Docks: a ledge area on top of a floor as wide as the room.
public class StackedPassageTests
{
    private const string Json = @"{""nodes"":[
        {""id"":""ledge"",""scene"":""Spire"",""x"":22.17,""y"":28.27,""w"":44.34,""h"":18.25},
        {""id"":""floor"",""scene"":""Spire"",""x"":112,""y"":11.07,""w"":224,""h"":16.15},
        {""id"":""far"",""scene"":""Spire"",""x"":196.8,""y"":34.24,""w"":54.4,""h"":15.52}],
      ""edges"":[{""from"":""ledge"",""to"":""floor"",""exitScene"":null,""any"":[[]]},
                 {""from"":""floor"",""to"":""far"",""exitScene"":null,""any"":[[]]}]}";

    private static double AimX(double x, double y, string last)
    {
        var list = ObjectiveList.Load(
            @"{""steps"":[{""id"":""a"",""what"":""Rock"",""where"":""Spire"",""node"":""far"",""done"":{""field"":""fa"",""equals"":true}}]}");
        var guidance = Navigator.Compute(Guide.Core.Graph.Load(Json), list, field => false, 0, "Spire", x, y, last, new HashSet<string>());
        return guidance.TargetX.Value;
    }

    // Positions from a play report where the needle turned left, then right, then left.
    [Theory]
    [InlineData(23, 18.4, "ledge")]
    [InlineData(41, 20, "ledge")]
    [InlineData(43, 18.4, "ledge")]
    [InlineData(42, 18, "floor")]
    public void PastTheMiddleOfAWidePassageItNeverPointsBack(double x, double y, string last) =>
        Assert.True(AimX(x, y, last) >= x - 3, $"aims {AimX(x, y, last)} from {x}");

    [Fact]
    public void BeforeTheMiddleItStillHeadsForThePassage() => Assert.Equal(22.17, AimX(5, 28, "ledge"), 2);
}
