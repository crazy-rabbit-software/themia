using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Widget.Pomodoro;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21560]..[S-21563] The Pomodoro's lines, each a whole pattern of its own. A list of wordings is longest first: the
/// card takes the first that fits whole, or none. A focus phase always says its round, so it is never taken for the focus session.
/// </summary>
public static class PomodoroWords
{
    /// <summary>[S-21560] The phase's name in the title bar, beside the round: "Focus", "Short break", or the person's own.</summary>
    public static string Name(Locale locale, PomodoroPlan plan) => PomodoroCycle.Label(locale, plan.Current);

    /// <summary>[S-21560] "2 of 4" beside the name; empty in a break.</summary>
    public static string Round(Locale locale, PomodoroPlan plan) => plan.Round is { } round
        ? PomodoroStr.Pomodoro_Round_Of.Format(locale, ("index", LocaleFormat.Integer(locale, round.Number)), ("count", LocaleFormat.Integer(locale, round.Count)))
        : string.Empty;

    /// <summary>[S-21560] The name on one line, longest first: "Focus 2 of 4", "Focus 2"; a break "Short break", "Break".</summary>
    public static IReadOnlyList<string> Names(Locale locale, PomodoroPlan plan)
    {
        var name = Name(locale, plan);
        if (plan.Round is { } round)
        {
            var index = LocaleFormat.Integer(locale, round.Number);
            return
            [
                PomodoroStr.Pomodoro_Round_Full.Format(locale, ("phase", name), ("index", index), ("count", LocaleFormat.Integer(locale, round.Count))),
                PomodoroStr.Pomodoro_Round_Short.Format(locale, ("phase", name), ("index", index)),
            ];
        }

        return Own(plan.Current) ? [name] : [name, PomodoroStr.Pomodoro_Break.Text(locale)];
    }

    /// <summary>[S-21560] The name in the narrowest line, which has no room for the round: "Focus", "Break".</summary>
    public static string Least(Locale locale, PomodoroPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.Round is null ? Names(locale, plan)[^1] : Name(locale, plan);
    }

    /// <summary>[S-21561] [S-21563] The line under the name: what comes when ("Short break at 10:51 AM"), or that it stands and what comes then ("Paused, then short break").</summary>
    public static IReadOnlyList<string> Context(Locale locale, PomodoroPlan plan, TimeZoneInfo zone)
    {
        if (plan.Ends is not { } ends)
        {
            return [Then(locale, plan), Standing(locale, plan)];
        }

        var time = Clock(locale, ends, zone);
        var until = PomodoroStr.Pomodoro_To.Format(locale, ("time", time));
        return plan.Next switch
        {
            null => [PomodoroStr.Pomodoro_DoneAt.Format(locale, ("time", time)), until],
            { } next when next.Kind != PomodoroPhaseKind.Focus && !Own(next) =>
                [At(PomodoroCycle.Label(locale, next)), At(PomodoroStr.Pomodoro_Break.Text(locale)), until],
            { } next => [At(PomodoroCycle.Label(locale, next)), until],
        };

        string At(string phase) => PomodoroStr.Pomodoro_PhaseAt.Format(locale, ("phase", phase), ("time", time));
    }

    /// <summary>
    /// [S-21561] [S-21563] The two facts: when it ends (or that it stands) and what comes next. [S-21569] <paramref name="titled"/>: the title
    /// bar says the phase and its round; without one the first fact does ("Focus 2 of 4", "to 10:51 AM").
    /// </summary>
    public static IReadOnlyList<(string Label, string Value)> Facts(Locale locale, PomodoroPlan plan, TimeZoneInfo zone, bool titled = true) =>
    [
        (titled, plan.Ends) switch
        {
            (true, { } ends) => (PomodoroStr.Pomodoro_Fact_Ends.Text(locale), Clock(locale, ends, zone)),
            (true, null) => (PomodoroStr.Pomodoro_Fact_Timer.Text(locale), Standing(locale, plan)),
            (false, { } ends) => (Names(locale, plan)[0], PomodoroStr.Pomodoro_To.Format(locale, ("time", Clock(locale, ends, zone)))),
            (false, null) => (Names(locale, plan)[0], Standing(locale, plan)),
        },
        (PomodoroStr.Pomodoro_Fact_Next.Text(locale), plan.Next is { } next ? PomodoroCycle.Label(locale, next) : PomodoroStr.Pomodoro_Done.Text(locale)),
    ];

