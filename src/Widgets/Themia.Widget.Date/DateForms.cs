using System.Collections.Concurrent;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Kit;
using Themia.Widget.Date;

namespace Themia.Core.Widgets;

/// <summary>[S-20770] A part of a day a face can draw on a line of its own.</summary>
public enum DatePart
{
    /// <summary>"Tuesday, November 17".</summary>
    Long,

    /// <summary>"Tue, Nov 17".</summary>
    Short,

    /// <summary>"11/17/2026".</summary>
    Numeric,

    /// <summary>"Tuesday".</summary>
    Weekday,

    /// <summary>"Tue".</summary>
    WeekdayShort,

    /// <summary>"November 17".</summary>
    MonthDay,

    /// <summary>"Nov 17".</summary>
    MonthDayShort,

    /// <summary>"November".</summary>
    Month,

    /// <summary>"Nov".</summary>
    MonthShort,

    /// <summary>"17": what is left of a date in the least card.</summary>
    Day,

    /// <summary>The numeric date without its year: "11/17", "17.11.".</summary>
    NumericDay,

    /// <summary>The first of its two numbers with what parts them: "11/", "17.".</summary>
    NumericFirst,

    /// <summary>The second: "17", "11.".</summary>
    NumericSecond,

    /// <summary>"2026".</summary>
    Year,
}

/// <summary>[S-20770] A line of a date's face: what it says, on which step, and whether it is one of the quieter ones.</summary>
public readonly record struct DateRow(DatePart Part, TypeStep Step, bool Quiet = false);

/// <summary>
/// [S-20770] A date's form: how much it says (its level, each saying all of the one before) and its lines, top to bottom;
/// <paramref name="Lead"/>: a number standing before them.
/// </summary>
public sealed record DateForm(int Detail, IReadOnlyList<DateRow> Rows, DateRow? Lead = null)
{
    /// <summary>The size the day is drawn at, at scale 1: what the form is judged by.</summary>
    public double Day { get; init; }

    /// <summary>The share of its own width and of its height its level joins at (<see cref="GrowForm.Of"/>); infinite: other forms open it.</summary>
    public (double Across, double Down) Joins { get; init; }

    /// <summary>Whether a card of a new one's height draws the day no larger than its line does (<see cref="DateForms.Capped"/>), so that a line stays one there.</summary>
    public bool Capped { get; init; }
}

/// <summary>[S-20770] The form a card holds, its scale (<paramref name="Held"/>: under what it would fill) and the insets it keeps.</summary>
public readonly record struct DateFit(DateForm Form, double Scale, double InsetX, double InsetY, bool Held);

/// <summary>
/// [S-20770] The date's forms (WR-156, WR-157), over <see cref="FormGrowth"/>, each style's own. The day of the month is the one
/// thing; the month, the weekday and the long names (the year) join in that order, each where the day is about as large
/// with it, and stay. A style says the same on one line, on two, on three or beside its number, whichever draws the day
/// largest. Held to the language's widest day in every part, so neither its form nor its size changes with the day. Pure.
/// </summary>
public static class DateForms
{
    private static readonly DateOnly First = new(2024, 1, 1);

    private const int Days = 731;

    private static readonly ConcurrentDictionary<(Locale, DatePart), string> Held = new();

    private static TypeStep Line => DateLayout.LineStep;

    private static TypeStep Number => DateLayout.NumberStep;

    private static TypeStep Under => FamilyType.Under(DateLayout.NumberStep);

    /// <summary>The words' step beside the page's number: two lines as tall as its figures.</summary>
    private static TypeStep Beside => FamilyType.Regular(FamilyType.Title);

    /// <summary>The words' step beside a number in a style of words.</summary>
    private static TypeStep Words => FamilyType.Big28;

    /// <summary>The most a capped form draws the day at in a content height: a line's size up to a new card's, from there on quickly more.</summary>
    public static double Capped(double height)
    {
        var line = FormGrowth.Within(Line.LineHeight + (2 * FamilySpace.Inset), FormGrowth.InsetAt);
        return Line.FontSize * (height <= line ? height / line : 1 + (2 * (height - line) / line));
    }

