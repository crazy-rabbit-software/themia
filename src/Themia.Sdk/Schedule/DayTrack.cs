using Themia.Core.Localization;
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
    /// Widened, it starts and ends on every fourth hour (04, 08, 12, 16, 20, 24): the hours under it are then even steps.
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

    /// <summary>The hours between two that are written under a day.</summary>
    internal const int Step = 4;

    /// <summary>The hour of <paramref name="day"/> a moment stands at on the wall clock, 0 to 24: before the day 0, after it 24.</summary>
    public static double Hour(DateTimeOffset moment, DateOnly day, TimeZoneInfo zone)
        => Math.Clamp((TimeZoneInfo.ConvertTime(moment, zone).DateTime - day.ToDateTime(TimeOnly.MinValue)).TotalHours, 0, 24);

    /// <summary>Where <paramref name="hour"/> stands along the span, 0 to 1; outside it, outside that.</summary>
    public double At(double hour) => Hours > 0 ? (hour - First) / Hours : 0;
}

/// <summary>[S-21866] One event on a day's track, from 0 to 1 along it.</summary>
/// <param name="Colour">Its calendar's colour as #rrggbb; null: the accent.</param>
/// <param name="Over">It has ended.</param>
public readonly record struct TrackMark(double From, double To, string? Colour, bool Over);

/// <summary>[S-21866] An hour written under a track, 0 to 1 along it.</summary>
public readonly record struct TrackHour(double At, string Text);

/// <summary>
/// [S-21866] One day on a rail: its events at their true place and length between the first and the last hour, an all-day entry as the rail's own
/// colour, and where the day stands now. Pure.
/// </summary>
/// <param name="AllDay">The day's first all-day event, over the whole rail; null: none.</param>
/// <param name="Now">Now, 0 to 1 along it; null: another day, or now is outside the hours.</param>
public sealed record DayTrack(DaySpan Span, IReadOnlyList<TrackMark> Marks, TrackMark? AllDay, double? Now)
{
    /// <summary>The track's parts: the rail, an event, the least an event is wide, and how far the now mark stands over and under an event.</summary>
    public const double Rail = 4, Mark = 8, LeastMark = 2, NowOver = 3, NowWide = 2;

    /// <summary>How strong an ended part is drawn; an all-day entry's rail, and one past.</summary>
    public const double OverShade = 0.45, AllDayShade = 0.3, AllDayOverShade = 0.2;

    /// <summary><paramref name="day"/>'s track. <paramref name="now"/> marks it only where it is the day it is.</summary>
    public static DayTrack Of(
        IEnumerable<CalendarEvent> events,
        DateOnly day,
        DaySpan span,
        DateTimeOffset now,
        TimeZoneInfo zone,
        Func<CalendarEvent, string?> colour)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(colour);
        var list = events as IReadOnlyCollection<CalendarEvent> ?? [.. events];
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var marks = BusyTime.Timed(list, day, zone)
            .Where(BusyTime.Counts)
            .Select(e => new TrackMark(
                span.At(DaySpan.Hour(e.Start, day, zone)),
                span.At(DaySpan.Hour(e.End > e.Start ? e.End : e.Start, day, zone)),
                colour(e),
                BusyTime.Over(e, now, zone)))
            .ToList();
        var whole = list.Where(e => e.AllDay && !e.Declined && CalendarRules.OccursOn(e, day, zone)).OrderBy(e => e.Start).ThenBy(e => e.Subject, StringComparer.Ordinal).FirstOrDefault();
        var at = span.At(DaySpan.Hour(now, day, zone));
        return new DayTrack(
            span,
            marks,
            whole is null ? null : new TrackMark(0, 1, colour(whole), day < today),
            day == today && at is >= 0 and <= 1 ? at : null);
    }

    /// <summary>
    /// [S-21866] An event's left edge and width on a track <paramref name="width"/> wide, in whole DIPs: its true length less the 1 that stays free
    /// before a neighbour, never under <see cref="LeastMark"/>, never over the track's end.
    /// </summary>
    public static (double X, double Width) Place(TrackMark mark, double width)
    {
        var from = Math.Round(Math.Clamp(mark.From, 0, 1) * width);
        var to = Math.Round(Math.Clamp(mark.To, 0, 1) * width);
        var wide = Math.Min(Math.Max(LeastMark, to - from - 1), width);
        return (Math.Min(from, width - wide), wide);
    }

    /// <summary>
    /// [S-21867] The hours written under a track <paramref name="width"/> wide: both ends, and between them every fourth hour, or every eighth or
    /// twelfth where those stand clear of each other: always even steps. <paramref name="label"/> is the room one hour's text needs with its gap.
    /// </summary>
    public static IReadOnlyList<TrackHour> Hours(DaySpan span, double width, double label, Locale locale)
    {
        if (span.Hours <= 0 || width < 2 * label)
        {
            return [];
        }

        // The first and the last stand inside the track's ends, so their neighbours need half a text more.
        var step = new[] { DaySpan.Step, 2 * DaySpan.Step, 3 * DaySpan.Step }.FirstOrDefault(s => span.Hours % s == 0 && width * s / span.Hours >= 1.5 * label, span.Hours);
        var hours = new List<TrackHour>();
        for (var hour = span.First; hour <= span.End; hour += step)
        {
            hours.Add(new TrackHour(span.At(hour), LocaleFormat.Hour(locale, hour)));
        }

        return hours;
    }
}
