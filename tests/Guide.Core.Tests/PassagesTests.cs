using System;
using System.IO;
using Guide.Core;
using Xunit;

// Rooms the map knows as one piece, where a straight line to the exit goes through a wall.
public class PassagesTests
{
    private const string Json = @"[
        {""scene"":""Room"",""exits"":[""Out""],""x"":[0,30],""y"":[56,75],""aim"":[7,52]},
        {""scene"":""Room"",""exits"":[""Out""],""x"":[0,30],""y"":[24,56],""aim"":[20,18]}]";

    private static (double X, double Y)? Aim(string scene, string exit, double x, double y) =>
        Passages.Load(Json).Aim(scene, exit, x, y);

    [Fact]
    public void FromAboveItAimsAtTheWayDown() => Assert.Equal((7.0, 52.0), Aim("Room", "Out", 19, 65));

    [Fact]
    public void HalfWayDownItAimsAtTheNextTurn() => Assert.Equal((20.0, 18.0), Aim("Room", "Out", 7, 50));

    [Theory]
    [InlineData("Room", "Out", 20, 18)]  // low enough to see the exit
    [InlineData("Room", "Out", 60, 65)]  // somewhere nobody has described
    [InlineData("Room", "Other", 19, 65)]
    [InlineData("Elsewhere", "Out", 19, 65)]
    [InlineData("Room", null, 19, 65)]
    public void ElsewhereItLeavesTheAimAlone(string scene, string exit, double x, double y) =>
        Assert.Null(Aim(scene, exit, x, y));

    [Theory]
    [InlineData("nonsense")]
    [InlineData("null")]
    [InlineData(@"[{""scene"":""Room"",""exits"":[""Out""],""x"":[0,30],""y"":[56,75]}]")]
    [InlineData(@"[{""scene"":""Room"",""exits"":[""Out""],""x"":[0],""y"":[56,75],""aim"":[7,52]}]")]
    public void ABrokenFileIsRefused(string json) => Assert.Throws<FormatException>(() => Passages.Load(json));

    // The owner's report: from the Deep Docks bench the way down is on the left.
    [Theory]
    [InlineData("Bone_East_01")]
    [InlineData("Dock_08")]
    public void FromTheDeepDocksBenchTheGuideAimsLeftAndDown(string exit)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "data", "passages.json"))) folder = folder.Parent;
        var passages = Passages.Load(File.ReadAllText(Path.Combine(folder.FullName, "data", "passages.json")));

        var aim = passages.Aim("Dock_01", exit, 19, 65);

        Assert.True(aim.HasValue && aim.Value.X < 19 && aim.Value.Y < 65);
    }
}
