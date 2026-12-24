using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Timers;

/// <summary>[S-21511] A stretch of a figure: its digits, or the unit beside them (the digits' step's own smaller one, in the secondary role).</summary>
public readonly record struct TimeRun(string Text, bool Unit);

/// <summary>
/// [S-21511] The figure of a time widget, cut from one whole translated sentence ("6:45 AM", "3d 5h", "2 days ago"): what holds a digit
/// is the figure, the letters and words round it its unit, wherever the language puts them. Digits stand on the step, units on the smaller one,
/// a narrow space where the sentence has one after the digits and a whole one before the next. Pure.
/// </summary>
public static class TimeFigure
{
    /// <summary>The space between digits and their unit.</summary>
    public const char Narrow = '\u2009';

    /// <summary>The space before the next digits; it does not break and is measured at an end too.</summary>
    public const char Space = '\u00A0';

    /// <summary>The runs of <paramref name="sentence"/>, in its order; one with no digit at all is one figure ("Now").</summary>
    public static IReadOnlyList<TimeRun> Runs(string? sentence)
    {
        var words = string.Join(Space, (sentence ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (!words.Any(char.IsDigit))
        {
            return words.Length == 0 ? [] : [new TimeRun(words, false)];
        }

        var runs = new List<TimeRun>();
        for (var at = 0; at < words.Length;)
        {
            var figure = Figure(words, at);
            var end = at + figure;
            while (figure == 0 && end < words.Length && Figure(words, end) == 0)
            {
                end++;
            }

            var text = words[at..end];
            runs.Add(figure > 0 ? new TimeRun(text, false) : new TimeRun(runs.Count > 0 && text[0] == Space && text.Length > 1 ? Narrow + text[1..] : text, true));
            at = end;
        }

        return runs;
    }

    /// <summary>How long the digits are that start at <paramref name="at"/>, with a sign before them and what stands between two of them (6:45, 88:88.8, −2); 0: none.</summary>
    private static int Figure(string text, int at)
    {
        var end = at;
        if (text[end] is '-' or '\u2212' && end + 1 < text.Length)
        {
            end++;
        }

        if (!char.IsDigit(text[end]))
        {
            return 0;
        }

        while (end < text.Length && (char.IsDigit(text[end]) || (text[end] is ':' or '.' or ',' or '\u066B' && end + 1 < text.Length && char.IsDigit(text[end + 1]))))
        {
            end++;
        }

        return end - at;
    }
}

/// <summary>[S-21512] The one table of steps the alarm and the timers draw their figure on, and what goes with each. Pure.</summary>
public static class TimeSteps
{
    /// <summary>The digits' share of a step: a figure's height is its digits', never its line box.</summary>
    public const double Digits = LineInk.FaceCap;

    /// <summary>The card a figure reaches the hero step from: this wide and high, or this wide alone.</summary>
    public const double HeroWidth = 400, HeroHeight = 300, HeroAlone = 800, HeroAloneHeight = 180;

    /// <summary>A panel's steps for a card, the largest first; a figure that does not fit takes the next.</summary>
    public static IReadOnlyList<double> Panel(double cardWidth, double cardHeight)
        => (cardWidth >= HeroWidth && cardHeight >= HeroHeight) || (cardWidth >= HeroAlone && cardHeight >= HeroAloneHeight) ? [68, 40, 28, 20] : [40, 28, 20];

    /// <summary>A tile's steps.</summary>
    public static IReadOnlyList<double> Tile { get; } = [28, 20, 14];

    /// <summary>The digits' height on a step, a whole DIP.</summary>
    public static double Height(double size, double textScale = 1) => Math.Round(size * Digits * textScale);

    /// <summary>The step of a size, strong.</summary>
    public static TypeStep Of(double size) => size switch
    {
        < FamilyType.CaptionSize => new TypeStep(size * FamilyType.TextScale, FamilyType.Caption.LineHeight, true),
        FamilyType.CaptionSize => FamilyType.Caption with { SemiBold = true },
        FamilyType.BodySize => FamilyType.BodyStrong,
        FamilyType.TitleSize => FamilyType.Title,
        28 => FamilyType.Big28,
        40 => FamilyType.Big40,
        68 => FamilyType.Hero68,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "not a step of a time figure"),
    };

    /// <summary>The size of the unit beside digits of <paramref name="size"/>: 12 with 12, 14 up to 28, 20 with 40, 28 with 68.</summary>
    public static double Unit(double size) => size switch
    {
        <= FamilyType.CaptionSize => size,
        <= 28 => FamilyType.BodySize,
        <= 40 => FamilyType.TitleSize,
        _ => 28,
    };

    /// <summary>The line of a step.</summary>
    public static double Line(double size, double textScale = 1) => Math.Ceiling((size <= FamilyType.CaptionSize ? FamilyType.CaptionLine : FamilyType.LineOf(size)) * textScale);
}
