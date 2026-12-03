using System;
using System.Collections.Generic;
using Guide.Core;
using Xunit;

public class ObjectivesTests
{
    private const string Json = @"{""steps"":[
      {""id"":""a"",""what"":""A"",""where"":""W1"",""node"":""n1"",""done"":{""field"":""fa"",""equals"":true}},
      {""id"":""b"",""what"":""B"",""where"":""W2"",""node"":""n2"",""done"":{""field"":""fb"",""equals"":true},""grants"":[""event:door""]},
      {""id"":""c"",""what"":""C"",""where"":""W3"",""node"":""n3"",""done"":{""field"":""fc"",""equals"":2}}
    ]}";

    private static readonly ObjectiveList List = ObjectiveList.Load(Json);

    private static Func<string, object> Save(params (string, object)[] fields)
    {
        var values = new Dictionary<string, object>();
        foreach (var (name, value) in fields) values[name] = value;
        return name => values.TryGetValue(name, out var value) ? value : null;
    }

    [Fact]
    public void SkipsStepsAlreadyDone() => Assert.Equal("b", List.Current(Save(("fa", true)), 0).Id);

    [Fact]
    public void SkipsLaterStepDoneEarly() =>
        Assert.Equal("c", List.Current(Save(("fa", true), ("fb", true)), 0).Id);

    [Fact]
    public void MissingFieldCountsAsNotDone() => Assert.Equal("a", List.Current(Save(), 0).Id);

    [Fact]
    public void ComparesNumbers() =>
        Assert.Null(List.Current(Save(("fa", true), ("fb", true), ("fc", 2)), 0));

    [Fact]
    public void OffsetMovesForwardAndBack()
    {
        Assert.Equal("c", List.Current(Save(("fa", true)), 1).Id);
        Assert.Equal("a", List.Current(Save(("fa", true)), -1).Id);
        Assert.Equal("a", List.Current(Save(("fa", true)), -9).Id);
        Assert.Null(List.Current(Save(("fa", true)), 9));
    }

    private const string Passable = @"{""steps"":[
      {""id"":""boss"",""what"":""A"",""where"":""W"",""node"":""n1"",""done"":{""field"":""fa"",""equals"":true},
        ""passedBy"":""later"",""grants"":[""event:arena""]},
      {""id"":""end"",""what"":""B"",""where"":""W"",""node"":""n2"",""done"":{""field"":""flags"",""atLeast"":1}}
    ]}";

    private enum Ending { None = 0, SoulSnare = 4 }

    [Fact]
    public void AStepTheStoryWentPastIsNotAskedAgain()
    {
        var list = ObjectiveList.Load(Passable);

        Assert.Equal("boss", list.Current(Save(), 0).Id);
        Assert.Equal("end", list.Current(Save(("later", true)), 0).Id);
    }

    [Fact]
    public void APassedStepOpensNothingItWouldHaveOpened() =>
        Assert.DoesNotContain("event:arena", ObjectiveList.Load(Passable).Abilities(Save(("later", true))));

    [Fact]
    public void FlagsAreDoneFromTheLeastValueAsked()
    {
        var list = ObjectiveList.Load(Passable);

        Assert.Equal("end", list.Current(Save(("fa", true), ("flags", Ending.None)), 0).Id);
        Assert.Null(list.Current(Save(("fa", true), ("flags", Ending.SoulSnare)), 0));
    }

    [Fact]
    public void AStepWithNoWayToBeDoneIsRefused() =>
        Assert.Throws<FormatException>(() => ObjectiveList.Load(
            @"{""steps"":[{""id"":""a"",""what"":""A"",""where"":""W"",""node"":""n"",""done"":{""field"":""f""}}]}"));

    private const string Late = @"{""steps"":[
      {""id"":""a"",""what"":""A"",""where"":""W"",""node"":""n"",""done"":{""field"":""fa"",""equals"":true}},
      {""id"":""h1"",""what"":""H"",""where"":""W"",""node"":""n"",""onlyWhen"":""later"",
        ""done"":{""field"":""x"",""equals"":true},""enough"":{""of"":[""x"",""y"",""z""],""atLeast"":2}},
      {""id"":""end"",""what"":""E"",""where"":""W"",""node"":""n"",""onlyWhen"":""later"",""done"":{""field"":""fe"",""equals"":true}}
    ]}";

    [Fact]
    public void ALockedStepEndsTheListUntilTheSaveOpensIt()
    {
        var list = ObjectiveList.Load(Late);

        Assert.Null(list.Current(Save(("fa", true)), 0));
        Assert.Null(list.Current(Save(("fa", true)), 1));
        Assert.Equal("h1", list.Current(Save(("fa", true), ("later", true)), 0).Id);
    }

    [Fact]
    public void EnoughOfTheOthersSettlesAStep()
    {
        var list = ObjectiveList.Load(Late);

        Assert.Equal("h1", list.Current(Save(("fa", true), ("later", true), ("y", true)), 0).Id);
        Assert.Equal("end", list.Current(Save(("fa", true), ("later", true), ("y", true), ("z", true)), 0).Id);
    }

    [Fact]
    public void ActThreeIsReadFromTheSave() =>
        Assert.Contains("act3", List.Abilities(Save(("blackThreadWorld", true))));

    [Fact]
    public void ActTwoOpensOnlyOnceTheSaveSaysItStarted()
    {
        Assert.DoesNotContain("act2", List.Abilities(Save()));
        Assert.Contains("act2", List.Abilities(Save(("act2Started", true))));
    }

    [Theory]
    [InlineData("hasNeedolinMemoryPowerup", "elegy")]
    [InlineData("CollectedHeartFlower", "heartFlower")]
    [InlineData("CollectedHeartHunter", "heartHunter")]
    [InlineData("CollectedHeartCoral", "heartCoral")]
    [InlineData("CollectedHeartClover", "heartClover")]
    [InlineData("CompletedRedMemory", "everbloom")]
    [InlineData("CompletedRedMemory", "event:mapper/reviewed:everbloom-ritual")]
    [InlineData("BallowGivenKey", "event:mapper/e8d8f7a6-b18b-4e25-9b2a-db6f51820926")]
    public void WhatActThreeGivesIsReadFromTheSave(string field, string ability)
    {
        Assert.DoesNotContain(ability, List.Abilities(Save()));
        Assert.Contains(ability, List.Abilities(Save((field, true))));
    }

    [Fact]
    public void SilkHeartsAreCountedFromTheSave()
    {
        Assert.DoesNotContain("count:progressive-silkheart:1", List.Abilities(Save()));
        var two = List.Abilities(field => field == "silkRegenMax" ? (object)2 : null);
        Assert.Contains("count:progressive-silkheart:1", two);
        Assert.Contains("count:progressive-silkheart:2", two);
        Assert.DoesNotContain("count:progressive-silkheart:3", two);
    }

    [Theory]
    [InlineData("HasMelodyArchitect", "melodyArchitect")]
    [InlineData("HasMelodyConductor", "melodyConductor")]
    [InlineData("HasMelodyLibrarian", "melodyVaultkeeper")]
    public void EachMelodyIsReadFromTheSave(string field, string ability) =>
        Assert.Contains(ability, List.Abilities(Save((field, true))));

    [Fact]
    public void AbilitiesComeFromTheSaveAndFinishedSteps()
    {
        var have = List.Abilities(Save(("hasDash", true), ("hasWalljump", true), ("hasNeedleThrow", true), ("fb", true)));
        Assert.Equal(new[] { "clingGrip", "dash", "event:door", "silkSpear" }, new SortedSet<string>(have));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{}")]
    [InlineData(@"{""steps"":[{""id"":""a""}]}")]
    public void BrokenJsonThrowsFormatException(string json) =>
        Assert.Throws<FormatException>(() => ObjectiveList.Load(json));
}
