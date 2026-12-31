using System;
using System.Collections.Generic;
using System.IO;
using Guide.Core;
using Xunit;

public class PerformanceTests
{
    private const string Map = @"{""nodes"":[{""id"":""a"",""scene"":""Hall""},{""id"":""b"",""scene"":""Vault""}],
        ""edges"":[{""from"":""a"",""to"":""b"",""exitScene"":""Vault"",""any"":[[""dash""]]}],""events"":[]}";

    private static HashSet<string> Have(params string[] items) => new HashSet<string>(items);

    [Fact]
    public void TheSameQuestionIsAnsweredWithTheSameRoute()
    {
        var graph = Graph.Load(Map);
        var routes = new RouteCache();
        var first = routes.Find(graph, "a", "b", Have("dash"));

        Assert.NotNull(first);
        Assert.Same(first, routes.Find(graph, "a", "b", Have("dash")));
    }

    [Fact]
    public void WhatChangesTheAnswerIsSearchedAgain()
    {
        var graph = Graph.Load(Map);
        var routes = new RouteCache();
        var have = Have("dash");
        Assert.NotNull(routes.Find(graph, "a", "b", have));

        // The caller keeps and changes its set.
        have.Remove("dash");
        Assert.Null(routes.Find(graph, "a", "b", have));
        have.Add("dash");
        Assert.NotNull(routes.Find(graph, "a", "b", have));
        Assert.Empty(routes.Find(graph, "b", "b", have).Path);
        Assert.Null(routes.Find(graph, "b", "a", have));
        Assert.NotNull(routes.Find(graph, "a", "b", have));
        Assert.Null(routes.Find(Graph.Load(@"{""nodes"":[{""id"":""a"",""scene"":""Hall""},
            {""id"":""b"",""scene"":""Vault""}],""edges"":[],""events"":[]}"), "a", "b", have));
    }

    [Fact]
    public void StandingStillDoesNotSearchTheRouteAgain()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "data", "graph.json"))) folder = Path.GetDirectoryName(folder);
        var graph = Graph.Load(File.ReadAllText(Path.Combine(folder, "data", "graph.json")));
        var steps = ObjectiveList.Load(File.ReadAllText(Path.Combine(folder, "data", "objectives.json")));
        var routes = new RouteCache();
        // Moss Mother is down: the way to the Bell Beast has things to do first.
        var start = graph.Node(steps.Steps[0].Node);
        Guidance Compute() => Navigator.Compute(graph, steps, field => field == steps.Steps[0].Done.Field, 0,
            start.Scene, start.X ?? 0, start.Y ?? 0, start.Id, new HashSet<string>(), routes: routes);

        var first = Compute();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var second = Compute();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.NotNull(first.PendingEventId);
        Assert.Equal((first.What, first.Where, first.ExitScene, first.TargetX, first.TargetY),
            (second.What, second.Where, second.ExitScene, second.TargetX, second.TargetY));
        Assert.True(allocated < 100_000, "allocated " + allocated);
    }

    // Every shard left is a target of its own, but all start from where the player stands.
    [Fact]
    public void LookingForEveryCollectibleSearchesTheMapOnceAndNotOncePerItem()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "data", "graph.json"))) folder = Path.GetDirectoryName(folder);
        string Read(string name) => File.ReadAllText(Path.Combine(folder, "data", name));
        var graph = Graph.Load(Read("graph.json"));
        var steps = ObjectiveList.Load(Read("objectives.json"));
        var collect = new Collect(Collectables.Load(Read("collectibles.json")), (scene, name) => false);
        var routes = new RouteCache();
        var start = graph.Node(steps.Steps[0].Node);
        Guidance Compute() => Navigator.Compute(graph, steps, field => field == steps.Steps[0].Done.Field, 0,
            start.Scene, start.X ?? 0, start.Y ?? 0, start.Id, new HashSet<string>(), routes: routes, collect: collect);
        long Allocated()
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            Compute();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        var arriving = Allocated();
        var standing = Allocated();

        Assert.True(arriving < 10_000_000, "arriving allocated " + arriving);
        Assert.True(standing < 300_000, "standing still allocated " + standing);
    }

    [Fact]
    public void NamingAPhraseDoesNotRebuildEveryPattern()
    {
        Func<string, string, string> game = (sheet, key) => "x";
        Names.Localise("Derrota a Bestia Campana", game);
        var before = GC.GetAllocatedBytesForCurrentThread();
        Names.Localise("Derrota a Bestia Campana", game);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(allocated < 20_000, "allocated " + allocated);
    }
}
