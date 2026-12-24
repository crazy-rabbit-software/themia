using Themia.App.Services.Web;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.Widget.WeatherFacts;

/// <summary>
/// Debug renders only ([S-1917], [S-2052], [S-14605]): <c>sample</c> is the sample (<see cref="ShowSampleAsync"/>); <c>nohours</c> its reading
/// before the hours came; <c>rain</c> while it rains; <c>storm</c> a gale; <c>summer</c> a hot day; <c>stale</c> the sample through a failed
/// refresh; <c>dayahead</c> the day after tomorrow; <c>polar</c> a place without a sunrise; <c>noplace</c> no place set; <c>loading</c>,
/// <c>offline</c> and <c>failed</c> no reading ([S-6734]). All but the sample are on one fixed day.
/// </summary>
internal sealed partial class WeatherFactView
{
    /// <summary>The day every state but the sample is on.</summary>
    private static readonly DateOnly Wednesday = new(2026, 12, 23);

    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "nohours", "rain", "storm", "summer", "stale", "dayahead", "polar", "noplace", "loading", "offline", "failed"];

    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        var sample = SamplePlaceReading();
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();

            case "nohours":
                Hold(sample, null, day: Wednesday);
                break;

            case "rain":
                Hold(sample with { Value = sample.Value! with { Precipitation = 1.3, Code = 61 } }, Wetter(SampleHours.Weather()), day: Wednesday);
                break;

            case "storm":
                Hold(sample with { Value = sample.Value! with { WindKilometresPerHour = 71, WindGusts = 112, Code = 82, Temperature = -12.4, FeelsLike = -24.2 } }, SampleHours.Weather(), day: Wednesday);
                break;

            case "summer":
                Hold(sample with { Value = sample.Value! with { Temperature = 27.6, FeelsLike = 29.4, Humidity = 57, UvIndex = 7.4, CloudCover = 4, Code = 0, Pressure = 1016 } }, SampleHours.Summer(), day: Wednesday);
                break;

            case "stale":
                Hold(sample.Stale(FetchStatus.Offline, null), SampleHours.Weather(), day: Wednesday);
                break;

            case "dayahead":
                _config.Day = _config.TakesDay ? 2 : 0;
                Hold(sample, SampleHours.Weather(), day: Wednesday);
                break;

            case "polar":
                (_config.Latitude, _config.Longitude, _config.LocationName) = (78.22, 15.65, "Longyearbyen");
                Hold(sample with { Value = sample.Value! with { Days = [.. sample.Value.Days.Select(d => d with { Sunrise = null, Sunset = null })] } }, SampleHours.Weather(), day: Wednesday);
                break;

            case "noplace":
                (_config.Latitude, _config.Longitude, _config.LocationName) = (null, null, string.Empty);
                Hold(null, null, FetchStatus.NotConfigured, day: Wednesday);
                break;

            case "loading":
                Hold(null, null, FetchStatus.Loading, day: Wednesday);
                break;

            case "offline":
                Hold(null, null, FetchStatus.Offline, day: Wednesday);
                break;

            case "failed":
                Hold(null, null, FetchStatus.Unreachable, day: Wednesday);
                break;
        }

        return Task.CompletedTask;
    }

    /// <summary>The same hours, the one under way already wet.</summary>
    private static WeatherHours Wetter(WeatherHours hours)
        => hours with { Hours = [.. hours.Hours.Select(h => h.At > SampleDay.Now && h.At <= SampleDay.Now.AddHours(1) ? h with { Precipitation = 1.3, PrecipitationChance = 90 } : h)] };
}
