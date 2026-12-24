using Themia.App.Services.Web;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-1917] [S-2052] The reading's sample: the sample day's reading at its place, without a place,
/// the network or the sync service. Nothing is fetched.
/// </summary>
internal sealed partial class WeatherNowView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        var reading = SamplePlaceReading();
        ShowHours();
        _feed.Preview(reading, FetchStatus.Ok);
        return Task.CompletedTask;
    }

    /// <summary>The sample day's hours, read at its moment.</summary>
    private void ShowHours()
    {
        _pinned = SampleDay.Now;
        _hours.Preview(new Fetched<WeatherHours>(FetchStatus.Ok, SampleHours.Weather(), null, SampleDay.MinutesAgo(4)), FetchStatus.Ok);
    }

    /// <summary>The sample place; the sample day's reading there.</summary>
    private Fetched<CurrentWeather> SamplePlaceReading()
    {
        _config = new WeatherNowConfig { Latitude = SamplePlace.Latitude, Longitude = SamplePlace.Longitude, LocationName = SamplePlace.LocationName };
        return new Fetched<CurrentWeather>(FetchStatus.Ok, SampleWeather.Reading(), null, SampleDay.MinutesAgo(4));
    }
}
