using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Core.Model;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Widget.Stopwatch;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21555]..[S-21557] What the stopwatch hands the timers' frame: the total as its figure, the lap under way and the average beside it, its
/// laps as a strip and, where the card has the height, as a table. Pure.
/// </summary>
public static class StopwatchCard
{
    /// <summary>[S-21555] A new card: the title bar, the total with its facts, the strip.</summary>
    public const double NaturalWidth = 300, NaturalHeight = 130;

    /// <summary>[S-21556] The height of a card from which the lap table takes the strip's place, where its box has the room too: lower, one lap of it would stand for the twelve of the strip.</summary>
    public const double TableFrom = 200;

    /// <summary>[S-21557] The table from which the fastest and the slowest lap are named in words.</summary>
    public const double NotedFrom = 340;

    /// <summary>[S-21557] The columns' least widths: the lap's name, with its note, its number alone; a time.</summary>
    private const double NameWide = 40, NotedWide = 92, NumberWide = 16, TimeWide = 48;

    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

    /// <summary>[S-21555] A new card's size, its title bar's band counted.</summary>
    public static WidgetSizing Sizing(StopwatchConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(NaturalWidth, NaturalHeight - HeadLayout.NaturalBand), config.Head);
    }

    /// <summary>[S-4603] The total as it reads now: whole seconds while it runs, the tenth when stopped under an hour.</summary>
    public static string Total(Locale locale, StopwatchState state, TimeSpan now)
    {
        var elapsed = state.Elapsed(now);
        return Time(locale, elapsed, state.Phase == StopwatchPhase.Paused);
    }

    /// <summary>[S-21555] The widest the figure gets before its next form: "88:88", "8:88:88" from an hour, "88:88:88" from ten, "88:88.8" stopped under an hour.</summary>
    public static string Widest(StopwatchState state, TimeSpan now)
    {
        var elapsed = state.Elapsed(now);
        return elapsed >= 10 * Hour ? "88:88:88" : elapsed >= Hour ? "8:88:88" : state.Phase == StopwatchPhase.Paused ? "88:88.8" : "88:88";
    }

    /// <summary>
    /// What the frame shows at <paramref name="now"/>; the three actions are the view's. <paramref name="titled"/>: the title bar says
    /// <see cref="Aside"/>; where it does not (no room, no bar) the lap's line under the figure says that the stopwatch is paused.
    /// </summary>
    public static TimeShown Shown(Locale locale, StopwatchConfig config, StopwatchState state, TimeSpan now, Action toggle, Action lap, Action reset, bool titled = false)
    {
        ArgumentNullException.ThrowIfNull(config);
        var elapsed = state.Elapsed(now);
        var laps = StopwatchLaps.Of(state, now);
        var figure = Total(locale, state, now);
        var (one, two) = (ShortSpan.One(locale, elapsed), ShortSpan.Two(locale, elapsed));
        var name = HeadLayout.Title(config.Head.Title, StopwatchStr.Stopwatch_Label.Text(locale));
        var stand = Stand(locale, state);
        var under = Context(locale, state, laps);
        var lapped = laps.Count > 0;
        return new TimeShown
        {
            Name = name,

            // What the figure is, as in the smaller forms: a state is no name.
            ShortName = StopwatchStr.Stopwatch_Total.Text(locale),
            Figure = figure,
            Widest = Widest(state, now),
            Dim = !state.Running,
            Tiny = new TimeWord(one),
            Short = new TimeWord(two),
            Line = new TimePair(new TimeWord(StopwatchStr.Stopwatch_Total.Text(locale)), new TimeWord(two)),
            Mini = new TimePair(new TimeWord(StopwatchStr.Stopwatch_Total.Text(locale)), new TimeWord(two)),
            Context = under,
            RowContext = lapped || state.Running ? null : [stand],
            LineContext = lapped ? null : [stand],
            Facts = Facts(locale, state, laps, titled),
            Actions = Actions(locale, state, toggle, lap, reset),
            Strip = room => !lapped ? TimeStrip.Line(under[^1]) : room.Columns ? null : Strip(locale, state, now, room.Width),
            Rows = lapped ? room => room.Columns || room.CardHeight >= CardForms.Of(TableFrom) ? TimeRows.Own(laps.Count) with { ForStrip = true } : null : null,
        };
    }

    /// <summary>[S-4601] Start, Pause or Resume (the main one while nothing runs), Lap, Reset; greyed in their place where they do nothing.</summary>
    public static IReadOnlyList<TimeAction> Actions(Locale locale, StopwatchState state, Action toggle, Action lap, Action reset) =>
    [
        new(state.Running ? Glyphs.Pause : Glyphs.Play, (state.Running ? StopwatchStr.Stopwatch_Pause : state.Idle ? StopwatchStr.Stopwatch_Start : StopwatchStr.Stopwatch_Resume).Text(locale), toggle) { Main = !state.Running },
        new(Glyphs.Flag, StopwatchStr.Stopwatch_Lap.Text(locale), lap) { Enabled = state.CanLap },
        new(Glyphs.Reset, StopwatchStr.Stopwatch_Reset.Text(locale), reset) { Enabled = state.CanReset },
    ];

    /// <summary>[S-21557] The table's columns in a box <paramref name="width"/> wide: the lap, its bar, its time, the total; under a column's narrow width its number, bar and time.</summary>
    public static IReadOnlyList<TableColumn> Columns(Locale locale, double width)
    {
        var narrow = width < CardForms.Of(TimeFrameLayout.NarrowColumn);
        var time = new TableColumn(ColumnRoom.Longest, TimeWide, End: true, Heading: StopwatchStr.Stopwatch_Time.Text(locale));
        var name = new TableColumn(ColumnRoom.Longest, narrow ? NumberWide : width >= CardForms.Of(NotedFrom) ? NotedWide : NameWide, Heading: StopwatchStr.Stopwatch_Lap.Text(locale));
        var bar = new TableColumn(ColumnRoom.Rest, Look: ColumnLook.Bar);
        return narrow ? [name, bar, time] : [name, bar, time, new TableColumn(ColumnRoom.Longest, TimeWide, ColumnLook.Second, End: true, Heading: StopwatchStr.Stopwatch_Total.Text(locale))];
    }

    /// <summary>[S-21557] A row a lap, the one under way on top.</summary>
    public static IReadOnlyList<TableRow> Rows(Locale locale, StopwatchState state, TimeSpan now, double width)
    {
        var narrow = width < CardForms.Of(TimeFrameLayout.NarrowColumn);
        var noted = width >= CardForms.Of(NotedFrom);
        return
        [
            .. StopwatchLaps.Of(state, now).Select(lap =>
            {
                var name = narrow ? LocaleFormat.Integer(locale, lap.Number) : Lap(locale, lap.Number);
                var note = !noted ? string.Empty : lap.Mark switch
                {
                    LapMark.Fastest => StopwatchStr.Stopwatch_Fastest.Text(locale),
                    LapMark.Slowest => StopwatchStr.Stopwatch_Slowest.Text(locale),
                    _ => string.Empty,
                };
                var cells = new List<TableCell> { new(name, note), TableCell.Bar(lap.Share, past: !lap.Running), new(Length(locale, lap, state)) };
                if (!narrow)
                {
                    cells.Add(new TableCell(Time(locale, lap.Total, !lap.Running || state.Phase == StopwatchPhase.Paused)));
                }

                return new TableRow(RowTone.Normal, cells);
            }),
        ];
    }

    /// <summary>[S-21555] The state in a word: "Running", "Paused", "Ready".</summary>
    public static string Stand(Locale locale, StopwatchState state)
        => (state.Running ? StopwatchStr.Stopwatch_Running : state.Idle ? StopwatchStr.Stopwatch_Ready : StopwatchStr.Stopwatch_Paused).Text(locale);

    /// <summary>[S-21555] After the title: "paused", else nothing; before the first lap the card says it under the figure.</summary>
    public static string Aside(Locale locale, StopwatchState state)
        => state.Phase == StopwatchPhase.Paused && state.Splits.Length > 0 ? StopwatchStr.Stopwatch_Aside_Paused.Text(locale) : string.Empty;

    private static IReadOnlyList<string> Context(Locale locale, StopwatchState state, IReadOnlyList<StopwatchLap> laps)
    {
        if (laps.Count == 0)
        {
            return [(state.Phase == StopwatchPhase.Paused ? StopwatchStr.Stopwatch_Paused : StopwatchStr.Stopwatch_NoLaps).Text(locale)];
        }

        var n = LocaleFormat.Integer(locale, laps[0].Number);
        var time = Length(locale, laps[0], state);
        return state.Running
            ? [StopwatchStr.Stopwatch_LapTime.Format(locale, ("n", n), ("time", time)), Lap(locale, laps[0].Number)]
            : [StopwatchStr.Stopwatch_PausedLapTime.Format(locale, ("n", n), ("time", time)), PausedLap(locale, laps[0].Number), StopwatchStr.Stopwatch_Paused.Text(locale)];
    }

    private static IReadOnlyList<TimeFact> Facts(Locale locale, StopwatchState state, IReadOnlyList<StopwatchLap> laps, bool titled)
        => StopwatchLaps.Average(state) is { } average && laps.Count > 0
            ? [new(state.Phase == StopwatchPhase.Paused && !titled ? PausedLap(locale, laps[0].Number) : Lap(locale, laps[0].Number), Length(locale, laps[0], state)), new(StopwatchStr.Stopwatch_Average.Text(locale), Time(locale, average, tenths: true))]
            : [];

    private static TimeStrip Strip(Locale locale, StopwatchState state, TimeSpan now, double width)
    {
        var laps = StopwatchLaps.Segments(state, now, width, TimeStripLayout.Gap);
        return new TimeStrip(
            [.. laps.Select(s => new TimeSegment(s.Share, s.Running ? TimeTone.Now : TimeTone.Past))],
            [new TimeLabels(TimeLabelsAt.Middle, [.. laps.Select(s => new TimeLabel(s.Numbered ? LocaleFormat.Integer(locale, s.Number) : string.Empty, s.Running ? ColourRole.TextPrimary : ColourRole.TextSecondary))])]);
    }

    /// <summary>A lap's length: with its tenth once it stands.</summary>
    private static string Length(Locale locale, StopwatchLap lap, StopwatchState state)
        => Time(locale, lap.Length, !lap.Running || state.Phase == StopwatchPhase.Paused);

    private static string Lap(Locale locale, int number) => StopwatchStr.Stopwatch_LapNumber.Format(locale, ("n", LocaleFormat.Integer(locale, number)));

    private static string PausedLap(Locale locale, int number) => StopwatchStr.Stopwatch_PausedLap.Format(locale, ("n", LocaleFormat.Integer(locale, number)));

    /// <summary>[S-4603] From an hour never a tenth.</summary>
    private static string Time(Locale locale, TimeSpan time, bool tenths)
        => LocaleFormat.Digits(locale, StopwatchText.Time(time, tenths && time < Hour, LocaleFormat.DecimalSeparator(locale)));
}
