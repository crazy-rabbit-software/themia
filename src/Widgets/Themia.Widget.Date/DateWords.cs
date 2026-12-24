using System.Collections.Concurrent;
using System.Globalization;
using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Sdk;
using Themia.Sdk.Faces;
using Themia.Widget.Date;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-10801] [S-21477] What the date widget says of a day, pure: through <see cref="LocaleFormat"/> and the module's own strings, never culture data. Each
/// text comes with the widest the language has for it ([S-15804]), which its face is held to.
/// </summary>
public static class DateWords
{
    private static readonly ConcurrentDictionary<Locale, string[]> WidestByLocale = new();

    /// <summary>Every text of a day, in the order <see cref="Says"/> takes them.</summary>
    private static string[] Of(Locale locale, DateOnly day, int week, int left)
    {
        var weekday = LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Wide);
        var weekdayShort = LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short);
        var monthDay = LocaleFormat.Date(locale, day, DateStyle.MonthDay);
        var year = Digits(locale, day.Year);
        var weekNumber = LocaleFormat.Integer(locale, week);
        var weekText = DateStr.Date_Week.Format(locale, ("week", weekNumber));
        var leftText = Left(locale, left);
        var (numericDay, numericYear, _) = Split(locale, day);
        return
        [
            LocaleFormat.Integer(locale, day.Day),
            weekday,
            weekdayShort,
            Brief(locale, day.DayOfWeek),
            DateStr.Date_Long.Format(locale, ("weekday", weekday), ("date", monthDay)),
            LocaleFormat.Date(locale, day, DateStyle.WeekdayMonthDayShort),
            monthDay,
            LocaleFormat.Date(locale, day, DateStyle.MonthDayShort),
            LocaleFormat.Date(locale, day, DateStyle.Long),
            LocaleFormat.MonthName(locale, day.Month, NameWidth.Wide),
            LocaleFormat.MonthName(locale, day.Month, NameWidth.Short),
            LocaleFormat.Date(locale, day, DateStyle.MonthYear),
            year,
            weekText,
            DateStr.Date_YearWeek.Format(locale, ("year", year), ("week", weekNumber)),
            DateStr.Date_WeekLeft.Format(locale, ("week", weekText), ("left", leftText)),
            leftText,
            DateStr.Date_WeekdayWeek.Format(locale, ("weekday", weekday), ("week", weekNumber)),
            DateStr.Date_YearWeekday.Format(locale, ("year", year), ("weekday", weekdayShort)),
            DateStr.Date_YearWeekday.Format(locale, ("year", year), ("weekday", weekday)),
            LocaleFormat.Date(locale, day, DateStyle.Short),
            numericDay,
            numericYear,
        ];
    }

    /// <summary>[S-21476] Everything the date's faces say of <paramref name="day"/>, its week by <paramref name="region"/>'s rule.</summary>
    public static DateSays Says(Locale locale, DateOnly day, RegionValues region)
    {
        var now = Of(locale, day, WeekOfYear.Of(day, region), WeekOfYear.DaysLeft(day));
        var widest = WidestByLocale.GetOrAdd(locale, Widest);
        DateText At(int i) => new(now[i], widest[i]);
        return new DateSays(
            At(0), At(1), At(2), At(3), At(4), At(5), At(6), At(7), At(8), At(9), At(10), At(11), At(12), At(13), At(14), At(15), At(16), At(17), At(18), At(19), At(20), At(21), At(22),
            Split(locale, day).YearFirst);
    }

    /// <summary>[S-10801] The whole date, the tooltip in every style: "Monday, November 17, 2026".</summary>
    public static string Full(Locale locale, DateOnly day) => LocaleFormat.Date(locale, day, DateStyle.Full);

    /// <summary>
    /// [S-21482] The fewest letters that still tell the weekday: the language's narrow name where all seven differ, else the start of the short one, as long
    /// for every day as the longest needs ("Tu" and "Th", never a "T" that is either).
    /// </summary>
    internal static string Brief(Locale locale, DayOfWeek day)
    {
        var days = Enum.GetValues<DayOfWeek>();
        bool Told(Func<DayOfWeek, string> name) => days.Select(name).Distinct(StringComparer.Ordinal).Count() == days.Length;
        string Narrow(DayOfWeek d) => LocaleFormat.WeekdayName(locale, d, NameWidth.Narrow);
        string Short(DayOfWeek d) => LocaleFormat.WeekdayName(locale, d, NameWidth.Short);
        if (Told(Narrow))
        {
            return Narrow(day);
        }

        for (var letters = 2; letters < 4; letters++)
        {
            string Start(DayOfWeek d) => new StringInfo(Short(d)) is var text && text.LengthInTextElements > letters ? text.SubstringByTextElements(0, letters) : Short(d);
            if (Told(Start))
            {
                return Start(day);
            }
        }

        return Short(day);
    }

    private static string Left(Locale locale, int days) => DateStr.Date_Left.Format(locale, ("days", Strings.Plural(locale, Str.WidgetsB_Habits_Units_Days, days)));

    /// <summary>
    /// The widest of each text: what the days say that are written widest in one of the styles, or have the widest weekday in the widest month
    /// (<see cref="HeldTime"/>). Every week is as wide as another of two figures.
    /// </summary>
    private static string[] Widest(Locale locale)
    {
        var left = Enumerable.Range(0, 366).MaxBy(count => HeroFit.Ems(Left(locale, count)));
        var widths = Enum.GetValues<NameWidth>();
        var days = Enum.GetValues<DateStyle>().Select(style => HeldTime.DateOf(locale, style))
            .Concat(widths.SelectMany(month => widths.Select(weekday => Twenties(HeldTime.MonthOf(locale, month)).First(d => d.DayOfWeek == HeldTime.WeekdayOf(locale, weekday)))));
        var said = days.Distinct().Select(day => Of(locale, day, 52, left)).ToList();
        return [.. Enumerable.Range(0, said[0].Length).Select(part => HeldTime.Widest(said.Select(texts => texts[part])))];

        // The 20th to the 28th have every weekday.
        static IEnumerable<DateOnly> Twenties(int month) => Enumerable.Range(20, 9).Select(d => new DateOnly(2026, month, d));
    }

    /// <summary>
    /// The numeric date in two: the day with its month as the language writes them ("17.11." keeps its point), and the year with
    /// what parts it, which the two together write whole again. A date whose year is not found is all day.
    /// </summary>
    private static (string Day, string Year, bool YearFirst) Split(Locale locale, DateOnly day)
    {
        var whole = LocaleFormat.Date(locale, day, DateStyle.Short);
        var year = Digits(locale, day.Year);
        var at = whole.IndexOf(year, StringComparison.Ordinal);
        if (at < 0)
        {
            return (whole, string.Empty, false);
        }

        if (at == 0)
        {
            var rest = whole[year.Length..].TrimStart(' ', '/', '-', '.', '年');
            return (rest, whole[..^rest.Length], true);
        }

        var before = whole[..at].TrimEnd(' ', '/', '-');
        return (before, whole[before.Length..], false);
    }

    private static string Digits(Locale locale, int year) => LocaleFormat.Digits(locale, year.ToString(CultureInfo.InvariantCulture));
}
