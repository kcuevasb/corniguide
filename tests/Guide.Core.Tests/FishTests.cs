using System;
using System.Collections.Generic;
using System.Linq;
using Guide.Core;
using Xunit;

public class FishTests
{
    private const string Json = @"{""fish"":[
      {""id"":""Reelbug A"",""sheet"":""Bay"",""key"":""A"",""zone"":""Deep"",""lure"":""standard""},
      {""id"":""Reelbug B"",""sheet"":""Bay"",""key"":""B"",""zone"":""Marsh"",""lure"":""lava""},
      {""id"":""Reelbug C"",""sheet"":""Bay"",""key"":""C"",""zone"":""Deep"",""lure"":""standard""}]}";

    [Fact]
    public void ItCountsWhatTheSaveHas()
    {
        var count = FishList.Load(Json).Count(id => id == "Reelbug B");

        Assert.Equal(1, count.Caught);
        Assert.Equal(3, count.Total);
        Assert.Equal(new[] { "Reelbug A", "Reelbug C" }, count.Missing.Select(fish => fish.Id));
    }

    [Fact]
    public void OnlyFishWhoseLureYouHaveAreCounted()
    {
        var list = FishList.Load(Json);

        var count = list.Count(id => false, lure => lure == "standard");

        Assert.Equal(2, count.Total);
        Assert.Equal(new[] { "Reelbug A", "Reelbug C" }, count.Missing.Select(fish => fish.Id));
    }

    [Fact]
    public void AGainedLureAddsItsFishToTheCount()
    {
        var list = FishList.Load(Json);

        Assert.Equal(3, list.Count(id => false, lure => lure != "lifeblood").Total);
        Assert.Equal(2, list.Count(id => false, lure => lure == "standard").Total);
    }

    [Fact]
    public void ACaughtFishCountsEvenIfItsLureLooksUnowned()
    {
        var count = FishList.Load(Json).Count(id => id == "Reelbug B", lure => lure == "standard");

        Assert.Equal(1, count.Caught);
        Assert.Equal(3, count.Total);
        Assert.Equal(2, count.Missing.Count);
    }

    [Fact]
    public void ItCountsNothingWhenNothingIsCaught()
    {
        var count = FishList.Load(Json).Count(id => false);

        Assert.Equal(0, count.Caught);
        Assert.Equal(3, count.Missing.Count);
    }

    [Fact]
    public void AllCaughtLeavesNothingMissing()
    {
        Assert.Empty(FishList.Load(Json).Count(id => true).Missing);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData(@"{""fish"":null}")]
    [InlineData(@"{""fish"":[{""id"":""x""}]}")]
    public void ABrokenListIsRefused(string json) => Assert.Throws<FormatException>(() => FishList.Load(json));

    [Fact]
    public void TheRealListHasSixtyFish()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "fish.json");

        Assert.Equal(60, FishList.Load(System.IO.File.ReadAllText(path)).Count(id => false).Total);
    }

    [Fact]
    public void TheMissingAreGroupedByZoneWithTheBiggestFirst()
    {
        var count = FishList.Load(Json).Count(id => false);

        Assert.Equal("Missing: Deep (2), Marsh (1)", Texts.English.FishMissingByZone(count, 5, fish => fish.Zone));
        Assert.Equal("Faltan: Deep (2) y 1 más", Texts.Spanish.FishMissingByZone(count, 1, fish => fish.Zone));
    }

    [Fact]
    public void TheZoneNamesAreShownAsTheCallerTranslatesThem()
    {
        var count = FishList.Load(Json).Count(id => false);

        var text = Texts.Spanish.FishMissingByZone(count, 5, fish => fish.Zone == "Marsh" ? "Ciénaga" : fish.Zone);

        Assert.Equal("Faltan: Deep (2), Ciénaga (1)", text);
    }

    [Fact]
    public void TheGamesOwnRegionWinsOverTheZoneAndIsLabelledByItsHint()
    {
        var json = @"{""fish"":[
          {""id"":""Reelbug A"",""sheet"":""Bay"",""key"":""A"",""zone"":""Z1"",""region"":""R"",""hintSheet"":""Bay"",""hintKey"":""HINT_R""},
          {""id"":""Reelbug B"",""sheet"":""Bay"",""key"":""B"",""zone"":""Z2"",""region"":""R"",""hintSheet"":""Bay"",""hintKey"":""HINT_R""},
          {""id"":""Reelbug C"",""sheet"":""Bay"",""key"":""C"",""zone"":""Z2"",""region"":""S"",""hintSheet"":""Bay"",""hintKey"":""HINT_S""}]}";
        var count = FishList.Load(json).Count(id => false);

        var text = Texts.English.FishMissingByZone(count, 5, fish => "hint " + fish.HintKey);

        Assert.Equal("Missing: hint HINT_R (2), hint HINT_S (1)", text);
    }

    [Fact]
    public void ACaughtFishLeavesItsZoneOutOfTheList()
    {
        var count = FishList.Load(Json).Count(id => id == "Reelbug B");

        Assert.Equal("Missing: Deep (2)", Texts.English.FishMissingByZone(count, 5, fish => fish.Zone));
    }

    [Theory]
    [InlineData("En aguas.<br>Su coraza.", "En aguas. Su coraza.")]
    [InlineData("  Dos   espacios ", "Dos espacios")]
    [InlineData("Sin marcas.", "Sin marcas.")]
    [InlineData("", "")]
    public void AHintLosesTheGamesLineBreakTags(string raw, string clean) =>
        Assert.Equal(clean, FishList.CleanHint(raw));

    [Fact]
    public void TheSummaryNamesTheFirstFewMissingAndCountsTheRest()
    {
        var count = FishList.Load(Json).Count(id => false);

        var text = Texts.Spanish.FishMissing(count, fish => fish.Id.Replace("Reelbug ", ""), 2);

        Assert.Equal("Faltan: A, B y 1 más", text);
        Assert.Equal("Faltan: A, B, C", Texts.Spanish.FishMissing(count, fish => fish.Id.Replace("Reelbug ", ""), 5));
        Assert.Equal("Missing: A, B and 1 more", Texts.English.FishMissing(count, fish => fish.Id.Replace("Reelbug ", ""), 2));
    }
}
