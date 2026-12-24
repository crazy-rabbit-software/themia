using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Timers;

/// <summary>[S-21510] A word or glyph the smallest forms say, in a role of its own where a state has one.</summary>
public readonly record struct TimeWord(string Text, ColourRole? Role = null, bool Glyph = false);

/// <summary>[S-21510] A subject and its short figure: the line's two ends, the mini's two lines.</summary>
public readonly record struct TimePair(TimeWord Subject, TimeWord Figure);

/// <summary>[S-21510] One of the two facts beside the figure: a short label and its value, a caution glyph before it where it warns.</summary>
public readonly record struct TimeFact(string Label, string Value, string? Warning = null)
{
    /// <summary>The value in a card from <see cref="TimeFrameLayout.LongFrom"/> wide ("Sat, Jul 3, 2027"); null: the same.</summary>
    public string? LongValue { get; init; }
}

/// <summary>
/// [S-21513] What a button of the frame does. A glyph button; with a <see cref="Word"/> a word button, whose glyph stands in for it
/// where the word does not fit; with <see cref="On"/> the family's switch.
/// </summary>
public sealed record TimeAction(string Glyph, string Name, Action Run)
{
    /// <summary>The word on it ("End"); null: a glyph button.</summary>
    public string? Word { get; init; }

    /// <summary>A longer word where there is room ("Snooze 10 min").</summary>
    public string? LongWord { get; init; }

    /// <summary>The one main action: a word in the accent's fill, a glyph in the accent (Play).</summary>
    public bool Main { get; init; }

    /// <summary>A switch and its state.</summary>
    public bool? On { get; init; }

    /// <summary>False: it stands in its place, greyed.</summary>
    public bool Enabled { get; init; } = true;
}

/// <summary>[S-21510] The room a strip, the rows or the last line are asked for.</summary>
/// <param name="Width">The width they stand in.</param>
/// <param name="CardWidth">The card's.</param>
/// <param name="CardHeight">The card's, its title bar counted.</param>
/// <param name="Columns">Whether the rows have a column of their own.</param>
public readonly record struct TimeRoom(double Width, double CardWidth, double CardHeight, bool Columns)
{
    /// <summary>The card is too narrow for what a line says in full.</summary>
    public bool Narrow => Width < TimeFrameLayout.NarrowColumn;
}

/// <summary>
/// [S-21516] The rows of 30 under the strip or beside it: facts (<see cref="FactRow"/>, the frame draws them), or a table the kind draws in
/// the box it is told (<see cref="Table"/>). Whole ones only: facts from two rows' room on, a table from its heading and one.
/// </summary>
public sealed record TimeRows(IReadOnlyList<FactRow> Facts)
{
    /// <summary>A caption of 20 over them, once three rows fit under it; null: none.</summary>
    public string? Heading { get; init; }

    /// <summary>The same facts under the heading, which then says the word they share ("Then"); null: as they are.</summary>
    public IReadOnlyList<FactRow>? Under { get; init; }

    /// <summary>The rows of the kind's own table, which it draws in the box it is told.</summary>
    public int Table { get; init; }

    /// <summary>The table draws a heading of 20 itself, over any number of rows.</summary>
    public bool Headed { get; init; }

    public static TimeRows Own(int count, bool headed = true) => new([]) { Table = count, Headed = headed };
}

/// <summary>
/// [S-21510] What the alarm, the countdown, the stopwatch, the pomodoro and the focus session hand their one frame: words, figures and
/// buttons, with nothing about where they stand (<see cref="TimeFrameLayout"/>'s alone).
/// </summary>
public sealed record TimeShown
{
    /// <summary>The name: the title bar's, the tile's and the row's.</summary>
    public required string Name { get; init; }

    /// <summary>What a tile says where <see cref="Name"/> does not fit beside the button.</summary>
    public string? ShortName { get; init; }

