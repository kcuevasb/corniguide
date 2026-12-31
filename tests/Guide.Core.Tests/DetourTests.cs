using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Guide.Core;
using Xunit;

// Before Moorwing the guide goes by the Reaper's chapel: leaving it with the crest moves the
// respawn point to its door, two rooms from the fight.
public class DetourTests
{
    private const string Moorwing = "event:mapper/4127289c-12aa-4bb2-84ca-ef581aa3941c";
    private const string Airlock = "event:mapper/f4a62b77-5755-4f96-b440-15cbec7f0a2b";
    private const string Gauntlet = "event:mapper/261ad522-a8cd-48eb-9d86-141235d4d630";
    private const string TiedPlatform = "event:mapper/485e15d4-fb49-4839-9c71-8dac362559c5";
    private const string Crest = "completedMemory_reaper", Closed = "chapelClosed_reaper";

    private static readonly string Data = DataFolder();
    private static readonly Graph Map = Graph.Load(File.ReadAllText(Path.Combine(Data, "graph.json")));
    private static readonly ObjectiveList Steps =
        ObjectiveList.Load(File.ReadAllText(Path.Combine(Data, "objectives.json")));

    private static string DataFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "data", "graph.json"))) folder = folder.Parent;
        return Path.Combine(folder.FullName, "data");
    }

    /// <summary>A save on its way to Cling Grip, which lies past Moorwing.</summary>
    private static Guidance At(string scene, double x, double y, string[] done = null, bool crest = false,
        object closed = null, string last = null, string[] avoid = null, bool tough = false, Texts texts = null)
    {
        var fields = new HashSet<string>(Steps.Steps.TakeWhile(step => step.Id != "cling-grip")
            .Select(step => step.Done.Field));
        return Navigator.Compute(Map, Steps,
            field => field == Crest ? crest : field == Closed ? closed ?? false : fields.Contains(field) ? (object)true : null,
            0, scene, x, y, last, new HashSet<string>(done ?? new string[0]), texts,
            tough: fight => tough, avoid: new HashSet<string>(avoid ?? new string[0]));
    }

    [Fact]
    public void OnTheWayToMoorwingTheCrestComesFirst()
    {
        var guidance = At("Greymoor_07", 18, 57);

        Assert.Equal("Greymoor_20b", guidance.ExitScene);
        // The reason to go shows on the way, not what the chapel will ask for once inside.
        Assert.Equal("Consigue el Blasón de la Reaper", guidance.What);
        Assert.Equal("Si el jefe te vence, reaparecerás cerca", guidance.Where);
        Assert.Null(guidance.PendingEventId);
    }

    [Fact]
    public void FromTheTopOfTheBossRoomItIsStillWorthGoingBack() =>
        Assert.Equal("Greymoor_07", At("Greymoor_08", 102, 40).ExitScene);

    [Fact]
    public void DownInTheArenaWithNoOpenWayBackTheFightComesFirst() =>
        Assert.Equal(Moorwing, At("Greymoor_08", 58, 5).PendingEventId);

    [Fact]
    public void InsideTheChapelTheGuideLeadsToTheCrestAndNotBackOut()
    {
        Assert.Equal("Greymoor_20c", At("Greymoor_20b", 34, 5).ExitScene);
        Assert.Equal(Airlock, At("Greymoor_20c", 20, 15).PendingEventId);
        Assert.Equal(Gauntlet, At("Greymoor_20c", 38, 34, new[] { Airlock }).PendingEventId);

        var above = At("Greymoor_20c", 33, 60, new[] { Airlock, Gauntlet });
        Assert.EndsWith("#upper-area", above.Node);
        Assert.Null(above.PendingEventId);
        Assert.Null(above.ExitScene);
    }

    [Fact]
    public void WithTheCrestTheGuideLeadsOutOfTheChapel()
    {
        var guidance = At("Greymoor_20c", 33, 60, new[] { Airlock, Gauntlet, TiedPlatform }, crest: true);

        Assert.Equal("Greymoor_20b", guidance.ExitScene);
        Assert.Null(guidance.PendingEventId);
    }

    [Fact]
    public void OnceTheChapelIsClosedTheFightComesNext()
    {
        var guidance = At("Greymoor_20b", 17, 4, new[] { Airlock, Gauntlet, TiedPlatform }, crest: true, closed: true);

        Assert.Equal(Moorwing, guidance.PendingEventId);
        Assert.Equal("Greymoor_07", guidance.ExitScene);
    }

    [Fact]
    public void WithMoorwingBeatenOrReplacedByTheCaravanThereIsNoDetour()
    {
        Assert.Equal("Greymoor_08", At("Greymoor_07", 18, 57, new[] { Moorwing }).ExitScene);
        Assert.Equal("Greymoor_08",
            At("Greymoor_07", 18, 57, new[] { "event:mapper/4bd95899-f90e-47f9-bc51-40ba084b1c1c" }).ExitScene);
    }

    [Fact]
    public void ASaveThatDoesNotSayWhetherTheChapelIsClosedGetsNoDetour() =>
        Assert.Equal(Moorwing, At("Greymoor_07", 18, 57, closed: "unknown").PendingEventId);

    [Fact]
    public void TheFightInTheChapelCanBeLeftForTheBossAtOnce()
    {
        var hard = At("Greymoor_20c", 20, 15, new[] { Airlock }, tough: true);
        Assert.Equal(Gauntlet, hard.PendingEventId);
        Assert.Equal(Gauntlet, hard.OfferEventId);

        var left = At("Greymoor_07", 18, 57, avoid: new[] { Gauntlet });
        Assert.Equal(Moorwing, left.PendingEventId);
        Assert.Equal("Greymoor_08", left.ExitScene);
    }

    [Fact]
    public void TheDetourAlsoAppliesWhileCollecting()
    {
        var items = Collectables.Load(File.ReadAllText(Path.Combine(Data, "collectibles.json")));
        // Only the shard past Bellhart is left.
        var collect = new Collect(items, (scene, name) => scene != "Shellwood_14");
        var guidance = Navigator.Compute(Map, Steps, field => field == Crest || field == Closed ? (object)false
                : field == "hasWalljump" || field == "hasBrolly" || field == "hasDash" ? (object)true : null,
            0, "Greymoor_07", 18, 57, null, new HashSet<string>(), collect: collect);

        Assert.Equal("Greymoor_20b", guidance.ExitScene);
    }

    [Theory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("zh")]
    public void EveryLanguageSaysWhyToGoThere(string code)
    {
        var texts = code == "es" ? Texts.Spanish : code == "en" ? Texts.English : Texts.Chinese;
        Assert.All(Steps.Detours.SelectMany(detour => detour.Steps), step =>
        {
            Assert.False(string.IsNullOrEmpty(step.WhatIn(texts)));
            Assert.False(string.IsNullOrEmpty(step.WhereIn(texts)));
            if (code != "es") Assert.NotEqual(step.What, step.WhatIn(texts));
        });
    }

    [Fact]
    public void EveryDetourNamesAreasAndEventsOfTheMap()
    {
        Assert.NotEmpty(Steps.Detours);
        foreach (var detour in Steps.Detours)
        {
            Assert.Contains(Map.Events, e => e.Id == detour.Before);
            Assert.NotNull(Map.Node(detour.Door));
            Assert.All(detour.Steps, step => Assert.NotNull(Map.Node(step.Node)));
        }
    }

    [Fact]
    public void AnUnfinishedDetourIsRefused() =>
        Assert.Throws<FormatException>(() => ObjectiveList.Load(
            @"{""steps"":[{""what"":""w"",""node"":""n"",""done"":{""field"":""f"",""equals"":true}}],
               ""detours"":[{""before"":""event:x"",""steps"":[]}]}"));
}
