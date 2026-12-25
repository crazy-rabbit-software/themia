using Themia.Core.Office;

namespace Themia.Sdk.Schedule;

/// <summary>[S-21865] The hours a day is drawn over: from the full hour <paramref name="First"/> to the full hour <paramref name="End"/> (24: midnight after).</summary>
public readonly record struct DaySpan(int First, int End)
{
    /// <summary>[S-21865] The day where nothing says when the user works.</summary>
    public static DaySpan Usual { get; } = new(8, 20);

    public int Hours => End - First;

    /// <summary>
    /// [S-21865] The hours for <paramref name="days"/> together: <paramref name="usual"/>, widened to whole hours round their earliest and latest
    /// timed event (a declined one widens nothing), so every event stands at its own place and none is held at an edge.
    /// Widened, it starts and ends on every fourth hour (04, 08, 12, 16, 20, 24).
    /// </summary>
    public static DaySpan Of(IEnumerable<CalendarEvent> events, IEnumerable<DateOnly> days, TimeZoneInfo zone, DaySpan? usual = null)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(days);
        var span = usual ?? Usual;
        var timed = events.Where(BusyTime.Counts).ToList();
        foreach (var day in days)
        {
            foreach (var item in timed.Where(e => CalendarRules.OccursOn(e, day, zone)))
            {
                var (from, to) = (Hour(item.Start, day, zone), Hour(item.End > item.Start ? item.End : item.Start, day, zone));
                span = new DaySpan(Math.Min(span.First, Math.Min(23, (int)Math.Floor(from))), Math.Max(span.End, Math.Max(1, (int)Math.Ceiling(to))));
            }
        }

        return span == (usual ?? Usual) ? span : new DaySpan(span.First / Step * Step, Math.Min(24, (span.End + Step - 1) / Step * Step));
    }

    /// <summary>The hours a widened span grows by.</summary>
    private const int Step = 4;

    /// <summary>The hour of <paramref name="day"/> a moment stands at on the wall clock, 0 to 24: before the day 0, after it 24.</summary>
    public static double Hour(DateTimeOffset moment, DateOnly day, TimeZoneInfo zone)
        => Math.Clamp((TimeZoneInfo.ConvertTime(moment, zone).DateTime - day.ToDateTime(TimeOnly.MinValue)).TotalHours, 0, 24);

    /// <summary>Where <paramref name="hour"/> stands along the span, 0 to 1; outside it, outside that.</summary>
    public double At(double hour) => Hours > 0 ? (hour - First) / Hours : 0;
}

/// <summary>How an ended event is drawn.</summary>
public static class DayTrack
{
    /// <summary>How strong its colour stays.</summary>
    public const double OverShade = 0.45;
}
