using System;
using System.Collections.Generic;
using System.Linq;
using SmallSpaces.Core;

namespace SmallSpaces.Adapters;

/// <summary>
/// The settings each piece runs on now, in the order of <see cref="PieceRows.All"/>. A change replaces the whole
/// list, so a reader always sees one complete set and the table check sees a change by the list itself.
/// </summary>
internal static class CurrentSettings
{
    private static PieceSettings[] _current = PieceRows.All.Select(kind => kind.Defaults).ToArray();

    public static IReadOnlyList<PieceSettings> Current => _current;

    public static PieceSettings Of(PieceKind kind) => _current[IndexOf(kind)];

    public static void Set(PieceKind kind, PieceSettings settings)
    {
        var next = (PieceSettings[])_current.Clone();

        next[IndexOf(kind)] = settings;
        _current = next;
    }

    private static int IndexOf(PieceKind kind)
    {
        for (var i = 0; i < PieceRows.All.Count; i++)
            if (ReferenceEquals(PieceRows.All[i], kind)) return i;

        throw new ArgumentException(kind.Name + " is not one of the mod's pieces", nameof(kind));
    }
}
