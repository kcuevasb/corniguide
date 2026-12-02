using Guide.Core;
using Xunit;

public class PanelLayoutTests
{
    [Fact]
    public void PartsFollowEachOtherWithAGapBetweenTheEdges()
    {
        var stack = PanelLayout.Stack(25, 7, 40, 18, 30, 22);

        Assert.Equal(new double[] { 25, 72, 97, 134 }, stack.Tops);
        // The last part must end where the bottom edge begins.
        Assert.Equal(134 + 22 + 25, stack.Height);
    }

    [Fact]
    public void AnEmptyPartTakesNoGap()
    {
        var stack = PanelLayout.Stack(10, 5, 0, 20, 0, 30);

        Assert.Equal(new double[] { 10, 10, 30, 35 }, stack.Tops);
        Assert.Equal(75, stack.Height);
    }
}
