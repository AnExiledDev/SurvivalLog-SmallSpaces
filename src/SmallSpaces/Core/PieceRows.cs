using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExiledToolkit.Kit;

namespace SmallSpaces.Core;

public enum Table
{
    Item,
    Furniture,
    Func,
    Recipe,
    Action,
    Effect,
    Bag,
}

/// <summary>One field to set on a row, by the name the table gives it: an int, a float, a string, a bool or an int[] list.</summary>
public sealed record RowField(string Name, object Value);

/// <summary>A row to add: a copy of the stock row <paramref name="CopyFrom"/> under <paramref name="Id"/>, with these fields changed.</summary>
public sealed record RowPlan(Table Table, int Id, int CopyFrom, IReadOnlyList<RowField> Fields);

/// <summary>A text key the rows point at, and the line written under it in each language.</summary>
public sealed record Text(string Key, FilledPhrase Line)
{
    public Text(string key, Phrase phrase)
        : this(key, phrase.With())
    {
    }

    public string En => Line.En;

    public string Zh => Line.Zh;
}

public sealed record PiecePlan(IReadOnlyList<RowPlan> Rows, IReadOnlyList<Text> Lines);

/// <summary>What the game's tables hold at one id, as far as writing our rows is concerned.</summary>
public enum Slot
{
    Empty,
    Ours,
    Stock,
}

/// <summary>
/// The five pieces and the table rows that make each one. The recipe, package, unpack action and furniture are copies of
/// a stock piece's, so ours install the same way. A piece that stores things has a storage grid of its own, and the
/// armchair has its own Nap and Rest buttons.
/// </summary>
public static class PieceRows
{
    public const string WebIconFolder = "Res/Mods/SmallSpaces";

    /// <summary>The kinds of spot the pieces go in (Config_SlotType).</summary>
    public const int SmallSlot = 1;
    public const int WallSlot = 4;

    // The stock pieces ours are copied from or saved as.
    public static readonly StockPiece Fridge = new(new RowIds(Item: 14034, Furniture: 215, Recipe: 332, Action: 100014034, Effect: 100014034), DyedItem: 14716, DyedRecipe: 1616, "P_Refrigerator_002_S1_M03");
    public static readonly StockPiece Sofa = new(new RowIds(Item: 14045, Furniture: 20002, Recipe: 341, Action: 100014045, Effect: 100014045), DyedItem: 14174, DyedRecipe: 1073, "P_Sofa_009_S1_M03");
    public static readonly StockPiece WashingMachine = new(new RowIds(Item: 14057, Furniture: 21006, Recipe: 353, Action: 100014057, Effect: 100014057), DyedItem: 14238, DyedRecipe: 1137, "P_WashingMachine_002_S1_M01");
    public static readonly StockPiece Nightstand = new(new RowIds(Item: 14042, Furniture: 10003, Recipe: 338, Action: 100014042, Effect: 100014042), DyedItem: 14134, DyedRecipe: 1033, "P_Nightstand_001_S1_M03");
    public static readonly StockPiece StorageRack = new(new RowIds(Item: 14005, Furniture: 10001, Recipe: 304, Action: 100014005, Effect: 100014005), DyedItem: 14118, DyedRecipe: 1017, "P_Shelf_013_S1_M01");

    /// <summary>The storage grids of the stock fridge and nightstand, which ours are copied from.</summary>
    public const int FridgeBag = 1004;
    public const int NightstandBag = 110003;

    /// <summary>The stock sofa's Nap and the Rest the game's seats have: the button, the action it starts and the action's effect.</summary>
    public static readonly (int Func, int Action, int Effect) StockNap = (314, 7, 11);
    public static readonly (int Func, int Action, int Effect) StockRest = (302, 252, 52);

    // The armchair's own Nap and Rest, one id each in all three tables. They are under 10000: the game runs only actions
    // below that on game time.
    public const int NapId = 6960;
    public const int RestId = 6961;

    /// <summary>The pose that sits a person on the piece's SitPoint (Config_Show), and the child it lines them up with.</summary>
    public const int SittingShow = 26;
    public const string SittingSpot = "Pos";

