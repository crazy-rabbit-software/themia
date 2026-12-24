using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Widget.Pomodoro;

namespace Themia.Core.Widgets;

/// <summary>[S-21566] What the pomodoro's buttons do; the view's.</summary>
public sealed record PomodoroActs(Action Toggle, Action Shorter, Action Longer, Action Reset, Action Skip);

/// <summary>
/// [S-21566] [S-21567] What the pomodoro hands the timers' frame: the time left as its figure, the round in its title, when the phase ends and
/// what comes next beside it, the cycle as its strip, the phases to come as its rows. Pure.
/// </summary>
public static class PomodoroCard
{
    /// <summary>[S-21566] A new card: the title bar, the figure with its facts, the cycle's strip.</summary>
    public const double NaturalWidth = 300, NaturalHeight = 130;

    /// <summary>[S-21562] The list's columns' least widths: the start, the length.</summary>
    private const double StartWide = 56, MinutesWide = 40;

    public static WidgetSizing Sizing(PomodoroConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(NaturalWidth, NaturalHeight - HeadLayout.NaturalBand), config.Head);
    }

    /// <summary>[S-1466] The widest time a phase of the cycle can show, "88:88" at least: neither a tick nor a new phase moves the figure to another step.</summary>
    public static string Widest(PomodoroPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var longest = plan.Phases.Select(PomodoroCycle.Seconds).Append(plan.Length).Append(PomodoroConfig.FocusMinutes * 60).Max();
        return FigureTemplateOf(PomodoroCycle.Clock(longest));
    }

    /// <summary>[S-21569] Whether the phase and its round stand over the figure: in the title bar, or as the name of a card too small for one. Else the facts say them.
    /// The lengths are the whole card's, compared to the nearest whole one: an arranged length is rounded to the display's pixels.</summary>
    public static bool Titled(bool bar, double width, double height) => bar || Math.Round(width) < TimeFrameLayout.PanelWidth || Math.Round(height) < TimeFrameLayout.PanelHeight;

    /// <summary>What the frame shows. <paramref name="titled"/>: <see cref="Titled"/>.</summary>
    public static TimeShown Shown(Locale locale, PomodoroPlan plan, TimeZoneInfo zone, PomodoroActs acts, bool titled = true)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var phases = new Lazy<IReadOnlyList<TimeShown>>(() => [.. Phases(plan, zone).Select(p => One(locale, p, zone, acts, titled))]);
        return One(locale, plan, zone, acts, titled) with { Phases = () => phases.Value };
    }

    /// <summary>[S-21569] Every phase of the cycle, running, paused and ready, with times as wide as the clock's get.</summary>
    private static IEnumerable<PomodoroPlan> Phases(PomodoroPlan plan, TimeZoneInfo zone)
    {
        // Late in the evening: two digits for the hour in either clock.
        var late = new DateTime(2026, 12, 23, 22, 48, 0, DateTimeKind.Unspecified);
        var ends = new DateTimeOffset(late, zone.GetUtcOffset(late));
        foreach (var index in Enumerable.Range(0, plan.Phases.Count))
        {
            var seconds = PomodoroCycle.Seconds(plan.Phases[index]);
            yield return plan with { Index = index, Remaining = seconds, Length = seconds, Ends = ends };
            yield return plan with { Index = index, Remaining = seconds, Length = seconds, Ends = null };
            yield return plan with { Index = index, Remaining = Math.Max(0, seconds - 1), Length = seconds, Ends = null };
        }
    }

    private static TimeShown One(Locale locale, PomodoroPlan plan, TimeZoneInfo zone, PomodoroActs acts, bool titled)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(acts);
        var left = TimeSpan.FromSeconds(plan.Remaining);
        var names = PomodoroWords.Names(locale, plan);
        var context = PomodoroWords.Context(locale, plan, zone);
        var two = new TimeWord(ShortSpan.Two(locale, left));
        IReadOnlyList<TimeSegment> cycle = [.. plan.Sections().Select(Segment)];
        return new TimeShown
        {
            Name = names[0],
            ShortName = names[^1],
            LineName = names[^1],
            Figure = LocaleFormat.Digits(locale, PomodoroCycle.Clock(plan.Remaining)),
            Widest = Widest(plan),
            Dim = !plan.Running,
            Tiny = new TimeWord(ShortSpan.One(locale, left)),
            Short = two,
            Line = new TimePair(new TimeWord(PomodoroWords.Least(locale, plan)), two),
            Mini = new TimePair(new TimeWord(names[^1]), two),

            // Under a figure with no name over it one line would say what is next and not what is now: the facts stay.
            Context = titled ? context : [],
            LineContext = [context[^1]],
            Facts = [.. PomodoroWords.Facts(locale, plan, zone, titled).Select(f => new TimeFact(f.Label, f.Value))],
            Actions = [.. Actions(locale, plan, acts).Select(a => a.Action)],
            Strip = _ => new TimeStrip(cycle, Labels(locale, plan, zone)),
            Foot = cycle,
            Rows = plan.After() is { Count: > 0 } after ? _ => TimeRows.Own(after.Count, headed: false) : null,
        };
    }

    /// <summary>[S-21566] The face's three: Start or Pause (the main one while it stands), Reset, Skip.</summary>
    public static IReadOnlyList<(ControlKey Key, TimeAction Action)> Actions(Locale locale, PomodoroPlan plan, PomodoroActs acts)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(acts);
        return
        [
            (ControlKey.Toggle, new TimeAction(plan.Running ? Glyphs.Pause : Glyphs.Play, (plan.Running ? PomodoroStr.WidgetsC_Pomodoro_Pause : PomodoroStr.WidgetsC_Pomodoro_Start).Text(locale), acts.Toggle) { Main = !plan.Running }),
            (ControlKey.Reset, new TimeAction(Glyphs.Reset, PomodoroStr.Pomodoro_Reset.Text(locale), acts.Reset)),
            (ControlKey.Next, new TimeAction(Glyphs.Next, PomodoroStr.WidgetsC_Pomodoro_Skip.Text(locale), acts.Skip)),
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

    /// <summary>[S-21562] The list in the room the frame gave it: its start, the phase, its length (not in a narrow box); a list with no start in it has no such column.</summary>
    public static (IReadOnlyList<TableColumn> Columns, IReadOnlyList<TableRow> Rows) List(Locale locale, PomodoroPlan plan, TimeZoneInfo zone, TimeRowsPlan room)
    {
        ArgumentNullException.ThrowIfNull(plan);

        // One list in every form: what the title, the facts and the strip do not say yet.
        var phases = plan.After();
        var timed = plan.Running;
        var lengths = !room.Narrow;
        List<TableColumn> shape = [new(ColumnRoom.Rest)];
        if (timed)
        {
            shape.Insert(0, new TableColumn(ColumnRoom.Longest, StartWide, ColumnLook.Small));
        }

        if (lengths)
        {
            shape.Add(new TableColumn(ColumnRoom.Longest, MinutesWide, ColumnLook.Small, End: true));
        }

        var rows = phases.Select(phase =>
        {
            List<TableCell> cells = [new(PomodoroCycle.Label(locale, plan.Phases[phase.Index]))];
            if (phase.Starts is { } starts)
            {
                cells.Insert(0, new TableCell(PomodoroWords.Clock(locale, starts, zone)));
            }

            if (lengths)
            {
                cells.Add(new TableCell(PomodoroWords.Minutes(locale, phase)));
            }

            return new TableRow(RowTone.Normal, cells);
        });
        return (shape, [.. rows]);
    }

    private static TimeSegment Segment(PomodoroSection section) => new(section.Share, section.Stand switch { PhaseStand.Done => TimeTone.Past, PhaseStand.Now => TimeTone.Now, _ => TimeTone.Ahead }, section.Fill);

    /// <summary>[S-21561] Under the strip: what is left of the cycle and when it ends, or in a narrow card its end alone; without the clock while it stands.</summary>
    private static IReadOnlyList<TimeLabels> Labels(Locale locale, PomodoroPlan plan, TimeZoneInfo zone)
    {
        var left = new TimeLabel(PomodoroWords.CycleLeft(locale, plan));
        var alone = new TimeLabels(TimeLabelsAt.Ends, [new TimeLabel(PomodoroWords.CycleAlone(locale, plan, zone))]);
        return plan.Running ? [new TimeLabels(TimeLabelsAt.Ends, [left, new TimeLabel(PomodoroWords.CycleEnds(locale, plan, zone))]), alone] : [alone];
    }

    private static string FigureTemplateOf(string clock) => new([.. clock.Select(c => char.IsDigit(c) ? '8' : c)]);
}
