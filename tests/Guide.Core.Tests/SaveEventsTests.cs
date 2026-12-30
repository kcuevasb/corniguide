using System;
using System.IO;
using System.Linq;
using Guide.Core;
using Xunit;

public class SaveEventsTests
{
    private const string Table = @"{""event:wall"":[[""Bone_01"",""Wall""]],
        ""event:two"":[[""Bone_01"",""Wall""],[""Bone_02"",""Lever""]]}";

    [Fact]
    public void AnEventIsDoneOnlyWhenEveryObjectOfItIs()
    {
        var events = SaveEvents.Load(Table);

        var done = events.Done((scene, id) => scene == "Bone_01" && id == "Wall");

        Assert.Equal("event:wall", Assert.Single(done));
    }

    [Fact]
    public void NothingRememberedMeansNothingDone() =>
        Assert.Empty(SaveEvents.Load(Table).Done((scene, id) => false));

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"event:x\":[]}")]
    [InlineData("{\"event:x\":[[\"Bone_01\"]]}")]
    [InlineData("null")]
    public void ABrokenTableIsRefused(string json) =>
        Assert.Throws<FormatException>(() => SaveEvents.Load(json));

    [Fact]
    public void TheShippedTableOnlyNamesEventsOfTheShippedMap()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "data", "graph.json"))) folder = folder.Parent;
        var data = Path.Combine(folder.FullName, "data");
        var known = Graph.Load(File.ReadAllText(Path.Combine(data, "graph.json"))).Events.Select(e => e.Id).ToHashSet();

        var done = SaveEvents.Load(File.ReadAllText(Path.Combine(data, "save_events.json"))).Done((scene, id) => true);

        Assert.True(done.Count > 200, "events covered: " + done.Count);
        Assert.Subset(known, done.ToHashSet());
    }

    private enum Place { Bone, Greymoor, CoralJudge }

    [Fact]
    public void AnEventCanBeReadFromTheSavesOwnFlags()
    {
        var events = SaveEvents.Load("{\"boss\":[[\"@flag\",\"beaten\"]],\"moved\":[[\"@flag\",\"place>=1\"]]}");

        Assert.Empty(events.Done((scene, id) => true, name => name == "place" ? (object)Place.Bone : false));
        Assert.Equal(new[] { "boss" }, events.Done((scene, id) => false, name => name == "beaten" ? (object)true : null));
        Assert.Equal(new[] { "moved" }, events.Done((scene, id) => false, name => name == "place" ? (object)Place.CoralJudge : null));
    }
}
