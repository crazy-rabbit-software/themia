using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Sdk.Facts;

/// <summary>[S-21967] The one graph a card may have.</summary>
public abstract record FactGraph
{
    /// <summary>It says something else than the fact (the load under a temperature, a day's place in the year): only on a card from 200 high, after everything else.</summary>
    public bool Other { get; init; }

    /// <summary>The same over a longer time, for a graph on a card from 560 wide.</summary>
    public FactGraph? Longer { get; init; }
}

/// <summary>[S-21967] What was read: the meters' own graph, a line over it that says what it is and its highest.</summary>
/// <param name="Plot">The readings and what the plot's top stands for.</param>
/// <param name="Label">What the line is and how long ("CPU load, last hour").</param>
/// <param name="Peak">Its highest in words ("Peak 74 %"); null: not said.</param>
public sealed record FactHistory(MeterPlot Plot, string Label, FactWords? Peak = null) : FactGraph
{
    /// <summary>What the line is without how long ("CPU load"), for a card too narrow for the whole label.</summary>
    public string? Brief { get; init; }

    /// <summary>The kind's own figure as a dashed hairline, on the plot's scale; null: none. The plot then states its top.</summary>
    public double? Mark { get; init; }

    /// <summary>Whether the peak in words is where the plot has its highest, so its dot stands there.</summary>
    public bool Marked { get; init; } = true;
}

/// <summary>
/// A word on a curve's axis: at a point (a part of one too). <paramref name="Hour"/>: its hour of the day; the axis then keeps every second,
/// third, ... of them, as many as have their room. Null: a day or a month, with its tick, its word after it.
/// </summary>
public readonly record struct FactHour(double At, string Label, int? Hour = null);

/// <summary>A figure written at a point of the curve, over it or under it.</summary>
public readonly record struct FactPeak(int At, string Label, bool Under = false, bool Partner = false);

/// <summary>A limit across a curve, with its word; <paramref name="Warns"/>: the line over it is in caution.</summary>
public readonly record struct FactLimit(double At, string Label, bool Warns = false);

/// <summary>
/// [S-21967] What is expected: the weather group's hour graph. The first value is the one before now, so the line comes in from the card's
/// edge; now stands on the inset. The scale is the kind's, fixed or in steps, never the values' own.
/// </summary>
public sealed record FactCourse(IReadOnlyList<double> Values, double Low, double High) : FactGraph
{
    /// <summary>What now is called at the axis' start.</summary>
    public required string Now { get; init; }

    public IReadOnlyList<FactHour> Hours { get; init; } = [];

    public IReadOnlyList<FactPeak> Peaks { get; init; } = [];

    public FactLimit? Limit { get; init; }

    /// <summary>A second line on the same scale (the air under what it feels like), dashed.</summary>
    public IReadOnlyList<double> Partner { get; init; } = [];

    /// <summary>[S-22958] Its values are never near nothing (a temperature, the air's pressure): bars of it stand on its own lowest, not on the scale's foot.</summary>
    public bool Floats { get; init; }

    /// <summary>[S-22958] Its values are shares of a whole: its scale is the whole.</summary>
    public bool Share { get; init; }

    /// <summary>Drawn as a bar an hour: one from this value up is likely, so the accent's; null: a line.</summary>
    public double? Likely { get; init; }

    /// <summary>
    /// The least scale in whole <paramref name="step"/>s from <paramref name="low"/> to <paramref name="high"/> that holds every value: a scale
    /// is widened by its next step, never stretched to a value.
    /// </summary>
    public static (double Low, double High) Scale(IEnumerable<double> values, double low, double high, double step)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(step);
        foreach (var value in values.Where(double.IsFinite))
        {
            low = value < low ? low - (Math.Ceiling((low - value) / step) * step) : low;
            high = value > high ? high + (Math.Ceiling((value - high) / step) * step) : high;
        }

        return (low, high);
    }
}

/// <summary>[S-21967] A course's points in its box. Pure.</summary>
public static class FactCourses
{
    /// <summary>What a drawn-out curve keeps free over its highest point for a figure, and under its lowest.</summary>
    public const double Over = 19, Bare = FamilySpace.S1, Under = FamilySpace.S1;

    /// <summary>The least height of a plot whose points carry words.</summary>
    public const double Worded = 40;

