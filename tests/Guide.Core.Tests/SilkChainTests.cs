using System;
using Guide.Core;
using Xunit;

public class SilkChainTests
{
    private const int Count = 12;
    private const double Segment = 10;

    private static SilkChain Settled(double windX = 0)
    {
        var chain = new SilkChain(Count, Segment);
        for (var i = 0; i < 240; i++) chain.Step(100, 50, windX, 0, 1.0 / 60);
        return chain;
    }

    private static double Distance((double X, double Y) a, (double X, double Y) b) =>
        Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    [Fact]
    public void TheFirstPointStaysOnTheAnchor() => Assert.Equal((100.0, 50.0), Settled(800).Points[0]);

    [Fact]
    public void SegmentsKeepTheirLength()
    {
        var points = Settled(800).Points;
        for (var i = 1; i < Count; i++) Assert.InRange(Distance(points[i - 1], points[i]), 9.5, 10.5);
    }

    [Fact]
    public void AtRestItHangsBelowTheAnchor()
    {
        var end = Settled().Points[Count - 1];
        Assert.InRange(end.X, 99, 101);
        Assert.InRange(end.Y, 50 + 10 * Segment, 50 + 11.5 * Segment);
    }

    [Fact]
    public void WindPushesTheEndItsWay() => Assert.True(Settled(800).Points[Count - 1].X > 120);

    [Fact]
    public void ALongFrameDoesNotThrowItAway()
    {
        var chain = Settled();
        chain.Step(400, 300, 5000, 0, 2);
        foreach (var point in chain.Points)
            Assert.InRange(Distance(point, (400, 300)), 0, Count * Segment * 1.1);
    }

    [Fact]
    public void AFarJumpOfTheAnchorStartsOver()
    {
        var chain = Settled();
        chain.Step(2000, 50, 0, 0, 1.0 / 60);
        Assert.InRange(chain.Points[Count - 1].X, 1999, 2001);
    }
}
