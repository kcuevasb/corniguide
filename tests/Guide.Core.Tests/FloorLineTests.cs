using Guide.Core;
using Xunit;

// Measures of the Ruined Chapel bench: its floor lies on the line between two areas.
public class FloorLineTests
{
    private static readonly Graph Graph = Guide.Core.Graph.Load(@"{""nodes"":[
        {""id"":""spot"",""scene"":""Chapel"",""x"":100.75,""y"":3.8,""w"":50.5,""h"":7.6},
        {""id"":""passage"",""scene"":""Chapel"",""x"":100.75,""y"":21.3,""w"":50.5,""h"":27.4}],""edges"":[]}");

    [Theory]
    [InlineData(null)]
    [InlineData("spot")]
    public void StandingJustUnderTheLineCountsAsTheAreaAbove(string last) =>
        Assert.Equal("passage", Graph.NodeAt("Chapel", 102, 7.55, last));

    [Fact]
    public void WellBelowTheLineIsStillTheLowerArea() =>
        Assert.Equal("spot", Graph.NodeAt("Chapel", 90, 4, "passage"));
}
