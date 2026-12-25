using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Timers;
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

    /// <summary>[S-21561] [S-21563] The line under the name: what comes when ("Short break at 10:51 AM"), or that it stands and what comes then ("Paused, then short break").</summary>
    public static IReadOnlyList<string> Context(Locale locale, PomodoroPlan plan, TimeZoneInfo zone)
    {
        if (plan.Ends is not { } ends)
        {
            return [Then(locale, plan), Standing(locale, plan)];
        }

        var time = Clock(locale, ends, zone);
        var until = PomodoroStr.Pomodoro_Until.Format(locale, ("time", TimeWords.Bare(time)));
        return plan.Next switch
        {
            null => [PomodoroStr.Pomodoro_DoneAt.Format(locale, ("time", time)), until],
            { } next when next.Kind != PomodoroPhaseKind.Focus && !Own(next) =>
                [At(PomodoroCycle.Label(locale, next)), At(PomodoroStr.Pomodoro_Break.Text(locale)), until],
            { } next => [At(PomodoroCycle.Label(locale, next)), until],
        };

        string At(string phase) => PomodoroStr.Pomodoro_PhaseAt.Format(locale, ("phase", phase), ("time", time));
    }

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
