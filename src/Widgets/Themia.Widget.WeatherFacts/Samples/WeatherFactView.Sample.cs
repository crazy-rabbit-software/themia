using Themia.App.Services.Web;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.Widget.WeatherFacts;

/// <summary>
/// [S-11850] [S-1917] [S-2052] A weather fact's sample: the sample day's reading at the sample place (the same the
/// reading card's sample draws, so a recipe's atoms agree), nothing fetched.
/// </summary>
internal sealed partial class WeatherFactView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        Hold(SamplePlaceReading(), SampleHours.Weather());
        return Task.CompletedTask;
    }

    /// <summary>
    /// A reading and its hours in hand, as the sync would have given them. The sample follows the render's day ([S-11850]); a state of
    /// <paramref name="day"/> is that day's whenever it is drawn.
    /// </summary>
    private void Hold(Fetched<CurrentWeather>? reading, WeatherHours? hours, FetchStatus status = FetchStatus.Ok, DateOnly? day = null)
    {
        var on = day ?? SampleDay.Today;
        var now = SampleDay.On(on, TimeZoneInfo.Local);
        var ahead = on.DayNumber - SampleDay.Today.DayNumber;
        DateTimeOffset Moved(DateTimeOffset at) => now + (at - SampleDay.Now);
        _clock = () => now;
        _hours.Preview(hours is null ? null : new Fetched<WeatherHours>(FetchStatus.Ok, hours with { Hours = [.. hours.Hours.Select(h => h with { At = Moved(h.At) })] }, null, now.AddMinutes(-4)), FetchStatus.Ok);
        _feed.Preview(reading is null ? null : reading with { Value = reading.Value! with { Days = [.. reading.Value.Days.Select(d => On(d, d.Day.AddDays(ahead)))] }, At = Moved(reading.At) }, status);
    }

    private static ForecastDay On(ForecastDay day, DateOnly date)
    {
        var (rise, set) = SamplePlace.Sun(date);
        return day with { Day = date, Sunrise = day.Sunrise is null ? null : rise, Sunset = day.Sunset is null ? null : set };
    }

    /// <summary>The card at the sample place; the sample day's reading there.</summary>
    private Fetched<CurrentWeather> SamplePlaceReading()
    {
        var config = (WeatherFactConfig)WeatherFactKinds.Of(_fact).Create();
        config.Latitude = SamplePlace.Latitude;
        config.Longitude = SamplePlace.Longitude;
        config.LocationName = SamplePlace.LocationName;
        if ((config, _config) is (WeatherGraphConfig sample, WeatherGraphConfig own))
        {
            (sample.Span, sample.Chart) = (own.Span, own.Chart);
        }

        config.Day = _config.Day;
        _config = config;

        // [S-15712] The sample stands at the sample place: a click opens the forecast there, so the item lights.
        OpenFor(config);
        return new Fetched<CurrentWeather>(FetchStatus.Ok, SampleWeather.Reading(), null, SampleDay.MinutesAgo(4));
    }
}
