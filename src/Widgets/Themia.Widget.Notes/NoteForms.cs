using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Core.Notes;

/// <summary>[S-20847] How a note stands in its card, the richest first.</summary>
public enum NoteForm
{
    /// <summary>The title bar and the text under it.</summary>
    Titled,

    /// <summary>The text alone, of a note whose title bar the user has hidden, or one written in while its card is small.</summary>
    Text,

    /// <summary>The note's words without their markdown marks, to read (<see cref="NoteGlance"/>).</summary>
    Glance,
}

/// <summary>
/// [S-20847] The forms of a note (<see cref="NoteForm"/>), over <see cref="FormFit"/>. Its text is the user's own and keeps its one
/// size where it is written; a card too small for it under its title bar shows as many of its words as it holds. Pure.
/// </summary>
public static class NoteForms
{
    /// <summary>The tallest line a note starts with, its title's.</summary>
    public const double FirstLine = 28;

    /// <summary>A line of the text.</summary>
    private const double Line = 20;

    /// <summary>The narrowest the text is written in: a mark and a word of ten letters.</summary>
    public const double TextLeast = 140;

    /// <summary>The smallest card a click opens the text of: a line of it, in the width its bar has.</summary>
    public static readonly SizeDip WriteLeast = new(OneSize.BarLeast, FamilySpace.Inset + FirstLine + FamilySpace.Inset);

    /// <summary>
    /// Over the text under a title bar: what stands over a list's first line in its first row (30 high, its line 20), so a note
    /// starts where every list does. Where no bar stands over it, the card's inset.
    /// </summary>
    public const double UnderBar = 5;

    /// <summary>The form of <paramref name="head"/>'s note in a card of <paramref name="width"/> by <paramref name="height"/>. Rolled up it is its title bar.</summary>
    public static NoteForm Fit(HeadConfig head, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(head);
        if (RollUps.IsUp(head))
        {
            return NoteForm.Titled;
        }

        // Under the bar, which says the note's name, a heading and two lines more: the heading alone would say that name twice.
        var full = head.Place == HeadPlace.Hidden
            ? OneSize.Need(1, TextLeast, FamilySpace.Inset + FirstLine + FamilySpace.Inset)
            : OneSize.Need(1, TextLeast, HeadLayout.Height(ItemGrid.Default(), head.Place) + TopOf(head, bar: true) + FirstLine + (2 * Line) + FamilySpace.Inset);
        return FormFit.Fit([full, new FormNeed(0, 0, 0, 0)], width, height).Index != 0 ? NoteForm.Glance
            : head.Place == HeadPlace.Hidden ? NoteForm.Text : NoteForm.Titled;
    }

    /// <summary>The narrowest the title bar keeps its picker and "…" in however long the name is; in a narrower one they go before the name is cut.</summary>
    public const double ButtonsLeast = 200;

    /// <summary>What stands over the text: <see cref="UnderBar"/> under a title bar that stands (<paramref name="bar"/>) at the top, else the inset.</summary>
    public static double TopOf(HeadConfig head, bool bar)
    {
        ArgumentNullException.ThrowIfNull(head);
        return bar && head.Place == HeadPlace.Top ? UnderBar : FamilySpace.Inset;
    }

    /// <summary>
    /// [S-20853] The size of a heading in a text <paramref name="room"/> wide, <paramref name="ems"/> the widest it must hold on one line
    /// (its mark with its first word, or its longest word) at size 1: its own, <paramref name="largest"/>, or less down to the text's,
    /// <paramref name="least"/>, in half steps, so a mark never stands alone on a line and no word is broken.
    /// </summary>
    public static double HeadingSize(double room, double ems, double largest, double least)
        => !(room > 0) || !(ems > 0) ? largest : Math.Clamp(Math.Floor(room / ems * 2) / 2, least, largest);

    /// <summary>
    /// [S-20853] That size, <paramref name="size"/>, less where the whole heading, <paramref name="ems"/> long, would take more than half of a
    /// text room <paramref name="width"/> by <paramref name="height"/>, so what it is the heading of shows too.
    /// </summary>
    public static double HeadingSizeIn(double width, double height, double ems, double size, double least)
    {
        while (width > 0 && height > 0 && size > least && Math.Ceiling(ems * size / width) * size * FirstLine / FamilyType.Title.FontSize > height / 2)
        {
            size = Math.Max(least, size - 0.5);
        }

        return size;
    }
}
