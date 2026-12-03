using System;
using System.Collections.Generic;
using Guide.Core;
using Xunit;

// A fight that keeps beating the player is offered a way round, when the map knows one.
public class OtherWayTests
{
    // From the start the goal is behind a short way with a boss, or a long way with none.
    // Behind "keep" there is only the boss.
    private static readonly Graph Map = Graph.Load(@"{
      ""nodes"":[
        {""id"":""start"",""scene"":""A""},{""id"":""arena"",""scene"":""B""},{""id"":""goal"",""scene"":""C""},
        {""id"":""long1"",""scene"":""D""},{""id"":""long2"",""scene"":""E""},{""id"":""keep"",""scene"":""F""}],
      ""edges"":[
        {""from"":""start"",""to"":""arena"",""exitScene"":""B"",""any"":[[]]},
        {""from"":""arena"",""to"":""goal"",""exitScene"":""C"",""any"":[[""event:boss""]]},
        {""from"":""arena"",""to"":""keep"",""exitScene"":""F"",""any"":[[""event:boss""]]},
        {""from"":""start"",""to"":""long1"",""exitScene"":""D"",""any"":[[]]},
        {""from"":""long1"",""to"":""long2"",""exitScene"":""E"",""any"":[[]]},
        {""from"":""long2"",""to"":""goal"",""exitScene"":""C"",""any"":[[""event:lever""]]}],
      ""events"":[
        {""id"":""event:boss"",""node"":""arena"",""kind"":""boss"",""label"":""boss"",""any"":[[]]},
        {""id"":""event:lever"",""node"":""long2"",""kind"":""switch"",""label"":""lever"",""any"":[[]]}]}");

    private static ObjectiveList Goal(string node) => ObjectiveList.Load(
        @"{""steps"":[{""id"":""s"",""kind"":""bell"",""node"":""" + node
        + @""",""what"":""Ring"",""where"":""There"",""done"":{""field"":""x"",""equals"":true}}]}");

    private static HashSet<string> Set(params string[] values) => new HashSet<string>(values);

    private static Guidance Guide(string goal = "goal", bool tough = false, params string[] avoid) =>
        Navigator.Compute(Map, Goal(goal), field => false, 0, "A", 0, 0, "start", Set(),
            tough: fight => tough, avoid: Set(avoid));

    [Fact]
    public void ARouteCanTreatAFightAsOutOfReach()
    {
        var route = Pathfinder.Find(Map, "start", "goal", Set(), Set("event:boss"));

        Assert.Equal("D", route.NextExitScene);
        Assert.Equal("event:lever", route.PendingEventId);
    }

    [Fact]
    public void WithNoWayRoundThereIsNoRoute() =>
        Assert.Null(Pathfinder.Find(Map, "start", "keep", Set(), Set("event:boss")));

    [Fact]
    public void ARouteRoundAFightDoesNotWalkThroughItsArena()
    {
        var map = Graph.Load(@"{
          ""nodes"":[{""id"":""a"",""scene"":""A""},{""id"":""arena"",""scene"":""B""},{""id"":""c"",""scene"":""C""}],
          ""edges"":[{""from"":""a"",""to"":""arena"",""exitScene"":""B"",""any"":[[]]},
            {""from"":""arena"",""to"":""c"",""exitScene"":""C"",""any"":[[]]}],
          ""events"":[{""id"":""event:boss"",""node"":""arena"",""kind"":""boss"",""label"":""b"",""any"":[[]]}]}");

        Assert.Null(Pathfinder.Find(map, "a", "c", Set(), Set("event:boss")));
        // Already inside, the way out still counts.
        Assert.NotNull(Pathfinder.Find(map, "arena", "c", Set(), Set("event:boss")));
    }

    [Fact]
    public void AFightNotYetTooHardIsRoutedThroughWithoutAnOffer()
    {
        var guidance = Guide();

        Assert.Equal("event:boss", guidance.PendingEventId);
        Assert.Null(guidance.OfferEventId);
    }

    [Fact]
    public void ATooHardFightGetsAnOfferButTheRouteStays()
    {
        var guidance = Guide(tough: true);

        Assert.Equal("event:boss", guidance.OfferEventId);
        Assert.Equal("B", guidance.ExitScene);
        Assert.False(guidance.Avoiding);
    }

    [Fact]
    public void NoOfferWhenTheFightIsTheOnlyWay() => Assert.Null(Guide("keep", true).OfferEventId);

    [Fact]
    public void OnceTakenTheGuideGoesRound()
    {
        var guidance = Guide(tough: true, avoid: "event:boss");

        Assert.True(guidance.Avoiding);
        Assert.Equal("D", guidance.ExitScene);
        Assert.Equal("event:lever", guidance.PendingEventId);
        Assert.Null(guidance.OfferEventId);
    }

    [Fact]
    public void WhenThereIsNoWayRoundAnyMoreTheGuideKeepsTheFight()
    {
        var guidance = Guide("keep", avoid: "event:boss");

        Assert.False(guidance.Avoiding);
        Assert.Equal("B", guidance.ExitScene);
    }

    [Fact]
    public void ALeverIsNeverOffered()
    {
        var guidance = Navigator.Compute(Map, Goal("goal"), field => false, 0, "D", 0, 0, "long2", Set(),
            tough: fight => true, avoid: Set());

        Assert.Equal("event:lever", guidance.PendingEventId);
        Assert.Null(guidance.OfferEventId);
    }

    [Fact]
    public void FiveDeathsMakeAFightTooHard()
    {
        var record = FightRecord.Empty();
        for (var i = 0; i < 4; i++) record.Add(1, "event:boss");
        Assert.False(record.TooHard(1, "event:boss"));

        Assert.Equal(5, record.Add(1, "event:boss"));

        Assert.True(record.TooHard(1, "event:boss"));
        Assert.False(record.TooHard(2, "event:boss"));
        Assert.False(record.TooHard(1, "event:other"));
    }

    [Fact]
    public void TheCountSurvivesBeingWrittenAndRead()
    {
        var record = FightRecord.Empty();
        record.Add(3, "event:boss");
        record.Add(3, "event:boss");

        Assert.Equal(3, FightRecord.Load(record.ToJson()).Add(3, "event:boss"));
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData("null")]
    [InlineData(@"{""1"":null}")]
    public void ABrokenRecordIsRefused(string json) =>
        Assert.Throws<FormatException>(() => FightRecord.Load(json));

    [Theory]
    [InlineData("event:boss", "B", true)]
    [InlineData("event:boss", "A", false)]  // not the fight's room
    [InlineData("event:lever", "E", false)] // not a fight
    [InlineData(null, "B", false)]
    public void ADeathCountsOnlyInThePendingFightsRoom(string pending, string scene, bool counts) =>
        Assert.Equal(counts, Navigator.FightHere(Map, pending, scene));

    [Fact]
    public void TheOfferReadsInEveryLanguage()
    {
        foreach (var texts in new[] { Texts.Spanish, Texts.English, Texts.Chinese })
        {
            Assert.False(string.IsNullOrWhiteSpace(texts.OtherWay), texts.Code);
            Assert.False(string.IsNullOrWhiteSpace(texts.BackToFight), texts.Code);
        }
    }
}
