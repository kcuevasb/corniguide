using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Guide.Core;
using Xunit;

// "Only masks": the needle goes to the nearest mask shard the player has not taken.
public class CollectTests
{
    // start -> near (1 step) -> far (2 steps); gated needs a dash from start.
    private static readonly Graph Map = Graph.Load(@"{
      ""nodes"":[
        {""id"":""r/start"",""scene"":""A""},{""id"":""r/near"",""scene"":""B""},
        {""id"":""r/far"",""scene"":""C""},{""id"":""r/gated"",""scene"":""D""},{""id"":""r/here"",""scene"":""A""}],
      ""edges"":[
        {""from"":""r/start"",""to"":""r/near"",""exitScene"":""B"",""any"":[[]]},
        {""from"":""r/near"",""to"":""r/far"",""exitScene"":""C"",""any"":[[]]},
        {""from"":""r/start"",""to"":""r/gated"",""exitScene"":""D"",""any"":[[""dash""]]},
        {""from"":""r/start"",""to"":""r/here"",""exitScene"":null,""any"":[[]]}],
      ""events"":[]}");

    private static readonly ObjectiveList Story = ObjectiveList.Load(
        @"{""steps"":[{""id"":""s"",""kind"":""boss"",""node"":""r/far"",""what"":""Beat it"",""where"":""There"",""done"":{""field"":""x"",""equals"":true}}]}");

    private static Collectables Shards(params string[] nodes) => Collectables.Load(
        @"{""masks"":[" + string.Join(",", nodes.Select((node, i) =>
            @"{""id"":""mask:" + node + @""",""scene"":""" + (node == "here" ? "A" : "X") + @""",""node"":""r/" + node
            + @""",""x"":12.5,""y"":7,""saved"":[[""S" + node + @""",""Heart Piece""]]}")) + "]}");

    private static Guidance Guide(Collectables shards, Func<string, string, bool> taken = null,
        Func<string, object> read = null, string from = "r/start", Texts texts = null) =>
        Navigator.Compute(Map, Story, read ?? (field => false), 0, "A", 0, 0, from, new HashSet<string>(), texts,
            collect: new Collect(shards, taken ?? ((scene, id) => false)));

    [Fact]
    public void TheNearestShardIsTheOneWithFewestSteps()
    {
        var guidance = Guide(Shards("far", "near"));

        Assert.Equal("B", guidance.ExitScene);
        Assert.Equal(Texts.Spanish.MaskShard + " · 1 sala", guidance.What);
    }

    [Fact]
    public void ItSaysHowManyRoomsAreLeft()
    {
        Assert.Equal(Texts.Spanish.MaskShard + " · 2 salas", Guide(Shards("far")).What);
        Assert.Equal(Texts.English.MaskShard + " · 2 rooms", Guide(Shards("far"), texts: Texts.English).What);
        Assert.Equal(Texts.Chinese.MaskShard + " · 2 个房间", Guide(Shards("far"), texts: Texts.Chinese).What);
        Assert.Equal(Texts.Spanish.MaskShard + " · en esta sala", Guide(Shards("here")).What);
    }

    [Fact]
    public void ADotMarksTheShardOnlyInItsOwnRoom()
    {
        var inRoom = Guide(Shards("here"));
        Assert.Equal(12.5, inRoom.MarkX);
        Assert.Equal(7, inRoom.MarkY);

        Assert.Null(Guide(Shards("near")).MarkX);
    }

    [Fact]
    public void ATakenShardIsSkipped()
    {
        var guidance = Guide(Shards("near", "far"), (scene, id) => scene == "Snear");

        Assert.Equal("B", guidance.ExitScene); // still on the way to far
        Assert.StartsWith(Texts.Spanish.MaskShard, guidance.What);
    }

    [Fact]
    public void WhenEveryShardIsTakenTheGuideSaysSo()
    {
        var guidance = Guide(Shards("near", "far"), (scene, id) => true);

        Assert.Equal(Texts.Spanish.NothingLeft, guidance.What);
        Assert.False(guidance.HasTarget);
    }

