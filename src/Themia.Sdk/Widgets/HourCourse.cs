namespace Themia.Core.Widgets;

/// <summary>[S-22360] A forecast's value at an hour.</summary>
public readonly record struct HourValue(DateTimeOffset At, double Value);

/// <summary>[S-22360] Where a course goes next: up or down, to which value and when.</summary>
/// <param name="Rises">Up (or down).</param>
/// <param name="To">The hour that reaches the end of that stretch first.</param>
/// <param name="Turns">It comes back from there; false: the hours held end first, so how far it goes is not known.</param>
public readonly record struct HourTurn(bool Rises, HourValue To, bool Turns);

/// <summary>
/// [S-22360] What a forecast's hours say in one phrase: its highest and lowest, where it goes next, when a level is reached or left. The hours come
/// in order; one that is not a number is a gap, passed over. Pure.
/// </summary>
public static class HourCourse
{
    /// <summary>The first hour with the highest value; null: none is held.</summary>
    public static HourValue? Highest(IEnumerable<HourValue> hours) => First(hours, static (a, b) => a > b);

    /// <summary>The first hour with the lowest value; null: none is held.</summary>
    public static HourValue? Lowest(IEnumerable<HourValue> hours) => First(hours, static (a, b) => a < b);

    /// <summary>The first hour at which <paramref name="holds"/> says yes; null: none does.</summary>
    public static DateTimeOffset? When(IEnumerable<HourValue> hours, Func<double, bool> holds)
    {
        ArgumentNullException.ThrowIfNull(hours);
        ArgumentNullException.ThrowIfNull(holds);
        foreach (var hour in hours)
        {
            if (double.IsFinite(hour.Value) && holds(hour.Value))
            {
                return hour.At;
            }
        }

        return null;
    }

    /// <summary>
    /// Where the course goes from <paramref name="now"/>: the end of its first stretch that moves by <paramref name="least"/> or more. A wobble of
    /// less than that turns nothing. Null: it stays as it is.
    /// </summary>
    public static HourTurn? Next(double now, IEnumerable<HourValue> ahead, double least)
    {
        ArgumentNullException.ThrowIfNull(ahead);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(least);
        HourValue? top = null, foot = null;
        bool? rises = null;
        foreach (var hour in ahead.Where(h => double.IsFinite(h.Value)))
        {
            if (rises is null or true && hour.Value > (top?.Value ?? now))
            {
                top = hour;
            }

            if (rises is null or false && hour.Value < (foot?.Value ?? now))
            {
                foot = hour;
            }

            // Which way it goes is known once it is far enough from where it is now.
            rises ??= hour.Value - now >= least ? true : now - hour.Value >= least ? false : null;
            if (rises is { } up && (up ? top : foot) is { } end && (up ? end.Value - hour.Value : hour.Value - end.Value) >= least)
            {
                return new HourTurn(up, end, Turns: true);
            }
        }

        return rises is { } way && (way ? top : foot) is { } last ? new HourTurn(way, last, Turns: false) : null;
    }

    private static HourValue? First(IEnumerable<HourValue> hours, Func<double, double, bool> beats)
    {
        ArgumentNullException.ThrowIfNull(hours);
        HourValue? best = null;
        foreach (var hour in hours.Where(h => double.IsFinite(h.Value)))
        {
            if (best is not { } held || beats(hour.Value, held.Value))
            {
                best = hour;
            }
        }

        return best;
    }
}
