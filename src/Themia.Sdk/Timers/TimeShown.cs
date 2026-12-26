using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Sdk.Timers;

/// <summary>
/// [S-21513] What a button of a timer does: its glyph, its name (the tooltip, the menu's line), what a press runs. With <see cref="On"/> it is the
/// family's switch.
/// </summary>
public sealed record TimeAction(string Glyph, string Name, Action Run)
{
    /// <summary>The word on an answer's button ("Dismiss"); its glyph stands in for it where it does not fit.</summary>
    public string? Word { get; init; }

    /// <summary>A longer word where there is room ("Snooze 10m").</summary>
    public string? LongWord { get; init; }

    /// <summary>The one main action: in the accent, and the one that stays in a narrow card.</summary>
    public bool Main { get; init; }

    /// <summary>A switch, and how it stands; null: a button.</summary>
    public bool? On { get; init; }

    /// <summary>[S-23301] Its place is the title bar's right end; in a card whose bar has no room for it, or none, it stands on the body's line.</summary>
    public bool InBar { get; init; }

    /// <summary>False: greyed in its place, never taken away.</summary>
    public bool Enabled { get; init; } = true;
}

/// <summary>
/// [S-21510] What a kind of timer hands the frame, in words and parts and with nothing about where they stand (<see cref="TimeFrameLayout"/>'s alone).
/// </summary>
public sealed record TimeShown
{
    /// <summary>Its name, the longest wording first ("Focus 2 of 4", "Focus 2").</summary>
    public required IReadOnlyList<string> Names { get; init; }

    /// <summary>The title bar's names where they are others: beside its aside a phase needs no round ("Focus").</summary>
    public IReadOnlyList<string>? Titles { get; init; }

    /// <summary>[S-21515] What stands after the title, no part of the name ("2 of 4").</summary>
    public string Aside { get; init; } = string.Empty;

    /// <summary>The time as one sentence ("6:45 AM", "3d 5h"); empty: none, and nothing is made up for it.</summary>
    public string Figure { get; init; } = string.Empty;

    /// <summary>The widest it gets as it runs; null: itself with every digit an 8.</summary>
    public string? Widest { get; init; }

    /// <summary>The figure's colour: quiet while it does not run, the caution colour while an alarm rings.</summary>
    public ColourRole Role { get; init; } = ColourRole.TextPrimary;

    /// <summary>The figure where the whole one does not fit, the longest first ("6:45"; "9:24", "9′").</summary>
    public IReadOnlyList<string> Short { get; init; } = [];

    /// <summary>What stands over the bar beside the buttons, the longest wording first: the first that is whole.</summary>
    public IReadOnlyList<string> Line { get; init; } = [];

    /// <summary>[S-21530] The line stands only where no title bar says the time: a title bar does not say it either ([S-24107]).</summary>
    public bool LineUntitled { get; init; }

    /// <summary>A caution glyph before the line.</summary>
    public string? Warning { get; init; }

    /// <summary>The buttons, or the switch, at the line's end.</summary>
    public IReadOnlyList<TimeAction> Actions { get; init; } = [];

    /// <summary>[S-23301] [S-24107] What the title bar holds at its end, the main one first; none: nothing of the kind's belongs there.</summary>
    public IReadOnlyList<TimeAction> BarActions => [.. Actions.Where(static a => a.InBar)];

    /// <summary>[S-24107] Whether there is something to draw under the title bar: the body is then that alone.</summary>
    public bool Draws => Bar is { Blocks.Count: > 0 };

    /// <summary>[S-24107] What the title bar says after the title, the longest wording first: the <see cref="Aside"/> with the line, then it alone.</summary>
    public IReadOnlyList<string> Asides
    {
        get
        {
            var lines = Draws && !LineUntitled ? Line : [];
            return Aside.Length == 0 ? lines : [.. lines.Select(l => $"{Aside} \u00B7 {l}"), Aside];
        }
    }

    /// <summary>[S-23301] [S-24107] What the body still shows while the title bar holds <see cref="BarActions"/>: no button, what the title bar has no room for is the card menu's.</summary>
    public TimeShown UnderBar => BarActions.Count == 0 ? this : this with { Actions = [] };

    /// <summary>What must be answered now (Snooze, Dismiss): two large buttons in place of the line and the bar.</summary>
    public IReadOnlyList<TimeAction> Answers { get; init; } = [];

    /// <summary>What fills the body; null: there is nothing to draw, and the line stands alone.</summary>
    public TimeBar? Bar { get; init; }

    /// <summary>[S-21512] The glyph that stands for it in a card too small for any word or button; null: its time is always said.</summary>
    public string? Mark { get; init; }

    /// <summary>What the pointer and a screen reader are told.</summary>
    public string Tooltip { get; init; } = string.Empty;

    /// <summary>[S-21518] The plate it lies on where the card has no ground of its own: what warns never stands on a bare wallpaper. Null: none.</summary>
    public ColourRole? Plate => Role == ColourRole.Caution ? ColourRole.CautionGround : null;

    /// <summary>The figure as the title bar and the line say it: digits semibold, their units small.</summary>
    public IReadOnlyList<MeterRun> Runs => Cut(Figure);

    /// <summary>The same at its widest.</summary>
    public IReadOnlyList<MeterRun> Held => Cut(Widest ?? FigureTemplate.Of(Figure));

    /// <summary><paramref name="figure"/> in the figure's two steps.</summary>
    public IReadOnlyList<MeterRun> Cut(string figure)
        => [.. TimeFigure.Runs(figure).Select(run => run.Unit ? new MeterRun(run.Text, MeterStep.Caption, ColourRole.TextSecondary) : new MeterRun(run.Text, MeterStep.BodyStrong, Role))];
}
