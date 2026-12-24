using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Sdk.Kit;

/// <summary>[S-21180] One line of a small form (a stack, a tile): its wordings, its step and colour, the space over it, and whether the kind's picture stands at its end (with no words: is the line).</summary>
public sealed record AnswerLine(IReadOnlyList<AnswerText> Wordings, TypeStep Step, ColourRole Role = ColourRole.TextPrimary, double Over = 0, bool Picture = false)
{
    /// <summary>[S-21182] Tried only when no wording fits on any step.</summary>
    public IReadOnlyList<AnswerText> Else { get; init; } = [];

    /// <summary>
    /// [S-21181] The line says something of the one over it ("Until tonight" of "Poor"): it never stands without it, and lines that follow one
    /// another so stand together or not at all. The one over it is written down to the legible floor before both go.
    /// </summary>
    public bool Refers { get; init; }

    /// <summary>
    /// [S-21181] The line stands from where a panel as high, under its title bar and over its graph, has this many rows of facts (0: always): a wider
    /// card says it there, and none lower would. Lines that refer (<see cref="Refers"/>) and are of one row stand together.
    /// </summary>
    public int Row { get; init; }

    /// <summary>[S-21181] The lines of this row go on from the run over them ("Then very poor" after "Hazardous / Until tonight"): where that did not stand they do not.</summary>
    public bool Continues { get; init; }

    public static AnswerLine Caption(params IReadOnlyList<AnswerText> wordings) => new(wordings, AnswerType.Caption, ColourRole.TextSecondary);

    public static AnswerLine Strong(params IReadOnlyList<AnswerText> wordings) => new(wordings, AnswerType.Strong);

    public static AnswerLine Title(params IReadOnlyList<AnswerText> wordings) => new(wordings, AnswerType.Title);

    /// <summary>[S-21186] This line as an old answer's reading (<paramref name="old"/>): in the quiet colour; else as it is.</summary>
    public AnswerLine Aged(bool old) => !old ? this : this with { Role = ColourRole.TextSecondary, Wordings = [.. Wordings.Select(w => w.Quiet())], Else = [.. Else.Select(w => w.Quiet())] };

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

    /// <summary>
    /// [S-21181] A pair too narrow for its name and its whole value says that value alone, down to the legible floor, before a shorter one with the
    /// name: what it says outranks what the card is.
    /// </summary>
    public bool PairValueFirst { get; init; }

    /// <summary>60 x 60: three lines.</summary>
    public IReadOnlyList<AnswerLine> Stack { get; init; } = [];

    /// <summary>What a stack adds from a panel's height (130) up: from there a wider card has it as rows.</summary>
    public IReadOnlyList<AnswerLine> StackMore { get; init; } = [];

    /// <summary>100 x 60: two lines; none given: the stack's first two.</summary>
    public IReadOnlyList<AnswerLine>? TwoLines { get; init; }

    /// <summary>110 x 100.</summary>
    public IReadOnlyList<AnswerLine> Tile { get; init; } = [];

    /// <summary>
    /// [S-21181] What a stack and a tile add from where a panel has its first row (<see cref="FigureFacts"/>): a wider card says it there, and none
    /// lower would.
    /// </summary>
    public IReadOnlyList<AnswerLine> Rowed { get; init; } = [];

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

    /// <summary>[S-21182] The wordings of a line (<see cref="Line"/>, <see cref="LineOver"/>, <see cref="NarrowLine"/>) that say all of it the shortest: in a row and a block down to the legible floor before one that says less; none: each at Caption.</summary>
    public IReadOnlyList<AnswerText> LineWhole { get; init; } = [];

    /// <summary>[S-21182] In a strip the sentence stands before its line: it is never said shorter to make that room.</summary>
    public bool StripKeepsAnswer { get; init; }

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

    /// <summary>
    /// [S-21182] A line of marks the kind draws right under the answer, this high (0: none): in a row whose end does not hold its
    /// <see cref="RowMark"/>, a block and a panel. It stands before the graph.
    /// </summary>
    public double MarkLine { get; init; }

