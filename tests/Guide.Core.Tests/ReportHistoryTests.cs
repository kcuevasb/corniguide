using System;
using System.IO;
using System.Linq;
using Guide.Core;
using Xunit;

// Each start of the game writes a fresh report; the ones before it are kept, up to a limit.
public sealed class ReportHistoryTests : IDisposable
{
    private readonly string folder = Directory.CreateDirectory(
        Path.Combine(Path.GetTempPath(), "guide-reports-" + Guid.NewGuid().ToString("N"))).FullName;

    private string Current => Path.Combine(folder, "play-report.log");
    private string Kept => Path.Combine(folder, "reports");

    public void Dispose() => Directory.Delete(folder, true);

    private void Session(string text, DateTime ended)
    {
        File.WriteAllText(Current, text);
        File.SetLastWriteTime(Current, ended);
    }

    [Fact]
    public void ThePreviousReportIsKeptUnderTheTimeItEnded()
    {
        Session("first", new DateTime(2026, 12, 30, 15, 17, 8));

        ReportHistory.Keep(Current, 10);

        Assert.False(File.Exists(Current));
        Assert.Equal("first", File.ReadAllText(Path.Combine(Kept, "play-report-2026-12-30-151708.log")));
    }

    [Fact]
    public void OnlyTheNewestAreKeptAndOtherFilesAreLeftAlone()
    {
        Directory.CreateDirectory(Kept);
        File.WriteAllText(Path.Combine(Kept, "notes.log"), "mine");
        for (var day = 1; day <= 5; day++)
        {
            Session("day " + day, new DateTime(2026, 12, day, 10, 0, 0));
            ReportHistory.Keep(Current, 3);
        }

        Assert.Equal(new[] { "day 3", "day 4", "day 5" }, Directory.GetFiles(Kept, "play-report-*.log")
            .OrderBy(path => path, StringComparer.Ordinal).Select(File.ReadAllText));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(Kept, "notes.log")));
    }

    [Fact]
    public void TwoReportsThatEndedInTheSameSecondAreBothKept()
    {
        var ended = new DateTime(2026, 12, 30, 10, 0, 0);
        Session("one", ended);
        ReportHistory.Keep(Current, 10);
        Session("two", ended);
        ReportHistory.Keep(Current, 10);

        Assert.Equal(new[] { "one", "two" }, Directory.GetFiles(Kept).Select(File.ReadAllText).OrderBy(text => text));
    }

    [Fact]
    public void WithNoReportYetThereIsNothingToDo()
    {
        ReportHistory.Keep(Current, 10);

        Assert.False(Directory.Exists(Kept));
    }
}