    [Fact]
    public void TheShardIsNamedByZoneRoomAndPlaceWithinIt()
    {
        var map = Graph.Load(@"{
          ""nodes"":[{""id"":""r/start"",""scene"":""A""},
            {""id"":""far-fields/sprintmaster-cave#the-race"",""scene"":""Cave""},
            {""id"":""hunter-s-march/hunters-room"",""scene"":""March""}],
          ""edges"":[
            {""from"":""r/start"",""to"":""far-fields/sprintmaster-cave#the-race"",""exitScene"":""Cave"",""any"":[[]]},
            {""from"":""r/start"",""to"":""hunter-s-march/hunters-room"",""exitScene"":""March"",""any"":[[]]}],
          ""events"":[]}");
        Guidance Where(string node) => Navigator.Compute(map, Story, field => false, 0, "A", 0, 0, "r/start",
            new HashSet<string>(), null, collect: new Collect(Collectables.Load(
                @"{""masks"":[{""id"":""m"",""scene"":""Cave"",""node"":""" + node + @""",""saved"":[[""S"",""x""]]}]}"),
                (scene, id) => false));

        Assert.Equal("en Far Fields: Sprintmaster Cave, The Race", Where("far-fields/sprintmaster-cave#the-race").Where);
        // A room with no named place within it, and a possessive in the zone.
        Assert.Equal("en Hunter's March: Hunters Room", Where("hunter-s-march/hunters-room").Where);
    }

    [Fact]
    public void WhenTheListIsDoneItDoesNotClaimTheGameHasNothingMore()
    {
        // Shop, race and quest shards have no known room, so the list can run out before the game does.
        foreach (var texts in new[] { Texts.Spanish, Texts.English, Texts.Chinese })
        {
            var guidance = Guide(Shards("near"), (scene, id) => true, texts: texts);

            Assert.Equal(texts.NotAllListed, guidance.Where);
            Assert.False(string.IsNullOrWhiteSpace(texts.NotAllListed), texts.Code);
            Assert.DoesNotContain("No queda nada por recoger", texts.NothingLeft);
        }
    }

    [Fact]
    public void AShardBehindAMissingAbilityIsSkippedForOneYouCanReach()
    {
        var guidance = Guide(Shards("gated", "far"));

        Assert.Equal("B", guidance.ExitScene);
    }

    [Fact]
    public void WithOnlyUnreachableShardsLeftTheGuideSaysSo()
    {
        var guidance = Guide(Shards("gated"));

        Assert.Equal(Texts.Spanish.NothingInReach, guidance.What);
        Assert.False(guidance.HasTarget);
    }

    [Fact]
    public void AnAbilityOpensTheShardUp()
    {
        var guidance = Guide(Shards("gated"), read: field => field == "hasDash" ? (object)true : false);

        Assert.Equal("D", guidance.ExitScene);
    }

    [Fact]
    public void ItReadsInEveryLanguage()
    {
        foreach (var texts in new[] { Texts.Spanish, Texts.English, Texts.Chinese })
        {
            Assert.Equal(texts.NothingLeft, Guide(Shards("near"), (s, i) => true, texts: texts).What);
            Assert.Equal(texts.NothingInReach, Guide(Shards("gated"), texts: texts).What);
            Assert.StartsWith(texts.MaskShard, Guide(Shards("near"), texts: texts).What);
            Assert.False(string.IsNullOrWhiteSpace(texts.RoomsLeft) || string.IsNullOrWhiteSpace(texts.OneRoomLeft)
                || string.IsNullOrWhiteSpace(texts.InThisRoom), texts.Code);
            Assert.False(string.IsNullOrWhiteSpace(texts.OnlyMasks), texts.Code);
        }
    }

    [Fact]
    public void SeveralTargetsShareTheRouteCache()
    {
        var routes = new RouteCache();
        var first = Navigator.Compute(Map, Story, f => false, 0, "A", 0, 0, "r/start", new HashSet<string>(), null,
            routes, collect: new Collect(Shards("far", "near"), (s, i) => false));
        var second = Navigator.Compute(Map, Story, f => false, 0, "A", 0, 0, "r/start", new HashSet<string>(), null,
            routes, collect: new Collect(Shards("far", "near"), (s, i) => false));

        Assert.Equal(first.ExitScene, second.ExitScene);
    }


    private static Collectables Mixed() => Collectables.Load(@"{
      ""masks"":[{""id"":""m"",""scene"":""X"",""node"":""r/far"",""saved"":[[""S"",""Heart Piece""]]}],
      ""spools"":[{""id"":""s"",""scene"":""X"",""node"":""r/near"",""saved"":[[""S"",""Silk Spool""]]}],
      ""tools"":[{""id"":""t"",""scene"":""X"",""node"":""r/here"",""item"":""Pin"",""any"":true,
        ""saved"":[[""S"",""Stand""],[""S"",""Fling""]]}]}");

    private static Guidance Only(string kind, Func<string, string, bool> taken = null) =>
        Navigator.Compute(Map, Story, field => false, 0, "A", 0, 0, "r/start", new HashSet<string>(), null,
            collect: new Collect(Mixed(), taken ?? ((scene, id) => false), kind));

    [Theory]
    [InlineData("masks", "Fragmento de máscara")]
    [InlineData("spools", "Fragmento de carrete")]
    [InlineData("tools", "Herramienta")]
    public void EachKindHasItsOwnName(string kind, string name) => Assert.StartsWith(name, Only(kind).What);

    [Fact]
    public void WithNoKindChosenTheNearestOfAllIsTaken()
    {
        var guidance = Navigator.Compute(Map, Story, field => false, 0, "A", 0, 0, "r/start", new HashSet<string>(),
            null, collect: new Collect(Mixed(), (scene, id) => false));

        Assert.StartsWith(Texts.Spanish.Tool, guidance.What); // in this very room
    }

    [Fact]
    public void AToolWithTwoPickupsIsTakenWhenEitherIs()
    {
        Assert.Equal(Texts.Spanish.NothingLeft, Only("tools", (scene, id) => id == "Fling").What);
        Assert.StartsWith(Texts.Spanish.Tool, Only("tools", (scene, id) => false).What);
    }

    [Fact]
    public void ToolsAreAskedOfTheToolListAndEverythingElseOfTheRooms()
    {
        var asked = new List<string>();
        var check = Collectables.Route((scene, id) => { asked.Add(scene + "/" + id); return false; },
            tool => tool == "Pin", flag => flag == "BoughtShard");

        Assert.True(check("@flag", "BoughtShard"));
        Assert.False(check("@flag", "Other"));
        Assert.True(check("@tool", "Pin"));
        Assert.False(check("@tool", "Claw"));
        Assert.False(check("Dock_08", "Heart Piece"));
        Assert.Equal(new[] { "Dock_08/Heart Piece" }, asked);
    }

    [Fact]
    public void ARewardForAFinishedQuestIsAskedOfTheQuestList()
    {
        var asked = new List<string>();
        var check = Collectables.Route((scene, id) => { asked.Add(scene + "/" + id); return false; },
            tool => false, flag => false, quest => quest == "Sprintmaster Race");

        Assert.True(check("@quest", "Sprintmaster Race"));
        Assert.False(check("@quest", "Other"));
        Assert.Empty(asked);
    }

    private static Collectables ShopGood(string source = "@quest", string name = "Missing Courier") => Collectables.Load(
        @"{""masks"":[],""spools"":[{""id"":""spool:shop"",""scene"":""B"",""node"":""r/near"",""saved"":[[""@flag"",""Bought""]],
           ""needs"":[[""" + source + @""",""" + name + @"""]]}]}");

    [Fact]
    public void WhatIsNotOnOfferYetIsNotATargetButStillCountsAsMissing()
    {
        var waiting = Guide(ShopGood());
        Assert.Equal(Texts.Spanish.NothingInReach, waiting.What);
        Assert.Null(waiting.ExitScene);

        Assert.Equal("B", Guide(ShopGood(), (scene, id) => id == "Missing Courier").ExitScene);
        Assert.Equal(Texts.Spanish.NothingLeft, Guide(ShopGood(), (scene, id) => id == "Bought").What);
        Assert.Equal((0, 1), new Collect(ShopGood(), (scene, id) => false).Counts()["spools"]);
    }

    [Fact]
    public void AFlagCanAskForAtLeastANumber()
    {
        var at = 1;
        var check = Collectables.Route((scene, id) => false, tool => false, flag => false,
            read: field => field == "Caravan" ? (object)at : null);

        Assert.False(check("@flag", "Caravan>=2"));
        at = 2;
        Assert.True(check("@flag", "Caravan>=2"));
    }

    [Fact]
    public void ABrokenConditionIsRefused() => Assert.Throws<FormatException>(() => Collectables.Load(
        @"{""masks"":[{""id"":""m"",""node"":""n"",""saved"":[[""A"",""B""]],""needs"":[[""@quest""]]}]}"));

    [Fact]
    public void ListsWithoutSomeKindsStillLoad()
    {
        Assert.Empty(Collectables.Load(@"{""masks"":[]}").Spools);
        Assert.Empty(Collectables.Load(@"{""masks"":[]}").Tools);
    }

    [Fact]
    public void ItCountsWhatIsTakenForEachKind()
    {
        var counts = new Collect(Mixed(), (scene, id) => id == "Silk Spool").Counts();

        Assert.Equal((0, 1), counts["masks"]);
        Assert.Equal((1, 1), counts["spools"]);
        Assert.Equal((0, 1), counts["tools"]);
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData(@"{""masks"":null}")]
    [InlineData(@"{""masks"":[{""id"":""m"",""scene"":""X"",""node"":""n"",""saved"":[]}]}")]
    [InlineData(@"{""masks"":[{""id"":""m"",""scene"":""X"",""saved"":[[""A"",""B""]]}]}")]
    public void ABrokenListIsRefused(string json) => Assert.Throws<FormatException>(() => Collectables.Load(json));

    [Fact]
    public void TheRealListHasEveryShardOnTheRealMap()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "data", "collectibles.json"))) folder = folder.Parent;
        var graph = Graph.Load(File.ReadAllText(Path.Combine(folder.FullName, "data", "graph.json")));
        var shards = Collectables.Load(File.ReadAllText(Path.Combine(folder.FullName, "data", "collectibles.json")));

        Assert.Equal(16, shards.Masks.Count);
        Assert.NotEmpty(shards.Spools);
        Assert.NotEmpty(shards.Tools);
        var all = shards.Masks.Concat(shards.Spools).Concat(shards.Tools).ToList();
        foreach (var shard in all) Assert.NotNull(graph.Node(shard.Node));
        Assert.Equal(all.Count, all.Select(shard => shard.Id).Distinct().Count());
    }
}
