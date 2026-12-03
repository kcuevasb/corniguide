using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Guide.Core;
using Xunit;

public class EmblemTests
{
    private static Guidance At(string eventKind, bool done = false)
    {
        var graph = Graph.Load(@"{""nodes"":[
            {""id"":""hall"",""scene"":""Hall""},{""id"":""vault"",""scene"":""Vault""}],
          ""edges"":[{""from"":""hall"",""to"":""vault"",""exitScene"":""Vault"",""any"":[[""event:x""]]}],
          ""events"":[{""id"":""event:x"",""node"":""hall"",""kind"":""" + eventKind + @""",""label"":""x"",""any"":[[]]}]}");
        var list = ObjectiveList.Load(@"{""steps"":[{""id"":""a"",""kind"":""bell"",""what"":""Toca"",""where"":""Cripta"",
            ""node"":""vault"",""done"":{""field"":""fa"",""equals"":true}}]}");
        return Navigator.Compute(graph, list, field => done, 0, "Hall", 0, 0, null, new HashSet<string>());
    }

    [Theory]
    [InlineData("boss", "boss")]
    [InlineData("miniboss", "boss")]
    [InlineData("gauntlet", "boss")]
    [InlineData("switch", "lever")]
    [InlineData("lock", "lock")]
    [InlineData("blockade", "lock")]
    [InlineData("something-new", "ability")]
    public void APendingStoryStepShowsItsOwnEmblem(string kind, string emblem) =>
        Assert.Equal(emblem, At(kind).Emblem);

    [Fact]
    public void TheFinishedListHasNoEmblem() => Assert.Null(At("boss", done: true).Emblem);

    [Fact]
    public void WithoutARouteTheObjectiveEmblemStays()
    {
        var graph = Graph.Load(@"{""nodes"":[],""edges"":[]}");
        var list = ObjectiveList.Load(@"{""steps"":[{""id"":""a"",""kind"":""bell"",""what"":""Toca"",""where"":""Cripta"",
            ""node"":""vault"",""done"":{""field"":""fa"",""equals"":true}}]}");
        var guidance = Navigator.Compute(graph, list, field => false, 0, "Hall", 0, 0, null, new HashSet<string>());
        Assert.Equal("bell", guidance.Emblem);
    }

    [Fact]
    public void EveryRealStepHasTheKindOfItsTask()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "data", "objectives.json")))
            folder = Path.GetDirectoryName(folder);
        var steps = ObjectiveList.Load(File.ReadAllText(Path.Combine(folder, "data", "objectives.json"))).Steps;
        var bosses = new[] { "moss-mother", "bell-beast", "lace", "fourth-chorus", "widow", "last-judge",
            "cogwork-dancers", "grand-mother-silk", "heart-woods", "heart-might", "heart-wild", "lost-lace" };
        foreach (var step in steps)
        {
            var expected = step.Id.StartsWith("shrine-") || step.Id == "songclave" ? "bell"
                : step.Id == "threefold-melody" ? "lever"
                : bosses.Contains(step.Id) ? "boss" : "ability";
            Assert.Equal((step.Id, expected), (step.Id, step.Kind));
        }
    }
}
