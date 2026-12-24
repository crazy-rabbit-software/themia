using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Sdk.Kit;

/// <summary>[S-21180] One line of a small form (a stack, a tile): its wordings, its step and colour, the space over it, and whether the kind's picture stands at its end (with no words: is the line).</summary>
public sealed record AnswerLine(IReadOnlyList<AnswerText> Wordings, TypeStep Step, ColourRole Role = ColourRole.TextPrimary, double Over = 0, bool Picture = false)
{
    /// <summary>[S-21182] Tried only when no wording fits on any step.</summary>
    public IReadOnlyList<AnswerText> Else { get; init; } = [];

    public static AnswerLine Caption(params IReadOnlyList<AnswerText> wordings) => new(wordings, AnswerType.Caption, ColourRole.TextSecondary);

    public static AnswerLine Strong(params IReadOnlyList<AnswerText> wordings) => new(wordings, AnswerType.Strong);

    public static AnswerLine Title(params IReadOnlyList<AnswerText> wordings) => new(wordings, AnswerType.Title);

    /// <summary>The kind's picture as a line of its own.</summary>
    public static AnswerLine Pictured => new([], AnswerType.Caption, Picture: true);
}

/// <summary>
/// [S-21180] Everything a card of the weather group says, in the shapes the frame asks for: a kind fills it from its data (pure, tested) and
/// <see cref="AnswerPlan"/> says which of it stands where in a box. Wordings run longest first.
/// </summary>
public sealed record AnswerSheet
{
    /// <summary>20 wide: the shortest reading; none: the picture alone.</summary>
    public IReadOnlyList<AnswerText> Dot { get; init; } = [];

    /// <summary>40 x 20: the reading with its unit.</summary>
    public IReadOnlyList<AnswerText> Tag { get; init; } = [];

    /// <summary>80 x 20, at the left (secondary); empty and <see cref="PairPicture"/>: the picture.</summary>
    public IReadOnlyList<AnswerText> PairName { get; init; } = [];

    /// <summary>80 x 20, at the right (primary, 600).</summary>
    public IReadOnlyList<AnswerText> PairValue { get; init; } = [];

    public bool PairPicture { get; init; }

    /// <summary>The left one is the reading (a temperature) and stays when both do not fit; else the right one does.</summary>
    public bool PairKeepsName { get; init; }

    /// <summary>60 x 60: three lines.</summary>
    public IReadOnlyList<AnswerLine> Stack { get; init; } = [];

    /// <summary>What a stack adds from a panel's height (130) up: from there a wider card has it as rows.</summary>
    public IReadOnlyList<AnswerLine> StackMore { get; init; } = [];

    /// <summary>100 x 60: two lines; none given: the stack's first two.</summary>
    public IReadOnlyList<AnswerLine>? TwoLines { get; init; }

    /// <summary>110 x 100.</summary>
    public IReadOnlyList<AnswerLine> Tile { get; init; } = [];

    /// <summary>[S-21181] What a tile adds from a panel's height up: whatever of <see cref="StackMore"/> its lines do not say.</summary>
    public IReadOnlyList<AnswerLine> TileMore { get; init; } = [];

    /// <summary>A small graph at a tile's foot, this high (0: none), <see cref="TileFootEdge"/>: edge to edge on the foot, else inset 12 and 10 over it.</summary>
    public double TileFoot { get; init; }

    public bool TileFootEdge { get; init; }

    /// <summary>The sentence, naming its subject.</summary>
    public required IReadOnlyList<AnswerText> Answer { get; init; }

    /// <summary>[S-21182] The sentence's last resort (a bare word), tried only when no wording fits on any step and the figure is gone, and in a strip before its line goes.</summary>
    public IReadOnlyList<AnswerText> AnswerElse { get; init; } = [];

    /// <summary>The sentence under a title bar that names the subject; none: the same.</summary>
    public IReadOnlyList<AnswerText>? BarAnswer { get; init; }

    /// <summary>The sentence in a block with no bar narrower than its figure needs, and beside a figure that leaves no room for the longer words; none: the same.</summary>
    public IReadOnlyList<AnswerText>? NarrowAnswer { get; init; }

