using System;
using System.Collections.Generic;
using Guide.Core;
using Xunit;

public class StepCursorTests
{
    private static readonly ObjectiveList List = ObjectiveList.Load(@"{""steps"":[
      {""id"":""a"",""what"":""A"",""where"":""W"",""node"":""n"",""done"":{""field"":""a"",""equals"":true}},
      {""id"":""b"",""what"":""B"",""where"":""W"",""node"":""n"",""done"":{""field"":""b"",""equals"":true}},
      {""id"":""c"",""what"":""C"",""where"":""W"",""node"":""n"",""done"":{""field"":""c"",""equals"":true}},
      {""id"":""d"",""what"":""D"",""where"":""W"",""node"":""n"",""done"":{""field"":""d"",""equals"":true}}
    ]}");

    private readonly HashSet<string> done = new HashSet<string>();
    private readonly StepCursor cursor = new StepCursor();

    private object Read(string field) => done.Contains(field);

    private string Shown() => List.Current(Read, cursor.Offset(List, Read))?.Id;

    [Fact]
    public void SkippingNeverLandsOnAFinishedStep()
    {
        cursor.Forward(List, Read);
        done.Add("b");
        Assert.Equal("c", Shown());
    }

    [Fact]
    public void ASkipDoesNotShiftOnceTheSkippedStepIsFinished()
    {
        cursor.Forward(List, Read);
        done.Add("a");
        Assert.Equal("b", Shown());
    }

    [Fact]
    public void ForwardStopsAtTheLastUnfinishedStep()
    {
        for (var i = 0; i < 9; i++) cursor.Forward(List, Read);
        Assert.Equal("d", Shown());
        cursor.Back(List, Read);
        Assert.Equal("c", Shown());
    }

    [Fact]
    public void BackStopsAtTheFirstStep()
    {
        done.Add("a");
        for (var i = 0; i < 9; i++) cursor.Back(List, Read);
        Assert.Equal("a", Shown());
        cursor.Forward(List, Read);
        Assert.Equal("b", Shown());
    }

    [Fact]
    public void WithOnlySkippedStepsLeftTheyComeBack()
    {
        cursor.Forward(List, Read);
        done.UnionWith(new[] { "b", "c", "d" });
        Assert.Equal("a", Shown());
    }

    [Fact]
    public void ResetForgetsTheSkips()
    {
        cursor.Forward(List, Read);
        cursor.Reset();
        Assert.Equal("a", Shown());
    }

    [Fact]
    public void WithEverythingDoneTheListIsFinished()
    {
        done.UnionWith(new[] { "a", "b", "c", "d" });
        Assert.Null(Shown());
    }
}
