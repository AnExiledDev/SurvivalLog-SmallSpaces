using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace SmallSpaces.Core;

/// <summary>
/// What one piece is made of and gives back, from its settings: the materials used and why the player's could not
/// be, what taking it down gives back and why the player's list could not be used, and the Return percent share of
/// the materials, which a blank Returns gives back.
/// </summary>
public sealed record PieceChoice(PieceKind Kind, int[] Materials, MaterialProblem? MaterialsProblem, int[] Back, MaterialProblem? ReturnsProblem, int[] Share, int Percent);

/// <summary>
/// Settles every piece's materials and returns at once, in the order of <see cref="PieceRows.All"/>, for the table
/// rows and for the Mod Manager's questions alike, so both say the same.
/// </summary>
public static class PieceChoices
{
    public const string MaterialsKey = "Materials";

    public const string ReturnsKey = "Returns";

    /// <param name="settings">Each piece's settings, in the order of <see cref="PieceRows.All"/>.</param>
    /// <param name="recipeUsing">The id of a stock recipe made of these materials in any order, or null.</param>
    /// <param name="recipeName">The name of what a stock recipe makes, in both languages, when it can be found.</param>
    public static IReadOnlyList<PieceChoice> Of(IReadOnlyList<PieceSettings> settings, Func<int, bool> isItem, Func<IReadOnlyList<int>, int?> recipeUsing, Func<int, Phrase?>? recipeName = null)
    {
        var chosen = new List<PieceChoice>();

        for (var i = 0; i < PieceRows.All.Count; i++)
        {
            var kind = PieceRows.All[i];
            var wanted = settings[i];

            // The earlier pieces' materials as chosen, and the later ones' defaults, which each may fall back to.
            var taken = chosen.Select(done => (done.Kind, (IReadOnlyList<int>)done.Materials, false))
                .Concat(PieceRows.All.Skip(i + 1).Select(later => (later, (IReadOnlyList<int>)MaterialList.Standard(later.Defaults.Materials), true)));
            var (materials, problem) = MaterialList.Choose(wanted.Materials, kind, isItem, recipeUsing, taken, recipeName);
            var (back, returnsProblem) = MaterialList.Returns(wanted.Returns, materials, wanted.ReturnPercent, isItem);

            chosen.Add(new PieceChoice(kind, materials, problem, back, returnsProblem, MaterialList.GivenBack(materials, wanted.ReturnPercent), wanted.ReturnPercent));
        }

        return chosen;
    }

    /// <summary>Why the piece cannot use the list in this setting, in the player's language, or "" when it can.</summary>
    public static string Problem(IReadOnlyList<PieceChoice> choices, string section, string key, bool isChinese) => Find(choices, section) is not { } choice ? "" : key switch
    {
        MaterialsKey => choice.MaterialsProblem?.Reason.Pick(isChinese) ?? "",
        ReturnsKey => choice.ReturnsProblem?.Reason.Pick(isChinese) ?? "",
        _ => "",
    };

    /// <summary>What a blank Returns gives back now, written like the setting.</summary>
    public static string Blank(IReadOnlyList<PieceChoice> choices, string section, string key) =>
        key == ReturnsKey && Find(choices, section) is { } choice ? MaterialList.Pairs(choice.Share) : "";

    public static string BlankNote(IReadOnlyList<PieceChoice> choices, string section, string key, bool isChinese) =>
        key == ReturnsKey && Find(choices, section) is { } choice ? Texts.ReturnsNotes.Blank.Say(isChinese, choice.Percent) : "";

    private static PieceChoice? Find(IReadOnlyList<PieceChoice> choices, string section) => choices.FirstOrDefault(choice => choice.Kind.Section == section);
}
