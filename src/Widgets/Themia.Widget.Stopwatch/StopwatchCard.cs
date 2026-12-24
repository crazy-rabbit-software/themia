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
/// laps as a strip and, where the card has the room, the taken ones in a table. Pure.
/// </summary>
public static class StopwatchCard
{
    /// <summary>[S-21555] A new card: the title bar, the total with its facts, the strip.</summary>
    public const double NaturalWidth = 300, NaturalHeight = 130;

    /// <summary>[S-21557] The table from which each lap has a bar too: the strip over it draws their lengths already.</summary>
    public const double BarsFrom = 340;

    /// <summary>[S-21557] The columns' least widths: the lap's name with its note, a time.</summary>
    private const double NotedWide = 92, TimeWide = 48;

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

    /// <summary>[S-21559] The width the figure holds: an hour's, as wide as the tenth of a stopped one, so neither Pause nor the first hour moves a part; a digit more from ten hours.</summary>
    public static string Widest(StopwatchState state, TimeSpan now) => state.Elapsed(now) >= 10 * Hour ? "88:88:88" : "8:88:88";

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
        var phases = new Lazy<IReadOnlyList<TimeShown>>(() => Phases(locale, name, Widest(state, now), laps.Count));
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
            Strip = room => lapped ? Strip(locale, state, now, room.Width) : TimeStrip.Line(under[^1]),

            // The lap under way stands beside the figure: the table has the others.
            Rows = lapped ? _ => TimeRows.Own(laps.Count - 1) : null,
            Phases = () => phases.Value,
        };
    }

    /// <summary>[S-21559] The words of every state at their widest: before a lap and with laps, running and paused, a lap past an hour.</summary>
    private static IReadOnlyList<TimeShown> Phases(Locale locale, string name, string widest, int laps)
    {
        var number = laps < 10 ? 8 : laps < 100 ? 88 : 888;
        var n = LocaleFormat.Integer(locale, number);
        var time = LocaleFormat.Digits(locale, "8:88:88");
        var average = new TimeFact(StopwatchStr.Stopwatch_Average.Text(locale), time);
        var paused = StopwatchStr.Stopwatch_Paused.Text(locale);
        return
        [
            .. new[] { StopwatchStr.Stopwatch_Running, StopwatchStr.Stopwatch_Ready, StopwatchStr.Stopwatch_Paused }.Select(stand => Phase([stand.Text(locale)], [])),
            Phase([StopwatchStr.Stopwatch_LapTime.Format(locale, ("n", n), ("time", time)), Lap(locale, number)], [new TimeFact(Lap(locale, number), time), average]),
            Phase([StopwatchStr.Stopwatch_PausedLapTime.Format(locale, ("n", n), ("time", time)), PausedLap(locale, number), paused], [new TimeFact(PausedLap(locale, number), time), average]),
        ];

        TimeShown Phase(IReadOnlyList<string> says, IReadOnlyList<TimeFact> facts)
        {
            var word = new TimeWord(string.Empty);
            return new TimeShown
            {
                Name = name,
                ShortName = StopwatchStr.Stopwatch_Total.Text(locale),
                Figure = widest,
                Widest = widest,
                Tiny = word,
                Short = word,
                Line = new TimePair(new TimeWord(StopwatchStr.Stopwatch_Total.Text(locale)), word),
                Mini = new TimePair(new TimeWord(StopwatchStr.Stopwatch_Total.Text(locale)), word),
                Context = says,
                Facts = facts,
                Actions = Actions(locale, StopwatchState.None, () => { }, () => { }, () => { }),
                Strip = facts.Count > 0 ? _ => new TimeStrip([.. Enumerable.Repeat(new TimeSegment(1), StopwatchLaps.MostSegments)], []) : _ => TimeStrip.Line(StopwatchStr.Stopwatch_NoLaps.Text(locale)),
                Rows = facts.Count > 0 ? _ => TimeRows.Own(1) : null,
            };
        }
    }

    /// <summary>[S-4601] Start, Pause or Resume (the main one while nothing runs), Lap, Reset; greyed in their place where they do nothing.</summary>
    public static IReadOnlyList<TimeAction> Actions(Locale locale, StopwatchState state, Action toggle, Action lap, Action reset) =>
    [
        new(state.Running ? Glyphs.Pause : Glyphs.Play, (state.Running ? StopwatchStr.Stopwatch_Pause : state.Idle ? StopwatchStr.Stopwatch_Start : StopwatchStr.Stopwatch_Resume).Text(locale), toggle) { Main = !state.Running },
        new(Glyphs.Flag, StopwatchStr.Stopwatch_Lap.Text(locale), lap) { Enabled = state.CanLap },
        new(Glyphs.Reset, StopwatchStr.Stopwatch_Reset.Text(locale), reset) { Enabled = state.CanReset },
    ];

    /// <summary>[S-21557] The table's columns in a box <paramref name="width"/> wide: the lap, its bar where there is room, its time, and but for a column's narrow width the total.</summary>
    public static IReadOnlyList<TableColumn> Columns(Locale locale, double width)
    {
        var barred = Barred(width);
        List<TableColumn> columns = [new(barred ? ColumnRoom.Longest : ColumnRoom.Rest, NotedWide, Heading: StopwatchStr.Stopwatch_Lap.Text(locale))];
        if (barred)
        {
            columns.Add(new TableColumn(ColumnRoom.Rest, Look: ColumnLook.Bar));
        }

        columns.Add(new TableColumn(ColumnRoom.Longest, TimeWide, End: true, Heading: StopwatchStr.Stopwatch_Time.Text(locale)));
        if (!Narrow(width))
        {
            columns.Add(new TableColumn(ColumnRoom.Longest, TimeWide, ColumnLook.Second, End: true, Heading: StopwatchStr.Stopwatch_Total.Text(locale)));
        }

        return columns;
    }

    /// <summary>[S-21557] A row a taken lap, the last one on top: the one under way is what the card says over them.</summary>
    public static IReadOnlyList<TableRow> Rows(Locale locale, StopwatchState state, TimeSpan now, double width) =>
    [
        .. StopwatchLaps.Of(state, now).Where(l => !l.Running).Select(lap =>
        {
            var note = lap.Mark switch
            {
                LapMark.Fastest => StopwatchStr.Stopwatch_Fastest.Text(locale),
                LapMark.Slowest => StopwatchStr.Stopwatch_Slowest.Text(locale),
                _ => string.Empty,
            };
            List<TableCell> cells = [new(Lap(locale, lap.Number), note)];
            if (Barred(width))
            {
                cells.Add(TableCell.Bar(lap.Share, past: true));
            }

            cells.Add(new TableCell(Time(locale, lap.Length, tenths: true)));
            if (!Narrow(width))
            {
                cells.Add(new TableCell(Time(locale, lap.Total, tenths: true)));
            }

            return new TableRow(RowTone.Normal, cells);
        }),
    ];

    private static bool Barred(double width) => width >= CardForms.Of(BarsFrom);

    private static bool Narrow(double width) => width < CardForms.Of(TimeFrameLayout.NarrowColumn);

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
