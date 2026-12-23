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

    /// <summary>"2026".</summary>
    Year,
}

/// <summary>[S-20770] A line of a date's face: what it says, on which step, and whether it is one of the quieter ones.</summary>
public readonly record struct DateRow(DatePart Part, TypeStep Step, bool Quiet = false);

/// <summary>[S-20770] A date's form: how much it says and its lines, top to bottom; <paramref name="Lead"/>: a number standing before them.</summary>
public sealed record DateForm(int Detail, IReadOnlyList<DateRow> Rows, DateRow? Lead = null)
{
    /// <summary>The step of what the form is judged by: the largest its words are drawn (the page: its number).</summary>
    public double Reads { get; init; }

    /// <summary>Its few parts stand in the middle of a small card, on the smaller inset.</summary>
    public bool Centred { get; init; }
}

/// <summary>[S-20770] The form a card holds, its scale and the insets it keeps.</summary>
public readonly record struct DateFit(DateForm Form, double Scale, double InsetX, double InsetY);

/// <summary>
/// [S-20770] The date's forms (WR-156, WR-157), over <see cref="FormFit"/>, each style's own, the richest first. The day of the
/// month is the one thing; the weekday, the month and the year are details. A style says the same on one line, on two or on
/// three, whichever draws its words larger; then with the language's short names; then without the weekday (the year); the day
/// alone last. Held to the language's widest day in every part, so neither its form nor its size changes with the day. Pure.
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
    private static TypeStep Beside => FamilyType.Title;

    private static readonly DateForm Alone = new(0, [new(DatePart.Day, FamilyType.Hero68)]) { Centred = true };

    /// <summary>The day over its month: a date without its weekday, stood up.</summary>
    private static readonly DateForm DayMonth = new(2, [new(DatePart.Day, FamilyType.Hero68), new(DatePart.MonthShort, FamilyType.Big28, Quiet: true)]) { Reads = FamilyType.Big28.FontSize, Centred = true };

    private static readonly DateForm[] ShortForms =
    [
        One(3, DatePart.Short),
        Lines(3, DatePart.WeekdayShort, DatePart.MonthDayShort),
        Column(3, DatePart.WeekdayShort, DatePart.MonthShort),
        One(2, DatePart.MonthDayShort),
        DayMonth,
        Alone,
    ];

    private static readonly DateForm[] LongForms =
    [
        One(4, DatePart.Long),
        Lines(4, DatePart.Weekday, DatePart.MonthDay),
        Column(4, DatePart.Weekday, DatePart.Month),
        .. ShortForms,
    ];

    private static readonly DateForm[] NumericForms =
    [
        One(3, DatePart.Numeric),
        Lines(3, DatePart.NumericDay, DatePart.Year),
        One(2, DatePart.NumericDay) with { Centred = true },
        Alone,
    ];

    private static readonly DateForm[] NumericYearFirst =
    [
        One(3, DatePart.Numeric),
        Lines(3, DatePart.Year, DatePart.NumericDay),
        One(2, DatePart.NumericDay) with { Centred = true },
        Alone,
    ];

    private static readonly DateForm[] PageForms =
    [
        Stack(4, DatePart.Weekday, DatePart.Month),
        Aside(4, DatePart.Weekday, DatePart.Month),
        One(4, DatePart.Long),
        Stack(3, DatePart.WeekdayShort, DatePart.MonthShort),
        Aside(3, DatePart.WeekdayShort, DatePart.MonthShort),
        new(3, [new(DatePart.WeekdayShort, FamilyType.Big28, Quiet: true), new(DatePart.Day, FamilyType.Hero68), new(DatePart.MonthShort, FamilyType.Big28, Quiet: true)]) { Reads = FamilyType.Hero68.FontSize },
        One(3, DatePart.Short),
        One(2, DatePart.MonthDayShort),
        DayMonth with { Reads = FamilyType.Hero68.FontSize },
        Alone,
    ];

    private static DateForm One(int detail, DatePart part) => new(detail, [new(part, Line)]) { Reads = Line.FontSize };

    private static DateForm Lines(int detail, DatePart first, DatePart second) => new(detail, [new(first, Line), new(second, Line)]) { Reads = Line.FontSize };

    /// <summary>The weekday, the day as large as a page's, the month: a square or a column, its words judged as a line's.</summary>
    private static DateForm Column(int detail, DatePart weekday, DatePart month)
        => new(detail, [new(weekday, Line), new(DatePart.Day, Number), new(month, Line)]) { Reads = Line.FontSize };

    private static DateForm Stack(int detail, DatePart weekday, DatePart month)
        => new(detail, [new(weekday, Under, Quiet: true), new(DatePart.Day, Number), new(month, Under, Quiet: true)]) { Reads = Number.FontSize };

    private static DateForm Aside(int detail, DatePart weekday, DatePart month)
        => new(detail, [new(weekday, Beside, Quiet: true), new(month, Beside, Quiet: true)], new DateRow(DatePart.Day, Number)) { Reads = Number.FontSize };

    /// <summary>The forms of <paramref name="style"/> in <paramref name="locale"/>, the richest first, the day alone last.</summary>
    public static IReadOnlyList<DateForm> Of(DateWidgetStyle style, Locale locale) => style switch
    {
        DateWidgetStyle.Page => PageForms,
        DateWidgetStyle.Short => ShortForms,
        DateWidgetStyle.Numeric => YearFirst(locale) ? NumericYearFirst : NumericForms,
        _ => LongForms,
    };

    /// <summary>The form of <paramref name="style"/> a card of <paramref name="width"/> by <paramref name="height"/> holds.</summary>
    public static DateFit Fit(DateWidgetStyle style, Locale locale, double width, double height, bool bare = false)
    {
        var forms = Of(style, locale);
        var needs = forms.Select(f => Need(f, locale).On(bare)).ToList();
        var chosen = FormFit.Fit(needs, width, height);
        var need = needs[chosen.Index];
        return new DateFit(forms[chosen.Index], chosen.Scale, need.InsetAt(width), need.InsetAt(height));
    }

    /// <summary>What <paramref name="form"/> needs at its own steps, on the language's widest days.</summary>
    public static FormNeed Need(DateForm form, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(form);
        double width = 0, height = 0, text = double.PositiveInfinity;
        foreach (var row in form.Rows)
        {
            width = Math.Max(width, Wide(row, locale));
            height += row.Step.LineHeight;
            text = Math.Min(text, row.Step.FontSize);
        }

        height -= LineInk.Of(form.Rows[0].Step).Over + LineInk.Of(form.Rows[^1].Step).Under;
        if (form.Lead is { } lead)
        {
            width += Wide(lead, locale) + Gap;
            height = Math.Max(height, lead.Step.LineHeight - LineInk.Of(lead.Step).Over - LineInk.Of(lead.Step).Under);
        }

        return new FormNeed(form.Detail, width, height, text) { Reads = form.Reads, Centred = form.Centred };
    }

    /// <summary>The gap between the page's number and the words beside it.</summary>
    public const double Gap = FamilySpace.S3;

    private static double Wide(DateRow row, Locale locale) => HeroFit.Ems(HeldText(row.Part, locale)) * row.Step.FontSize;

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

    private static string Digits(Locale locale, int year) => string.Concat(year.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(c => LocaleFormat.Integer(locale, c - '0')));
}
