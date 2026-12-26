using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Widget.Pomodoro;

namespace Themia.Core.Widgets;

/// <summary>[S-21566] What the pomodoro's buttons do; the view's.</summary>
public sealed record PomodoroActs(Action Toggle, Action Shorter, Action Longer, Action Reset, Action Skip);

/// <summary>
/// [S-21566] What the pomodoro says on the timers' card ([S-21510]): the phase with its round and the time left in the title bar, when the next phase comes
/// with the buttons under it, the whole cycle as the bar. Pure.
/// </summary>
public static class PomodoroCard
{
    /// <summary>[S-21565] A break's own colour, how strong it is once past, now and still to come.</summary>
    private const double BreakPast = 0.6, BreakAhead = 0.25;

    /// <summary>[S-1466] The widest time a phase of the cycle can show, "88:88" at least: neither a tick nor a new phase moves the figure to another step.</summary>
    public static string Widest(PomodoroPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var longest = plan.Phases.Select(PomodoroCycle.Seconds).Append(plan.Length).Append(PomodoroConfig.FocusMinutes * 60).Max();
        return FigureTemplateOf(PomodoroCycle.Clock(longest));
    }

    /// <summary>What the card shows.</summary>
    public static TimeShown Shown(Locale locale, PomodoroPlan plan, TimeZoneInfo zone, PomodoroActs acts)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(acts);
        var left = TimeSpan.FromSeconds(plan.Remaining);
        return new TimeShown
        {
            Names = PomodoroWords.Names(locale, plan),
            Titles = [PomodoroWords.Name(locale, plan)],
            Aside = PomodoroWords.Round(locale, plan),
            Figure = LocaleFormat.Digits(locale, PomodoroCycle.Clock(plan.Remaining)),
            Widest = Widest(plan),
            Role = plan.Running ? ColourRole.TextPrimary : ColourRole.TextSecondary,
            Short = [ShortSpan.Two(locale, left), ShortSpan.One(locale, left)],
            Line = PomodoroWords.Context(locale, plan, zone),
            Actions = [.. Actions(locale, plan, acts).Select(a => a.Action)],
            Bar = new TimeBar([.. plan.Sections().Select((section, i) => Block(section, plan.Phases[i].Kind == PomodoroPhaseKind.Focus))]),
        };
    }

    /// <summary>[S-21566] The face's three: Start or Pause (the main one), Reset, Skip.</summary>
    public static IReadOnlyList<(ControlKey Key, TimeAction Action)> Actions(Locale locale, PomodoroPlan plan, PomodoroActs acts)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(acts);
        return
        [
            (ControlKey.Toggle, new TimeAction(plan.Running ? Glyphs.Pause : Glyphs.Play, (plan.Running ? PomodoroStr.WidgetsC_Pomodoro_Pause : PomodoroStr.WidgetsC_Pomodoro_Start).Text(locale), acts.Toggle) { Main = true, InBar = true }),
            (ControlKey.Reset, new TimeAction(Glyphs.Reset, PomodoroStr.Pomodoro_Reset.Text(locale), acts.Reset)),
            (ControlKey.Next, new TimeAction(Glyphs.Next, PomodoroStr.WidgetsC_Pomodoro_Skip.Text(locale), acts.Skip) { InBar = true }),
        ];
    }

    /// <summary>[S-8111] The menu's two more: five minutes shorter, longer; greyed where they do nothing.</summary>
    public static IReadOnlyList<TimeAction> Nudges(Locale locale, PomodoroPlan plan, PomodoroActs acts)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(acts);
        var state = new PomodoroState(plan.Index, plan.Remaining);
        return
        [
            new(Glyphs.Minus, PomodoroStr.Pomodoro_Shorter.Text(locale), acts.Shorter) { Enabled = PomodoroNudge.Can(state, plan.Length, -1) },
            new(Glyphs.Add, PomodoroStr.Pomodoro_Longer.Text(locale), acts.Longer) { Enabled = PomodoroNudge.Can(state, plan.Length, +1) },
        ];
    }

    /// <summary>[S-21565] A focus phase in the accent, faded once past, a break green, dim while it is to come: which is which shows without a word.</summary>
    private static TimeBlock Block(PomodoroSection section, bool focus)
    {
        var now = section.Stand == PhaseStand.Now;
        return focus
            ? new TimeBlock(section.Share, section.Fill) { Strength = now ? 1 : FamilyShape.SecondShade }
            : new TimeBlock(section.Share, section.Fill) { Role = ColourRole.Gain, Strength = now ? 1 : BreakPast, Ground = ColourRole.Gain, GroundStrength = BreakAhead };
    }

    private static string FigureTemplateOf(string clock) => new([.. clock.Select(c => char.IsDigit(c) ? '8' : c)]);
}
