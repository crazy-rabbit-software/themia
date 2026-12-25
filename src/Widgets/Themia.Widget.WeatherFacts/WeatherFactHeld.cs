using System.Text.RegularExpressions;
using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;

namespace Themia.Widget.WeatherFacts;

/// <summary>Which of its widest wordings a time takes while a record is written for its room ([S-22373]).</summary>
public enum WeatherWide
{
    /// <summary>The time as it is.</summary>
    None,
    Clock,
    Midnight,
    Weekday,
}

/// <summary>
/// [S-22373] The room a fact's words keep, so that the card's form follows no live value: the same record is written again with the widest times,
/// and every number in it becomes the widest its unit can have. The card lays by these and writes the present ones.
/// </summary>
internal static partial class WeatherFactHeld
{
    /// <summary>The digits of a time are kept out of the numbers' way until the end.</summary>
    private const char Kept = '\uE000';

    private const char Seam = '\u0001';

    public static string Weekday(Locale locale, NameWidth width) => HeldTime.Weekday(locale, width);

    /// <summary>The widest full hour in a sentence.</summary>
    public static string Hour(Locale locale) => Keep(HeldTime.HourSaid(locale));

    /// <summary>The widest clock time.</summary>
    public static string Time(Locale locale) => HeldTime.Clock(locale);

    /// <summary>The widest a day's sky is said in a row: a week's days stand together or not at all.</summary>
    public static string Sky(Locale locale)
        => HeldTime.Widest(Enumerable.Range(0, 100).Where(code => WeatherReport.Look(code) != WeatherLook.Unknown).Select(code => WeatherWords.Brief(locale, code)));

    /// <summary>The widest a day's rain is said in a row at its shortest: an amount, or a chance alone.</summary>
    public static string Rain(Locale locale)
        => HeldTime.Widest([WeatherReport.Precipitation(locale, 8.8), WeatherReport.Precipitation(locale, 188), WeatherReport.Chance(locale, 100)]);

    public static string Keep(string time) => string.Concat(time.Select(c => char.IsDigit(c) ? (char)(Kept + (int)char.GetNumericValue(c)) : c));

    /// <summary><paramref name="card"/> with the room of <paramref name="wides"/>, the same record written wide. A room it has already stays.</summary>
    public static FactCard Hold(FactCard card, IReadOnlyList<FactCard> wides, string number)
    {
        IReadOnlyList<FactFigure> Figures(Func<FactCard, IReadOnlyList<FactFigure>> of) => FiguresOf(of(card), [.. wides.Select(of)], number);
        IReadOnlyList<FactWords> Words(Func<FactCard, IReadOnlyList<FactWords>> of) => WordsOf(of(card), [.. wides.Select(of)], number);
        return card with
        {
            Figures = Figures(c => c.Figures),
            ShortFigures = Figures(c => c.ShortFigures),
            Dot = Figures(c => c.Dot is { } dot ? [dot] : []).FirstOrDefault(),
            Note = Words(c => c.Note is { } note ? [note] : []).FirstOrDefault(),
            Says = Words(c => c.Says is { } says ? [says] : []).FirstOrDefault(),
            Context = Words(c => c.Context),
            Line = card.Line is null ? null : Words(c => c.Line ?? []),
            Rows = [.. card.Rows.Select((row, i) => row with { Held = row.Held ?? Row(i) })],
        };

        // A row's name leaves room for the shortest wording of its value: the widest that one can be.
        string? Row(int i) => wides.Where(w => i < w.Rows.Count && w.Rows[i].Row.Values.Count > 0).Select(w => Wide(w.Rows[i].Row.Values[^1].Text, number)).MaxBy(t => t.Length);
    }

    private static IReadOnlyList<FactFigure> FiguresOf(IReadOnlyList<FactFigure> figures, IReadOnlyList<IReadOnlyList<FactFigure>> wides, string number)
        => [.. figures.Select((figure, i) => figure.Held.Count > 0 ? figure : figure with
        {
            Held = [.. wides.Where(w => i < w.Count).Select(w => new FactFigure([.. w[i].Parts.Select(p => Wide(p, number))])).Distinct()],
        })];

    private static IReadOnlyList<FactWords> WordsOf(IReadOnlyList<FactWords> phrases, IReadOnlyList<IReadOnlyList<FactWords>> wides, string number)
        => [.. phrases.Select((phrase, i) => phrase.Held.Count > 0 ? phrase : new FactWords(phrase.Ways)
        {
            AsIs = phrase.AsIs,
            Held = [.. wides.Where(w => i < w.Count).Select(w => new FactWords([.. w[i].Ways.Select(s => Wide(s, number))])).DistinctBy(w => w.ToString())],
        })];

    /// <summary>A number apart from its unit is widened by it all the same.</summary>
    private static FigurePart Wide(FigurePart part, string number)
        => Wide(part.Number + Seam + part.Unit, number).Split(Seam) is [var figure, var unit] ? new FigurePart(figure, unit) : part;

    private static string Wide(string text, string number)
    {
        var wide = Numbers().Replace(text, m => m.Groups["heat"].Success ? "-88" : m.Groups["share"].Success ? "100" : m.Groups["step"].Success ? "88"
            : m.Groups["rain"].Success || m.Value.Any(c => !char.IsDigit(c)) ? "88.8" : number);
        return string.Concat(wide.Select(c => c is >= Kept and < (char)(Kept + 10) ? (char)('0' + c - Kept) : c));
    }

    [GeneratedRegex(@"(?<heat>[-\u2212]?\d+(?=\u0001?\s*°))|(?<share>\d+(?=\u0001?\s*[%٪])|(?<=[%٪]\s*)\d+)|(?<rain>\d+([.,٫]\d+)?(?=\u0001?\s*mm))|(?<step>(?<=[+\u2212])\d+)|\d+([.,٫]\d+)?")]
    private static partial Regex Numbers();
}
