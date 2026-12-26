using Themia.App.Services.Web;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.Widget.AirFacts;

/// <summary>
/// [S-11850] The air index's sample: the sample day's readings at the sample place, its UV the
/// weather's, through the SDK's parser, so the atoms of a recipe agree.
/// </summary>
internal sealed partial class AirMetricView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        HoldSample(SampleReading(poor: false), SampleAhead(poor: false), FetchStatus.Ok);
        return Task.CompletedTask;
    }

    /// <summary>The sample day's reading (<paramref name="poor"/>: a bad day's), as a reply would have become.</summary>
    internal static Fetched<AirReading> SampleReading(bool poor)
    {
        var at = SampleDay.Now.ToUnixTimeSeconds() / 3600 * 3600;
        var uv = SampleWeather.UvIndex.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var json = "{\"current\":{\"time\":" + at + ",\"interval\":3600"
            + (poor
                ? ",\"european_aqi\":72,\"us_aqi\":118,\"pm2_5\":48.6,\"pm10\":71.2,\"ozone\":131.0,\"uv_index\":7.4"
                  + ",\"alder_pollen\":0,\"birch_pollen\":140,\"grass_pollen\":22,\"mugwort_pollen\":0,\"olive_pollen\":0,\"ragweed_pollen\":0"
                : ",\"european_aqi\":25,\"us_aqi\":36,\"pm2_5\":7.7,\"pm10\":11.9,\"ozone\":41.0,\"uv_index\":" + uv
                  + ",\"alder_pollen\":0,\"birch_pollen\":0,\"grass_pollen\":12,\"mugwort_pollen\":0.2,\"olive_pollen\":0,\"ragweed_pollen\":0")
            + "}}";
        return new Fetched<AirReading>(FetchStatus.Ok, AirQualityWire.Parse(json).Value, null, SampleDay.MinutesAgo(12));
    }

    /// <summary>The sample place's coming hours; <paramref name="poor"/>: a bad day that clears by the next evening.</summary>
    internal static Fetched<AirHours> SampleAhead(bool poor)
    {
        var air = SampleHours.Air();
        if (poor)
        {
            air = new AirHours([.. air.Hours.Select((hour, i) =>
            {
                // Worst in the next hours, then down to a fair day.
                var share = i < 8 ? 1 + (0.1 * Math.Sin(i)) : Math.Max(0.3, 1 - ((i - 8) * 0.7 / 28));
                double Of(double worst) => Math.Round(worst * share, 1);
                return hour with { EuropeanAqi = Math.Round(Of(72)), UsAqi = Math.Round(Of(118)), Pm25 = Of(48.6), Pm10 = Of(71.2), Ozone = Of(131) };
            })]);
        }

        return new Fetched<AirHours>(FetchStatus.Ok, air, null, SampleDay.MinutesAgo(12));
    }

    /// <summary>The sample place, <paramref name="reading"/> held as the feed's answer and <paramref name="hours"/> as its hours'.</summary>
    internal void HoldSample(Fetched<AirReading>? reading, Fetched<AirHours>? hours, FetchStatus status, double longitude = SamplePlace.Longitude)
    {
        var config = (AirMetricConfig)AirKinds.Of(_fact.ToString()).Create();
        config.Latitude = SamplePlace.Latitude;
        config.Longitude = longitude;
        config.LocationName = SamplePlace.LocationName;
        if ((config, _config) is (AirGraphConfig sample, AirGraphConfig own))
        {
            (sample.Span, sample.Chart) = (own.Span, own.Chart);
        }

        _config = config;
        _clock = () => SampleDay.Now;

        // [S-15712] The sample stands at the sample place: a click opens the forecast there, so the item lights.
        OpenFor(config);
        _hours.Preview(hours, status);
        _feed.Preview(reading, status);
    }
}
