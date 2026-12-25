using Themia.Core.Widgets;
using Themia.Sdk.Readings;

namespace Themia.Sdk.Facts;

/// <summary>[S-21967] The one graph a card may have, of the fact itself.</summary>
public abstract record FactGraph;

/// <summary>[S-21967] What was read: the meters' own graph.</summary>
/// <param name="Plot">The readings and what the plot's top stands for.</param>
public sealed record FactHistory(MeterPlot Plot) : FactGraph
{
    /// <summary><paramref name="span"/> up to <paramref name="top"/> (null: its own highest). Null: nothing read yet, no graph.</summary>
    public static FactHistory? Of(MeterSpan? span, double? top) => span is { HasReadings: true } ? new(new MeterPlot(span, top)) : null;
}

/// <summary>
/// [S-21967] What is expected: the weather group's hour graph. The first value is the one before now, so the line comes in from the card's
/// edge; now stands on the inset. The scale is the kind's, fixed or in steps, never the values' own.
/// </summary>
public sealed record FactCourse(IReadOnlyList<double> Values, double Low, double High) : FactGraph
{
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

/// <summary>[S-21967] A service's hours as a course's values. Pure.</summary>
public static class FactHours
{
    /// <summary>
    /// The hour before the one under way at <paramref name="now"/>, that one, and the <paramref name="span"/> after it. Fewer than three hours:
    /// nothing to draw.
    /// </summary>
    public static IReadOnlyList<double> Of<THour>(IReadOnlyList<THour> hours, Func<THour, DateTimeOffset> at, Func<THour, double?> value, DateTimeOffset now, int span)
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
            return [];
        }

        var shown = hours.Skip(current).Take(span + 1).ToList();
        return [(current > 0 ? value(hours[current - 1]) : null) ?? value(shown[0]) ?? double.NaN, .. shown.Select(h => value(h) ?? double.NaN)];
    }
}
