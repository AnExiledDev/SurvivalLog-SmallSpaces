using SmallSpaces.Core;
using Xunit;

namespace SmallSpaces.Tests;

// A game without the mod drops what it does not know, so Uninstall prep must turn every piece's ids into its stock piece's
// and leave everything else alone (the game's furniture most of all).
public class UninstallTests
{
    [Theory]
    [InlineData("MiniFridge", 215, 14034)]
    [InlineData("Armchair", 20002, 14045)]
    [InlineData("SlimWasher", 21006, 14057)]
    [InlineData("CornerShelf", 10001, 14005)]
    [InlineData("WallCabinet", 10001, 14005)]
    public void EachPieceBecomesItsStockPiece(string part, int furniture, int package)
    {
        var kind = PieceRows.All.Single(piece => piece.Part == part);

        Assert.Equal(furniture, Uninstall.StockFurniture(kind.Ids.Furniture, PieceRows.All));
        Assert.Equal(package, Uninstall.StockItem(kind.Ids.Item, PieceRows.All));
    }

    [Theory]
    [InlineData(215)]
    [InlineData(10001)]
    [InlineData(14034)]
    [InlineData(0)]
    public void AnythingElseIsLeftAlone(int id)
    {
        Assert.Null(Uninstall.StockItem(id, PieceRows.All));
        Assert.Null(Uninstall.StockFurniture(id, PieceRows.All));
    }

    [Fact]
    public void BoughtPiecesAreRecordedAsStockPieces()
    {
        var records = new Dictionary<int, int>
        {
            [20002] = 4,
            [PieceRows.Armchair.Ids.Furniture] = 2,
            [215] = 1,
            [PieceRows.MiniFridge.Ids.Furniture] = 0,
            [PieceRows.WallCabinet.Ids.Furniture] = 1,
        };

        var moves = Uninstall.LedgerMoves(records, PieceRows.All);

        Assert.Equal(new[] { (PieceRows.Armchair.Ids.Furniture, 20002, 2), (PieceRows.WallCabinet.Ids.Furniture, 10001, 1) }, moves);
    }

    [Fact]
    public void EveryRecipeIsListedOnceWithItsEightColours()
    {
        var recipes = Uninstall.RecipesOf(PieceRows.All).ToList();

        Assert.Equal(PieceRows.All.Count * 9, recipes.Distinct().Count());
    }
}
