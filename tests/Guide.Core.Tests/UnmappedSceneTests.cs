using Guide.Core;
using Xunit;

public class UnmappedSceneTests
{
    private static readonly Graph Map = Graph.Load(
        @"{""nodes"":[{""id"":""a"",""scene"":""Bone_05""},{""id"":""b"",""scene"":""Memory_Mapped""}],""edges"":[]}");

    [Theory]
    [InlineData("Bone_05", true)]
    [InlineData("Memory_Silk_Heart_BellBeast", false)]
    [InlineData("Memory_Mapped", true)]
    // A real room missing from the map still shows the objective, so the gap gets noticed.
    [InlineData("Bone_99", true)]
    public void OnlyMemoriesTheMapDoesNotKnowAreLeftAlone(string scene, bool guided) =>
        Assert.Equal(guided, Navigator.Guides(Map, scene));
}
