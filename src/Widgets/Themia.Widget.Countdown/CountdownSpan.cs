using Themia.Core.Localization;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Widget.Countdown;

namespace Themia.Core.Widgets;

/// <summary>[S-21532] What a segment of the wait is.</summary>
public enum CountdownUnit
{
    Days,
    Weeks,
    Months,
    Years,
}

/// <summary>
/// [S-21532] The wait as a strip: a segment a day from the moment it was set to the target, each as long as its share of the wait (the first
/// and the last day are cut by those moments); weeks from the day it was set where that is more than 14, months where those are, years over
/// 24 months. Pure.
/// </summary>
public static class CountdownSpan
{
    /// <summary>The most segments of a day or a week, and of a month.</summary>
    public const int MostDays = 14, MostWeeks = 14, MostMonths = 24;

    /// <summary>The card's height from which every segment is named, not the wait's two ends alone.</summary>
    public const double EveryFrom = 200;

    /// <summary>The first day of every segment, in <paramref name="zone"/>, and what they are.</summary>
    public static (CountdownUnit Unit, IReadOnlyList<DateOnly> Starts) Starts(DateTimeOffset created, DateTimeOffset target, TimeZoneInfo zone)
    {
        var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(created, zone).DateTime);

        // A target at midnight ends the day before.
        var last = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(target.AddTicks(-1), zone).DateTime);
        var days = last.DayNumber - first.DayNumber + 1;
        if (days <= MostDays)
        {
            return (CountdownUnit.Days, [.. Enumerable.Range(0, Math.Max(1, days)).Select(first.AddDays)]);
        }

        var weeks = (days + 6) / 7;
        if (weeks <= MostWeeks)
        {
            return (CountdownUnit.Weeks, [.. Enumerable.Range(0, weeks).Select(i => first.AddDays(7 * i))]);
        }

        var months = ((last.Year - first.Year) * 12) + last.Month - first.Month + 1;
        var month = new DateOnly(first.Year, first.Month, 1);
        return months <= MostMonths
            ? (CountdownUnit.Months, [first, .. Enumerable.Range(1, months - 1).Select(month.AddMonths)])
            : (CountdownUnit.Years, [first, .. Enumerable.Range(first.Year + 1, last.Year - first.Year).Select(y => new DateOnly(y, 1, 1))]);
    }

    /// <summary>The segments at <paramref name="now"/>: what is past faded, the present one in the accent as far as it is over.</summary>
    public static IReadOnlyList<TimeSegment> Segments(DateTimeOffset created, DateTimeOffset target, DateTimeOffset now, IReadOnlyList<DateOnly> starts, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(starts);
        var edges = starts.Select((day, i) => i == 0 ? created.UtcDateTime : AlarmSchedule.At(day.ToDateTime(TimeOnly.MinValue), 0, zone)).Append(target.UtcDateTime).ToList();
        return [.. starts.Select((_, i) =>
        {
            var (from, to) = (edges[i], edges[i + 1]);
            var length = (to - from).TotalSeconds;
            return to <= now.UtcDateTime ? new TimeSegment(length, TimeTone.Past)
                : from <= now.UtcDateTime ? new TimeSegment(length, TimeTone.Now, (now.UtcDateTime - from).TotalSeconds / length)
                : new TimeSegment(length);
        })];
    }

    /// <summary>The strip; <paramref name="every"/>: a label a segment, else the wait's two ends.</summary>
    public static TimeStrip Strip(Locale locale, DateTimeOffset created, DateTimeOffset target, DateTimeOffset now, TimeZoneInfo zone, bool every)
    {
        var (unit, starts) = Starts(created, target, zone);
        var segments = Segments(created, target, now, starts, zone);
        var (set, end) = (TimeZoneInfo.ConvertTime(created, zone), TimeZoneInfo.ConvertTime(target, zone));

        // Within one day its two ends are times.
        if (segments.Count == 1)
        {
            return new TimeStrip(segments, [Ends(LocaleFormat.Time(locale, set.DateTime), LocaleFormat.Time(locale, end.DateTime))]);
        }

        var last = DateOnly.FromDateTime(end.DateTime);
        string Whole(DateOnly day) => unit switch
        {
            CountdownUnit.Days => CountdownStr.Countdown_WeekdayDay.Format(locale, ("weekday", LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short)), ("day", LocaleFormat.Integer(locale, day.Day))),
            CountdownUnit.Weeks => LocaleFormat.Date(locale, day, DateStyle.MonthDayShort),
            _ => LocaleFormat.Date(locale, day, DateStyle.Medium),
        };
        if (!every)
        {
            return new TimeStrip(segments, [Ends(Whole(starts[0]), Whole(last))]);
        }

        TimeLabels Say(Func<DateOnly, string> name) => new(TimeLabelsAt.Span, [.. starts.Select((day, i) => new TimeLabel(name(day),
            i == starts.Count - 1 || segments[i].Tone == TimeTone.Now ? ColourRole.TextPrimary : segments[i].Tone == TimeTone.Past ? ColourRole.TextTertiary : ColourRole.TextSecondary))]);
        return new TimeStrip(segments, unit switch
        {
            CountdownUnit.Days => [Say(Whole), Say(d => LocaleFormat.WeekdayName(locale, d.DayOfWeek, NameWidth.Short)), Say(d => TimeWords.TwoLetters(locale, d.DayOfWeek))],
            CountdownUnit.Weeks => [Say(Whole)],
            CountdownUnit.Months => [Say(d => LocaleFormat.MonthName(locale, d.Month, NameWidth.Short))],
            _ => [Say(d => LocaleFormat.Digits(locale, d.Year.ToString(System.Globalization.CultureInfo.InvariantCulture)))],
        });
    }

    private static TimeLabels Ends(string start, string end) => new(TimeLabelsAt.Ends, [new TimeLabel(start), new TimeLabel(end, ColourRole.TextPrimary)]);
}
