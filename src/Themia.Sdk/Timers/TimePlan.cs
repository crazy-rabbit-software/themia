using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Timers;

/// <summary>[S-21510] The forms of the frame, by the card's box alone.</summary>
public enum TimeForm
{
    Dot,
    Short,
    Line,
    Mini,
    Thin,
    Row,
    Tile,
    Panel,
}

/// <summary>[S-21510] What a placed part is, for the tests and for what the pointer meets.</summary>
public enum TimePart
{
    Figure,
    Sentence,
    Name,
    Context,
    FactLabel,
    FactValue,
    Strip,
    StripLabel,
    Foot,
    Tail,
    Heading,
    Glyph,
}

public enum TimeAlign
{
    Start,
    Middle,
    End,
}

/// <summary>[S-21510] A text in its line box: a size of the family's, its role, where it stands in the box.</summary>
public readonly record struct TimeText(string Text, double Size, bool Strong, ColourRole Role, GraphBox Box, TimeAlign Align, TimePart Part)
{
    /// <summary>It is a name the user typed: it may end in an ellipsis.</summary>
    public bool Cuts { get; init; }

    /// <summary>It is a sentence whose box holds several lines.</summary>
    public bool Wraps { get; init; }

    /// <summary>Its text is a glyph.</summary>
    public bool Glyph { get; init; }
}

/// <summary>[S-21514] A filled box: a track, a fill, a segment.</summary>
public readonly record struct TimeBar(GraphBox Box, ColourRole Role, double Opacity, TimePart Part)
{
    /// <summary>It lies on its track.</summary>
    public bool Fill { get; init; }
}

/// <summary>[S-21513] How a button is drawn: its glyph, its word, its longer word, or the switch.</summary>
public enum TimeButtonLook
{
    Glyph,
    Word,
    LongWord,
    Switch,
}

/// <summary>[S-21513] A button in its box. <paramref name="Answer"/>: one of <see cref="TimeShown.Answers"/>, else of <see cref="TimeShown.Actions"/>.</summary>
public readonly record struct TimeButton(int Index, bool Answer, TimeButtonLook Look, GraphBox Box);

/// <summary>[S-21510] A card of the frame laid out: every part in whole DIPs from the body's top left corner.</summary>
public sealed record TimePlan(TimeForm Form)
{
    /// <summary>The figure's size, a step of <see cref="TimeSteps"/>; 0: this card draws none of its own (the smallest forms' words stand in the texts).</summary>
    public double Size { get; init; }

    /// <summary>The digits' box: as high as the digits.</summary>
    public GraphBox Figure { get; init; }

    public IReadOnlyList<TimeRun> Runs { get; init; } = [];

    public IReadOnlyList<TimeText> Texts { get; init; } = [];

    public IReadOnlyList<TimeBar> Bars { get; init; } = [];

    public IReadOnlyList<TimeButton> Buttons { get; init; } = [];

    /// <summary>The running line of one share at the card's foot; an empty box: none (segments stand in <see cref="Bars"/>).</summary>
    public GraphBox Running { get; init; }

    public double Share { get; init; }

    /// <summary>Where the rows stand, heading included, and how many whole ones.</summary>
    public TimeRowsPlan? Rows { get; init; }

    /// <summary>What they say.</summary>
    public TimeRows? Listed { get; init; }

    /// <summary>Whether the rows have a column of their own.</summary>
    public bool Columns { get; init; }

    /// <summary>The strip stands (its bars, its sentence, or the answers in its place).</summary>
    public bool Stripped { get; init; }
}

/// <summary>[S-21516] The rows' box: <paramref name="Count"/> rows of 30, under a heading <paramref name="Over"/> high (0: none), which the box holds.</summary>
public readonly record struct TimeRowsPlan(GraphBox Box, int Count, double Over)
{
    public bool Heading => Over > 0;

    /// <summary>The rows stand in the narrow column: a short weekday, fewer columns.</summary>
    public bool Narrow => Box.Width < TimeFrameLayout.NarrowColumn;
}

/// <summary>[S-21510] What the layout knows of the texts and of the card's ground.</summary>
/// <param name="Width">A text's width at a size (unscaled), strong or not, at the live text size.</param>
/// <param name="TextScale">The user's text size.</param>
/// <param name="Edgeless">On a transparent card the words reach its left and right edges.</param>
/// <param name="Barred">The title bar stands: the body is less high than the card by <paramref name="Band"/>, and says no name.</param>
public sealed record TimeMeasures(Func<string, double, bool, double> Width, double TextScale = 1, bool Edgeless = false, bool Barred = false, double Band = 0)
{
    public double Wide(string text, double size, bool strong) => string.IsNullOrEmpty(text) ? 0 : Math.Ceiling(Width(text, size, strong));

    /// <summary>A figure's width on a step.</summary>
    public double Wide(IReadOnlyList<TimeRun> runs, double size)
        => runs.Sum(r => Wide(r.Text, r.Unit ? TimeSteps.Unit(size) : size, !r.Unit));

    /// <summary>A length that holds text, at the user's text size, as the shared rows grow theirs (<see cref="Cards.CardForms.Of"/>).</summary>
    public double Of(double length) => Math.Round(length * Math.Max(1, TextScale));

    public double Line(double size) => TimeSteps.Line(size, TextScale);
}
