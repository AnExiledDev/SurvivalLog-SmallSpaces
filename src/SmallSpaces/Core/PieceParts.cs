using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace SmallSpaces.Core;

/// <summary>A door of a piece: its part in the model file, and how far it turns when open, in degrees about its hinge (Unity's way round).</summary>
public sealed record Door(string Part, float OpenAngle);

/// <summary>The parts of the pieces' models that move or light up, by their names in the model files.</summary>
public static class PieceParts
{
    // The model files' materials.
    public const string Painted = "Painted", Glass = "Glass", Lamp = "Lamp", Led = "Led";

    // The armchair's.
    public const string Cushion = "Cushion", BackCushion = "BackCushion";

    // The washer's.
    public const string Drum = "Drum", Dial = "Dial";
    public static readonly IReadOnlyList<string> Leds = Enumerable.Range(0, WasherMotion.LedCount).Select(i => "Led" + i).ToArray();
    public static readonly IReadOnlyList<string> Clothes = Enumerable.Range(0, WasherMotion.ClothCount).Select(i => "Cloth" + i).ToArray();

    /// <summary>How far the armchair's back cushion leans back, in degrees. It is squeezed along that lean.</summary>
    public const float BackLean = 11.459f;

    private static readonly IReadOnlyDictionary<string, Door[]> DoorsOf = new Dictionary<string, Door[]>
    {
        [PieceRows.MiniFridge.Part] = new[] { new Door("Door", -111.7f) },
        [PieceRows.CornerShelf.Part] = new[] { new Door("Door", 42.1f) },
        [PieceRows.WallCabinet.Part] = new[] { new Door("DoorL", 106f), new Door("DoorR", -106f) },
    };

    /// <summary>The doors that open while the player looks inside the piece, or none.</summary>
    public static IReadOnlyList<Door> Doors(PieceKind kind) => DoorsOf.TryGetValue(kind.Part, out var doors) ? doors : Array.Empty<Door>();

    /// <summary>The parts one piece's model file keeps apart from its body.</summary>
    public static IReadOnlyList<string> MoversOf(PieceKind kind)
    {
        if (kind == PieceRows.Armchair) return new[] { Cushion, BackCushion };

        if (kind == PieceRows.SlimWasher) return Leds.Concat(Clothes).Append(Drum).Append(Dial).ToArray();

        return Doors(kind).Select(door => door.Part).ToArray();
    }

    /// <summary>The same, with an axis each for the reader.</summary>
    public static IReadOnlyDictionary<string, Vector3> Movers(PieceKind kind) => MoversOf(kind).ToDictionary(name => name, _ => Vector3.UnitY);
}
