using System.Collections.Generic;

namespace SmallSpaces.Core;

/// <summary>
/// What Uninstall prep turns the pieces' own ids into, so a save made with it on loads cleanly without the mod. A
/// game without the mod drops an item it does not know when it loads, so a package becomes the package of the stock
/// piece it is saved as (all of them take the same room in a bag). A shop stops selling the pieces, and the pre-disaster purchase record counts each one bought as its stock piece.
/// Placed and packed pieces need nothing here: every save already writes them as stock pieces.
/// </summary>
public static class Uninstall
{
    /// <summary>
    /// The stock package a piece's package becomes, or null for any other item. A coloured one keeps
    /// its colour.
    /// </summary>
    public static int? StockItem(int itemId, IReadOnlyList<PieceKind> kinds)
    {
        for (var i = 0; i < kinds.Count; i++)
            if (kinds[i].Ids.Item == itemId) return kinds[i].SavedAs.Ids.Item;

        return Dyes.OfPackage(itemId, kinds) is var (kind, dye) ? Dyes.StockIds(kind.SavedAs, dye).Item : null;
    }

    /// <summary>The stock piece a piece's furniture id becomes, or null for any other furniture.</summary>
    public static int? StockFurniture(int furnitureId, IReadOnlyList<PieceKind> kinds)
    {
        for (var i = 0; i < kinds.Count; i++)
            if (kinds[i].Ids.Furniture == furnitureId) return kinds[i].SavedAs.Ids.Furniture;

        return null;
    }

    /// <summary>
    /// The moves that turn the pieces in a purchase record into stock pieces: take <c>Count</c> off
    /// <c>From</c> and add it to <c>To</c>. Records of anything else stay as they are.
    /// </summary>
    public static List<(int From, int To, int Count)> LedgerMoves(IEnumerable<KeyValuePair<int, int>> records, IReadOnlyList<PieceKind> kinds)
    {
        var moves = new List<(int From, int To, int Count)>();

        foreach (var record in records)
            if (record.Value > 0 && StockFurniture(record.Key, kinds) is int stock) moves.Add((record.Key, stock, record.Value));

        return moves;
    }

    /// <summary>Every recipe the mod adds: each piece's own and its eight coloured ones.</summary>
    public static IEnumerable<int> RecipesOf(IReadOnlyList<PieceKind> kinds)
    {
        foreach (var kind in kinds)
        {
            yield return kind.Ids.Recipe;

            foreach (var dye in Dyes.All) yield return Dyes.Ids(kind.Ids, dye).Recipe;
        }
    }
}