    /// <summary>Where the value <paramref name="at"/> (a part of one too) stands across: now, the second value, on the inset; the last on the edge.</summary>
    public static double X(double at, int count, double width, double inset)
        => count < 3 ? inset : inset + ((at - 1) * (width - inset) / (count - 2));

    /// <summary>The height of <paramref name="value"/> in a plot <paramref name="height"/> high.</summary>
    public static double Y(FactCourse course, double value, double height)
    {
        ArgumentNullException.ThrowIfNull(course);
        var top = height < Worded ? Bare : Over;
        return top + ((height - top - Under) * (1 - Math.Clamp((value - course.Low) / (course.High - course.Low), 0, 1)));
    }

    /// <summary>The line through <paramref name="values"/>, in stretches between gaps, from the card's edge.</summary>
    public static IReadOnlyList<IReadOnlyList<ChartPoint>> Line(FactCourse course, IReadOnlyList<double> values, double width, double height, double inset)
    {
        ArgumentNullException.ThrowIfNull(values);
        var stretches = new List<IReadOnlyList<ChartPoint>>();
        var run = new List<ChartPoint>();
        for (var i = 0; i <= values.Count; i++)
        {
            if (i < values.Count && double.IsFinite(values[i]))
            {
                run.Add(new ChartPoint(X(i, values.Count, width, inset), Y(course, values[i], height)));
                continue;
            }

            if (run.Count > 1)
            {
                stretches.Add(run);
            }

            run = [];
        }

        return stretches;
    }
}

/// <summary>[S-21967] A service's hours as a course's values and its axis' words. Pure.</summary>
public static class FactHours
{
    /// <summary>The span from which the axis names the days, not the hours.</summary>
    public const int Days = 49;

    /// <summary>
    /// The hour before the one under way at <paramref name="now"/>, that one, and the <paramref name="span"/> after it, with the words under
    /// them: the hours, or from <see cref="Days"/> on the midnights by their weekday. Fewer than three hours: nothing to draw.
    /// </summary>
    public static (IReadOnlyList<double> Values, IReadOnlyList<FactHour> Hours) Of<THour>(
        Core.Localization.Locale locale, IReadOnlyList<THour> hours, Func<THour, DateTimeOffset> at, Func<THour, double?> value, DateTimeOffset now, int span)
    {
        ArgumentNullException.ThrowIfNull(hours);
        ArgumentNullException.ThrowIfNull(at);
        ArgumentNullException.ThrowIfNull(value);
        var current = -1;
        for (var i = 0; i < hours.Count && at(hours[i]) <= now; i++)
        {
            current = i;
        }

        if (current < 0 || hours.Count - current < 2)
        {
            return ([], []);
        }

        var shown = hours.Skip(current).Take(span + 1).ToList();
        var values = new List<double> { (current > 0 ? value(hours[current - 1]) : null) ?? value(shown[0]) ?? double.NaN };
        values.AddRange(shown.Select(h => value(h) ?? double.NaN));
        var words = new List<FactHour>();
        for (var i = 1; i < shown.Count; i++)
        {
            var time = at(shown[i]);
            if (time.Hour == 0)
            {
                words.Add(new FactHour(i + 1, Core.Localization.LocaleFormat.WeekdayName(locale, time.DayOfWeek, Core.Localization.NameWidth.Short), span >= Days ? null : 0));
            }
            else if (span < Days)
            {
                words.Add(new FactHour(i + 1, Label(locale, time.Hour), time.Hour));
            }
        }

        return (values, words);
    }

    /// <summary>"3 PM", "15": a full hour as an axis writes it, on the user's clock. [S-21878] LocaleFormat.Hour takes this place when it lands.</summary>
    public static string Label(Core.Localization.Locale locale, int hour)
        => Core.Localization.RegionFormat.Uses24Hour(locale)
            ? Core.Localization.LocaleFormat.Digits(locale, hour.ToString("00", System.Globalization.CultureInfo.InvariantCulture))
            : Core.Localization.LocaleFormat.Integer(locale, hour % 12 == 0 ? 12 : hour % 12) + " " + (hour < 12 ? Core.Localization.LocaleFormat.Am(locale) : Core.Localization.LocaleFormat.Pm(locale));
}
