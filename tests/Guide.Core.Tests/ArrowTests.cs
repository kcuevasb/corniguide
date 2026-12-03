using Guide.Core;
using Xunit;

// Which drawing points the way, and how far it is turned.
public class ArrowTests
{
    [Theory]
    [InlineData(null, 0)]
    [InlineData("3", 0)]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(9, 4)]
    public void TheNeedleLevelIsReadFromTheSaveAndKeptInRange(object saved, int level) =>
        Assert.Equal(level, Arrow.Level(saved));

    [Fact]
    public void TheNeedleDrawingFollowsItsLevel() => Assert.Equal("needle_2", Arrow.Art(ArrowStyle.Weapon, 2));

    [Fact]
    public void TheCursorHasOneDrawing() => Assert.Equal("cursor", Arrow.Art(ArrowStyle.Cursor, 2));

    [Fact]
    public void TheNeedleIsDrawnPointingRightSoItTurnsByTheHeading() =>
        Assert.Equal(90, Arrow.Turn(ArrowStyle.Weapon, 90));

    // The cursor is drawn with its tip up and to the left, 231 degrees clockwise from the right.
    [Fact]
    public void TheCursorIsTurnedUntilItsTipPointsTheWay() => Assert.Equal(-231, Arrow.Turn(ArrowStyle.Cursor, 0));

    // In the menu there is nowhere to point, so each one is shown as it is drawn.
    [Theory]
    [InlineData(ArrowStyle.Weapon)]
    [InlineData(ArrowStyle.Cursor)]
    public void TheSampleInTheMenuIsNotTurned(ArrowStyle style) =>
        Assert.Equal(0, Arrow.Turn(style, Arrow.SampleHeading(style)));
}
