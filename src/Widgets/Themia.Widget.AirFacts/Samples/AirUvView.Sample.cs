using Themia.App.Services.Web;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.Widget.AirFacts;

/// <summary>[S-11850] The sample day's UV at the sample place, the weather's own reading and hours there.</summary>
internal sealed partial class AirUvView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        Hold(Reading(), SampleHours.Weather());
        return Task.CompletedTask;
    }

    private static Fetched<CurrentWeather> Reading() => new(FetchStatus.Ok, SampleWeather.Reading(), null, SampleDay.MinutesAgo(4));

    /// <summary>A reading and its hours in hand at the sample place, as the sync would have given them; <paramref name="day"/>: the day it is, else the render's.</summary>
    private void Hold(Fetched<CurrentWeather>? reading, WeatherHours? hours, FetchStatus status = FetchStatus.Ok, DateOnly? day = null)
    {
        _config = new AirUvConfig { Latitude = SamplePlace.Latitude, Longitude = SamplePlace.Longitude, LocationName = SamplePlace.LocationName, Span = _config.Span };

        // [S-15712] The sample stands at the sample place: a click opens the forecast there, so the item lights.
        OpenFor(_config);
        var on = day ?? SampleDay.Today;
        var now = SampleDay.On(on, TimeZoneInfo.Local);
        DateTimeOffset Moved(DateTimeOffset at) => now + (at - SampleDay.Now);
        _clock = () => now;
        _hours.Preview(hours is null ? null : new Fetched<WeatherHours>(FetchStatus.Ok, hours with { Hours = [.. hours.Hours.Select(h => h with { At = Moved(h.At) })] }, null, now.AddMinutes(-4)), FetchStatus.Ok);
        _feed.Preview(reading is null ? null : reading with
        {
            Value = reading.Value! with { Days = [.. reading.Value.Days.Select(d => d with { Day = d.Day.AddDays(on.DayNumber - SampleDay.Today.DayNumber) })] },
            At = Moved(reading.At),
        }, status);
    }
}
