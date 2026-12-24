using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Widget.AirFacts;

/// <summary>[S-22404] A day's highest and lowest in the hours still to come.</summary>
public readonly record struct AirSpan(DateOnly Day, HourValue High, HourValue Low);

/// <summary>[S-22404] [S-22405] What the coming hours say of one reading: the readings in, times and values out, every time in the zone's clock. Pure.</summary>
public static class AirAhead
{
    /// <summary>The hours a day's guide and ozone's are a mean over, and how many of them must be there: three quarters, as air is reported.</summary>
    private const int Day = 24, Eight = 8;

    private const double Enough = 0.75;

    /// <summary>
    /// The hours from the one under way on, whose value is the reading itself, so the course and the figure never disagree. Fewer than two
    /// (or no hourly answer): none.
    /// </summary>
    public static IReadOnlyList<HourValue> Points(AirFactKind kind, AirHours? hours, AirQualityScale scale, double reading, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var points = new List<HourValue>();
        foreach (var hour in hours?.Hours ?? [])
        {
            if (hour.At > now.AddHours(-1) && (hour.At <= now ? reading : AirFactRules.Hourly(kind, hour, scale)) is { } value)
            {
                points.Add(new HourValue(TimeZoneInfo.ConvertTime(hour.At, zone), value));
            }
        }

        return points.Count < 2 ? [] : points;
    }

    /// <summary>Each day of <paramref name="points"/> with its first highest and first lowest hour; the one under way is no hour to come.</summary>
    public static IReadOnlyList<AirSpan> Days(IReadOnlyList<HourValue> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        return [.. points.Skip(1).GroupBy(p => On(p.At)).Select(d => new AirSpan(d.Key, HourCourse.Highest(d)!.Value, HourCourse.Lowest(d)!.Value))];
    }

    /// <summary>
    /// [S-22405] What a pollutant's guide is held against over the next 24 hours: their mean, for ozone the highest mean of 8 hours in a row.
    /// Null where too few hours are there to say it.
    /// </summary>
    public static double? Mean(AirFactKind kind, IReadOnlyList<HourValue> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        return points.Count == 0 ? null : Mean(kind, points, points[0].At.DateTime);
    }

    /// <summary>[S-22405] The first whole day to come on which it is back under <paramref name="guide"/>; null: none in the hours.</summary>
    public static DateOnly? Under(AirFactKind kind, IReadOnlyList<HourValue> points, double guide)
    {
        ArgumentNullException.ThrowIfNull(points);
        for (var day = points.Count == 0 ? default : points[0].At.Date.AddDays(1); points.Count > 0 && day <= points[^1].At.DateTime; day = day.AddDays(1))
        {
            if (Mean(kind, points, day) <= guide)
            {
                return DateOnly.FromDateTime(day);
            }
        }

        return null;
    }

    /// <summary>The day of <paramref name="at"/> on its own clock.</summary>
    public static DateOnly On(DateTimeOffset at) => DateOnly.FromDateTime(at.DateTime);

    private static double? Mean(AirFactKind kind, IReadOnlyList<HourValue> points, DateTime from)
    {
        double? Over(DateTime start, int hours)
        {
            var held = points.Where(p => p.At.DateTime >= start && p.At.DateTime < start.AddHours(hours)).ToList();
            return held.Count >= hours * Enough ? held.Average(p => p.Value) : null;
        }

        if (kind != AirFactKind.Ozone)
        {
            return Over(from, Day);
        }

        var windows = Enumerable.Range(0, Day - Eight + 1).Select(i => Over(from.AddHours(i), Eight)).OfType<double>().ToList();
        return windows.Count >= (Day - Eight + 1) * Enough ? windows.Max() : null;
    }
}