    /// <summary>The kind has a picture (the sky, the moon): from 160 wide, 16 in a strip and in every card under 200, else 32.</summary>
    public bool Picture { get; init; }

    /// <summary>The kind has a graph to draw now.</summary>
    public bool Graph { get; init; }

    /// <summary>[S-21184] The least of the graph rows leave it.</summary>
    public double GraphLeast { get; init; } = AnswerPlan.GraphLeast;

    /// <summary>[S-21184] The most the graph takes, for one that has no height to show: it stays right under the words. By default all the room to the foot.</summary>
    public double GraphMost { get; init; } = double.PositiveInfinity;

    /// <summary>[S-21185] The facts under the answer for one, two or three columns, the shared rows of a fact ([S-21003]).</summary>
    public Func<int, IReadOnlyList<IReadOnlyList<FactRow>>> Facts { get; init; } = _ => [];

    /// <summary>The figure as rows, first in a panel too narrow for the figure.</summary>
    public IReadOnlyList<FactRow> FigureFacts { get; init; } = [];

    /// <summary>[S-21186] The reading is old: "From 8:12 AM"; null: it is not.</summary>
    public string? Stale { get; init; }

    /// <summary>
    /// [S-21182] This sheet with every wording's room held by <paramref name="hold"/> (<see cref="AnswerText.HoldingFor"/>): a kind says once what in
    /// its words changes with the day.
    /// </summary>
    public AnswerSheet Holding(Func<AnswerText, AnswerText> hold)
    {
        ArgumentNullException.ThrowIfNull(hold);
        IReadOnlyList<AnswerText> Texts(IReadOnlyList<AnswerText> texts) => [.. texts.Select(hold)];
        IReadOnlyList<AnswerText>? Maybe(IReadOnlyList<AnswerText>? texts) => texts is null ? null : Texts(texts);
        AnswerText? One(AnswerText? text) => text is null ? null : hold(text);
        IReadOnlyList<AnswerLine> Lines(IReadOnlyList<AnswerLine> lines) => [.. lines.Select(l => l with { Wordings = Texts(l.Wordings), Else = Texts(l.Else) })];
        return this with
        {
            Dot = Texts(Dot),
            Tag = Texts(Tag),
            PairName = Texts(PairName),
            PairValue = Texts(PairValue),
            Stack = Lines(Stack),
            StackMore = Lines(StackMore),
            TwoLines = TwoLines is null ? null : Lines(TwoLines),
            Tile = Lines(Tile),
            Rowed = Lines(Rowed),
            Answer = Texts(Answer),
            AnswerElse = Texts(AnswerElse),
            BarAnswer = Maybe(BarAnswer),
            NarrowAnswer = Maybe(NarrowAnswer),
            Line = Texts(Line),
            BarLine = Maybe(BarLine),
            NarrowLine = Maybe(NarrowLine),
            LineOver = LineOver is { } over ? rows => Texts(over(rows)) : null,
            RowLine = Maybe(RowLine),
            StripLine = Maybe(StripLine),
            Figure = One(Figure),
            FigureLines = Texts(FigureLines),
            StripFigure = One(StripFigure),
            RowFigure = One(RowFigure),
        };
    }

    /// <summary>
    /// [S-21187] Nothing is held yet: what the card is about (<paramref name="name"/>, longest first) over why
    /// (<paramref name="why"/>, longest first); under a title bar, which names it, "--" over why. No figure, no fact, no graph.
    /// </summary>
    public static AnswerSheet Nothing(IReadOnlyList<AnswerText> name, IReadOnlyList<AnswerText> why)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(why);
        var none = AnswerText.In("--", ColourRole.TextSecondary);
        AnswerLine[] lines = [AnswerLine.Caption(name), AnswerLine.Strong(why) with { Role = ColourRole.TextSecondary, Else = [none] }];
        return new AnswerSheet
        {
            Dot = [none],
            Tag = [none],
            PairName = name,
            PairValue = [.. why, none],
            Stack = lines,
            Tile = lines,
            Answer = name,
            BarAnswer = [none],
            Line = why,
        };
    }
}
