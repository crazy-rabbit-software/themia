using Themia.Core.Astronomy;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;

namespace Themia.Widget.WeatherFacts;

/// <summary>[S-22372] The sun's days at a weather place: the service's times on the days it sent, the sky's on every other, on the place's clock.</summary>
public static class WeatherSun
{
    public static SunDays Days(WeatherFactSky sky, double latitude, double longitude)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var zone = Clock(sky, latitude, longitude);
        return new SunDays(sky.Now, zone, date =>
        {
            var day = SunDay.Of(SunDays.Midday(date, zone), latitude, longitude);
            return sky.Reading.Days.FirstOrDefault(d => d.Day == date) is { Sunrise: { } rise, Sunset: { } set }
                ? day with { Sun = new SunTimes(On(date, rise, zone), On(set < rise ? date.AddDays(1) : date, set, zone), PolarState.None) }
                : day;
        });
    }

    /// <summary>
    /// The place's clock. The service writes its sunrise and sunset by it and does not name it, so it is what lies between the middle of the two
    /// and the sun's highest there, to the quarter of an hour. Where that is the reader's own clock now, theirs, with its summer time.
    /// </summary>
    public static TimeZoneInfo Clock(WeatherFactSky sky, double latitude, double longitude)
    {
        ArgumentNullException.ThrowIfNull(sky);
        if (sky.Reading.Days.FirstOrDefault(d => d is { Sunrise: not null, Sunset: not null }) is not { Sunrise: { } rise, Sunset: { } set } day)
        {
            return sky.Zone;
        }

        var up = set - rise; // Around midnight where the sun sets after it: TimeOnly's difference is never negative.
        var middle = rise.ToTimeSpan() + (up / 2);
        var noon = SolarPosition.NoonFor(new DateTimeOffset(day.Day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero), latitude, longitude).At.UtcDateTime;
        var apart = (middle - noon.TimeOfDay).TotalHours;
        var hours = Math.Round(apart * 4) / 4;

        // A clock and the sun differ by the hour of the day only: which day it is there tells UTC+13 from UTC-11.
        var first = sky.Reading.Days[0].Day;
        var ways = new[] { hours, hours - 24, hours + 24 }.Where(h => h is >= -12 and <= 14).ToList();
        var offset = TimeSpan.FromHours(ways.Where(h => DateOnly.FromDateTime(sky.ReadAt.UtcDateTime.AddHours(h)) == first).Append(ways[0]).First());
        return offset == sky.Zone.GetUtcOffset(sky.Now) ? sky.Zone : TimeZoneInfo.CreateCustomTimeZone("place", offset, "place", "place");
    }

    private static DateTimeOffset On(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var at = date.ToDateTime(time, DateTimeKind.Unspecified);
        return new DateTimeOffset(at, zone.GetUtcOffset(at));
    }
}
