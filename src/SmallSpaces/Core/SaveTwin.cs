using System;
using System.Collections.Generic;
using System.Linq;

namespace SmallSpaces.Core;

/// <summary>
/// A piece is saved as a stock piece, so a save still loads after the mod is removed (the game cannot
/// create a furniture whose id it does not know). The furniture's save has a name field the game only uses for the
/// player, so the piece writes a marker there saying which piece it is and which ids it swapped; on load with the
/// mod present those ids turn back. Without the mod the marker is ignored and the player has the stock piece.
/// </summary>
public static class SaveTwin
{
    /// <summary>What every piece's marker starts with.</summary>
    public const string MarkerStart = "SmallSpaces.Piece";

    private const char Placed = 'a';
    private const char Packed = 'b';

    /// <summary>The fields of one furniture save the swap reads and writes.</summary>
    public struct Fields
    {
        public int AgentConfigId;
        public bool IsBagFurniture;
        public int BagFurnitureConfigId;
        public string? Name;
    }

    /// <summary>Swaps a piece's ids for its stock twin's and marks them. False when there was nothing of ours to swap.</summary>
    public static bool ToStock(ref Fields save, IReadOnlyList<PieceKind> kinds)
    {
        if (!string.IsNullOrEmpty(save.Name)) return false;

        foreach (var kind in kinds)
        {
            var swapped = "";

            if (save.AgentConfigId == kind.Ids.Furniture)
            {
                save.AgentConfigId = kind.SavedAs.Ids.Furniture;
                swapped += Placed;
            }

            if (save.IsBagFurniture && save.BagFurnitureConfigId == kind.Ids.Furniture)
            {
                save.BagFurnitureConfigId = kind.SavedAs.Ids.Furniture;
                swapped += Packed;
            }

            if (swapped.Length == 0) continue;

            save.Name = kind.SaveMarker + swapped;

            return true;
        }

        return false;
    }

    /// <summary>Turns marked stock ids back into the piece's and clears the marker. False when the save is not a marked piece.</summary>
    public static bool FromStock(ref Fields save, IReadOnlyList<PieceKind> kinds)
    {
        if (save.Name == null) return false;

        foreach (var kind in kinds)
        {
            if (!save.Name.StartsWith(kind.SaveMarker, StringComparison.Ordinal)) continue;

            var swapped = save.Name.Substring(kind.SaveMarker.Length);

            if (swapped.IndexOf(Placed) >= 0 && save.AgentConfigId == kind.SavedAs.Ids.Furniture) save.AgentConfigId = kind.Ids.Furniture;

            if (swapped.IndexOf(Packed) >= 0 && save.IsBagFurniture && save.BagFurnitureConfigId == kind.SavedAs.Ids.Furniture) save.BagFurnitureConfigId = kind.Ids.Furniture;

            save.Name = null;

            return true;
        }

        return false;
    }

    /// <summary>
    /// The pieces a save may turn back into: all but <paramref name="skipped"/>, the ones whose rows could not be added.
    /// Those stay the stock pieces they were saved as, because the game cannot create a furniture it has no row for.
    /// </summary>
    public static IReadOnlyList<PieceKind> Loadable(IReadOnlyList<PieceKind> kinds, IReadOnlyCollection<PieceKind> skipped) =>
        skipped.Count == 0 ? kinds : kinds.Where(kind => !skipped.Contains(kind)).ToList();
}