    /// <summary>[S-21561] Under the strip's start: "1h 24m left in the cycle"; under a minute it says one, as it still runs.</summary>
    public static string CycleLeft(Locale locale, PomodoroPlan plan)
        => PomodoroStr.Pomodoro_CycleLeft.Format(locale, ("time", Formatting.Duration(locale, TimeSpan.FromMinutes(Math.Max(1, (long)plan.CycleLeft.TotalMinutes)))));

    /// <summary>[S-21561] Under the strip's end, beside what is left: "ends 12:06 PM"; empty while it stands.</summary>
    public static string CycleEnds(Locale locale, PomodoroPlan plan, TimeZoneInfo zone)
        => plan.CycleEnds is { } ends ? PomodoroStr.Pomodoro_CycleEnds_Beside.Format(locale, ("time", Clock(locale, ends, zone))) : string.Empty;

    /// <summary>[S-21561] The one line under a strip too narrow for two: "Cycle ends 12:06 PM", or what is left while it stands.</summary>
    public static string CycleAlone(Locale locale, PomodoroPlan plan, TimeZoneInfo zone)
        => plan.CycleEnds is { } ends ? PomodoroStr.Pomodoro_CycleEnds_Alone.Format(locale, ("time", Clock(locale, ends, zone))) : CycleLeft(locale, plan);

    /// <summary>[S-21562] A row's length, in the app's one wording: "25m".</summary>
    public static string Minutes(Locale locale, PlannedPhase phase) => Formatting.Duration(locale, TimeSpan.FromSeconds(phase.Seconds));

    private static string Standing(Locale locale, PomodoroPlan plan)
        => (plan.Ready ? PomodoroStr.Pomodoro_Ready : PomodoroStr.Pomodoro_Paused).Text(locale);

    // A phase's word inside a sentence is a pattern of its own: a language decides itself about its case and its article.
    private static string Then(Locale locale, PomodoroPlan plan)
    {
        var ready = plan.Ready;
        return plan.Next switch
        {
            null => (ready ? PomodoroStr.Pomodoro_Ready_Last : PomodoroStr.Pomodoro_Paused_Last).Text(locale),
            { } next when Own(next) => (ready ? PomodoroStr.Pomodoro_Ready_Named : PomodoroStr.Pomodoro_Paused_Named).Format(locale, ("phase", PomodoroCycle.Label(locale, next))),
            { Kind: PomodoroPhaseKind.ShortBreak } => (ready ? PomodoroStr.Pomodoro_Ready_ShortBreak : PomodoroStr.Pomodoro_Paused_ShortBreak).Text(locale),
            { Kind: PomodoroPhaseKind.LongBreak } => (ready ? PomodoroStr.Pomodoro_Ready_LongBreak : PomodoroStr.Pomodoro_Paused_LongBreak).Text(locale),
            _ => (ready ? PomodoroStr.Pomodoro_Ready_Focus : PomodoroStr.Pomodoro_Paused_Focus).Text(locale),
        };
    }

    private static bool Own(PomodoroPhaseSpec phase) => !string.IsNullOrWhiteSpace(phase.Name);

    public static string Clock(Locale locale, DateTimeOffset at, TimeZoneInfo zone)
        => LocaleFormat.Time(locale, TimeZoneInfo.ConvertTime(at, zone).DateTime);
}
