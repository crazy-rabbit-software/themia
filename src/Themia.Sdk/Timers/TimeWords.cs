using System.Globalization;
using Themia.Core.Localization;

namespace Themia.Sdk.Timers;

/// <summary>[S-21517] The lengths of time and the days the alarm and the timers say, as whole translated sentences. Pure.</summary>
public static class TimeWords
{
    /// <summary>"3 d 5 h", "20 h 3 min", "8 min": the two units that say most, the smaller one left out where it is none; under a minute one minute.</summary>
    public static string Length(Locale locale, TimeSpan span)
    {
        var s = Whole(span);
        return s.Days > 0 ? s.Hours > 0 ? Strings.Format(locale, Str.Timers_Dh, ("days", s.Days), ("hours", s.Hours)) : Strings.Format(locale, Str.Timers_D, ("days", s.Days))
            : s.Hours > 0 && s.Minutes > 0 ? Strings.Format(locale, Str.Timers_Hm, ("hours", s.Hours), ("minutes", s.Minutes))
            : Largest(locale, s);
    }

    /// <summary>"3 d", "20 h", "8 min": the largest unit alone.</summary>
    public static string Largest(Locale locale, TimeSpan span)
    {
        var s = Whole(span);
        return s.Days > 0 ? Strings.Format(locale, Str.Timers_D, ("days", s.Days)) : s.Hours > 0 ? Strings.Format(locale, Str.Timers_H, ("hours", s.Hours)) : Strings.Format(locale, Str.Timers_Min, ("minutes", s.Minutes));
    }

    /// <summary>"in 20 h 3 min".</summary>
    public static string In(Locale locale, string length) => Strings.Format(locale, Str.Timers_In, ("time", length));

    /// <summary>"Today", "Tomorrow", else the weekday.</summary>
    public static string Day(Locale locale, DateOnly day, DateOnly today) => (day.DayNumber - today.DayNumber) switch
    {
        0 => Strings.Get(locale, Str.Common_Today),
        1 => Strings.Get(locale, Str.Common_Tomorrow),
        _ => LocaleFormat.WeekdayName(locale, day.DayOfWeek),
    };

    /// <summary>"Friday, Dec 25", "Friday, December 25".</summary>
    public static string LongDay(Locale locale, DateOnly day, DateStyle month = DateStyle.MonthDayShort)
        => Strings.Format(locale, Str.Timers_WeekdayDate, ("weekday", LocaleFormat.WeekdayName(locale, day.DayOfWeek)), ("date", LocaleFormat.Date(locale, day, month)));

    /// <summary>A weekday in two letters ("Mo"): its short name's first two.</summary>
    public static string TwoLetters(Locale locale, DayOfWeek day)
    {
        var name = new StringInfo(LocaleFormat.WeekdayName(locale, day, NameWidth.Short));
        return name.SubstringByTextElements(0, Math.Min(2, name.LengthInTextElements)).TrimEnd('.');
    }

    /// <summary>The time of day without the words round it ("6:45" of "6:45 AM"): the smallest cards'.</summary>
    public static string Bare(string time)
    {
        ArgumentNullException.ThrowIfNull(time);
        return time.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(w => w.Any(char.IsDigit)) ?? time;
    }

    /// <summary>To the next whole minute: a moment ahead is never "0 min".</summary>
    private static TimeSpan Whole(TimeSpan span) => TimeSpan.FromMinutes(Math.Max(1, Math.Ceiling(span.TotalMinutes)));
}