    /// <summary>The states an action puts its furniture's model in when it starts and when it ends.</summary>
    public const string InUseState = "StateC_Run";
    public const string IdleState = "StateA_Stop";

    /// <summary>
    /// The Production levels a recipe can ask for. A new game starts at 1, and the game never hides a level 1 recipe, so
    /// the lowest is 2.
    /// </summary>
    public const int LowestCraftLevel = 2;
    public const int TopCraftLevel = 5;

    /// <summary>The pre-disaster shops (Config_ShopFurniture) that sell home furniture.</summary>
    public static readonly IReadOnlyList<int> Shops = new[] { 1, 14, 15, 16 };

    // The ids are far above the ones the game uses (1.2.24510: furniture 90291, recipe 1760) and clear of 960000 to 969999,
    // which the game's Workshop mods use.
    public static readonly PieceKind MiniFridge = new()
    {
        Title = Texts.MiniFridge.Name,
        Description = Texts.MiniFridge.Description,
        Part = "MiniFridge",
        Ids = IdsOf(1),
        Copied = Fridge,
        SavedAs = Fridge,
        ResName = "Mod_Small_MiniFridge",
        LargestBag = (8, 7),
        Defaults = new PieceSettings("20360:2, 20372:1, 20210:2, 20102:1", CraftLevel: 3, ShopPrice: 30, ShopStock: 2, PowerCost: 1, ColdRate: 0.2f, BagWidth: 6, BagHeight: 5),
    };

    public static readonly PieceKind Armchair = new()
    {
        Title = Texts.Armchair.Name,
        Description = Texts.Armchair.Description,
        Part = "Armchair",
        Ids = IdsOf(2),
        Copied = Sofa,
        SavedAs = Sofa,
        ResName = "Mod_Small_Armchair",
        Defaults = new PieceSettings("20106:2, 20005:3, 20003:2, 20101:2", CraftLevel: 2, ShopPrice: 15, ShopStock: 2, NapStamina: 6f, RestMorale: 3f),
    };

    public static readonly PieceKind SlimWasher = new()
    {
        Title = Texts.SlimWasher.Name,
        Description = Texts.SlimWasher.Description,
        Part = "SlimWasher",
        Ids = IdsOf(3),
        Copied = WashingMachine,
        SavedAs = WashingMachine,
        ResName = "Mod_Small_SlimWasher",
        RunsInUse = true,
        Defaults = new PieceSettings("20360:2, 20210:2, 20103:1, 20372:1", CraftLevel: 3, ShopPrice: 40, ShopStock: 2, PowerCost: 2),
    };

    public static readonly PieceKind CornerShelf = new()
    {
        Title = Texts.CornerShelf.Name,
        Description = Texts.CornerShelf.Description,
        Part = "CornerShelf",
        Ids = IdsOf(4),
        Copied = Nightstand,
        SavedAs = StorageRack,
        ResName = "Mod_Small_CornerShelf",
        LargestBag = (8, 10),
        Defaults = new PieceSettings("20106:3, 20376:2, 20362:1", CraftLevel: 2, ShopPrice: 25, ShopStock: 2, BagWidth: 6, BagHeight: 10),
    };

    public static readonly PieceKind WallCabinet = new()
    {
        Title = Texts.WallCabinet.Name,
        Description = Texts.WallCabinet.Description,
        Part = "WallCabinet",
        Ids = IdsOf(5),
        Copied = Nightstand,
        SavedAs = StorageRack,
        SlotType = WallSlot,
        ResName = "Mod_Small_WallCabinet",
        LargestBag = (8, 10),
        Defaults = new PieceSettings("20106:2, 20376:1, 20362:1", CraftLevel: 2, ShopPrice: 20, ShopStock: 2, BagWidth: 6, BagHeight: 4),
    };

    public static readonly IReadOnlyList<PieceKind> All = new[] { MiniFridge, Armchair, SlimWasher, CornerShelf, WallCabinet };

    /// <summary>The piece with this furniture id, or null for any other furniture.</summary>
    public static PieceKind? OfFurniture(int furniture)
    {
        for (var i = 0; i < All.Count; i++)
            if (All[i].Ids.Furniture == furniture) return All[i];

        return null;
    }