    /// <summary>The line under the sentence: each wording the same thing said shorter, never another one, for what stands beside it is judged by the shortest.</summary>
    public required IReadOnlyList<AnswerText> Line { get; init; }

    public IReadOnlyList<AnswerText>? BarLine { get; init; }

    /// <summary>[S-21182] The line under the short sentence: what that leaves out, first its end ("Until tonight").</summary>
    public IReadOnlyList<AnswerText>? NarrowLine { get; init; }

    /// <summary>[S-21185] The line over rows of facts, by the ones that stand under it (the first column's), so it never says what one of them says; none: the same.</summary>
    public Func<IReadOnlyList<FactRow>, IReadOnlyList<AnswerText>>? LineOver { get; init; }

    public IReadOnlyList<AnswerText>? RowLine { get; init; }

    public IReadOnlyList<AnswerText>? StripLine { get; init; }

    /// <summary>The figure at the block's right end, and its own line under it.</summary>
    public AnswerText? Figure { get; init; }

    /// <summary>The figure's line where it has one wording.</summary>
    public AnswerText? FigureLine
    {
        get => FigureLines.Count > 0 ? FigureLines[0] : null;
        init => FigureLines = value is null ? [] : [value];
    }

    /// <summary>[S-21182] The figure's line, longest first: it is said shorter before the sentence or the line beside it is.</summary>
    public IReadOnlyList<AnswerText> FigureLines { get; init; } = [];

    /// <summary>Two quiet captions rather than a figure ("High 13°" over "Low 6°").</summary>
    public bool QuietFigure { get; init; }

    /// <summary>
    /// [S-21181] The figure is half of the reading (the air's index): it stands in every form from a strip on, narrow ones too, before the longer
    /// words (<see cref="AnswerElse"/> beside it). Its <see cref="TileFoot"/> holds it in a tile and so stays over the graph.
    /// </summary>
    public bool KeepsFigure { get; init; }

    /// <summary>A strip's figure where it is another; <see cref="NoStripFigure"/>: none.</summary>
    public AnswerText? StripFigure { get; init; }

    public bool NoStripFigure { get; init; }

    /// <summary>A row's figure where it is another; a strip with room to spare writes it too.</summary>
    public AnswerText? RowFigure { get; init; }

    /// <summary>A mark the kind draws at a row's end (small bars, a band): under the row's figure where one is given, else in the figure's place.</summary>
    public (double Width, double Height) RowMark { get; init; }

    /// <summary>The kind has a picture (the sky, the moon): from 160 wide, 16 in a strip and in every card under 200, else 32.</summary>
    public bool Picture { get; init; }

    /// <summary>The kind has a graph to draw now.</summary>
    public bool Graph { get; init; }

    /// <summary>[S-21184] The least of the graph rows leave it, and the most it grows to.</summary>
    public double GraphLeast { get; init; } = AnswerPlan.GraphLeast;

    public double GraphMost { get; init; } = AnswerPlan.GraphMost;

    /// <summary>[S-21185] The facts under the answer for one, two or three columns, the shared rows of a fact ([S-21003]).</summary>
    public Func<int, IReadOnlyList<IReadOnlyList<FactRow>>> Facts { get; init; } = _ => [];

    /// <summary>The figure as rows, first in a panel too narrow for the figure.</summary>
    public IReadOnlyList<FactRow> FigureFacts { get; init; } = [];

    /// <summary>[S-21186] The reading is old: "From 8:12 AM"; null: it is not.</summary>
    public string? Stale { get; init; }

    /// <summary>[S-21187] Nothing is held yet: "--" in the reading's place and <c>why</c> its line; no figure, no fact, no graph.</summary>
    public static AnswerSheet Nothing(string why)
    {
        var none = AnswerText.In("--", ColourRole.TextSecondary);
        return new AnswerSheet
        {
            Dot = [none],
            Tag = [none],
            PairValue = [none],
            Stack = [AnswerLine.Strong(none), AnswerLine.Caption(why)],
            Tile = [AnswerLine.Title(none), AnswerLine.Caption(why)],
            Answer = [none],
            Line = [why],
        };
    }
}
