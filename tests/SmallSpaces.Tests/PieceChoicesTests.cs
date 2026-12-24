using SmallSpaces.Core;
using Xunit;

namespace SmallSpaces.Tests;

/// <summary>
/// The pieces' materials and returns are settled once for the table rows and the Mod Manager's questions alike, so
/// what the Mods screen says about a list is what the game then does with it.
/// </summary>
public class PieceChoicesTests
{
    private static bool AnyItem(int id) => true;

    private static int? NoStockRecipe(IReadOnlyList<int> materials) => null;

    /// <summary>The settings in the order of PieceRows.All, each from its defaults, with one piece's changed.</summary>
    private static List<PieceSettings> Settings(PieceKind? changed = null, Func<PieceSettings, PieceSettings>? change = null) =>
        PieceRows.All.Select(kind => kind == changed ? change!(kind.Defaults) : kind.Defaults).ToList();

    [Fact]
    public void WithTheDefaultsEveryListCanBeUsedAndABlankReturnsGivesBackHalf()
    {
        var choices = PieceChoices.Of(Settings(), AnyItem, NoStockRecipe);

        Assert.All(new[] { "MiniFridge", "Armchair", "SlimWasher", "CornerShelf", "WallCabinet" }, section =>
        {
            Assert.Equal("", PieceChoices.Problem(choices, section, "Materials", false));
            Assert.Equal("", PieceChoices.Problem(choices, section, "Returns", false));
            Assert.NotEqual("", PieceChoices.Blank(choices, section, "Returns"));
        });
        Assert.Equal("20360:1,20372:1,20210:1", PieceChoices.Blank(choices, "MiniFridge", "Returns"));
        Assert.Equal(MaterialList.Standard("20360:1, 20372:1, 20210:1"), choices[0].Back);
        Assert.Equal("Follows Return percent: 50% of the materials.", PieceChoices.BlankNote(choices, "MiniFridge", "Returns", false));
        Assert.Equal("按「Return percent」返还材料的 50%。", PieceChoices.BlankNote(choices, "MiniFridge", "Returns", true));
    }

    // The fridge comes before the washer, so the washer's default is kept for it.
    [Fact]
    public void APieceCannotTakeALaterOnesDefaultAndTheScreenSaysWhich()
    {
        var clash = PieceChoices.Of(Settings(PieceRows.MiniFridge, s => s with { Materials = PieceRows.SlimWasher.Defaults.Materials }), AnyItem, NoStockRecipe);

        Assert.StartsWith("These are the Slim Washing Machine's default materials", PieceChoices.Problem(clash, "MiniFridge", "Materials", false));
        Assert.StartsWith("这是窄身洗衣机的默认材料", PieceChoices.Problem(clash, "MiniFridge", "Materials", true));
        Assert.Equal(MaterialList.Standard(PieceRows.MiniFridge.Defaults.Materials), clash[0].Materials);
    }

    [Fact]
    public void APieceThatTakesTheSameMaterialsAsAnEarlierOneIsToldWhich()
    {
        var choices = PieceChoices.Of(Settings(PieceRows.WallCabinet, s => s with { Materials = PieceRows.CornerShelf.Defaults.Materials }), AnyItem, NoStockRecipe);

        Assert.Equal("", PieceChoices.Problem(choices, "CornerShelf", "Materials", false));
        Assert.StartsWith("The Corner Shelf already takes exactly these materials.", PieceChoices.Problem(choices, "WallCabinet", "Materials", false));
    }

    // What a blank Returns gives back follows the materials really in use: the default when the player's list fails.
    [Fact]
    public void ABlankReturnsFollowsTheMaterialsInUse()
    {
        var own = PieceChoices.Of(Settings(PieceRows.Armchair, s => s with { Materials = "20312:4" }), AnyItem, NoStockRecipe);
        var failed = PieceChoices.Of(Settings(PieceRows.MiniFridge, s => s with { Materials = "99999:2" }), id => id != 99999, NoStockRecipe);

        Assert.Equal("20312:2", PieceChoices.Blank(own, "Armchair", "Returns"));
        Assert.Equal("20360:1,20372:1,20210:1", PieceChoices.Blank(failed, "MiniFridge", "Returns"));
        Assert.StartsWith("The game has no item 99999,", PieceChoices.Problem(failed, "MiniFridge", "Materials", false));
    }

    [Fact]
    public void AReturnsListSetByHandIsWhatComesBack()
    {
        var listed = PieceChoices.Of(Settings(PieceRows.Armchair, s => s with { Returns = "20312:2" }), AnyItem, NoStockRecipe);
        var none = PieceChoices.Of(Settings(PieceRows.Armchair, s => s with { Returns = "none" }), AnyItem, NoStockRecipe);

        Assert.Equal(new[] { 20312, 20312 }, listed[1].Back);
        Assert.Empty(none[1].Back);
    }

    [Fact]
    public void OtherSettingsGetNoAnswer()
    {
        var choices = PieceChoices.Of(Settings(PieceRows.MiniFridge, s => s with { Materials = "" }), AnyItem, NoStockRecipe);

        Assert.NotEqual("", PieceChoices.Problem(choices, "MiniFridge", "Materials", false));
        Assert.Equal("", PieceChoices.Problem(choices, "MiniFridge", "PowerCost", false));
        Assert.Equal("", PieceChoices.Problem(choices, "Dismantle", "ReturnPercent", false));
        Assert.Equal("", PieceChoices.Blank(choices, "MiniFridge", "Materials"));
    }
}
