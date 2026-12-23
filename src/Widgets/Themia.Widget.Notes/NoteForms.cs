using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Core.Notes;

/// <summary>[S-20847] How a note stands in its card, the richest first.</summary>
public enum NoteForm
{
    /// <summary>The title bar and the text under it.</summary>
    Titled,

    /// <summary>The text alone: a line of it goes before the bar.</summary>
    Text,

    /// <summary>The note's first line as one item.</summary>
    Alone,
}

/// <summary>
/// [S-20847] The forms of a note (<see cref="NoteForm"/>), over <see cref="FormFit"/>. Its text is the user's own and keeps its one
/// size: a larger card shows more lines, a smaller one fewer, and one that holds not even a line gives the first as a headline. Pure.
/// </summary>
public static class NoteForms
{
    /// <summary>The tallest line a note starts with, its title's.</summary>
    public const double FirstLine = 28;

    /// <summary>The narrowest the text wraps in without breaking most words, its insets included.</summary>
    public const double TextLeast = OneSize.BarLeast;

    /// <summary>The narrowest a heading stands in on one line: its mark and a word of ten letters.</summary>
    public const double HeadingLeast = 140;

    /// <summary>
    /// Over the text under a title bar: what stands over a list's first line in its first row (30 high, its line 20), so a note
    /// starts where every list does. Where no bar stands over it, the card's inset.
    /// </summary>
    public const double UnderBar = 5;

    /// <summary>The form of <paramref name="head"/>'s note in a card of <paramref name="width"/> by <paramref name="height"/>. Rolled up it is its title bar.</summary>
    public static NoteForm Fit(HeadConfig head, double width, double height)
    {
        if (RollUps.IsUp(head))
        {
            return NoteForm.Titled;
        }

        (NoteForm Form, bool Broken)[] forms = [(NoteForm.Titled, false), (NoteForm.Titled, true), (NoteForm.Text, false), (NoteForm.Text, true), (NoteForm.Alone, false)];
        return forms[Math.Max(0, FormFit.Fit([.. forms.Select(form => Need(head, form.Form, form.Broken))], width, height).Index)].Form;
    }

    /// <summary>
    /// What <paramref name="form"/> needs of the card. <paramref name="broken"/>: in a card too narrow for a heading's mark and a word
    /// beside it, room for the word on a second line, so no note starts with a mark alone.
    /// </summary>
    public static FormNeed Need(HeadConfig head, NoteForm form, bool broken = false)
    {
        ArgumentNullException.ThrowIfNull(head);
        var (width, lines) = broken ? (TextLeast, 2) : (HeadingLeast, 1);
        return form switch
        {
            NoteForm.Titled => OneSize.Need(2, width, HeadLayout.Height(ItemGrid.Default(), head.Place) + TopOf(head, bar: true) + (lines * FirstLine) + FamilySpace.Inset),
            NoteForm.Text => OneSize.Need(1, width, FamilySpace.Inset + (lines * FirstLine) + FamilySpace.Inset),
            _ => new FormNeed(0, 0, 0, 0),
        };
    }

    /// <summary>The narrowest the title bar keeps its picker and "…" in, beside the start of the name; in a narrower one the name goes first.</summary>
    public const double ButtonsLeast = TextLeast + (2 * FamilyShape.LineButton);

    /// <summary>What stands over the text: <see cref="UnderBar"/> under a title bar that stands (<paramref name="bar"/>) at the top, else the inset.</summary>
    public static double TopOf(HeadConfig head, bool bar)
    {
        ArgumentNullException.ThrowIfNull(head);
        return bar && head.Place == HeadPlace.Top ? UnderBar : FamilySpace.Inset;
    }
}
