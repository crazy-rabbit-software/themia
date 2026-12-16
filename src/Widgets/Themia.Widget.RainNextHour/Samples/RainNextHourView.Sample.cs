using Themia.App.Services.Web;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-2052] The nowcast's sample: the sample day's shower from a quarter past eleven, built
/// through the SDK's parser, so it is exactly what a reply would have become. Nothing is fetched or saved.
/// </summary>
internal sealed partial class RainNextHourView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        ShowNowcast(SampleWeather.NextQuarters, stale: false);
        return Task.CompletedTask;
    }

    /// <summary>
    /// A nowcast of <paramref name="amounts"/> (a quarter hour each from the one under way) at the sample place and moment,
    /// kept through a failed refresh when <paramref name="stale"/>.
    /// </summary>
    internal void ShowNowcast(IReadOnlyList<double> amounts, bool stale)
    {
        // A quarter-hour grid around the sample moment: the quarter under way first, then the ones after it.
        var now = SampleDay.Now;
        var quarter = now.ToUnixTimeSeconds() / 900 * 900;
        var dry = amounts.All(a => a == 0);
        var times = string.Join(',', amounts.Select((_, i) => quarter + (i * 900)));
        var values = string.Join(',', amounts.Select(a => a.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        var hour = now.ToUnixTimeSeconds() / 3600 * 3600;
        var json = "{\"minutely_15\":{\"time\":[" + times + "],\"precipitation\":[" + values + "]},"
            + "\"hourly\":{\"time\":[" + hour + "," + (hour + 3600) + "],\"precipitation_probability\":[" + (dry ? "5,10" : $"{SampleWeather.Days(1)[0].PrecipitationChance},80") + "]}}";

        _config = new RainNextHourConfig { Latitude = SamplePlace.Latitude, Longitude = SamplePlace.Longitude, LocationName = SamplePlace.LocationName, Style = _config.Style, Trend = _config.Trend, ChartStored = _config.ChartStored };
        _pinnedNow = now;

        // [S-15712] The sample stands at the sample place: a click opens the forecast there, so the item lights.
        OpenFor(_config);
        var nowcast = new Fetched<RainNowcast>(FetchStatus.Ok, RainWire.Parse(json).Value, null, SampleDay.MinutesAgo(6));

        // [S-7042] stale: the answer on screen, and the last refresh failed: the status's problem glyph.
        _feed.Preview(stale ? nowcast.Stale(FetchStatus.Offline, null) : nowcast, FetchStatus.Ok);
    }
}
