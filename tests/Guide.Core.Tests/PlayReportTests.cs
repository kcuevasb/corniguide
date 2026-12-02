using System;
using System.IO;
using Guide.Core;
using Xunit;

public class PlayReportTests
{
    private static string[] Lines(StringWriter writer) =>
        writer.ToString().Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void EveryEntryIsOneLine()
    {
        var writer = new StringWriter();

        new PlayReport(writer, 10).Add("first\r\nsecond\nthird");

        Assert.Equal("first second third", Assert.Single(Lines(writer)));
    }

    [Fact]
    public void TheSameLineTwiceInARowIsWrittenOnce()
    {
        var writer = new StringWriter();
        var report = new PlayReport(writer, 10);

        report.Add("a");
        report.Add("a");
        report.Add("b");
        report.Add("a");

        Assert.Equal(new[] { "a", "b", "a" }, Lines(writer));
    }

    [Fact]
    public void AFullReportSaysSoOnceAndStops()
    {
        var writer = new StringWriter();
        var report = new PlayReport(writer, 2);

        foreach (var line in new[] { "a", "b", "c", "d" }) report.Add(line);

        Assert.Equal(new[] { "a", "b", "(report full)" }, Lines(writer));
    }
}