    private static RowIds IdsOf(int number) => new(Item: 985000 + number, Furniture: 985000 + number, Recipe: 98500 + number, Action: 100985000 + number, Effect: 100985000 + number);

    /// <summary>The key the game files a recipe under: its materials, sorted.</summary>
    public static string MaterialKey(IEnumerable<int> materials) => string.Join(",", materials.OrderBy(id => id));

    /// <param name="materials">The recipe's materials, each id once per piece.</param>
    /// <param name="settings">The numbers to write.</param>
    /// <param name="givenBack">What taking it down gives back; when left out, the settings' Return percent share of the materials.</param>
    public static PiecePlan Plan(PieceKind kind, IReadOnlyList<int> materials, PieceSettings settings, IReadOnlyList<int>? givenBack = null)
    {
        var ids = kind.Ids;
        var package = kind.Key("Package");
        var name = kind.Key("Name");
        var unpack = kind.Key("Unpack");
        var unpacking = kind.Key("Unpacking");

        var lines = kind.Lines;

        string Zh(string key) => lines.First(line => line.Key == key).Zh;

        var rows = new List<RowPlan>
        {
            new RowPlan(Table.Recipe, ids.Recipe, kind.Copied.Ids.Recipe, new[]
            {
                new RowField("ID", ids.Recipe),
                new RowField("ShopName", package),
                new RowField("ShopName_Local", Zh(package)),
                new RowField("ProductID", new[] { ids.Item }),
                new RowField("MaterialList", materials.ToArray()),
                new RowField("perfect_item_id", materials.ToArray()),
                // The Production level that shows it at the workbench and lets it be crafted.
                new RowField("show_level", settings.CraftLevel),
                new RowField("craft_level", settings.CraftLevel),
            }),
            new RowPlan(Table.Item, ids.Item, kind.Copied.Ids.Item, new[]
            {
                new RowField("ID", ids.Item),
                new RowField("ItemName", package),
                new RowField("ItemName_Local", Zh(package)),
                new RowField("TargetFurnitureID", ids.Furniture),
                new RowField("UseAction", ids.Action),
                new RowField("WebIcon", kind.WebIcon),
            }),
            new RowPlan(Table.Action, ids.Action, kind.Copied.Ids.Action, new[]
            {
                new RowField("ID", ids.Action),
                new RowField("Name", unpack),
                new RowField("Name_Local", Zh(unpack)),
                new RowField("NameDoing", unpacking),
                new RowField("NameDoing_Local", Zh(unpacking)),
                new RowField("EffectConfigID", ids.Effect),
                new RowField("WebIcon", kind.WebIcon),
            }),
            new RowPlan(Table.Effect, ids.Effect, kind.Copied.Ids.Effect, new[]
            {
                new RowField("ID", ids.Effect),
            }),
            new RowPlan(Table.Furniture, ids.Furniture, kind.Copied.Ids.Furniture, FurnitureFields(kind, settings, givenBack ?? MaterialList.GivenBack(materials, settings.ReturnPercent), Zh)),
        };

        if (kind.HasBag)
        {
            rows.Add(new RowPlan(Table.Bag, ids.Furniture, kind.IsFridge ? FridgeBag : NightstandBag, new[]
            {
                new RowField("ID", ids.Furniture),
                new RowField("Name", name),
                new RowField("Name_Local", Zh(name)),
                new RowField("Size", new[] { settings.BagWidth, settings.BagHeight }),
            }));
        }

        if (kind.IsSeat) rows.AddRange(SeatRows(kind, settings, Zh));

        return new PiecePlan(rows, lines);
    }

