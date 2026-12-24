using Themia.Core.Astronomy;

namespace Themia.Widget.Sun;

/// <summary>[S-21253] A sunset some months ahead and how much later the clock then says than at today's (null: the clocks change between them).</summary>
public readonly record struct SunAhead(DateTimeOffset At, int? MinutesLater);

/// <summary>
/// [S-21250] What the sun does around a moment at a place, everything the card says: the event ahead, the pass it draws, the
/// light before and after it, the noon, and the sunsets of the next months. Pure over <see cref="SolarPosition"/>.
/// </summary>
/// <param name="Light">The sun is up.</param>
/// <param name="Next">The next sunrise or sunset; null in the polar day and night.</param>
/// <param name="Pass">[S-21252] Sunrise to sunset: the running day's while the sun is up, else the coming one's; null where one end is missing.</param>
/// <param name="LastSet">The sunset before now while it is dark.</param>
/// <param name="Return">[S-21254] The first sunset after a polar day, the first sunrise after a polar night.</param>
/// <param name="Change">How much longer the pass is than the one a day before.</param>
/// <param name="LastLight">The end of the civil twilight after the pass; none in a white night.</param>
/// <param name="FirstLight">The start of the civil twilight that comes next (by day tomorrow's, at night the coming day's).</param>
public sealed record SunSky(
    DateTimeOffset Now,
    bool Light,
    SunEvent? Next,
    SkySpan? Pass,
    DateTimeOffset? LastSet,
    SunEvent? Return,
    TimeSpan? Change,
    DateTimeOffset? LastLight,
    DateTimeOffset? FirstLight,
    SolarNoon Noon,
    IReadOnlyList<SunAhead> Ahead)
{
    /// <summary>The altitude a sunrise and a sunset are cut at: the sun's upper limb on the horizon.</summary>
    public const double Horizon = -0.833;

    /// <summary>[S-21253] The months ahead it looks at.</summary>
    public const int Months = 3;

    /// <summary>[S-21254] A polar day or night is over within the year.</summary>
    private const int DaysToReturn = 366;

    public static SunSky Of(DateTimeOffset now, double latitude, double longitude, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var events = new List<SunEvent>();
        for (var day = -2; day <= 2; day++)
        {
            var times = SolarPosition.TimesFor(now.AddDays(day), latitude, longitude);
            Add(times.Sunrise, SunEventKind.Sunrise);
            Add(times.Sunset, SunEventKind.Sunset);
        }

        events.Sort((a, b) => a.At.CompareTo(b.At));
        var next = SolarPosition.NextEvent(now, latitude, longitude);
        var light = next is { } n ? n.Kind == SunEventKind.Sunset : Altitude(now, latitude, longitude) > Horizon;

        SkySpan? pass = null;
        if (next is { Kind: SunEventKind.Sunset } set && Last(SunEventKind.Sunrise, now) is { } rose)
        {
            pass = new SkySpan(rose, set.At);
        }
        else if (next is { Kind: SunEventKind.Sunrise } rise && events.Where(e => e.Kind == SunEventKind.Sunset && e.At > rise.At).Select(e => (DateTimeOffset?)e.At).FirstOrDefault() is { } sets)
        {
            pass = new SkySpan(rise.At, sets);
        }

        // The twilight of the day drawn; without one the day the moment is on (a polar night still gets its hours of dusk).
        var about = pass is { } p ? p.From + (p.Length / 2) : now;
        var twilight = SolarPosition.CivilTwilightFor(about, latitude, longitude);
        var first = light ? SolarPosition.CivilTwilightFor(about.AddDays(1), latitude, longitude).Sunrise : twilight.Sunrise;
        return new SunSky(
            now,
            light,
            next,
            pass,
            light ? null : Last(SunEventKind.Sunset, now),
            next is null ? ReturnAfter(now, light, latitude, longitude) : null,
            SolarPosition.DaylightChange(about, latitude, longitude),
            twilight.Sunset,
            first,
            SolarPosition.NoonFor(about, latitude, longitude),
            AheadOf(Today(events, now, zone) ?? pass?.To, latitude, longitude, zone));

        void Add(DateTimeOffset? at, SunEventKind kind)
        {
            if (at is { } moment)
            {
                events.Add(new SunEvent(kind, moment));
            }
        }

        DateTimeOffset? Last(SunEventKind kind, DateTimeOffset until)
            => events.Where(e => e.Kind == kind && e.At <= until).Select(e => (DateTimeOffset?)e.At).LastOrDefault();
    }

    /// <summary>How high the sun's centre stands at <paramref name="at"/>, in degrees.</summary>
    public static double Altitude(DateTimeOffset at, double latitude, double longitude)
        => SkyPath.PositionOf(SolarPosition.SubsolarPoint(at), latitude, longitude).AltitudeDegrees;

    /// <summary>The sunset on the day it is in <paramref name="zone"/>.</summary>
    private static DateTimeOffset? Today(List<SunEvent> events, DateTimeOffset now, TimeZoneInfo zone)
    {
        var today = TimeZoneInfo.ConvertTime(now, zone).Date;
        return events.Where(e => e.Kind == SunEventKind.Sunset && TimeZoneInfo.ConvertTime(e.At, zone).Date == today).Select(e => (DateTimeOffset?)e.At).FirstOrDefault();
    }

    /// <summary>[S-21254] The first event of the kind that ends a polar day or night.</summary>
    private static SunEvent? ReturnAfter(DateTimeOffset now, bool light, double latitude, double longitude)
    {
        for (var day = 1; day <= DaysToReturn; day++)
        {
            var times = SolarPosition.TimesFor(now.AddDays(day), latitude, longitude);
            var at = light ? times.Sunset : times.Sunrise;

            // At a pole itself nothing crosses: one day is all light, a later one all dark.
            if (at is null && times.Polar == (light ? PolarState.Night : PolarState.Day))
            {
                at = now.AddDays(day);
            }

            if (at is { } then)
            {
                return new SunEvent(light ? SunEventKind.Sunset : SunEventKind.Sunrise, then);
            }
        }

        return null;
    }

    /// <summary>
    /// [S-21253] The sunset of the same day in each of the next months, against <paramref name="from"/>'s clock time. Across a
    /// clock change the two clock times say nothing about the light, so the difference is left out.
    /// </summary>
    private static List<SunAhead> AheadOf(DateTimeOffset? from, double latitude, double longitude, TimeZoneInfo zone)
    {
        var ahead = new List<SunAhead>();
        if (from is not { } sunset)
        {
            return ahead;
        }

        var here = TimeZoneInfo.ConvertTime(sunset, zone);
        for (var month = 1; month <= Months; month++)
        {
            var then = DateTime.SpecifyKind(here.DateTime.AddMonths(month), DateTimeKind.Unspecified);
            if (SolarPosition.TimesFor(new DateTimeOffset(then, zone.GetUtcOffset(then)), latitude, longitude).Sunset is not { } at)
            {
                continue;
            }

            var there = TimeZoneInfo.ConvertTime(at, zone);
            var later = Minutes(there) - Minutes(here);

            // A sunset past midnight stands on another day's clock.
            var same = there.Offset == here.Offset && Math.Abs(later) < 12 * 60;
            ahead.Add(new SunAhead(at, same ? later : null));
        }

        return ahead;

        static int Minutes(DateTimeOffset at) => (at.Hour * 60) + at.Minute;
    }
}
