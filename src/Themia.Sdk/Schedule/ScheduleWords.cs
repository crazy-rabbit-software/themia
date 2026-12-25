using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;

namespace Themia.Sdk.Schedule;

/// <summary>
/// [S-21864] The one form in which every calendar and meeting widget says a time, a length and how long until: "11:00" or "11:00 AM" by the
/// region, "45m", "1h 30m", "in 18m", "Tomorrow", "in 3 days". Pure.
/// </summary>
public static class ScheduleWords
{
    /// <summary>What separates two facts on one line.</summary>
    public const string Dot = " · ";

    /// <summary>From how many days on an entry is said in weeks.</summary>
    public const int WeeksFrom = 28;

    /// <summary>A moment's time of day, on the regional clock.</summary>
    public static string Clock(Locale locale, DateTimeOffset moment, TimeZoneInfo zone) => LocaleFormat.Time(locale, TimeZoneInfo.ConvertTime(moment, zone).DateTime);

    /// <summary>A moment's time of day without the half of the day: "11:00" of "11:00 AM".</summary>
    public static string Brief(Locale locale, DateTimeOffset moment, TimeZoneInfo zone)
    {
        var clock = Clock(locale, moment, zone);
        foreach (var half in new[] { LocaleFormat.Am(locale), LocaleFormat.Pm(locale) }.Where(h => h.Length > 0))
        {
            clock = clock.EndsWith(half, StringComparison.Ordinal) ? clock[..^half.Length].TrimEnd()
                : clock.StartsWith(half, StringComparison.Ordinal) ? clock[half.Length..].TrimStart()
                : clock;
        }

        return clock;
    }

    /// <summary>A full hour of the day, 24 its end: "9 AM" on the 12-hour clock, "09:00" on the other.</summary>
    public static string Hour(Locale locale, int hour)
    {
        var said = LocaleFormat.Time(locale, new TimeOnly(hour % 24, 0));
        var brief = said.Replace(":00", string.Empty, StringComparison.Ordinal);
        return brief.Any(c => !char.IsDigit(c)) ? brief : said;
    }

    /// <summary>"11:00–11:45"; on the 12-hour clock inside one half of a day its name once, "11:00–11:45 AM".</summary>
    public static string Range(Locale locale, CalendarEvent item, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(item);
        var (start, end) = (Clock(locale, item.Start, zone), Clock(locale, item.End, zone));
        if (item.End <= item.Start)
        {
            return start;
        }

        // Twelve hours or more apart, the same half's name is another half.
        foreach (var half in item.End - item.Start < TimeSpan.FromHours(12) ? new[] { LocaleFormat.Am(locale), LocaleFormat.Pm(locale) } : [])
        {
            if (start.EndsWith(half, StringComparison.Ordinal) && end.EndsWith(half, StringComparison.Ordinal))
            {
                start = start[..^half.Length].TrimEnd();
            }
            else if (start.StartsWith(half, StringComparison.Ordinal) && end.StartsWith(half, StringComparison.Ordinal))
            {
                end = end[half.Length..].TrimStart();
            }
        }

        return $"{start}–{end}";
    }

    /// <summary>The app's one wording of a length of time (<see cref="Formatting.Duration(Locale, TimeSpan)"/>, "1h 30m"), a minute at least; from two days on "2 days".</summary>
    public static string Length(Locale locale, TimeSpan time)
    {
        var minutes = Math.Max(1, (long)Math.Round(time.TotalMinutes));
        return minutes >= 2 * 24 * 60 ? Strings.Plural(locale, Str.Schedule_Days, minutes / (24 * 60)) : Formatting.Duration(locale, TimeSpan.FromMinutes(minutes));
    }

    /// <summary>The minutes the wall clock still has to run to <paramref name="then"/>: at 10:42:30 it is 18 to 11:00, as the clock beside it says.</summary>
    public static TimeSpan Until(DateTimeOffset then, DateTimeOffset now)
        => TimeSpan.FromMinutes(Math.Max(0, Math.Floor(then.UtcTicks / (double)TimeSpan.TicksPerMinute) - Math.Floor(now.UtcTicks / (double)TimeSpan.TicksPerMinute)));

