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

    private static readonly ConcurrentDictionary<Locale, string[]> WidestArt = new();

    /// <summary>The texts only the drawn faces say, in the order <see cref="Art"/> takes them.</summary>
    private static string[] ArtOf(Locale locale, DateOnly day, int inWeek)
    {
        var (weekday, month) = (LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Wide), LocaleFormat.MonthName(locale, day.Month, NameWidth.Wide));
        var (weekdayCut, monthCut) = (Cut(LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short)), Cut(LocaleFormat.MonthName(locale, day.Month, NameWidth.Short)));
        return
        [
            weekdayCut,
            monthCut,
            DateStr.Date_YearDay.Format(locale, ("day", LocaleFormat.Integer(locale, day.DayOfYear))),
            DateStr.Date_Long.Format(locale, ("weekday", weekday), ("date", month)),
            DateStr.Date_Long.Format(locale, ("weekday", weekdayCut), ("date", monthCut)),
            DateStr.Date_YearShare.Format(locale, ("year", Digits(locale, day.Year)), ("percent", LocaleFormat.Percent(locale, Math.Floor(100.0 * day.DayOfYear / (DateTime.IsLeapYear(day.Year) ? 366 : 365))))),
            DateStr.Date_WeekShare.Format(locale, ("day", LocaleFormat.Integer(locale, inWeek)), ("days", LocaleFormat.Integer(locale, 7))),
        ];
    }

    /// <summary>A short name without the point some languages end it in: it stands alone.</summary>
    private static string Cut(string name) => name.TrimEnd('.');

    /// <summary>[S-22982] Everything the date's drawn faces say of <paramref name="day"/>, its week from <paramref name="region"/>'s first day.</summary>
    public static DateArtSays Art(Locale locale, DateOnly day, RegionValues region)
    {
        ArgumentNullException.ThrowIfNull(region);
        var says = Says(locale, day, region);
        var before = CalendarDays.WeekStartOffset(day.DayOfWeek, region.WeekStart);
        var now = ArtOf(locale, day, before + 1);

        // Every weekday in every month, on a day of the year of three figures where the month has one.
        var widest = WidestArt.GetOrAdd(locale, static key =>
        {
            var said = Enumerable.Range(1, 12).SelectMany(m => Enumerable.Range(20, 7).Select(d => ArtOf(key, new DateOnly(2028, m, d), 4))).ToList();
            return [.. Enumerable.Range(0, said[0].Length).Select(part => HeldTime.Widest(said.Select(texts => texts[part])))];
        });
        DateText At(int i) => new(now[i], widest[i]);
        var (yesterday, tomorrow) = (day.AddDays(-1), day.AddDays(1));
        var (monthBefore, monthAfter) = (((day.Month + 10) % 12) + 1, (day.Month % 12) + 1);
        string Weekday(DateOnly d) => LocaleFormat.WeekdayName(locale, d.DayOfWeek, NameWidth.Wide);
        string WeekdayCut(DateOnly d) => Cut(LocaleFormat.WeekdayName(locale, d.DayOfWeek, NameWidth.Short));
        string Month(int m) => LocaleFormat.MonthName(locale, m, NameWidth.Wide);
        string MonthCut(int m) => Cut(LocaleFormat.MonthName(locale, m, NameWidth.Short));
        string Number(DateOnly d) => LocaleFormat.Integer(locale, d.Day);
        var first = new DateOnly(day.Year, day.Month, 1);
        return new DateArtSays(
            says,
            At(0),
            At(1),
            At(2),
            At(3),
            At(4),
            At(5),
            At(6),
            new(says.Weekday, At(0), Weekday(yesterday), WeekdayCut(yesterday), Weekday(tomorrow), WeekdayCut(tomorrow)),
            new(says.Day, says.Day, Number(yesterday), Number(yesterday), Number(tomorrow), Number(tomorrow)),
            new(says.Month, At(1), Month(monthBefore), MonthCut(monthBefore), Month(monthAfter), MonthCut(monthAfter)),
            [.. Enumerable.Range(-DateArtSays.Today, 13).Select(i => day.AddDays(i)).Select(d => new DateNear(Brief(locale, d.DayOfWeek), Number(d)))],
            HeldTime.Widest(Enum.GetValues<DayOfWeek>().Select(d => Brief(locale, d))),
            DateArtSays.Today - before,
            [.. Enumerable.Range(1, DateTime.DaysInMonth(day.Year, day.Month)).Select(d => LocaleFormat.Integer(locale, d))],
            CalendarDays.WeekStartOffset(first.DayOfWeek, region.WeekStart),
            day,
            DayFirst(locale),
            name => Capitals(locale, name));
    }

    /// <summary>
    /// [S-22984] A name in the language's capitals, without culture data: Turkish keeps its dotted i, Greek writes no accent on a capital. A script without
    /// capitals reads as it is.
    /// </summary>
    internal static string Capitals(Locale locale, string name) => locale switch
    {
        Locale.Tr => name.Replace('i', '\u0130').ToUpperInvariant(),
        Locale.El => string.Concat(name.Select(Unaccented)).ToUpperInvariant(),
        _ => name.ToUpperInvariant(),
    };

    private static char Unaccented(char letter)
        => "\u03AC\u03AD\u03AE\u03AF\u03CC\u03CD\u03CE\u0386\u0388\u0389\u038A\u038C\u038E\u038F".IndexOf(letter, StringComparison.Ordinal) is var at and >= 0
            ? "\u03B1\u03B5\u03B7\u03B9\u03BF\u03C5\u03C9"[at % 7]
            : letter;

    /// <summary>Whether the language writes the day before the month in figures.</summary>
    private static bool DayFirst(Locale locale)
    {
        var (day, _, _) = Split(locale, new(2026, 11, 28));
        return day.IndexOf(LocaleFormat.Integer(locale, 28), StringComparison.Ordinal) < day.IndexOf(LocaleFormat.Integer(locale, 11), StringComparison.Ordinal);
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
