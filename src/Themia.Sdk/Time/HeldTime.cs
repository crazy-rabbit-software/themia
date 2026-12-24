using Themia.Core.Localization;
using Themia.Core.Widgets;

namespace Themia.Core.Time;

/// <summary>
/// [S-22444] How wide a clock time, a date, a weekday, a month and a length of time can get in a language, for a card laid by its widest
/// value and never by the present one. Each is given as the text itself and, where a sentence is to be made of it, as the value to say it
/// with: the same sentence is then written twice, once of now and once of this. Widths are <see cref="HeroFit.Ems"/>'s, so without a screen;
/// names and patterns are <see cref="LocaleFormat"/>'s. Pure.
/// </summary>
public static class HeldTime
{
    /// <summary>The times a sentence is held with: four digits in either half of the day, so the widest on both clocks is among them.</summary>
    public static IReadOnlyList<TimeOnly> Clocks { get; } = [new(10, 48), new(22, 48)];

    /// <summary>The widest clock time: "10:48 PM", "22:48".</summary>
    public static string Clock(Locale locale, HourCycle cycle = HourCycle.Locale, bool seconds = false)
        => Widest(Clocks.Select(t => LocaleFormat.Time(locale, seconds ? t.Add(TimeSpan.FromSeconds(48)) : t, cycle, seconds)));

    /// <summary>The full hour, 0 to 23, that is said widest in a sentence (<see cref="LocaleFormat.HourSaid(Locale, int)"/>).</summary>
    public static int HourSaidOf(Locale locale) => Enumerable.Range(0, 24).MaxBy(h => HeroFit.Ems(LocaleFormat.HourSaid(locale, h)));

    /// <summary>The widest full hour as a sentence says it, on the clock in use: "10 AM", "10:00".</summary>
    public static string HourSaid(Locale locale) => LocaleFormat.HourSaid(locale, HourSaidOf(locale));

    /// <summary>The weekday with the widest name: "Wednesday", "Wed".</summary>
    public static DayOfWeek WeekdayOf(Locale locale, NameWidth width = NameWidth.Wide)
        => Enum.GetValues<DayOfWeek>().MaxBy(d => HeroFit.Ems(LocaleFormat.WeekdayName(locale, d, width)));

    /// <summary>The widest name of a weekday.</summary>
    public static string Weekday(Locale locale, NameWidth width = NameWidth.Wide) => LocaleFormat.WeekdayName(locale, WeekdayOf(locale, width), width);

    /// <summary>The month, 1 to 12, with the widest name.</summary>
    public static int MonthOf(Locale locale, NameWidth width = NameWidth.Wide)
        => Enumerable.Range(1, 12).MaxBy(m => HeroFit.Ems(LocaleFormat.MonthName(locale, m, width)));

    /// <summary>The widest name of a month.</summary>
    public static string Month(Locale locale, NameWidth width = NameWidth.Wide) => LocaleFormat.MonthName(locale, MonthOf(locale, width), width);

    /// <summary>The date that is written widest in <paramref name="style"/>, its day of two digits.</summary>
    public static DateOnly DateOf(Locale locale, DateStyle style)
    {
        // The 20th to the 28th have every weekday in every month.
        return Enumerable.Range(1, 12).SelectMany(m => Enumerable.Range(20, 9).Select(d => new DateOnly(2026, m, d))).MaxBy(d => HeroFit.Ems(LocaleFormat.Date(locale, d, style)));
    }

    /// <summary>The widest date in <paramref name="style"/>: "Wed, Nov 25".</summary>
    public static string Date(Locale locale, DateStyle style) => LocaleFormat.Date(locale, DateOf(locale, style), style);

    /// <summary>
    /// The length written widest (<see cref="Formatting.Duration(Locale, TimeSpan)"/>) among those shorter than <paramref name="limit"/>, in
    /// whole minutes: 23h 59m under a day, 59m under an hour, 9h 59m under ten hours and a minute.
    /// </summary>
    public static TimeSpan LengthUnder(Locale locale, TimeSpan limit)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, TimeSpan.FromMinutes(2));
        var minutes = (long)Math.Ceiling(limit.TotalMinutes) - 1;
        var hours = minutes / 60;

        // The longest, the last minute of the hour before it, and the last of the hour before the hours took one digit more.
        var digit = 1L;
        while (digit * 10 <= hours)
        {
            digit *= 10;
        }

        return new[] { minutes, (hours * 60) - 1, (digit * 60) - 1 }.Where(m => m > 0 && m <= minutes).Select(m => TimeSpan.FromMinutes(m)).MaxBy(l => HeroFit.Ems(Formatting.Duration(locale, l)));
    }

    /// <summary>The widest length shorter than <paramref name="limit"/>: "23h 59m".</summary>
    public static string Length(Locale locale, TimeSpan limit) => Formatting.Duration(locale, LengthUnder(locale, limit));

    /// <summary>The widest of <paramref name="texts"/>, the first of equals; for the wordings of a kind's own.</summary>
    public static string Widest(IEnumerable<string> texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return texts.MaxBy(HeroFit.Ems) ?? string.Empty;
    }
}
