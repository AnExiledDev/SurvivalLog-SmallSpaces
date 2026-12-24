using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace SmallSpaces.Core;

/// <summary>The ids of one piece's rows for making and placing it: the recipe crafts the package item, whose unpack action and effect place the furniture.</summary>
public sealed record RowIds(int Item, int Furniture, int Recipe, int Action, int Effect);

/// <summary>
/// A furniture piece the game already has: its rows, and the package and recipe of its first colour (Sage Green). The
/// other seven colours follow those two, one id each.
/// </summary>
public sealed record StockPiece(RowIds Ids, int DyedItem, int DyedRecipe, string Prefab)
{
    /// <summary>How the names of its meshes start: P_Sofa_009_S1_M03 holds G_Sofa_009 and on.</summary>
    public string MeshName => "G_" + Prefab.Substring(2, Prefab.LastIndexOf("_S", StringComparison.Ordinal) - 2);
}

/// <summary>
/// What the player sets for one piece. PowerCost counts only for a piece that runs on power, ColdRate only for the
/// fridge, BagWidth and BagHeight only for a piece that stores things, NapStamina and RestMorale only for the armchair.
/// Materials is written as id:count pairs, "20102:1, 20104:1". Returns is what taking the piece down gives back, written
/// the same way: blank gives back ReturnPercent of the materials, "none" nothing.
/// </summary>
public sealed record PieceSettings(
    string Materials,
    int CraftLevel,
    int ShopPrice,
    int ShopStock,
    int PowerCost = 0,
    float ColdRate = 0f,
    int BagWidth = 0,
    int BagHeight = 0,
    float NapStamina = 0f,
    float RestMorale = 0f,
    int ReturnPercent = MaterialList.DefaultReturnPercent,
    string Returns = "");

/// <summary>One piece the mod adds: its own ids, model and text, and the settings it starts with. Everything else is the stock piece's.</summary>
public sealed record PieceKind
{
    public Phrase Title { get; init; }

    public Phrase Description { get; init; }

    /// <summary>The English name, for the log.</summary>
    public string Name => Title.En;

    /// <summary>"MiniFridge": the middle of each text key (SmallSpaces_MiniFridge_Name) and its section of the settings.</summary>
    public string Part { get; init; } = "";

    public RowIds Ids { get; init; } = new(0, 0, 0, 0, 0);

    /// <summary>The stock piece its rows and model are copied from.</summary>
    public StockPiece Copied { get; init; } = PieceRows.Fridge;

    /// <summary>
    /// The stock piece a save writes in its place. The same as <see cref="Copied"/>, except where that one holds less
    /// than ours: without the mod, what doesn't fit would be left on the floor.
    /// </summary>
    public StockPiece SavedAs { get; init; } = PieceRows.Fridge;

    /// <summary>The kind of spot it goes in, from Config_SlotType: 1 is small, 4 is on a wall.</summary>
    public int SlotType { get; init; } = PieceRows.SmallSlot;

    /// <summary>The prefab name the furniture row gives. The game has no such prefab: the mod builds it.</summary>
    public string ResName { get; init; } = "";

    public string ModelFile => Part + ".glb";

    public string IconFile => $"UI_Item_Icon_Small_{Part}.png";

    /// <summary>The same picture as the icon, white where the piece takes a dye and black elsewhere.</summary>
    public string IconMaskFile => IconFile.Replace(".png", "_Dye.png");

    /// <summary>Runs on power.</summary>
    public bool HasPower => Defaults.PowerCost > 0;

    /// <summary>Runs only while someone uses it, so it draws nothing the rest of the time.</summary>
    public bool RunsInUse { get; init; }

    /// <summary>Keeps food cold.</summary>
    public bool IsFridge => Defaults.ColdRate > 0f;

    /// <summary>Holds things. Its storage grid is a row of its own, under the furniture's id.</summary>
    public bool HasBag => Defaults.BagWidth > 0;

    /// <summary>Has the Nap and Rest buttons.</summary>
    public bool IsSeat => Defaults.NapStamina > 0f;

    /// <summary>The largest storage grid it can be set to: what the stock piece it is saved as holds.</summary>
    public (int Width, int Height) LargestBag { get; init; }

    /// <summary>What the save's name field starts with while this piece is saved as its stock piece.</summary>
    public string SaveMarker => $"{SaveTwin.MarkerStart}.{Part}:";

    public PieceSettings Defaults { get; init; } = new("", 0, 0, 0);

    /// <summary>Where the web UI finds the icon, written the way the game writes its own (from a page two folders below WebUI).</summary>
    public string WebIcon => "../../" + PieceRows.WebIconFolder + "/" + IconFile;

    public string Key(string part) => $"SmallSpaces_{Part}_{part}";

    /// <summary>Its section of the settings: MiniFridge, Armchair and so on.</summary>
    public string Section => Part;

    /// <summary>The names and descriptions its rows point at, under their text keys.</summary>
    public IReadOnlyList<Text> Lines
    {
        get
        {
            var package = Texts.Package.With(Title);
            var lines = new List<Text>
            {
                new(Key("Package"), package),
                new(Key("Name"), Title),
                new(Key("Des"), Description),
                new(Key("Unpack"), Texts.Unpack.With(package)),
                new(Key("Unpacking"), Texts.Unpacking.With(package)),
            };

            if (IsSeat)
            {
                lines.Add(new Text(Key("Rest"), Texts.Armchair.Rest));
                lines.Add(new Text(Key("Resting"), Texts.Armchair.Resting));
            }

            return lines;
        }
    }
}
