using Guide.Core;
using Xunit;

public class AreaTests
{
    // "wide" spans x 0..100, y 0..10. "nook" sits inside it. "top" spans y 30..40.
    private static readonly Graph Graph = Guide.Core.Graph.Load(@"{""nodes"":[
        {""id"":""wide"",""scene"":""Room"",""x"":50,""y"":5,""w"":100,""h"":10},
        {""id"":""nook"",""scene"":""Room"",""x"":90,""y"":5,""w"":6,""h"":6},
        {""id"":""top"",""scene"":""Room"",""x"":50,""y"":35,""w"":20,""h"":10}],""edges"":[]}");

    private static string At(double x, double y, string last = null) => Graph.NodeAt("Room", x, y, last);

    [Fact]
    public void TheAreaContainingThePlayerWinsOverANearerCentre() => Assert.Equal("wide", At(84, 5));

    [Fact]
    public void TheSmallestOfOverlappingAreasWins() => Assert.Equal("nook", At(89, 5));

    [Fact]
    public void BetweenAreasTheLastOneIsKept() => Assert.Equal("wide", At(50, 28, "wide"));

    [Fact]
    public void FarFromTheLastAreaTheClosestOneTakesOver() => Assert.Equal("top", At(50, 60, "wide"));

    [Fact]
    public void BetweenAreasWithNoHistoryTheClosestEdgeWins() => Assert.Equal("top", At(50, 28));
}
