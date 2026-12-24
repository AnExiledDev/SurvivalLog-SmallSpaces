using SmallSpaces.Core;
using Xunit;

namespace SmallSpaces.Tests;

public class SaveTwinTests
{
    private static readonly IReadOnlyList<PieceKind> Kinds = PieceRows.All;

    private static PieceKind Kind(string part) => PieceRows.All.Single(kind => kind.Part == part);

    private static SaveTwin.Fields Placed(PieceKind kind) => new() { AgentConfigId = kind.Ids.Furniture };

    // Without the mod the game must find an id it knows, or the save does not load.
    [Theory]
    [InlineData("MiniFridge", 215)]
    [InlineData("Armchair", 20002)]
    [InlineData("SlimWasher", 21006)]
    [InlineData("CornerShelf", 10001)]
    [InlineData("WallCabinet", 10001)]
    public void APlacedPieceIsSavedAsItsStockPieceAndComesBackAsItself(string part, int stock)
    {
        var kind = Kind(part);
        var save = Placed(kind);

        Assert.True(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(stock, save.AgentConfigId);
        Assert.StartsWith(SaveTwin.MarkerStart, save.Name);

        Assert.True(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    [Theory]
    [InlineData("MiniFridge", 215)]
    [InlineData("Armchair", 20002)]
    [InlineData("SlimWasher", 21006)]
    [InlineData("CornerShelf", 10001)]
    [InlineData("WallCabinet", 10001)]
    public void APackedPieceSwapsItsPackedIdToo(string part, int stock)
    {
        var kind = Kind(part);
        var save = new SaveTwin.Fields { AgentConfigId = 7, IsBagFurniture = true, BagFurnitureConfigId = kind.Ids.Furniture };

        SaveTwin.ToStock(ref save, Kinds);

        Assert.Equal((7, stock), (save.AgentConfigId, save.BagFurnitureConfigId));

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((7, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    // The shelf and the cabinet are both saved as the Medium Storage Rack, so the marker alone says which one comes back.
    [Fact]
    public void NoMarkerIsReadAsAnotherPieces()
    {
        foreach (var kinds in new[] { Kinds, Kinds.Reverse().ToList() })
        foreach (var kind in Kinds)
        {
            var save = new SaveTwin.Fields { AgentConfigId = kind.SavedAs.Ids.Furniture, Name = kind.SaveMarker + "a" };

            Assert.True(SaveTwin.FromStock(ref save, kinds));
            Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
        }
    }

    // A real rack has no marker, so loading must never turn it into one of ours.
    [Fact]
    public void ARealRackStaysARack()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 10001 };

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.False(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(10001, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // Only the ids the marker names turn back: a marked packed id never changes the placed one.
    [Fact]
    public void OnlyTheIdsTheMarkerNamesAreTurnedBack()
    {
        var kind = PieceRows.WallCabinet;
        var save = new SaveTwin.Fields { AgentConfigId = 10001, IsBagFurniture = true, BagFurnitureConfigId = 10001, Name = kind.SaveMarker + "b" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((10001, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));

        save = new SaveTwin.Fields { AgentConfigId = 10001, IsBagFurniture = true, BagFurnitureConfigId = 10001, Name = kind.SaveMarker + "a" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((kind.Ids.Furniture, 10001), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    [Fact]
    public void ASaveThatAlreadyHasANameIsLeftAlone()
    {
        var save = Placed(PieceRows.WallCabinet);

        save.Name = "Kitchen";

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal((PieceRows.WallCabinet.Ids.Furniture, "Kitchen"), (save.AgentConfigId, save.Name));
    }

    [Fact]
    public void OtherFurnitureIsNotTouched()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 60009, Name = "Kitchen" };

        Assert.False(SaveTwin.FromStock(ref save, Kinds));

        save.Name = null;

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(60009, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // A piece whose rows could not be added has no furniture row, and a save holding its id would not load.
    [Fact]
    public void APieceTheGameHasNoRowsForLoadsAsItsStockPiece()
    {
        var skipped = Kind("WallCabinet");
        var save = Placed(skipped);

        SaveTwin.ToStock(ref save, Kinds);

        Assert.False(SaveTwin.FromStock(ref save, SaveTwin.Loadable(Kinds, new[] { skipped })));
        Assert.Equal(10001, save.AgentConfigId);
    }

    [Fact]
    public void OneSkippedPieceLeavesTheOthersLoading()
    {
        var kind = Kind("CornerShelf");
        var save = Placed(kind);

        SaveTwin.ToStock(ref save, Kinds);

        Assert.True(SaveTwin.FromStock(ref save, SaveTwin.Loadable(Kinds, new[] { Kind("WallCabinet") })));
        Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
    }
}
