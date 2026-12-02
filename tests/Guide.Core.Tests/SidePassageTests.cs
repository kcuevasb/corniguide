using System.Collections.Generic;
using Guide.Core;
using Xunit;

// Measures of the Ruined Chapel: the arena is left of the bench passage, both tall.
public class SidePassageTests
{
    private const string Json = @"{""nodes"":[
        {""id"":""passage"",""scene"":""Chapel"",""x"":100.75,""y"":21.3,""w"":50.5,""h"":27.4},
        {""id"":""arena"",""scene"":""Chapel"",""x"":58.85,""y"":17.5,""w"":33.3,""h"":35}],
      ""edges"":[{""from"":""passage"",""to"":""arena"",""exitScene"":null,""any"":[[]]}]}";

    private static (double, double) Aim(double x, double y)
    {
        var list = ObjectiveList.Load(
            @"{""steps"":[{""id"":""a"",""what"":""Boss"",""where"":""Chapel"",""node"":""arena"",""done"":{""field"":""fa"",""equals"":true}}]}");
        var guidance = Navigator.Compute(Guide.Core.Graph.Load(Json), list, field => false, 0, "Chapel", x, y, null, new HashSet<string>());
        return (guidance.TargetX.Value, guidance.TargetY.Value);
    }

    [Fact]
    public void ASidePassageIsAimedAtThePlayersHeight() => Assert.Equal((75.5, 9.0), Aim(90, 9));

    [Fact]
    public void AtTheSidePassageItKeepsPointingSideways() => Assert.Equal((58.85, 9.0), Aim(76, 9));

    [Fact]
    public void InsideTheGoalAreaItPointsSideways() => Assert.Equal((58.85, 9.0), Aim(70, 9));
}
