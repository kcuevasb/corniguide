using System.Collections.Generic;
using Guide.Core;
using Xunit;

public class NavigatorTests
{
    private static readonly Graph Graph = Guide.Core.Graph.Load(@"{
      ""nodes"":[
        {""id"":""hall"",""scene"":""Hall"",""x"":1,""y"":2},
        {""id"":""door"",""scene"":""Hall"",""x"":30,""y"":4},
        {""id"":""vault"",""scene"":""Vault"",""x"":null,""y"":null}],
      ""edges"":[
        {""from"":""hall"",""to"":""door"",""exitScene"":null,""any"":[[]]},
        {""from"":""door"",""to"":""hall"",""exitScene"":null,""any"":[[]]},
        {""from"":""door"",""to"":""vault"",""exitScene"":""Vault"",""any"":[[""event:lever""]]},
        {""from"":""vault"",""to"":""door"",""exitScene"":""Hall"",""any"":[[]]}],
      ""events"":[{""id"":""event:lever"",""node"":""hall"",""kind"":""switch"",""label"":""lever"",""any"":[[]]}]}");

    private static readonly ObjectiveList List = ObjectiveList.Load(
        @"{""steps"":[{""id"":""a"",""what"":""Entra"",""where"":""La cripta"",""node"":""vault"",""done"":{""field"":""fa"",""equals"":true}}]}");

    private static Guidance At(string scene, double x, bool done = false, params string[] events) =>
        Navigator.Compute(Graph, List, field => done, 0, scene, x, 3, null, new HashSet<string>(events));

    [Fact]
    public void UnknownSceneShowsNoRoute()
    {
        var guidance = At("Cog_11", 0);
        Assert.Equal("Sin ruta conocida", guidance.Where);
        Assert.False(guidance.HasTarget);
    }

    [Fact]
    public void FinishedListSaysSo() => Assert.Equal("Acto 2 completado", At("Hall", 0, true).What);

    [Fact]
    public void PointsAtTheStoryStepInThisRoom()
    {
        var guidance = At("Hall", 28);
        Assert.Equal("Antes: palanca aquí", guidance.What);
        Assert.Equal("event:lever", guidance.PendingEventId);
        Assert.Null(guidance.ExitScene);
        Assert.Equal(1.0, guidance.TargetX);
    }

    [Fact]
    public void PointsAtTheExitOnceTheLeverIsMarkedDone()
    {
        var guidance = At("Hall", 28, false, "event:lever");
        Assert.Equal("Entra", guidance.What);
        Assert.Equal("La cripta", guidance.Where);
        Assert.Equal("Vault", guidance.ExitScene);
        Assert.Equal(30.0, guidance.TargetX);
    }

    [Fact]
    public void ArrivalNodeFollowsTheDoorJustCrossed() =>
        Assert.Equal("door", Navigator.Arrival(Graph, "vault", "Hall"));

    private static readonly Graph Regions = Guide.Core.Graph.Load(@"{
      ""nodes"":[
        {""id"":""bone-bottom/town#street"",""scene"":""Town"",""x"":0,""y"":0},
        {""id"":""the-marrow/hall#floor"",""scene"":""Marrow"",""x"":0,""y"":0},
        {""id"":""bone-bottom/loft#room"",""scene"":""Loft"",""x"":0,""y"":0}],
      ""edges"":[
        {""from"":""bone-bottom/town#street"",""to"":""the-marrow/hall#floor"",""exitScene"":""Marrow"",""any"":[[]]},
        {""from"":""the-marrow/hall#floor"",""to"":""bone-bottom/town#street"",""exitScene"":""Town"",""any"":[[]]},
        {""from"":""bone-bottom/town#street"",""to"":""bone-bottom/loft#room"",""exitScene"":""Loft"",""any"":[[""event:fight""]]},
        {""from"":""the-marrow/hall#floor"",""to"":""bone-bottom/loft#room"",""exitScene"":""Loft"",""any"":[[""event:fight""],[""dash""]]}],
      ""events"":[{""id"":""event:fight"",""node"":""the-marrow/hall#floor"",""kind"":""gauntlet"",""label"":""fight"",""any"":[[]]}]}");

    [Fact]
    public void APendingStepElsewhereNamesItsArea()
    {
        var loft = ObjectiveList.Load(
            @"{""steps"":[{""id"":""a"",""what"":""Sube"",""where"":""Desván"",""node"":""bone-bottom/loft#room"",""done"":{""field"":""fa"",""equals"":true}}]}");
        var guidance = Navigator.Compute(Regions, loft, field => false, 0, "Town", 0, 0, null, new HashSet<string>());
        Assert.Equal("Antes: combate en The Marrow", guidance.What);
        Assert.Equal("Para: Sube", guidance.Where);
    }

    [Theory]
    [InlineData("hunter-s-march", "Hunter's March")]
    [InlineData("sinner-s-road", "Sinner's Road")]
    public void AreaNamesKeepTheirApostrophe(string slug, string name)
    {
        var json = @"{""nodes"":[{""id"":""a/town#street"",""scene"":""Town"",""x"":0,""y"":0},
            {""id"":""SLUG/hall#floor"",""scene"":""Far"",""x"":0,""y"":0}],
          ""edges"":[{""from"":""a/town#street"",""to"":""SLUG/hall#floor"",""exitScene"":""Far"",""any"":[[""event:fight""]]}],
          ""events"":[{""id"":""event:fight"",""node"":""SLUG/hall#floor"",""kind"":""gauntlet"",""label"":""f"",""any"":[[]]}]}";
        // The fight stands on this side of the door it opens.
        json = json.Replace(@"""id"":""event:fight"",""node"":""SLUG/hall#floor""", @"""id"":""event:fight"",""node"":""SLUG/yard#gate""")
            .Replace(@"""nodes"":[", @"""nodes"":[{""id"":""SLUG/yard#gate"",""scene"":""Yard"",""x"":0,""y"":0},")
            .Replace(@"""edges"":[", @"""edges"":[{""from"":""a/town#street"",""to"":""SLUG/yard#gate"",""exitScene"":""Yard"",""any"":[[]]},")
            .Replace("SLUG", slug);
        var steps = ObjectiveList.Load(
            @"{""steps"":[{""id"":""s"",""what"":""Go"",""where"":""W"",""node"":""SLUG/hall#floor"",""done"":{""field"":""f"",""equals"":true}}]}"
                .Replace("SLUG", slug));
        var guidance = Navigator.Compute(Guide.Core.Graph.Load(json), steps, field => false, 0, "Town", 0, 0, null,
            new HashSet<string>());
        Assert.Equal("Antes: combate en " + name, guidance.What);
    }
}