    /// <summary>Only a form that opens nothing.</summary>
    private static readonly (double, double) Never = (double.PositiveInfinity, double.PositiveInfinity);

    private static readonly DateForm Alone = new(0, [new(DatePart.Day, Number)]) { Day = Number.FontSize };

    /// <summary>The day and its month: the day over it, or on one line.</summary>
    private static readonly DateForm[] DayMonth =
    [
        new(1, [new(DatePart.Day, Number), new(DatePart.MonthShort, Words, Quiet: true)]) { Day = Number.FontSize },
        One(1, DatePart.MonthDayShort, 0.55),
    ];

    private static readonly DateForm[] ShortForms =
    [
        One(2, DatePart.Short, 0.8),
        Lines(2, DatePart.WeekdayShort, DatePart.MonthDayShort),
        Column(2, DatePart.WeekdayShort, DatePart.MonthShort, (0, 0.5)),
        Aside(2, DatePart.WeekdayShort, DatePart.MonthShort, Words, Never) with { Capped = true },
        .. DayMonth,
        Alone,
    ];

    private static readonly DateForm[] LongForms =
    [
        One(3, DatePart.Long, 0.8),
        Lines(3, DatePart.Weekday, DatePart.MonthDay),
        Column(3, DatePart.Weekday, DatePart.Month, (0.5, 0.5)),
        Aside(3, DatePart.Weekday, DatePart.Month, Words, Never) with { Capped = true },
        .. ShortForms,
    ];

    private static readonly DateForm[] NumericForms = [NumericLine, Lines(2, DatePart.NumericDay, DatePart.Year), Three(DatePart.NumericFirst, DatePart.NumericSecond, DatePart.Year), .. NumericLess];

    private static readonly DateForm[] NumericYearFirst = [NumericLine, Lines(2, DatePart.Year, DatePart.NumericDay), Three(DatePart.Year, DatePart.NumericFirst, DatePart.NumericSecond), .. NumericLess];

    private static DateForm NumericLine => One(2, DatePart.Numeric, 0.75);

    /// <summary>What a numeric date says without its year.</summary>
    private static DateForm[] NumericLess =>
    [
        One(1, DatePart.NumericDay, 0.6),
        Lines(1, DatePart.NumericFirst, DatePart.NumericSecond) with { Joins = (0, 0.5) },
        Alone,
    ];

    private static readonly DateForm[] PageForms =
    [
        Stack(3, DatePart.Weekday, DatePart.Month),
        Aside(3, DatePart.Weekday, DatePart.Month, Beside, (0.55, 0)),
        One(3, DatePart.Long, 0.8),
        Stack(2, DatePart.WeekdayShort, DatePart.MonthShort) with { Joins = Never },
        Aside(2, DatePart.WeekdayShort, DatePart.MonthShort, Beside, default),
        new(2, [new(DatePart.WeekdayShort, Words, Quiet: true), new(DatePart.Day, Number), new(DatePart.MonthShort, Words, Quiet: true)]) { Day = Number.FontSize, Joins = (0, 0.5) },
        One(2, DatePart.Short, 0.8),
        .. DayMonth,
        Alone,
    ];

    private static DateForm One(int detail, DatePart part, double joins) => new(detail, [new(part, Line)]) { Day = Line.FontSize, Joins = (joins, 0) };

    private static DateForm Lines(int detail, DatePart first, DatePart second) => new(detail, [new(first, Line), new(second, Line)]) { Day = Line.FontSize, Joins = Never };

    /// <summary>A numeric date as three lines: a narrow column.</summary>
    private static DateForm Three(DatePart first, DatePart second, DatePart third) => new(2, [new(first, Line), new(second, Line), new(third, Line)]) { Day = Line.FontSize, Joins = (0, 0.7) };

