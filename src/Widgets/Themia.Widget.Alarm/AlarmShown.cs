using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;

namespace Themia.Widget.Alarm;

/// <summary>What the alarm's buttons do.</summary>
public readonly record struct AlarmActs(Action Toggle, Action Snooze, Action Dismiss);

/// <summary>
/// [S-21520] What an alarm says on the timers' card ([S-21510]): its time in the title bar, when it rings next and how long that is with its switch
/// under it, its week as the bar; switched off no next ring is made up; ringing its two answers fill the card. Pure.
/// </summary>
public static class AlarmShown
{
    /// <summary>The bell, and the glyph of Dismiss.</summary>
    private const string Bell = "\uEA8F", Close = "\uE711";

    /// <param name="first">The day the region's week starts on.</param>
    public static TimeShown Of(Locale locale, AlarmConfig config, AlarmStatus status, DateTime utc, TimeZoneInfo zone, DayOfWeek first, AlarmActs acts)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(zone);
        var plan = config.Plan;
        var time = AlarmWords.Time(locale, plan);
        var name = AlarmWords.Name(locale, config);
        return status.Phase switch
        {
            AlarmPhase.Ringing => Ringing(locale, config, name, time, acts),
            AlarmPhase.Snoozed when status.Until is { } until => Snoozed(locale, plan, name, time, Wall(until, zone), first, acts),
            AlarmPhase.Off => Off(locale, plan, name, time, first) with { Actions = [Switch(locale, name, false, acts)] },
            _ => Set(locale, plan, name, time, status.Next ?? AlarmSchedule.Next(plan, utc, zone), utc, zone, first) with { Actions = [Switch(locale, name, true, acts)] },
        };
    }

    private static DateTime Wall(DateTime utc, TimeZoneInfo zone) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);

    private static TimeAction Switch(Locale locale, string name, bool on, AlarmActs acts)
        => new(Bell, (on ? AlarmStr.Alarm_SwitchOff : AlarmStr.Alarm_SwitchOn).Format(locale, ("name", name)), acts.Toggle) { On = on, InBar = true };

    private static TimeShown Set(Locale locale, AlarmPlan plan, string name, string time, DateTime next, DateTime utc, TimeZoneInfo zone, DayOfWeek first)
    {
        var rings = DateOnly.FromDateTime(Wall(next, zone));
        var day = TimeWords.Day(locale, rings, DateOnly.FromDateTime(Wall(utc, zone)));
        var length = TimeWords.Length(locale, next - utc);
        string In(string on) => AlarmStr.Alarm_DayIn.Format(locale, ("day", on), ("time", length));
        var said = In(day);
        return new TimeShown
        {
            Names = [name],
            Figure = time,
            Short = [TimeWords.Bare(time)],
            Line = [said, In(LocaleFormat.WeekdayName(locale, rings.DayOfWeek, NameWidth.Short)), TimeWords.In(locale, length)],

            // One that rings once has its one day.
            Bar = Week(locale, plan.Days, first, rings.DayOfWeek, off: false),
            Tooltip = $"{name}, {time}, {said}",
        };
    }

    private static TimeShown Off(Locale locale, AlarmPlan plan, string name, string time, DayOfWeek first)
    {
        var off = Strings.Get(locale, Str.Alarm_Off);
        string[] line = plan.Repeats ? [WhenOn(locale, plan.Days), off] : [off];
        return new TimeShown
        {
            Names = [name],
            Figure = time,
            Role = ColourRole.TextSecondary,
            Short = [TimeWords.Bare(time)],
            Line = line,
            Bar = Week(locale, plan.Days, first, null, off: true),
            Tooltip = $"{name}, {time}, {line[0]}",
        };
    }

    private static string WhenOn(Locale locale, int days) => days switch
    {
        AlarmDays.Every => AlarmStr.Alarm_OffEveryDay.Text(locale),
        AlarmDays.Weekdays => AlarmStr.Alarm_OffWeekdays.Text(locale),
        AlarmDays.Weekend => AlarmStr.Alarm_OffWeekends.Text(locale),
        _ => AlarmStr.Alarm_OffDays.Format(locale, ("days", AlarmWords.Days(locale, days))),
    };

    private static TimeShown Ringing(Locale locale, AlarmConfig config, string name, string time, AlarmActs acts)
    {
        var ringing = Strings.Get(locale, Str.Alarm_Ringing);
        return new TimeShown
        {
            Names = [name],
            Figure = time,
            Role = ColourRole.Caution,
            Short = [TimeWords.Bare(time)],
            Mark = Bell,
            Line = [AlarmStr.Alarm_RingingNow.Text(locale), ringing],
            Answers =
            [
                new TimeAction(AlarmModule.Glyph, Strings.Get(locale, Str.Alarm_Snooze), acts.Snooze)
                {
                    Word = Strings.Get(locale, Str.Alarm_Snooze),
                    LongWord = AlarmStr.Alarm_SnoozeFor.Format(locale, ("duration", Formatting.Duration(locale, config.Snooze))),
                    Main = true,
                },
                Dismiss(locale, acts) with { Word = Strings.Get(locale, Str.Alarm_Dismiss) },
            ],
            Tooltip = $"{name}, {time}, {ringing}",
        };
    }

    private static TimeAction Dismiss(Locale locale, AlarmActs acts) => new(Close, Strings.Get(locale, Str.Alarm_Dismiss), acts.Dismiss);

    private static TimeShown Snoozed(Locale locale, AlarmPlan plan, string name, string time, DateTime until, DayOfWeek first, AlarmActs acts)
    {
        var again = LocaleFormat.Time(locale, until);
        var rang = AlarmStr.Alarm_SnoozedFirst.Format(locale, ("time", time));
        return new TimeShown
        {
            Names = [name],
            Figure = again,
            Short = [TimeWords.Bare(again)],
            Line = [rang, AlarmStr.Alarm_Snoozed.Text(locale)],
            Actions = [Dismiss(locale, acts) with { Main = true, InBar = true }],
            Bar = Week(locale, plan.Days, first, until.DayOfWeek, off: false),
            Tooltip = $"{name}, {again}, {rang}",
        };
    }

    // ---- the week ---------------------------------------------------------------------------------------

    /// <summary>[S-21521] Seven days in the region's order: the next ring's in the accent, another it rings on faded, the others the track; off, its days grey.</summary>
    public static TimeBar Week(Locale locale, int days, DayOfWeek first, DayOfWeek? next, bool off)
    {
        var week = AlarmDays.From(first).ToList();
        IReadOnlyList<TimeLabel> Say(Func<DayOfWeek, string> name) => [.. week.Select(day => new TimeLabel(name(day), day == next))];
        return new TimeBar([.. week.Select(day => new TimeBlock(1, day == next || AlarmDays.Has(days, day) ? 1 : 0)
        {
            Role = off ? ColourRole.TextTertiary : ColourRole.Accent,
            Strength = day == next ? 1 : FamilyShape.SecondShade,
        })])
        {
            Labels = [Say(day => TimeWords.TwoLetters(locale, day)), Say(day => LocaleFormat.WeekdayName(locale, day, NameWidth.Narrow))],
        };
    }
}
