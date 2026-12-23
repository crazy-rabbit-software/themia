using Themia.Core.Localization;
using Themia.Core.Office;

namespace Themia.Sdk.Schedule;

/// <summary>
/// [S-21864] The one form in which every calendar and meeting widget says a time, a length and how long until: "11:00" or "11:00 AM" by the
/// region, "45 min", "1 h 30", "in 18 min", "tomorrow", "in 3 days". Pure.
/// </summary>
public static class ScheduleWords
{
    /// <summary>What separates two facts on one line.</summary>
    public const string Dot = " · ";

    /// <summary>From how many days on an entry is said in weeks.</summary>
    public const int WeeksFrom = 28;

    /// <summary>A moment's time of day, on the regional clock.</summary>
    public static string Clock(Locale locale, DateTimeOffset moment, TimeZoneInfo zone) => LocaleFormat.Time(locale, TimeZoneInfo.ConvertTime(moment, zone).DateTime);

    /// <summary>"11:00–11:45".</summary>
    public static string Range(Locale locale, CalendarEvent item, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.End > item.Start ? $"{Clock(locale, item.Start, zone)}–{Clock(locale, item.End, zone)}" : Clock(locale, item.Start, zone);
    }

    /// <summary>A full hour as an axis writes it: "08", "8 AM"; the hour after the last is 24 on the 24-hour clock.</summary>
    public static string Hour(Locale locale, int hour)
    {
        var text = LocaleFormat.Time(locale, new TimeOnly(hour % 24, 0));
        if (hour == 24 && RegionFormat.Uses24Hour(locale) && !LocaleFormat.HasNativeDigits(locale))
        {
            return "24";
        }

        // The minutes and the mark before them go: they are "00" on every full hour.
        var at = text.LastIndexOf("00", StringComparison.Ordinal);
        return at > 1 && !char.IsAsciiDigit(text[at - 1]) ? text.Remove(at - 1, 3) : text;
    }

    /// <summary>"45 min", "1 h", "1 h 30", from two days on "2 days"; whole minutes.</summary>
    public static string Length(Locale locale, TimeSpan time)
    {
        var minutes = (long)Math.Round(Math.Max(0, time.TotalMinutes));
        return minutes switch
        {
            < 60 => Strings.Format(locale, Str.Schedule_Minutes, ("minutes", minutes)),
            >= 2 * 24 * 60 => Strings.Plural(locale, Str.Schedule_Days, minutes / (24 * 60)),
            _ when minutes % 60 == 0 => Strings.Format(locale, Str.Schedule_Hours, ("hours", minutes / 60)),
            _ => Strings.Format(locale, Str.Schedule_HoursMinutes, ("hours", minutes / 60), ("minutes", LocaleFormat.Digits(locale, (minutes % 60).ToString("00", System.Globalization.CultureInfo.InvariantCulture)))),
        };
    }

    /// <summary>The minutes the wall clock still has to run to <paramref name="then"/>: at 10:42:30 it is 18 to 11:00, as the clock beside it says.</summary>
    public static TimeSpan Until(DateTimeOffset then, DateTimeOffset now)
        => TimeSpan.FromMinutes(Math.Max(0, Math.Floor(then.UtcTicks / (double)TimeSpan.TicksPerMinute) - Math.Floor(now.UtcTicks / (double)TimeSpan.TicksPerMinute)));

    /// <summary>
    /// [S-21864] How long until <paramref name="item"/>: "in 18 min", "in 2 h" today and within the hour, "tomorrow", "in 3 days"; "now" while it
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
        return day == today || until < TimeSpan.FromHours(1) ? In(locale, Length(locale, until)) : Day(locale, day, today);
    }

    /// <summary>[S-21864] How far off a day is: "now" on it or before, "tomorrow", "in 3 days", from <see cref="WeeksFrom"/> "in 6 weeks".</summary>
    public static string Day(Locale locale, DateOnly day, DateOnly today) => BusyTime.DaysUntil(day, today) switch
    {
        <= 0 => Strings.Get(locale, Str.Schedule_Now),
        1 => Strings.Get(locale, Str.Schedule_Tomorrow),
        var days when days < WeeksFrom => In(locale, Strings.Plural(locale, Str.Schedule_Days, days)),
        var days => In(locale, Strings.Plural(locale, Str.Schedule_Weeks, (long)Math.Round(days / 7.0))),
    };

    /// <summary>"Now, 25 min left", for an event under way.</summary>
    public static string NowLeft(Locale locale, CalendarEvent item, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(item);
        return Strings.Format(locale, Str.Schedule_NowLeft, ("time", Length(locale, Until(item.End, now))));
    }

    private static string In(Locale locale, string time) => Strings.Format(locale, Str.Schedule_In, ("time", time));

    /// <summary>"4 left".</summary>
    public static string Left(Locale locale, int count) => Strings.Format(locale, Str.Schedule_Left, ("count", count));

    /// <summary>"4 left · 2 h 45"; without booked time the count alone.</summary>
    public static string Left(Locale locale, TimeLeft left)
        => left.Time > TimeSpan.Zero ? Left(locale, left.Count) + Dot + Length(locale, left.Time) : Left(locale, left.Count);

    /// <summary>"3 events · 1 h 15".</summary>
    public static string Events(Locale locale, int count, TimeSpan booked)
    {
        var events = Strings.Plural(locale, Str.Schedule_Events, count);
        return booked > TimeSpan.Zero ? events + Dot + Length(locale, booked) : events;
    }

    /// <summary>"2 h 45 to come".</summary>
    public static string ToCome(Locale locale, TimeSpan time) => Strings.Format(locale, Str.Schedule_ToCome, ("time", Length(locale, time)));

    /// <summary>"45 min free".</summary>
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