    /// <summary>The weekday, the day as large as a page's, the month: a square or a column.</summary>
    private static DateForm Column(int detail, DatePart weekday, DatePart month, (double, double) joins)
        => new(detail, [new(weekday, Line), new(DatePart.Day, Number), new(month, Line)]) { Day = Number.FontSize, Joins = joins };

    private static DateForm Stack(int detail, DatePart weekday, DatePart month)
        => new(detail, [new(weekday, Under, Quiet: true), new(DatePart.Day, Number), new(month, Under, Quiet: true)]) { Day = Number.FontSize };

    private static DateForm Aside(int detail, DatePart weekday, DatePart month, TypeStep words, (double, double) joins)
        => new(detail, [new(weekday, words, Quiet: true), new(month, words, Quiet: true)], new DateRow(DatePart.Day, Number)) { Day = Number.FontSize, Joins = joins };

    /// <summary>The forms of <paramref name="style"/> in <paramref name="locale"/>, the richest first, the day alone last.</summary>
    public static IReadOnlyList<DateForm> Of(DateWidgetStyle style, Locale locale) => style switch
    {
        DateWidgetStyle.Page => PageForms,
        DateWidgetStyle.Short => ShortForms,
        DateWidgetStyle.Numeric => YearFirst(locale) ? NumericYearFirst : NumericForms,
        _ => LongForms,
    };

    /// <summary>The form of <paramref name="style"/> a card of <paramref name="width"/> by <paramref name="height"/> holds, each axis less <paramref name="inset"/> at both ends.</summary>
    public static DateFit Fit(DateWidgetStyle style, Locale locale, double width, double height, Func<double, double> inset, Func<string, TypeStep, double>? measured = null)
    {
        ArgumentNullException.ThrowIfNull(inset);
        var forms = Of(style, locale);
        var needs = forms.Select(f => Need(f, locale, measured)).ToList();
        var chosen = FormGrowth.Fit([.. forms.Zip(needs, Grow)], width, height, inset);
        var (form, need) = (forms[chosen.Index], needs[chosen.Index]);
        var scale = chosen.Size / form.Day;
        var fills = Math.Min(FormGrowth.Within(width, inset) / need.Width, FormGrowth.Within(height, inset) / need.Height);
        return new DateFit(form, scale, inset(width), inset(height), scale < fills * 0.999);
    }

    private static GrowForm Grow(DateForm form, FormNeed need)
    {
        var grown = GrowForm.Of(form.Detail, need, form.Day, form.Joins.Across, form.Joins.Down);
        return form.Capped ? grown with { Size = (width, height) => Math.Min(grown.Size(width, height), Capped(height)) } : grown;
    }

    /// <summary>What <paramref name="form"/> needs at its own steps, on the language's widest days; <paramref name="measured"/>: a text's width as it is drawn (else on the family's widest advances).</summary>
    public static FormNeed Need(DateForm form, Locale locale, Func<string, TypeStep, double>? measured = null)
    {
        ArgumentNullException.ThrowIfNull(form);
        double width = 0, height = 0, text = double.PositiveInfinity;
        foreach (var row in form.Rows)
        {
            width = Math.Max(width, Wide(row, locale, measured));
            height += row.Step.LineHeight;
            text = Math.Min(text, row.Step.FontSize);
        }

        height -= LineInk.Of(form.Rows[0].Step).Over + LineInk.Of(form.Rows[^1].Step).Under;
        if (form.Lead is { } lead)
        {
            width += Wide(lead, locale, measured) + Gap;
            height = Math.Max(height, lead.Step.LineHeight - LineInk.Of(lead.Step).Over - LineInk.Of(lead.Step).Under);
        }

        return new FormNeed(form.Detail, width, height, text) { Reads = form.Day };
    }

    /// <summary>The gap between the page's number and the words beside it.</summary>
    public const double Gap = FamilySpace.S3;

