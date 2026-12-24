using System.Globalization;
using Themia.App.Services.Web;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-2052] The nowcast's sample: the sample day's shower from eleven, built through the SDK's parser, so it is exactly what a reply
/// would have become, and the sample's days after it. Nothing is fetched or saved.
/// </summary>
internal sealed partial class RainNextHourView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        ShowNowcast(SampleWeather.NextQuarters);
        return Task.CompletedTask;
    }

    /// <summary>
    /// A nowcast of <paramref name="amounts"/> (a quarter hour each from the one under way) at the sample place and moment, kept through a failed
    /// refresh when <paramref name="stale"/>; <paramref name="days"/>: the days beside it, the sample's by default.
    /// </summary>
    internal void ShowNowcast(IReadOnlyList<double> amounts, bool stale = false, double chance = 75, IReadOnlyList<ForecastDay>? days = null)
    {
        // A quarter-hour grid around the sample moment: the quarter under way first, then the ones after it.
        var now = SampleDay.Now;
        var quarter = now.ToUnixTimeSeconds() / 900 * 900;
        var times = string.Join(',', amounts.Select((_, i) => quarter + (i * 900)));
        var values = string.Join(',', amounts.Select(a => a.ToString(CultureInfo.InvariantCulture)));
        var hour = now.ToUnixTimeSeconds() / 3600 * 3600;
        var percent = chance.ToString(CultureInfo.InvariantCulture);
        var json = "{\"minutely_15\":{\"time\":[" + times + "],\"precipitation\":[" + values + "]},"
            + "\"hourly\":{\"time\":[" + hour + "," + (hour + 3600) + "],\"precipitation_probability\":[" + percent + "," + percent + "]}}";

        _config = new RainNextHourConfig { Latitude = SamplePlace.Latitude, Longitude = SamplePlace.Longitude, LocationName = SamplePlace.LocationName };
        _pinned = now;
        var reading = SampleWeather.Reading();
        _days.Preview(new Fetched<CurrentWeather>(FetchStatus.Ok, reading with { Days = days ?? reading.Days }, null, SampleDay.MinutesAgo(4)), FetchStatus.Ok);

        // [S-7042] stale: the answer on screen, and the last refresh failed.
        var nowcast = new Fetched<RainNowcast>(FetchStatus.Ok, RainWire.Parse(json).Value, null, SampleDay.MinutesAgo(6));
        _feed.Preview(stale ? nowcast.Stale(FetchStatus.Offline, null) : nowcast, FetchStatus.Ok);
    }
}
