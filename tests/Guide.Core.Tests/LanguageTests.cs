using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Guide.Core;
using Xunit;

public class LanguageTests
{
    [Theory]
    [InlineData(GuideLanguage.Auto, "ES", "es")]
    [InlineData(GuideLanguage.Auto, "ES_MX", "es")]
    [InlineData(GuideLanguage.Auto, "ZH", "zh")]
    [InlineData(GuideLanguage.Auto, "DE", "en")]
    [InlineData(GuideLanguage.Auto, null, "en")]
    [InlineData(GuideLanguage.Spanish, "ZH", "es")]
    [InlineData(GuideLanguage.English, "ES", "en")]
    [InlineData(GuideLanguage.Chinese, "EN", "zh")]
    public void TheSettingWinsAndAutoFollowsTheGame(GuideLanguage chosen, string game, string code) =>
        Assert.Equal(code, Texts.For(chosen, game).Code);

    private static ObjectiveList Steps()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "data", "objectives.json"))) folder = folder.Parent;
        return ObjectiveList.Load(File.ReadAllText(Path.Combine(folder.FullName, "data", "objectives.json")));
    }

    [Fact]
    public void EveryObjectiveIsTranslated()
    {
        foreach (var step in Steps().Steps)
        foreach (var texts in new[] { Texts.English, Texts.Chinese })
        {
            Assert.True(step.WhatIn(texts) != step.What, step.Id + " what " + texts.Code);
            Assert.False(string.IsNullOrWhiteSpace(step.WhereIn(texts)), step.Id + " where " + texts.Code);
        }
    }

    [Theory]
    [InlineData("en", "First: fight in The Marrow", "Then: Climb")]
    [InlineData("zh", "先完成：战斗（The Marrow）", "之后：爬")]
    public void APendingStepReadsInTheChosenLanguage(string code, string what, string where)
    {
        var graph = Graph.Load(@"{
          ""nodes"":[{""id"":""a/town#street"",""scene"":""Town"",""x"":0,""y"":0},
            {""id"":""the-marrow/hall#floor"",""scene"":""Marrow"",""x"":0,""y"":0},
            {""id"":""a/loft#room"",""scene"":""Loft"",""x"":0,""y"":0}],
          ""edges"":[{""from"":""a/town#street"",""to"":""the-marrow/hall#floor"",""exitScene"":""Marrow"",""any"":[[]]},
            {""from"":""a/town#street"",""to"":""a/loft#room"",""exitScene"":""Loft"",""any"":[[""event:fight""]]}],
          ""events"":[{""id"":""event:fight"",""node"":""the-marrow/hall#floor"",""kind"":""gauntlet"",""label"":""f"",""any"":[[]]}]}");
        var steps = ObjectiveList.Load(@"{""steps"":[{""id"":""s"",""what"":""Sube"",""where"":""W"",""node"":""a/loft#room"",
          ""done"":{""field"":""f"",""equals"":true},""en"":{""what"":""Climb"",""where"":""W""},""zh"":{""what"":""爬"",""where"":""W""}}]}");
        var texts = code == "en" ? Texts.English : Texts.Chinese;
        var guidance = Navigator.Compute(graph, steps, field => false, 0, "Town", 0, 0, null, new HashSet<string>(), texts);
        Assert.Equal(what, guidance.What);
        Assert.Equal(where, guidance.Where);
    }
}
