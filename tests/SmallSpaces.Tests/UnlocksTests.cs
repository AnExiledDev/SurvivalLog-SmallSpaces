using SmallSpaces.Core;
using Xunit;

namespace SmallSpaces.Tests;

public class UnlocksTests
{
    private static readonly int[] Ours = { 985001, 985002 };

    [Fact]
    public void AShopGainsEachPieceWithItsStockAndKeepsItsOwnGoods()
    {
        var shop = Unlocks.Shop(new[] { 20001, 20000 }, new[] { 3, 1 }, Ours, new[] { (985002, 2), (985001, 2) });

        Assert.Equal(new[] { 20001, 20000, 985002, 985001 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3, 1, 2, 2 }, shop.Value.Counts);
    }

    [Fact]
    public void AShopListsOnlyThePiecesWithStock()
    {
        Assert.Equal(new[] { (985003, 1), (985001, 2) }, Unlocks.Stocked(new[] { (985003, 1), (985002, 0), (985001, 2) }));
    }

    [Fact]
    public void AShopAlreadyStockedAsSetIsLeftAlone()
    {
        Assert.Null(Unlocks.Shop(new[] { 20001, 985002 }, new[] { 3, 2 }, Ours, new[] { (985002, 2) }));
    }

    [Fact]
    public void ANewStockSettingReplacesThePiecesCount()
    {
        var shop = Unlocks.Shop(new[] { 985002, 20001 }, new[] { 2, 3 }, Ours, new[] { (985002, 5) });

        Assert.Equal(new[] { 20001, 985002 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3, 5 }, shop.Value.Counts);
    }

    [Fact]
    public void AStockOfNoneTakesThePieceOffTheShelves()
    {
        var shop = Unlocks.Shop(new[] { 20001, 985002 }, new[] { 3, 2 }, Ours, new[] { (985002, 0) });

        Assert.Equal(new[] { 20001 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3 }, shop.Value.Counts);
    }

    // A live shop moves by the change in the setting, so pieces already bought stay bought.
    [Theory]
    [InlineData(2, 2, 3, 3)]   // nothing bought: the shop fills to the new setting
    [InlineData(1, 2, 3, 2)]   // one bought: one more than before
    [InlineData(2, 2, 0, 0)]   // off the shelves
    [InlineData(0, 2, 1, 0)]   // sold out and lowered: never below none
    [InlineData(5, 2, 3, 3)]   // more than the setting somehow: never above a full shop
    public void ALiveShopsCountMovesByTheChangeInTheSetting(int current, int before, int after, int expected)
    {
        Assert.Equal(expected, Unlocks.NewStock(current, before, after));
    }
}
