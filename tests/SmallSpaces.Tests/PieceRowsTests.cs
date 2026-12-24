using SmallSpaces.Core;
using Xunit;

namespace SmallSpaces.Tests;

public class PieceRowsTests
{
    public static IEnumerable<object[]> Parts => PieceRows.All.Select(kind => new object[] { kind.Part });

    private static PieceKind Kind(string part) => PieceRows.All.Single(kind => kind.Part == part);

    private static PiecePlan Plan(PieceKind kind, PieceSettings? settings = null) => PieceRows.Plan(kind, MaterialList.Standard(kind.Defaults.Materials), settings ?? kind.Defaults);

    private static RowPlan Row(PiecePlan plan, Table table, int id) => plan.Rows.Single(row => row.Table == table && row.Id == id);

    private static object Field(RowPlan row, string name) => row.Fields.Single(field => field.Name == name).Value;

    private static RowPlan Furniture(PieceKind kind, PieceSettings? settings = null) => Row(Plan(kind, settings), Table.Furniture, kind.Ids.Furniture);

    // The mod takes its paint from the stock mesh with this name. Sofa and Shelf start with an S, which is easy to
    // mistake for the _S1 the name should stop at.
    [Theory]
    [InlineData("P_Refrigerator_002_S1_M03", "G_Refrigerator_002")]
    [InlineData("P_Sofa_009_S1_M03", "G_Sofa_009")]
    [InlineData("P_WashingMachine_002_S1_M01", "G_WashingMachine_002")]
    [InlineData("P_Nightstand_001_S1_M03", "G_Nightstand_001")]
    [InlineData("P_Shelf_013_S1_M01", "G_Shelf_013")]
    public void AStockPieceKnowsItsMeshName(string prefab, string mesh) => Assert.Equal(mesh, (PieceRows.Sofa with { Prefab = prefab }).MeshName);

