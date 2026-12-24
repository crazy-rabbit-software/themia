using Themia.Core.Astronomy;

namespace Themia.Sdk.Facts;

/// <summary>[S-22441] A moment of the sun's day a card can be about.</summary>
public enum SunMoment
{
    Sunrise,
    Sunset,
    Noon,

    /// <summary>First light: the start of civil twilight.</summary>
    Dawn,

    /// <summary>Last light: its end.</summary>
    Dusk,
}

/// <summary>[S-22441] One day of the sun at a place: its rise and set, its first and last light, and its highest.</summary>
public sealed record SunDay(SunTimes Sun, SunTimes Twilight, SolarNoon Noon)
{
    /// <summary>The day around <paramref name="moment"/>, worked out from the sky.</summary>
    public static SunDay Of(DateTimeOffset moment, double latitude, double longitude) => new(
        SolarPosition.TimesFor(moment, latitude, longitude),
        SolarPosition.CivilTwilightFor(moment, latitude, longitude),
        SolarPosition.NoonFor(moment, latitude, longitude));

    /// <summary>When <paramref name="moment"/> is; null: it does not happen.</summary>
    public DateTimeOffset? At(SunMoment moment) => moment switch
    {
        SunMoment.Sunrise => Sun.Sunrise,
        SunMoment.Sunset => Sun.Sunset,
        SunMoment.Noon => Noon.At,
        SunMoment.Dawn => Twilight.Sunrise,
        _ => Twilight.Sunset,
    };

    /// <summary>Sunrise to sunset; all of the day, or none, where the sun does neither.</summary>
    public TimeSpan Length => SolarPosition.Daylight(Sun) ?? (Sun.Polar == PolarState.Day ? TimeSpan.FromDays(1) : TimeSpan.Zero);
}

/// <summary>
/// [S-22441] The days of the sun a card speaks of, by the calendar of the clock it writes: this PC's for the sun's own cards, the place's for
/// the weather's. Every day comes from one source, so what the card says of today, tomorrow and half a year ahead agrees.
/// </summary>
/// <param name="now">The moment the card speaks at.</param>
/// <param name="zone">The clock it writes.</param>
/// <param name="of">The day on a date of that clock.</param>
public sealed class SunDays(DateTimeOffset now, TimeZoneInfo zone, Func<DateOnly, SunDay> of)
{
    /// <summary>The days as the sky has them at a place.</summary>
    public static SunDays Of(DateTimeOffset now, TimeZoneInfo zone, double latitude, double longitude)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return new SunDays(now, zone, date => SunDay.Of(Midday(date, zone), latitude, longitude));
    }

    /// <summary>Noon of <paramref name="date"/> on <paramref name="zone"/>'s clock: a moment well inside the day meant.</summary>
    public static DateTimeOffset Midday(DateOnly date, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var noon = date.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Unspecified);
        return new DateTimeOffset(noon, zone.GetUtcOffset(noon));
    }

    public DateTimeOffset Now => now;

    public TimeZoneInfo Zone => zone;

    public DateOnly Today => Date(now);

    public SunDay On(DateOnly date) => of(date);

    public DateOnly Date(DateTimeOffset at) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);

    public TimeOnly Clock(DateTimeOffset at) => TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);

    /// <summary>The next time <paramref name="moment"/> comes, and the day it is on; null: not before the day after tomorrow is over.</summary>
    public (DateTimeOffset At, SunDay Day)? Next(SunMoment moment)
    {
        for (var ahead = -1; ahead <= 2; ahead++)
        {
            var day = On(Today.AddDays(ahead));
            if (day.At(moment) is { } at && at > now)
            {
                return (at, day);
            }
        }

        return null;
    }

    /// <summary>The day the sun is up on now, else today.</summary>
    public SunDay Running
    {
        get
        {
            for (var ahead = -1; ahead <= 1; ahead++)
            {
                var day = On(Today.AddDays(ahead));
                if (day.Sun is { Sunrise: { } rise, Sunset: { } set } && rise <= now && now < set)
                {
                    return day;
                }
            }

            return On(Today);
        }
    }

    /// <summary>
    /// How many minutes later the clock says <paramref name="then"/> than <paramref name="from"/>; null across a clock change, or across
    /// midnight, where the two clock times say nothing about the light.
    /// </summary>
    public int? Later(DateTimeOffset from, DateTimeOffset then)
    {
        var (here, there) = (TimeZoneInfo.ConvertTime(from, zone), TimeZoneInfo.ConvertTime(then, zone));
        var later = (there.Hour * 60) + there.Minute - (here.Hour * 60) - here.Minute;
        return here.Offset == there.Offset && Math.Abs(later) < 12 * 60 ? later : null;
    }
}