    /// <summary>
    /// [S-21864] How long until <paramref name="item"/>: "in 18m", "in 2h 5m" today and within the hour, "Tomorrow", "in 3 days"; "now" while it
    /// runs (from its first minute), "ended" after.
    /// </summary>
    public static string When(Locale locale, CalendarEvent item, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(zone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        if (BusyTime.Over(item, now, zone))
        {
            return Strings.Get(locale, Str.Schedule_Ended);
        }

        if (item.AllDay)
        {
            return Day(locale, item.FirstDay, today);
        }

        var until = Until(item.Start, now);
        if (item.Start <= now || until <= TimeSpan.Zero)
        {
            return Strings.Get(locale, Str.Schedule_Now);
        }

        var day = CalendarRules.StartDay(item, zone);
        return day == today || until < TimeSpan.FromHours(1) ? Strings.Format(locale, Str.Schedule_In, ("duration", Length(locale, until))) : Day(locale, day, today);
    }

    /// <summary>[S-21864] How far off a day is: "now" on it or before, "Tomorrow", "in 3 days", from <see cref="WeeksFrom"/> "in 6 weeks".</summary>
    public static string Day(Locale locale, DateOnly day, DateOnly today) => BusyTime.DaysUntil(day, today) switch
    {
        <= 0 => Strings.Get(locale, Str.Schedule_Now),
        1 => Strings.Get(locale, Str.Common_Tomorrow),
        var days when days < WeeksFrom => LocaleFormat.Relative(locale, RelativeUnit.Day, days),
        var days => LocaleFormat.Relative(locale, RelativeUnit.Week, (long)Math.Round(days / 7.0)),
    };

    /// <summary>"Now, 25m left", for an event under way.</summary>
    public static string NowLeft(Locale locale, CalendarEvent item, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(item);
        return Strings.Format(locale, Str.Schedule_NowLeft, ("time", Length(locale, Until(item.End, now))));
    }

    /// <summary>"4 left".</summary>
    public static string Left(Locale locale, int count) => Strings.Format(locale, Str.Schedule_Left, ("count", count));

    /// <summary>"4 left · 2h 45m"; without booked time the count alone.</summary>
    public static string Left(Locale locale, TimeLeft left)
        => left.Time > TimeSpan.Zero ? Left(locale, left.Count) + Dot + Length(locale, left.Time) : Left(locale, left.Count);

    /// <summary>"3 events · 1h 15m".</summary>
    public static string Events(Locale locale, int count, TimeSpan booked)
    {
        var events = Strings.Plural(locale, Str.Schedule_Events, count);
        return booked > TimeSpan.Zero ? events + Dot + Length(locale, booked) : events;
    }

    /// <summary>"45m free".</summary>
    public static string Free(Locale locale, TimeSpan time) => Strings.Format(locale, Str.Schedule_Free, ("time", Length(locale, time)));

    /// <summary>"free until 11:00".</summary>
    public static string FreeUntil(Locale locale, DateTimeOffset then, TimeZoneInfo zone) => Strings.Format(locale, Str.Schedule_FreeUntil, ("time", Clock(locale, then, zone)));

    /// <summary>"done at 16:30".</summary>
    public static string DoneAt(Locale locale, DateTimeOffset then, TimeZoneInfo zone) => Strings.Format(locale, Str.Schedule_DoneAt, ("time", Clock(locale, then, zone)));

    /// <summary>"Mia Chen turns 32"; without a year "Jonas Weber's birthday".</summary>
    public static string Birthday(Locale locale, Birthday birthday, DateOnly on)
    {
        ArgumentNullException.ThrowIfNull(birthday);
        return BirthdayRules.AgeOn(birthday, on) is { } age
            ? Strings.Format(locale, Str.Schedule_Turns, ("name", birthday.Name), ("age", age))
            : Strings.Format(locale, Str.Schedule_Birthday, ("name", birthday.Name));
    }
}
