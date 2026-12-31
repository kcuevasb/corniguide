using Guide.Core;
using Xunit;

public class NamesTests
{
    private static string Game(string sheet, string key)
    {
        switch (sheet + ":" + key)
        {
            case "Journal:NAME_MOSSBONE_MOTHER": return "苔藓之母";
            case "Titles:CHAPEL_REAPER_MAIN": return "Parca";
            case "Journal:NAME_LACE": return "蕾丝";
            case "Journal:NAME_LOST_LACE": return "遗失蕾丝";
            case "Journal:NAME_CLOCKWORK_DANCER": return "机枢舞者";
            case "Journal:NAME_SILK_BOSS": return "灵丝之母";
            case "Map Zones:PATH_OF_BONE": return "髓骨洞窟";
            case "Map Zones:KELP_FOREST": return "溺水深渊";
            case "Fast Travel:BAY_LOCATION_MANSION": return "断盐庄园";
            case "Fast Travel:BAY_LOCATION_BLUEISLAND": return "伽摩加";
            case "Map Zones:COG_CORE": return "Cogwork <br>Core";
            case "Map Zones:RED_CORAL_GORGE": return "!!Map Zones/RED_CORAL_GORGE!!";
            default: return null;
        }
    }

    [Theory]
    [InlineData("击败 Moss Mother", "击败苔藓之母")]
    [InlineData("The Marrow 钟殿", "髓骨洞窟钟殿")]
    [InlineData("Consigue el Blasón de la Reaper", "Consigue el Blasón de la Parca")]
    [InlineData("Defeat Lace", "Defeat 蕾丝")]
    [InlineData("击败 Lost Lace", "击败遗失蕾丝")]
    [InlineData("击败 Cogwork Dancers", "击败机枢舞者")]
    [InlineData("击败 Grand Mother Silk", "击败灵丝之母")]
    [InlineData("Drowned Depths", "溺水深渊")]
    [InlineData("Saltbreak Manor", "断盐庄园")]
    [InlineData("Storm Cursed Gamorga", "伽摩加")]
    [InlineData("A Place for it", "A Place for it")]
    [InlineData("First: fight in Cogwork Core", "First: fight in Cogwork Core")]
    [InlineData("Sands Of Karak", "Sands Of Karak")]
    [InlineData("Far Fields", "Far Fields")]
    public void ProperNamesTakeTheGamesOwnWords(string text, string expected) =>
        Assert.Equal(expected, Names.Localise(text, Game));

    [Theory]
    [InlineData("en", "EN", true)]
    [InlineData("es", "ES_MX", true)]
    [InlineData("zh", "ZH", true)]
    [InlineData("en", "JA", false)]
    [InlineData("es", "EN", false)]
    [InlineData("en", null, false)]
    public void TheGamesNamesAreOnlyUsedInItsOwnLanguage(string guide, string game, bool used)
    {
        var texts = guide == "es" ? Texts.Spanish : guide == "zh" ? Texts.Chinese : Texts.English;
        Assert.Equal(used ? "Defeat 蕾丝" : "Defeat Lace", Names.Localise("Defeat Lace", texts, game, Game));
    }

    [Fact]
    public void AMissingTextStaysAsItWas() => Assert.Equal("", Names.Localise("", Game));
}
