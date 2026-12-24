using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.Bases.Head;

namespace Themia.Widget.Alarm;

/// <summary>What the alarm's buttons do.</summary>
public readonly record struct AlarmActs(Action Toggle, Action Snooze, Action Dismiss);

/// <summary>
/// [S-21520] What an alarm says on the timers' frame ([S-21510]): when it rings next, how long that is, the days it repeats on and the
/// rings after the next one; switched off no next ring is made up; ringing and snoozed it asks to be answered. Pure.
/// </summary>
public static class AlarmShown
{
    /// <summary>The rings after the next one a card lists at most: a week of them.</summary>
    public const int MostThen = 7;

    /// <summary>The bell, the bell of an alarm that is off, and Dismiss where its word has no room.</summary>
    private const string Bell = "\uEA8F", NoBell = "\uE7ED", Close = "\uE711";

    /// <summary>[S-21520] Its card before anyone resizes it: the time with its two facts, and the week under it.</summary>
    public static WidgetSizing Sizing(HeadConfig head) => HeadLayout.Over(WidgetSizing.Of(300, 130 - HeadLayout.NaturalBand), head);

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
            AlarmPhase.Ringing => Ringing(locale, config, name, time, Wall(utc, zone), acts),
            AlarmPhase.Snoozed when status.Until is { } until => Snoozed(locale, name, time, until, utc, zone, acts),
            AlarmPhase.Off => Off(locale, plan, name, time, first) with { Actions = [Switch(locale, name, false, acts)] },
            _ => Set(locale, plan, name, time, status.Next ?? AlarmSchedule.Next(plan, utc, zone), utc, zone, first) with { Actions = [Switch(locale, name, true, acts)] },
        };
    }

    private static DateTime Wall(DateTime utc, TimeZoneInfo zone) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);

    private static TimeAction Switch(Locale locale, string name, bool on, AlarmActs acts)
        => new(Bell, (on ? AlarmStr.Alarm_SwitchOff : AlarmStr.Alarm_SwitchOn).Format(locale, ("name", name)), acts.Toggle) { On = on };

    private static TimeShown Set(Locale locale, AlarmPlan plan, string name, string time, DateTime next, DateTime utc, TimeZoneInfo zone, DayOfWeek first)
    {
        var today = DateOnly.FromDateTime(Wall(utc, zone));
        var rings = DateOnly.FromDateTime(Wall(next, zone));
        var left = next - utc;
        var day = TimeWords.Day(locale, rings, today);
        var length = TimeWords.Length(locale, left);
        var ahead = TimeWords.In(locale, length);
        var subject = new TimeWord(LocaleFormat.WeekdayName(locale, rings.DayOfWeek, NameWidth.Short));
        var bare = new TimeWord(TimeWords.Bare(time));
        return new TimeShown
        {
            Name = name,
            Figure = time,
            Tiny = new TimeWord(Bell, Glyph: true),
            Short = bare,
            Line = new TimePair(subject, bare),
            Mini = new TimePair(subject, bare),
            Context = [AlarmStr.Alarm_DayIn.Format(locale, ("day", day), ("time", length)), ahead, TimeWords.In(locale, TimeWords.Largest(locale, left))],
            Facts = [new TimeFact(AlarmStr.Alarm_Rings.Text(locale), day), new TimeFact(AlarmStr.Alarm_In.Text(locale), length)],
            Strip = _ => plan.Repeats ? Week(locale, plan.Days, first, rings.DayOfWeek, off: false) : TimeStrip.Line(AlarmStr.Alarm_RingsOnce.Text(locale)),
            Rows = plan.Repeats ? room => Then(locale, plan, next, today, zone, room.Narrow) : null,
            Tooltip = $"{name}, {time}, {day}, {ahead}",
        };
    }

    private static TimeShown Off(Locale locale, AlarmPlan plan, string name, string time, DayOfWeek first)
    {
        var off = Strings.Get(locale, Str.Alarm_Off);
        var word = new TimeWord(off);
        var bare = new TimeWord(TimeWords.Bare(time));
        string[] context = plan.Repeats ? [WhenOn(locale, plan.Days), off] : [off];
        return new TimeShown
        {
            Name = name,
            Figure = time,
            Dim = true,
            Tiny = new TimeWord(NoBell, ColourRole.TextTertiary, Glyph: true),
            Short = bare,
            Line = new TimePair(word, bare),
            Mini = new TimePair(word, bare),
            Context = context,
            Facts =
            [
                new TimeFact(Strings.Get(locale, Str.Alarm_Untitled), off),
                new TimeFact(AlarmStr.Alarm_Repeats.Text(locale), plan.Repeats ? AlarmWords.Days(locale, plan.Days) : AlarmStr.Alarm_Once.Text(locale)),
            ],
            Strip = _ => plan.Repeats ? Week(locale, plan.Days, first, null, off: true) : TimeStrip.Line(AlarmStr.Alarm_RingsOnce.Text(locale)),
            Tooltip = $"{name}, {time}, {context[0]}",
        };
    }

    private static string WhenOn(Locale locale, int days) => days switch
    {
        AlarmDays.Every => AlarmStr.Alarm_OffEveryDay.Text(locale),
        AlarmDays.Weekdays => AlarmStr.Alarm_OffWeekdays.Text(locale),
        AlarmDays.Weekend => AlarmStr.Alarm_OffWeekends.Text(locale),
        _ => AlarmStr.Alarm_OffDays.Format(locale, ("days", AlarmWords.Days(locale, days))),
    };

    private static TimeShown Ringing(Locale locale, AlarmConfig config, string name, string time, DateTime now, AlarmActs acts)
    {
        var ringing = Strings.Get(locale, Str.Alarm_Ringing);
        var since = AlarmStr.Alarm_Now.Text(locale);
        var bare = new TimeWord(TimeWords.Bare(time), ColourRole.Caution);
        var set = TimeSpan.FromMinutes(config.Plan.Minutes);
        List<TimeFact> facts = [new TimeFact(since, ringing)];

        // After a snooze it rings later than its own time: when that ring stops is not known here, so nothing is said of it.
        if (now.TimeOfDay >= set && now.TimeOfDay < set + AlarmBook.RingFor)
        {
            facts.Add(new TimeFact(AlarmStr.Alarm_Stops.Text(locale), LocaleFormat.Time(locale, now.Date + set + AlarmBook.RingFor)));
        }

        return new TimeShown
        {
            Name = name,
            Figure = time,
            Tiny = new TimeWord(Bell, ColourRole.Caution, Glyph: true),
            Short = bare,
            Line = new TimePair(new TimeWord(since, ColourRole.Caution), bare),
            Mini = new TimePair(new TimeWord(ringing, ColourRole.Caution), bare),
            Context = [AlarmStr.Alarm_RingingNow.Text(locale), ringing],
            Facts = facts,
            Answers =
            [
                new TimeAction(AlarmModule.Glyph, Strings.Get(locale, Str.Alarm_Snooze), acts.Snooze)
                {
                    Word = Strings.Get(locale, Str.Alarm_Snooze),
                    LongWord = AlarmStr.Alarm_SnoozeFor.Format(locale, ("duration", Formatting.Duration(locale, config.Snooze))),
                    Main = true,
                },
                Dismiss(locale, acts),
            ],
            Tooltip = $"{name}, {time}, {ringing}",
        };
    }

    private static TimeAction Dismiss(Locale locale, AlarmActs acts) => new(Close, Strings.Get(locale, Str.Alarm_Dismiss), acts.Dismiss) { Word = Strings.Get(locale, Str.Alarm_Dismiss) };

    private static TimeShown Snoozed(Locale locale, string name, string time, DateTime until, DateTime utc, TimeZoneInfo zone, AlarmActs acts)
    {
        var again = LocaleFormat.Time(locale, Wall(until, zone));
        var bare = new TimeWord(TimeWords.Bare(again));
        var snoozed = AlarmStr.Alarm_Snoozed.Text(locale);
        var first = AlarmStr.Alarm_SnoozedFirst.Format(locale, ("time", time));
        return new TimeShown
        {
            Name = name,
            Figure = again,
            Tiny = new TimeWord(Bell, Glyph: true),
            Short = bare,
            Line = new TimePair(new TimeWord(AlarmStr.Alarm_Again.Text(locale)), bare),
            Mini = new TimePair(new TimeWord(snoozed), bare),
            Context = [first, snoozed],
            Facts =
            [
                new TimeFact(AlarmStr.Alarm_Again.Text(locale), TimeWords.In(locale, TimeWords.Length(locale, until - utc))),
                new TimeFact(AlarmStr.Alarm_Rang.Text(locale), time),
            ],
            Answers = [Dismiss(locale, acts)],
            Tooltip = $"{name}, {again}, {first}",
        };
    }

    // ---- the week ---------------------------------------------------------------------------------------

    /// <summary>[S-21521] Seven days in the region's order, each its tone: the next ring's the accent, another it rings on faded, off grey.</summary>
    public static IReadOnlyList<TimeSegment> Segments(int days, DayOfWeek first, DayOfWeek? next, bool off)
        => [.. AlarmDays.From(first).Select(day => new TimeSegment(1, !AlarmDays.Has(days, day) ? TimeTone.Ahead : off ? TimeTone.Off : day == next ? TimeTone.Now : TimeTone.Past))];

    private static TimeStrip Week(Locale locale, int days, DayOfWeek first, DayOfWeek? next, bool off)
    {
        TimeLabels Say(Func<DayOfWeek, string> name) => new(
            TimeLabelsAt.Middle,
            [.. AlarmDays.From(first).Select(day => new TimeLabel(name(day), day == next ? ColourRole.TextPrimary : AlarmDays.Has(days, day) ? ColourRole.TextSecondary : ColourRole.TextTertiary))]);
        return new TimeStrip(Segments(days, first, next, off), [Say(day => TimeWords.TwoLetters(locale, day)), Say(day => LocaleFormat.WeekdayName(locale, day, NameWidth.Narrow))]);
    }

    // ---- the rings after the next -----------------------------------------------------------------------

    /// <summary>[S-21522] The days it rings on after <paramref name="next"/>, at most <see cref="MostThen"/>; none of an alarm that rings once.</summary>
    public static IReadOnlyList<DateOnly> After(AlarmPlan plan, DateTime next, TimeZoneInfo zone)
    {
        var days = new List<DateOnly>();
        for (var at = next; plan.Repeats && days.Count < MostThen;)
        {
            at = AlarmSchedule.Next(plan, at, zone);
            days.Add(DateOnly.FromDateTime(Wall(at, zone)));
        }

        return days;
    }

    private static TimeRows Then(Locale locale, AlarmPlan plan, DateTime next, DateOnly today, TimeZoneInfo zone, bool narrow)
    {
        var days = After(plan, next, zone);
        string Away(DateOnly day)
            => day.DayNumber - today.DayNumber == 1 ? Strings.Get(locale, Str.Common_Tomorrow) : LocaleFormat.Relative(locale, RelativeUnit.Day, day.DayNumber - today.DayNumber);
        IReadOnlyList<FactRow> Say(Func<DateOnly, string> name) => [.. days.Select(day => new FactRow(name(day), new FactValue([new FactPiece(Away(day), true)])) { Main = true })];
        string Short(DateOnly day) => LocaleFormat.Date(locale, day, DateStyle.WeekdayMonthDayShort);
        return new TimeRows(Say(day => AlarmStr.Alarm_ThenDay.Format(locale, ("day", Short(day)))))
        {
            Heading = AlarmStr.Alarm_Then.Text(locale),
            Under = Say(day => narrow ? Short(day) : TimeWords.LongDay(locale, day)),
        };
    }
}
