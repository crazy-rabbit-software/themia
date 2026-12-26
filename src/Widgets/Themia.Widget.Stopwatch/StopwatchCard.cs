using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Widget.Stopwatch;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21555] What the stopwatch says on the timers' card ([S-21510]): the total in the title bar, the lap under way with the buttons under it, a column a
/// lap as the bar. Pure.
/// </summary>
public static class StopwatchCard
{
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

    /// <summary>[S-21554] What the one column of a stopwatch without a lap grows to its full height in.</summary>
    private static readonly TimeSpan First = TimeSpan.FromMinutes(1);

    /// <summary>[S-4603] The total as it reads now: whole seconds while it runs, the tenth when stopped under an hour.</summary>
    public static string Total(Locale locale, StopwatchState state, TimeSpan now) => Time(locale, state.Elapsed(now), state.Phase == StopwatchPhase.Paused);

    /// <summary>What the card shows at <paramref name="now"/>; the three actions are the view's.</summary>
    public static TimeShown Shown(Locale locale, StopwatchState state, TimeSpan now, Action toggle, Action lap, Action reset)
    {
        var elapsed = state.Elapsed(now);
        var figure = Total(locale, state, now);
        return new TimeShown
        {
            Names = [StopwatchStr.Stopwatch_Label.Text(locale)],
            Figure = figure,

            // Under ten minutes it holds the digit to come.
            Widest = figure.Length < 5 ? "88:88" : null,
            Role = state.Running ? ColourRole.TextPrimary : ColourRole.TextSecondary,
            Short = [ShortSpan.Two(locale, elapsed), ShortSpan.One(locale, elapsed)],
            Line = Line(locale, state, StopwatchLaps.Of(state, now)),
            Actions = Actions(locale, state, toggle, lap, reset),
            Bar = Laps(state, now),
        };
    }

    /// <summary>[S-4601] Start, Pause or Resume (the main one), Lap, Reset; greyed in their place where they do nothing.</summary>
    public static IReadOnlyList<TimeAction> Actions(Locale locale, StopwatchState state, Action toggle, Action lap, Action reset) =>
    [
        new(state.Running ? Glyphs.Pause : Glyphs.Play, (state.Running ? StopwatchStr.Stopwatch_Pause : state.Idle ? StopwatchStr.Stopwatch_Start : StopwatchStr.Stopwatch_Resume).Text(locale), toggle) { Main = true, InBar = true },
        new(Glyphs.Flag, StopwatchStr.Stopwatch_Lap.Text(locale), lap) { Enabled = state.CanLap, InBar = state.Running || state.Idle },
        new(Glyphs.Reset, StopwatchStr.Stopwatch_Reset.Text(locale), reset) { Enabled = state.CanReset, InBar = !state.Running && !state.Idle },
    ];

    /// <summary>[S-21554] A column a lap, the last <see cref="StopwatchLaps.MostShown"/>, as high as the lap is long against the longest, the finished ones faded; before the first lap one that grows for a minute.</summary>
    public static TimeBar Laps(StopwatchState state, TimeSpan now)
    {
        var laps = StopwatchLaps.Of(state, now);
        IEnumerable<TimeBlock> columns = laps.Count > 0 ? laps.Take(StopwatchLaps.MostShown).Reverse().Select(l => new TimeBlock(1, l.Share) { Strength = l.Running ? 1 : FamilyShape.SecondShade })
            : state.Idle ? []
            : [new TimeBlock(1, Math.Min(1, state.Elapsed(now) / First))];
        return new TimeBar([.. columns]) { Columns = StopwatchLaps.MostShown };
    }

    private static IReadOnlyList<string> Line(Locale locale, StopwatchState state, IReadOnlyList<StopwatchLap> laps)
    {
        if (laps.Count == 0)
        {
            return [(state.Phase == StopwatchPhase.Paused ? StopwatchStr.Stopwatch_Paused : StopwatchStr.Stopwatch_NoLaps).Text(locale)];
        }

        var n = LocaleFormat.Integer(locale, laps[0].Number);
        var time = Time(locale, laps[0].Length, state.Phase == StopwatchPhase.Paused);
        return state.Running
            ? [StopwatchStr.Stopwatch_LapTime.Format(locale, ("n", n), ("time", time)), StopwatchStr.Stopwatch_LapNumber.Format(locale, ("n", n))]
            : [StopwatchStr.Stopwatch_PausedLapTime.Format(locale, ("n", n), ("time", time)), StopwatchStr.Stopwatch_PausedLap.Format(locale, ("n", n)), StopwatchStr.Stopwatch_Paused.Text(locale)];
    }

    /// <summary>[S-4603] From an hour never a tenth.</summary>
    private static string Time(Locale locale, TimeSpan time, bool tenths)
        => LocaleFormat.Digits(locale, StopwatchText.Time(time, tenths && time < Hour, LocaleFormat.DecimalSeparator(locale)));
}
