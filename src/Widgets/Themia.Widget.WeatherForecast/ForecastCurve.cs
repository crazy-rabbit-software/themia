using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.WeatherForecast;

/// <summary>A word of the curve, about the middle of its day's column.</summary>
public sealed record ForecastWord(double X, double Top, AnswerText Text, ColourRole Role);

/// <summary>A sky's glyph, 16 across.</summary>
public readonly record struct ForecastSky(int Day, double X, double Top);

/// <summary>What the curve draws in one size: the lines (each unbroken run of days), the days' rain on the axis, the words and the skies.</summary>
/// <param name="Axis">Where the hairline stands.</param>
/// <param name="Lined">Whether the lines have their room; without them the figures stand as text.</param>
public sealed record ForecastPlot(
    double Axis,
    bool Lined,
    IReadOnlyList<IReadOnlyList<ChartPoint>> Highs,
    IReadOnlyList<IReadOnlyList<ChartPoint>> Lows,
    IReadOnlyList<(double Left, double Width, double Height)> Rain,
    IReadOnlyList<ForecastWord> Words,
    IReadOnlyList<ForecastSky> Skies);

/// <summary>
/// [S-21215] The days side by side: their highs and lows as two quiet lines from edge to edge on one scale, their rain on the axis in the
/// accent. A day with no figure breaks its line. Pure.
/// </summary>
public static class ForecastCurve
{
    /// <summary>A day's least column.</summary>
    public const double Column = 60;

    /// <summary>From these heights under the sentence the lines stand, then the amount over the chance, then the wind.</summary>
    public const double LinesFrom = 150, AmountFrom = 220, WindFrom = 270;

    /// <summary>The rain's scale: this much, mm, fills its room; a bar's width and its least height.</summary>
    public const double RainTop = 10, RainWidth = 24, RainLeast = 4;

    /// <summary>The rain's room on the axis, a little air over it.</summary>
    private const double RainRoom = 20;

    /// <summary>A corner towards the other line: both neighbours this far off, the lines this far apart, and the figure goes to its open side.</summary>
    private const double Corner = 10, Open = 44;

    /// <summary>The coldest and the warmest of <paramref name="values"/>; nothing usable is 0..1.</summary>
    public static (double Coldest, double Warmest) Scale(IEnumerable<double?> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var held = values.OfType<double>().Where(double.IsFinite).ToList();
        return held.Count == 0 ? (0, 1) : (held.Min(), held.Max());
    }

