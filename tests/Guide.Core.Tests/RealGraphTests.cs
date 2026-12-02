using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Guide.Core;
using Xunit;

public class RealGraphTests
{
    private const string Start = "moss-grotto/moss-grotto-center#rock-bottom";

    private static Graph Load()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "data", "graph.json"))) folder = folder.Parent;
        return Graph.Load(File.ReadAllText(Path.Combine(folder.FullName, "data", "graph.json")));
    }

    [Fact]
    public void FromTheStartBoneBottomIsBehindTheMossMother()
    {
        var graph = Load();
        var target = graph.NodesIn("Bonetown").First().Id;
        var route = Pathfinder.Find(graph, Start, target, new HashSet<string>());
        Assert.NotNull(route);
        Assert.Equal("event:mapper/c1c40522-825e-4744-a8c8-a6ea83f47f32", route.PendingEventId);
    }
}