    // The game follows recipe -> package -> unpack action -> effect, and package -> furniture. One wrong link makes a
    // recipe that crafts a stock fridge.
    [Theory]
    [MemberData(nameof(Parts))]
    public void EveryLinkPointsAtThePiecesOwnRows(string part)
    {
        var kind = Kind(part);
        var plan = Plan(kind);
        var item = Row(plan, Table.Item, kind.Ids.Item);
        var action = Row(plan, Table.Action, kind.Ids.Action);

        Assert.Equal(new[] { item.Id }, (int[])Field(Row(plan, Table.Recipe, kind.Ids.Recipe), "ProductID"));
        Assert.Equal(Row(plan, Table.Furniture, kind.Ids.Furniture).Id, Field(item, "TargetFurnitureID"));
        Assert.Equal(action.Id, Field(item, "UseAction"));
        Assert.Equal(Row(plan, Table.Effect, kind.Ids.Effect).Id, Field(action, "EffectConfigID"));
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void EachRowSetsItsOwnIdAndIsNotTheOneItCopies(string part)
    {
        Assert.All(Plan(Kind(part)).Rows, row =>
        {
            Assert.Equal(row.Id, Field(row, "ID"));
            Assert.NotEqual(row.CopyFrom, row.Id);
        });
    }

    // From the Data Dump: the stock Fridge, Sofa, Washing Machine and Nightstand.
    [Theory]
    [InlineData("MiniFridge", 14034, 215, 332)]
    [InlineData("Armchair", 14045, 20002, 341)]
    [InlineData("SlimWasher", 14057, 21006, 353)]
    [InlineData("CornerShelf", 14042, 10003, 338)]
    [InlineData("WallCabinet", 14042, 10003, 338)]
    public void EachPieceIsCopiedFromItsStockPiece(string part, int item, int furniture, int recipe)
    {
        var kind = Kind(part);
        var plan = Plan(kind);

        Assert.Equal(item, Row(plan, Table.Item, kind.Ids.Item).CopyFrom);
        Assert.Equal(furniture, Row(plan, Table.Furniture, kind.Ids.Furniture).CopyFrom);
        Assert.Equal(recipe, Row(plan, Table.Recipe, kind.Ids.Recipe).CopyFrom);
    }

    // Workshop mods built with the game's mod kit get ids from 960000 to 969999.
    [Fact]
    public void NoPieceTakesAnIdWorkshopModsUse()
    {
        Assert.All(PieceRows.All, kind =>
        {
            Assert.NotInRange(kind.Ids.Item, 960000, 969999);
            Assert.NotInRange(kind.Ids.Furniture, 960000, 969999);
        });
    }

    [Fact]
    public void NoTwoPiecesShareAnIdInAnyTable()
    {
        var rows = PieceRows.All.SelectMany(kind => Plan(kind).Rows.Concat(Dyes.All.SelectMany(dye => Dyes.Rows(kind, dye, new[] { 20102 })))).Select(row => (row.Table, row.Id)).ToList();

        Assert.Equal(rows.Count, rows.Distinct().Count());
    }

    [Fact]
    public void OnlyTheCabinetGoesOnAWall()
    {
        Assert.All(PieceRows.All, kind => Assert.Equal(kind == PieceRows.WallCabinet ? 4 : 1, Field(Furniture(kind), "SlotType")));
    }

    [Theory]
    [InlineData("MiniFridge")]
    [InlineData("CornerShelf")]
    [InlineData("WallCabinet")]
    public void AStorageSizeSetByThePlayerIsTheSizeOfThePiecesOwnBag(string part)
    {
        var kind = Kind(part);
        var bag = Row(Plan(kind, kind.Defaults with { BagWidth = 7, BagHeight = 3 }), Table.Bag, kind.Ids.Furniture);

        Assert.Equal(new[] { 7, 3 }, (int[])Field(bag, "Size"));
        Assert.Equal(bag.Id, Field(Furniture(kind), "BagId"));
    }

    [Fact]
    public void TheChairAndTheWasherHaveNoStorageRow()
    {
        Assert.All(new[] { PieceRows.Armchair, PieceRows.SlimWasher }, kind => Assert.DoesNotContain(Plan(kind).Rows, row => row.Table == Table.Bag));
    }

    // Without the mod the piece is its stock twin, and what doesn't fit in that one ends up on the floor.
    [Fact]
    public void NoPieceHoldsMoreThanTheStockPieceItIsSavedAs()
    {
        Assert.Equal((8, 7), PieceRows.MiniFridge.LargestBag);
        Assert.Equal((8, 10), PieceRows.CornerShelf.LargestBag);
        Assert.Equal((8, 10), PieceRows.WallCabinet.LargestBag);
        Assert.All(PieceRows.All.Where(kind => kind.HasBag), kind =>
        {
            Assert.True(kind.Defaults.BagWidth <= kind.LargestBag.Width);
            Assert.True(kind.Defaults.BagHeight <= kind.LargestBag.Height);
        });
    }

    [Fact]
    public void ThePowerAndCoolingSetGoIntoTheRows()
    {
        var fridge = Furniture(PieceRows.MiniFridge, PieceRows.MiniFridge.Defaults with { PowerCost = 5, ColdRate = 0.4f });
        var washer = Furniture(PieceRows.SlimWasher, PieceRows.SlimWasher.Defaults with { PowerCost = 7 });

        Assert.Equal((5, 0.4f), ((int)Field(fridge, "PowerCost"), (float)Field(fridge, "ColdRate")));
        Assert.Equal(0, Field(fridge, "Story"));
        Assert.Equal(7, Field(washer, "PowerCost"));
        Assert.DoesNotContain(washer.Fields, field => field.Name == "ColdRate");
    }

    // The game runs only actions below 10000 on game time; a nap above it would not pass the hours.
    [Fact]
    public void TheChairsNapAndRestRunOnGameTimeWithTheirOwnNumbers()
    {
        var kind = PieceRows.Armchair;
        var plan = Plan(kind, kind.Defaults with { NapStamina = 9f, RestMorale = 4.5f });

        Assert.True(PieceRows.NapId < 10000 && PieceRows.RestId < 10000);
        Assert.Equal(new[] { PieceRows.NapId, PieceRows.RestId }, (int[])Field(Row(plan, Table.Furniture, kind.Ids.Furniture), "FurnitureFunc"));
        Assert.All(new[] { PieceRows.NapId, PieceRows.RestId }, id =>
        {
            Assert.Equal(new[] { id }, (int[])Field(Row(plan, Table.Func, id), "ActionIds"));
            Assert.Equal(id, Field(Row(plan, Table.Action, id), "EffectConfigID"));
            Assert.Equal("StateC_Run", Field(Row(plan, Table.Action, id), "StartSetState"));
            Assert.Equal("StateA_Stop", Field(Row(plan, Table.Action, id), "EndSetState"));
        });
        Assert.Equal(9f, Field(Row(plan, Table.Effect, PieceRows.NapId), "FloatValue0"));
        Assert.Equal(4.5f, Field(Row(plan, Table.Effect, PieceRows.RestId), "ItemMoraleEnd"));
        Assert.Equal("Morale:+4.5", Field(Row(plan, Table.Func, PieceRows.RestId), "PreviewAttrDelta"));
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void TheLevelPriceAndMaterialsGoIntoTheRows(string part)
    {
        var kind = Kind(part);
        var plan = PieceRows.Plan(kind, new[] { 20104, 20104, 20210, 20210 }, kind.Defaults with { CraftLevel = 4, ShopPrice = 75 });
        var recipe = Row(plan, Table.Recipe, kind.Ids.Recipe);
        var furniture = Row(plan, Table.Furniture, kind.Ids.Furniture);

        Assert.Equal((4, 4), ((int)Field(recipe, "show_level"), (int)Field(recipe, "craft_level")));
        Assert.Equal(new[] { 20104, 20104, 20210, 20210 }, (int[])Field(recipe, "MaterialList"));
        Assert.Equal(75, Field(furniture, "FurniturePrice"));
        Assert.Equal(new[] { 20104, 20210 }, (int[])Field(furniture, "RemoveGet"));
    }

    [Fact]
    public void EveryPieceIsInTheShopsAndAtAWorkbenchLevelThePlayerCanReach()
    {
        Assert.All(PieceRows.All, kind =>
        {
            Assert.True(kind.Defaults.ShopStock > 0);
            Assert.InRange(kind.Defaults.CraftLevel, PieceRows.LowestCraftLevel, PieceRows.TopCraftLevel);
        });
    }

    // Two recipes with one key are filed as one, and only one of them shows at the workbench.
    [Fact]
    public void NoTwoDefaultRecipesShareAKey()
    {
        Assert.Equal(PieceRows.All.Count, PieceRows.All.Select(kind => PieceRows.MaterialKey(MaterialList.Standard(kind.Defaults.Materials))).Distinct().Count());
        Assert.Equal(PieceRows.MaterialKey(new[] { 3, 1, 2, 1 }), PieceRows.MaterialKey(new[] { 1, 1, 2, 3 }));
        Assert.NotEqual(PieceRows.MaterialKey(new[] { 1, 2 }), PieceRows.MaterialKey(new[] { 1, 2, 2 }));
    }

    // The game shows the key itself when its line is missing, and the _Local fields hold the Chinese text directly.
    [Theory]
    [MemberData(nameof(Parts))]
    public void EveryTextKeyHasALineAndEachLocalFieldMatchesIt(string part)
    {
        var plan = Plan(Kind(part));
        var texts = plan.Lines.ToDictionary(text => text.Key);

        foreach (var row in plan.Rows)
        foreach (var field in row.Fields.Where(field => field.Name.EndsWith("_Local")))
        {
            var key = (string)Field(row, field.Name[..^"_Local".Length]);

            Assert.True(texts.ContainsKey(key), $"{row.Table}.{field.Name}: no text for {key}");
            Assert.Equal(texts[key].Zh, field.Value);
        }
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void TheIconPathIsTheModsFolder(string part)
    {
        var kind = Kind(part);

        Assert.Equal($"../../Res/Mods/SmallSpaces/UI_Item_Icon_Small_{part}.png", Field(Furniture(kind), "ICON"));
        Assert.Equal(kind.WebIcon, Field(Row(Plan(kind), Table.Item, kind.Ids.Item), "WebIcon"));
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void RowsCanBeAddedTwiceButNeverOverAGameRow(string part)
    {
        var kind = Kind(part);
        var plan = Plan(kind);
        bool IsStock(Table table, int id) => plan.Rows.Any(row => row.Table == table && row.CopyFrom == id);

        Assert.Empty(PieceRows.Problems(plan, (table, id) => IsStock(table, id) ? Slot.Stock : Slot.Empty, _ => null));
        Assert.Empty(PieceRows.Problems(plan, (table, id) => IsStock(table, id) ? Slot.Stock : Slot.Ours, _ => null));

        Assert.Equal(new[] { $"Furniture {kind.Ids.Furniture} is already used by the game" },
            PieceRows.Problems(plan, (table, id) => IsStock(table, id) || (table == Table.Furniture && id == kind.Ids.Furniture) ? Slot.Stock : Slot.Empty, _ => null));
        Assert.Equal(new[] { $"Furniture {kind.Copied.Ids.Furniture}, the row to copy, is missing" },
            PieceRows.Problems(plan, (table, id) => IsStock(table, id) && !(table == Table.Furniture && id == kind.Copied.Ids.Furniture) ? Slot.Stock : Slot.Empty, _ => null));
        Assert.Equal(new[] { "Recipe 555 already uses the same materials, so only one of the two could be crafted" },
            PieceRows.Problems(plan, (table, id) => IsStock(table, id) ? Slot.Stock : Slot.Empty, _ => 555));
    }
}