    /// <summary>The plot of the first <paramref name="days"/> of <paramref name="week"/> in a box.</summary>
    public static ForecastPlot Of(ForecastWeek week, int days, double width, double height, ForecastWidths widths)
    {
        ArgumentNullException.ThrowIfNull(week);
        ArgumentNullException.ThrowIfNull(widths);
        double Of(double length) => CardForms.Of(length);
        var tall = height + LayoutMath.Tolerance;
        var shown = week.Days.Take(days).ToList();
        var column = width / Math.Max(1, shown.Count);
        double X(int day) => (day + 0.5) * column;
        var line = AnswerType.Caption.LineHeight;
        var next = line + FamilySpace.LeastInset;
        var skies = FamilySpace.S1 + line + FamilySpace.LeastInset;
        var under = skies + FamilyShape.Icon + FamilySpace.S1;
        var lined = tall >= Of(LinesFrom);
        var more = !lined ? 0 : tall >= Of(WindFrom) ? 2 : tall >= Of(AmountFrom) ? 1 : 0;
        var axis = Math.Floor(height - AnswerAxis.Band - (more * next));
        var word = axis + FamilyShape.Hairline;
        var (top, foot) = (under + line + FamilySpace.S1, axis - RainRoom - line - FamilySpace.S1);
        var words = new List<ForecastWord>();
        var rain = new List<(double, double, double)>();

        double Y(double value) => widths.Warmest > widths.Coldest ? foot - ((value - widths.Coldest) / (widths.Warmest - widths.Coldest) * (foot - top)) : (top + foot) / 2;
        double?[] Along(Func<ForecastDay, double?> of) => [.. shown.Select(d => of(d) is { } v && double.IsFinite(v) ? Y(v) : (double?)null)];
        var (highs, lows) = (Along(d => d.High), Along(d => d.Low));
        var (over, below) = (Runs(highs, X, width), Runs(lows, X, width));

        for (var i = 0; i < shown.Count; i++)
        {
            var day = shown[i];
            var today = day.Day == week.Today;
            words.Add(new(X(i), FamilySpace.S1, AnswerText.In(ForecastRow.Name(week, day), today ? ColourRole.TextPrimary : ColourRole.TextSecondary, today), ColourRole.TextSecondary));
            if (lined)
            {
                var apart = highs[i] is { } a && lows[i] is { } b && b - a > Open;
                Figure(highs, over, i, day.High, up: true, apart);
                Figure(lows, below, i, day.Low, up: false, apart);
            }
            else
            {
                words.Add(new(X(i), under, WeatherWords.HighLow(day), ColourRole.TextPrimary));
            }

            if (WeatherWords.IsWet(day))
            {
                var chance = ForecastRow.Chance(week, day);
                if (lined && day.Precipitation is { } amount and > 0)
                {
                    rain.Add((Math.Round(X(i) - (RainWidth / 2)), RainWidth, Math.Round(Math.Max(RainLeast, Math.Min(1, amount / RainTop) * (RainRoom - FamilySpace.S1)))));
                }

                if (more > 0)
                {
                    Say(i, word, ForecastRow.Amount(week, day), ColourRole.TextPrimary);
                    Say(i, word + next, chance, ColourRole.TextSecondary);
                }
                else
                {
                    Say(i, lined ? word : under + next, chance, ColourRole.TextPrimary);
                }
            }

            if (more > 1 && day.WindMax is not null)
            {
                Say(i, word + (2 * next), WeatherReport.Wind(day.WindMax), ColourRole.TextTertiary);
            }
        }

        return new ForecastPlot(axis, lined, lined ? over : [], lined ? below : [], rain, words, [.. shown.Select((_, i) => new ForecastSky(i, Math.Round(X(i) - (FamilyShape.Icon / 2)), skies))]);

        void Say(int day, double at, string text, ColourRole role)
        {
            if (text.Length > 0)
            {
                words.Add(new(X(day), at, text, role));
            }
        }

        // A figure stands over a high and under a low, clear of its line over the figure's whole width; at a corner that points to the other
        // line it stands on the open side.
        void Figure(double?[] points, IReadOnlyList<IReadOnlyList<ChartPoint>> lines, int i, double? value, bool up, bool apart)
        {
            if (points[i] is not { } y)
            {
                return;
            }

            var away = up ? -1 : 1;
            var corner = apart && i > 0 && i < points.Length - 1 && new[] { points[i - 1], points[i + 1] }.All(p => p is { } n && (n - y) * away > Corner);
            var above = up != corner;
            var half = (up ? widths.SmallHigh : widths.SmallLow) / 2;
            var edge = Reach(lines, X(i) - half, X(i) + half, above) ?? y;
            var at = above ? edge - FamilySpace.S1 - line : edge + FamilySpace.S1;
            words.Add(new(X(i), Math.Round(at), AnswerText.In(WeatherReport.Degrees(value), up ? ColourRole.TextPrimary : ColourRole.TextSecondary, up), ColourRole.TextPrimary));
        }
    }

    /// <summary>The unbroken runs of <paramref name="points"/>; one that starts or ends the days is held out level to the plot's edge.</summary>
    private static List<IReadOnlyList<ChartPoint>> Runs(double?[] points, Func<int, double> x, double width)
    {
        var runs = new List<IReadOnlyList<ChartPoint>>();
        var run = new List<ChartPoint>();
        for (var i = 0; i <= points.Length; i++)
        {
            if (i < points.Length && points[i] is { } y)
            {
                if (i == 0)
                {
                    run.Add(new(0, y));
                }

                run.Add(new(x(i), y));
                if (i == points.Length - 1)
                {
                    run.Add(new(width, y));
                }
            }
            else if (run.Count > 0)
            {
                runs.Add(run);
                run = [];
            }
        }

        return runs;
    }

    /// <summary>The highest (or lowest) a line runs between <paramref name="from"/> and <paramref name="to"/>; null where none does.</summary>
    private static double? Reach(IReadOnlyList<IReadOnlyList<ChartPoint>> lines, double from, double to, bool highest)
    {
        double? best = null;
        foreach (var points in lines)
        {
            for (var k = 0; k + 1 < points.Count; k++)
            {
                var (a, b) = (points[k], points[k + 1]);
                var (left, right) = (Math.Max(from, a.X), Math.Min(to, b.X));
                if (left > right || b.X <= a.X)
                {
                    continue;
                }

                foreach (var x in new[] { left, right })
                {
                    var y = a.Y + ((b.Y - a.Y) * (x - a.X) / (b.X - a.X));
                    best = best is not { } held ? y : highest ? Math.Min(held, y) : Math.Max(held, y);
                }
            }
        }

        return best;
    }
}