    private static double Wide(DateRow row, Locale locale, Func<string, TypeStep, double>? measured)
        => measured?.Invoke(HeldText(row.Part, locale), row.Step) ?? HeroFit.Ems(HeldText(row.Part, locale)) * row.Step.FontSize;

    /// <summary>What <paramref name="part"/> says of <paramref name="day"/>, through the language's own formats.</summary>
    public static string Text(DatePart part, Locale locale, DateOnly day) => part switch
    {
        DatePart.Long => DateLayout.Line(DateWidgetStyle.Long, locale, day),
        DatePart.Short => DateLayout.Line(DateWidgetStyle.Short, locale, day),
        DatePart.Numeric => DateLayout.Line(DateWidgetStyle.Numeric, locale, day),
        DatePart.Weekday => LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Wide),
        DatePart.WeekdayShort => LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short),
        DatePart.MonthDay => LocaleFormat.Date(locale, day, DateStyle.MonthDay),
        DatePart.MonthDayShort => LocaleFormat.Date(locale, day, DateStyle.MonthDayShort),
        DatePart.Month => LocaleFormat.MonthName(locale, day.Month, NameWidth.Wide),
        DatePart.MonthShort => LocaleFormat.MonthName(locale, day.Month, NameWidth.Short),
        DatePart.NumericDay => Split(locale, day).Day,
        DatePart.NumericFirst => Halves(locale, day).First,
        DatePart.NumericSecond => Halves(locale, day).Second,
        DatePart.Year => Split(locale, day).Year,
        _ => LocaleFormat.Integer(locale, day.Day),
    };

    /// <summary>The widest text of <paramref name="part"/> over two whole years ([S-15804]).</summary>
    public static string HeldText(DatePart part, Locale locale) => Held.GetOrAdd((locale, part), static key =>
    {
        var (most, widest) = (-1.0, string.Empty);
        for (var i = 0; i < Days; i++)
        {
            var text = Text(key.Item2, key.Item1, First.AddDays(i));
            var ems = HeroFit.Ems(text);
            if (ems > most)
            {
                (most, widest) = (ems, text);
            }
        }

        return widest;
    });

    /// <summary>Whether the language's numeric date begins with its year.</summary>
    public static bool YearFirst(Locale locale)
    {
        var whole = LocaleFormat.Date(locale, First.AddDays(44), DateStyle.Short);
        return whole.StartsWith(Digits(locale, First.Year), StringComparison.Ordinal);
    }

    /// <summary>
    /// The numeric date's year and the rest of it: the year's digits cut out with the separator between, the rest as the language
    /// writes it ("17.11." keeps its point). A date whose year is not found whole is all rest.
    /// </summary>
    private static (string Day, string Year) Split(Locale locale, DateOnly day)
    {
        var whole = LocaleFormat.Date(locale, day, DateStyle.Short);
        var year = Digits(locale, day.Year);
        var at = whole.IndexOf(year, StringComparison.Ordinal);
        if (at < 0)
        {
            year = year[^2..];
            at = whole.LastIndexOf(year, StringComparison.Ordinal);
        }

        if (at < 0)
        {
            return (whole, Digits(locale, day.Year));
        }

        var rest = at == 0 ? whole[year.Length..].TrimStart(' ', '/', '-', '.', '年') : whole[..at].TrimEnd(' ', '/', '-');
        return (rest.Trim(), year);
    }

    /// <summary>The numeric day's two numbers, what stands between them with the first; one that has no two is all the second.</summary>
    private static (string First, string Second) Halves(Locale locale, DateOnly day)
    {
        var both = Split(locale, day).Day;
        var parts = both.IndexOfAny(['/', '.', '-', ' ', '月']);
        return parts < 0 || parts == both.Length - 1 ? (string.Empty, both) : (both[..(parts + 1)].TrimEnd(), both[(parts + 1)..].TrimStart());
    }

    private static string Digits(Locale locale, int year) => string.Concat(year.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(c => LocaleFormat.Integer(locale, c - '0')));
}
