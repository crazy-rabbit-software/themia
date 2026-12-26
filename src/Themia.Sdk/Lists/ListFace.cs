using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Lists;

/// <summary>[S-22110] The answer of a list in one figure: "3 unread", "1 late". A figure is never cut.</summary>
/// <param name="Said">The whole answer as a line says it, in the language's order.</param>
/// <param name="Figure">Its figure alone: what is left where the words do not fit.</param>
/// <param name="Word">Its words alone, which stand under the figure in a <see cref="ListFaceForm.Stamp"/>.</param>
/// <param name="Role">Its colour: the text's, or one that means something ("late").</param>
public sealed record ListAnswer(string Said, string Figure, string Word, ColourRole Role = ColourRole.TextPrimary)
{
    /// <summary>The answer of a figure and the wording around it ("{count} late"): its word is what the wording leaves without the figure.</summary>
    public static ListAnswer Of(string figure, Func<string, string> said, ColourRole role = ColourRole.TextPrimary)
    {
        ArgumentNullException.ThrowIfNull(said);
        return new ListAnswer(said(figure), figure, said(string.Empty).Trim(), role);
    }
}

/// <summary>[S-22113] A list whose answer is its first item's reading ("Pen", "18 %", its level, "Low"): devices, drives, adapters, programs.</summary>
/// <param name="Name">What is read, which may end in an ellipsis.</param>
/// <param name="Figure">The reading with its unit.</param>
/// <param name="Bare">The reading alone, for the least box ("18"): three characters at most, as a figure is never cut.</param>
/// <param name="Role">The figure's colour.</param>
public sealed record ListReading(string Name, string Figure, string Bare, ColourRole Role = ColourRole.TextPrimary)
{
    /// <summary>Shorter wordings of the name for the least forms, longest first (a device's type: "Pen").</summary>
    public IReadOnlyList<string> Short { get; init; } = [];

    /// <summary>The widest its figure can become ("100 %", "888 MB/s"): what decides the form, so no part comes or goes as it runs; null: the figure itself.</summary>
    public string? Hold { get; init; }

    /// <summary>Its level as a bar, 0 to 1; null for a reading without one.</summary>
    public double? Level { get; init; }

    /// <summary>The bar's colour.</summary>
    public ColourRole LevelRole { get; init; } = ColourRole.Accent;

    /// <summary>A word under it ("Low", "full"): whole or absent.</summary>
    public string? Note { get; init; }
}

/// <summary>[S-22110] The list's first item as its small forms say it: only what the list itself says of it in the item size it draws.</summary>
/// <param name="Name">Its name, the one text that may end in an ellipsis.</param>
public sealed record ListFaceItem(string Name)
{
    /// <summary>Shorter wordings of the name for the least boxes, the longest first ("Ada", "AL").</summary>
    public IReadOnlyList<string> Short { get; init; } = [];

    /// <summary>Its end: an age, a due day, a figure. Whole or absent.</summary>
    public ItemFact? End { get; init; }

    /// <summary>The width from which the list's own items always say <see cref="End"/>: 240 in Compact, <see cref="ItemRows.Slim"/> in Dense and Regular.</summary>
    public double EndFrom { get; init; } = ItemRows.Narrow;

    /// <summary>
    /// The list's narrow item says <see cref="End"/> beside words of its own on the last line (a mail's subject, a notification's message: an item with
    /// <see cref="ItemLines.Wide"/>), so it comes only where they keep their room (<see cref="ItemRows.EndFrom"/>).
    /// </summary>
    public bool EndWaits { get; init; }

    /// <summary>Its second line (a feed, a company); null where the item size drawn has none.</summary>
    public ItemFact? Second { get; init; }

    /// <summary>What leads it.</summary>
    public ItemLeadKind Lead { get; init; }

    /// <summary>The name is a sentence (a headline): small, on more lines.</summary>
    public bool Sentence { get; init; }

    /// <summary>The name stands at 600 where no answer stands over it.</summary>
    public bool Strong { get; init; }
}

/// <summary>
/// [S-22110] What a list's widget says in a card too small for its title bar and items (<see cref="ListFaces"/>). A kind hands over its words
/// and nothing else. An empty list is an answer of 0 without an item.
/// </summary>
public sealed record ListFace
{
    /// <summary>The list's answer; null for a list that has none (people, copied texts).</summary>
    public ListAnswer? Answer { get; init; }

    /// <summary>In place of <see cref="Answer"/> and <see cref="First"/>: the first item's reading.</summary>
    public ListReading? Reading { get; init; }

    /// <summary>The first item; null for an empty list.</summary>
    public ListFaceItem? First { get; init; }

    /// <summary>The names of the items after it, in the list's order.</summary>
    public IReadOnlyList<string> Others { get; init; } = [];

    /// <summary>One item's height in the list, so a tile names no more items than the list beside it shows.</summary>
    public double Row { get; init; } = 30;

    /// <summary>The room the list keeps at its foot (an add row).</summary>
    public double Foot { get; init; }

    /// <summary>The list runs across (a Horizontal list): under 160 wide its card is a tile however high it is.</summary>
    public bool Across { get; init; }

    /// <summary>[S-24060] How many items a list without an answer has, longest wording first: what a box says in which not one word of an item stands.</summary>
    public IReadOnlyList<string> Counts { get; init; } = [];

    /// <summary>The kind's glyph, for a box in which not one word stands; null for none.</summary>
    public string? Glyph { get; init; }
}

/// <summary>[S-22110] The forms under the list, by the card's box alone.</summary>
public enum ListFaceForm
{
    /// <summary>Under 60 wide, or under 200 wide and 54 high: the answer in Caption, in the middle.</summary>
    Word,

    /// <summary>Under 54 high, from 200 wide: the answer, the first item, its end.</summary>
    Line,

    /// <summary>60 to 109 wide: the figure over its word, in the middle.</summary>
    Stamp,

    /// <summary>54 to 99 high, from 110 wide: the answer, under it the first item.</summary>
    Strip,

    /// <summary>110 to 159 wide, 100 to 199 high: the same from the top left, then the items after it.</summary>
    Tile,

    /// <summary>The title bar and the items: no face.</summary>
    List,
}

/// <summary>[S-22111] Which part of a face a piece is.</summary>
public enum ListFaceAt
{
    /// <summary>The whole answer on one line.</summary>
    Answer,

    Figure,
    Word,
    Name,
    End,
    Second,

    /// <summary>An item after the first, told apart by <see cref="ListFacePiece.Index"/>.</summary>
    Other,

    /// <summary>A reading's bar.</summary>
    Level,

    /// <summary>A reading's word.</summary>
    Note,

    /// <summary>The first item's lead.</summary>
    Lead,

    /// <summary>The kind's glyph.</summary>
    Glyph,
}

/// <summary>[S-22111] One part where it stands, whole DIPs from the card's top left; no words for a lead, a glyph and a bar.</summary>
public sealed record ListFacePiece(ListFaceAt At, GraphBox Box, ItemFact? Words = null, TypeStep Step = default, int Lines = 1, InkAlign Align = InkAlign.Start, int Index = 0);