    /// <summary>The name in a row of 60, where it is another ("Focus 2 of 4").</summary>
    public string? RowName { get; init; }

    /// <summary>The name in a thin row, where it is another ("Lap 6").</summary>
    public string? LineName { get; init; }

    /// <summary>The figure as one sentence ("3 d 5 h").</summary>
    public string Figure { get; init; } = string.Empty;

    /// <summary>
    /// A card that says only this, whole, with its buttons and no figure ("Choose a date to count to"); null: the figure's card. Under the
    /// name in a row or a tile, alone where <see cref="Name"/> is empty or the title bar says it.
    /// </summary>
    public string? Says { get; init; }

    /// <summary>Its widest text (WR-15: "88:88"), which picks the step; null: the figure's own with every digit an 8.</summary>
    public string? Widest { get; init; }

    /// <summary>The figure with one unit more, for a panel from <see cref="TimeFrameLayout.LongFrom"/> wide, where it costs no step.</summary>
    public string? LongFigure { get; init; }

    /// <summary>The figure is not running: in the secondary role.</summary>
    public bool Dim { get; init; }

    /// <summary>[S-21518] The plate it lies on where the card has no ground of its own: what warns (an alarm that rings) never stands on a bare wallpaper. Null: none.</summary>
    public ColourRole? Plate => Line.Figure.Role switch { ColourRole.Critical => ColourRole.CriticalGround, ColourRole.Caution => ColourRole.CautionGround, _ => null };

    /// <summary>In the least card.</summary>
    public required TimeWord Tiny { get; init; }

    /// <summary>Alone in a card 40 wide.</summary>
    public required TimeWord Short { get; init; }

    /// <summary>In a line from 80 wide.</summary>
    public required TimePair Line { get; init; }

    /// <summary>In two centred lines.</summary>
    public required TimePair Mini { get; init; }

    /// <summary>What the figure means, its wordings the longest first: the first that fits whole stands, else none.</summary>
    public IReadOnlyList<string> Context { get; init; } = [];

    /// <summary>The same in a row of 60 and in a thin row, where they are others.</summary>
    public IReadOnlyList<string>? RowContext { get; init; }

    public IReadOnlyList<string>? LineContext { get; init; }

    /// <summary>A caution glyph before the context.</summary>
    public string? ContextWarning { get; init; }

    /// <summary>At most two facts beside the figure.</summary>
    public IReadOnlyList<TimeFact> Facts { get; init; } = [];

    /// <summary>The buttons or the switch: in the title bar, at a row's end, on a tile's first line.</summary>
    public IReadOnlyList<TimeAction> Actions { get; init; } = [];

    /// <summary>What must be answered now, as words (Snooze, Dismiss): it takes the strip's place and a row's figure's.</summary>
    public IReadOnlyList<TimeAction> Answers { get; init; } = [];

    /// <summary>The strip under the figure for a room; null: none.</summary>
    public Func<TimeRoom, TimeStrip?>? Strip { get; init; }

    /// <summary>The running line at the foot of rows and tiles, and of a panel with no room for its strip: the strip's segments, or one share.</summary>
    public IReadOnlyList<TimeSegment> Foot { get; init; } = [];

    /// <summary>The rows under the strip or beside it.</summary>
    public Func<TimeRoom, TimeRows?>? Rows { get; init; }

    /// <summary>The last line under the strip: what stands at its start and at its end.</summary>
    public Func<TimeRoom, (string Start, string End)?>? Tail { get; init; }

    /// <summary>
    /// [S-21549] The same card in every phase of the kind, in their widest words (paused, a break, past an hour): a look stands only where it keeps
    /// every phase's words, so the box alone decides where a part stands. Null: its own words are all there is.
    /// </summary>
    public Func<IReadOnlyList<TimeShown>>? Phases { get; init; }

    /// <summary>What the pointer and a screen reader are told.</summary>
    public string Tooltip { get; init; } = string.Empty;
}
