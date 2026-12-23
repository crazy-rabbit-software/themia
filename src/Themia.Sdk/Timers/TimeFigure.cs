using System.Text;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Timers;

/// <summary>[S-21511] A stretch of a figure: its digits, or the unit beside them (the digits' step's own smaller one, in the secondary role).</summary>
public readonly record struct TimeRun(string Text, bool Unit);

/// <summary>
/// [S-21511] The figure of a time widget, cut from one whole translated sentence ("6:45 AM", "3 d 5 h", "2 days ago"): what holds a digit
/// is the figure, the words round it its unit, wherever the language puts them. Digits stand on the step, units on the smaller one,
/// a narrow space after the digits and a whole one before the next. Pure.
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
        var words = (sentence ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (!words.Any(IsFigure))
        {
            return words.Length == 0 ? [] : [new TimeRun(string.Join(Space, words), false)];
        }

        var runs = new List<TimeRun>();
        var unit = new StringBuilder();
        void Close()
        {
            if (unit.Length > 0)
            {
                runs.Add(new TimeRun(unit.ToString(), true));
                unit.Clear();
            }
        }

        for (var i = 0; i < words.Length; i++)
        {
            var figure = IsFigure(words[i]);
            var before = i == 0 ? (char?)null : figure ? Space : IsFigure(words[i - 1]) ? Narrow : Space;
            if (before is { } gap)
            {
                unit.Append(gap);
            }

            if (figure)
            {
                Close();
                runs.Add(new TimeRun(words[i], false));
            }
            else
            {
                unit.Append(words[i]);
            }
        }

        Close();
        return runs;
    }

    /// <summary>Digits with what stands in them (6:45, 88:88.8, −2): no letter, so a "3d" written as one word stays whole.</summary>
    private static bool IsFigure(string word) => word.Any(char.IsDigit);
}

/// <summary>[S-21512] The one table of steps the alarm and the timers draw their figure on, and what goes with each. Pure.</summary>
public static class TimeSteps
{
    /// <summary>The digits' share of a step: a figure's height is its digits', never its line box.</summary>
    public const double Digits = LineInk.FaceCap;

    /// <summary>The card a figure reaches the hero step from: this wide and high, or this wide alone.</summary>
    public const double HeroWidth = 400, HeroHeight = 300, HeroAlone = 800;

    /// <summary>A panel's steps for a card, the largest first; a figure that does not fit takes the next.</summary>
    public static IReadOnlyList<double> Panel(double cardWidth, double cardHeight)
        => (cardWidth >= HeroWidth && cardHeight >= HeroHeight) || cardWidth >= HeroAlone ? [68, 40, 28, 20] : [40, 28, 20];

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
