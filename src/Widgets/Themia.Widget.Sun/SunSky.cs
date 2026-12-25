using Themia.Core.Astronomy;

namespace Themia.Widget.Sun;

/// <summary>
/// [S-21250] What the sun does around a moment at a place, everything the card says: the event ahead and the day or
/// night under way. Pure over <see cref="SolarPosition"/>.
/// </summary>
/// <param name="Light">The sun is up.</param>
/// <param name="Next">The next sunrise or sunset; null in the polar day and night.</param>
/// <param name="Pass">[S-21252] Sunrise to sunset: the running day's while the sun is up, else the coming one's; null where one end is missing.</param>
/// <param name="LastSet">The sunset before now while it is dark.</param>
/// <param name="Return">[S-21254] The first sunset after a polar day, the first sunrise after a polar night.</param>
public sealed record SunSky(
    DateTimeOffset Now,
    bool Light,
    SunEvent? Next,
    SkySpan? Pass,
    DateTimeOffset? LastSet,
    SunEvent? Return)
{
    /// <summary>The altitude a sunrise and a sunset are cut at: the sun's upper limb on the horizon.</summary>
    public const double Horizon = -0.833;

    /// <summary>[S-21254] A polar day or night is over within the year.</summary>
    private const int DaysToReturn = 366;

    public static SunSky Of(DateTimeOffset now, double latitude, double longitude)
    {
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

        return new SunSky(
            now,
            light,
            next,
            pass,
            light ? null : Last(SunEventKind.Sunset, now),
            next is null ? ReturnAfter(now, light, latitude, longitude) : null);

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
}