    private static IReadOnlyList<RowField> FurnitureFields(PieceKind kind, PieceSettings settings, IReadOnlyList<int> givenBack, Func<string, string> zh)
    {
        var fields = new List<RowField>
        {
            new("ID", kind.Ids.Furniture),
            new("Name", kind.Key("Name")),
            new("Name_Local", zh(kind.Key("Name"))),
            new("Des", kind.Key("Des")),
            new("Des_Local", zh(kind.Key("Des"))),
            new("ResName", kind.ResName),
            new("ICON", kind.WebIcon),
            new("SlotType", kind.SlotType),
            new("FurniturePrice", settings.ShopPrice),
            new("InCodex", true),
            // What taking it down gives back. The copied row would give the stock piece's parts.
            new("RemoveGet", givenBack.ToArray()),
        };

        if (kind.HasPower) fields.Add(new RowField("PowerCost", settings.PowerCost));

        if (kind.HasBag) fields.Add(new RowField("BagId", kind.Ids.Furniture));

        if (kind.IsFridge)
        {
            fields.Add(new RowField("ColdRate", settings.ColdRate));
            // The stock fridge's row starts a story of its own.
            fields.Add(new RowField("Story", 0));
        }

        if (kind.IsSeat)
        {
            fields.Add(new RowField("FurnitureFunc", new[] { NapId, RestId }));
            fields.Add(new RowField("ActionPos", SittingSpot));
        }

        return fields;
    }

    /// <summary>The armchair's two buttons, each with the action it starts and the action's effect. Both sit the person down in the chair.</summary>
    private static IEnumerable<RowPlan> SeatRows(PieceKind kind, PieceSettings settings, Func<string, string> zh)
    {
        RowField[] Action(int id, params RowField[] more) => new[]
        {
            new RowField("ID", id),
            new RowField("EffectConfigID", id),
            new RowField("ShowConfigID", SittingShow),
            new RowField("StartSetState", InUseState),
            new RowField("EndSetState", IdleState),
        }.Concat(more).ToArray();

        yield return new RowPlan(Table.Func, NapId, StockNap.Func, new[] { new RowField("ID", NapId), new RowField("ActionIds", new[] { NapId }) });
        yield return new RowPlan(Table.Action, NapId, StockNap.Action, Action(NapId));
        yield return new RowPlan(Table.Effect, NapId, StockNap.Effect, new[] { new RowField("ID", NapId), new RowField("FloatValue0", settings.NapStamina) });

        var morale = settings.RestMorale.ToString("0.##", CultureInfo.InvariantCulture);

        yield return new RowPlan(Table.Func, RestId, StockRest.Func, new[]
        {
            new RowField("ID", RestId),
            new RowField("ActionIds", new[] { RestId }),
            // What the button says it gives, before it is pressed.
            new RowField("PreviewAttrDelta", $"Morale:+{morale}"),
        });
        yield return new RowPlan(Table.Action, RestId, StockRest.Action, Action(RestId,
            new RowField("Name", kind.Key("Rest")),
            new RowField("Name_Local", zh(kind.Key("Rest"))),
            new RowField("NameDoing", kind.Key("Resting")),
            new RowField("NameDoing_Local", zh(kind.Key("Resting"))),
            new RowField("FmodPath", "event:/Model/Human/fangsong")));
        yield return new RowPlan(Table.Effect, RestId, StockRest.Effect, new[] { new RowField("ID", RestId), new RowField("ItemMoraleEnd", settings.RestMorale) });
    }

    /// <summary>
    /// Why the plan cannot be written, or nothing if it can. Writing is all or nothing: a piece missing its recipe or
    /// its storage is worse than no piece, and a stock row at one of our ids must never be replaced.
    /// </summary>
    /// <param name="recipeUsing">The id of another recipe made of these materials in any order, or null.</param>
    public static List<string> Problems(PiecePlan plan, Func<Table, int, Slot> slotAt, Func<IReadOnlyList<int>, int?> recipeUsing)
    {
        var problems = new List<string>();

        foreach (var row in plan.Rows)
        {
            if (slotAt(row.Table, row.CopyFrom) == Slot.Empty) problems.Add($"{row.Table} {row.CopyFrom}, the row to copy, is missing");

            if (slotAt(row.Table, row.Id) == Slot.Stock) problems.Add($"{row.Table} {row.Id} is already used by the game");

            if (row.Fields.FirstOrDefault(field => field.Name == "MaterialList")?.Value is int[] materials && recipeUsing(materials) is int other)
                problems.Add($"Recipe {other} already uses the same materials, so only one of the two could be crafted");
        }

        return problems;
    }
}
