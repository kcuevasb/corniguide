using System.Collections.Generic;
using Guide.Core;
using Xunit;

public class ClosedAreaTests
{
    // Two rooms side by side with a wall between them until the fight is done, as in the
    // arena at the entrance of The Marrow, where the area boxes meet inside the wall.
    private static readonly Graph Graph = Guide.Core.Graph.Load(@"{
      ""nodes"":[
        {""id"":""nook"",""scene"":""S"",""x"":10,""y"":10,""w"":20,""h"":10},
        {""id"":""arena"",""scene"":""S"",""x"":35,""y"":10,""w"":30,""h"":20},
        {""id"":""loft"",""scene"":""S"",""x"":35,""y"":30,""w"":30,""h"":10}],
      ""edges"":[
        {""from"":""nook"",""to"":""arena"",""exitScene"":null,""any"":[[""event:fight""]]},
        {""from"":""loft"",""to"":""arena"",""exitScene"":null,""any"":[[]]}],
      ""events"":[{""id"":""event:fight"",""node"":""arena"",""kind"":""gauntlet"",""label"":""fight"",""any"":[[]]}]}");

    private static string At(double x, string lastNode, params string[] have) =>
        Graph.NodeAt("S", x, 10, lastNode, new HashSet<string>(have));

    [Fact]
    public void LeaningOnAClosedWallDoesNotPutYouBehindIt() => Assert.Equal("nook", At(21, "nook"));

    [Fact]
    public void OnceOpenTheSameSpotIsTheOtherSide() => Assert.Equal("arena", At(21, "nook", "event:fight"));

    [Fact]
    public void WellInsideTheOtherSideYouAreThereHoweverYouGot() => Assert.Equal("arena", At(35, "nook"));

    [Fact]
    public void AnOpenWayIsFollowedAtOnce() => Assert.Equal("arena", At(21, "loft"));
}
