using Themia.App.Services.Web;
using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2052]): <c>sample</c> is the sample (<see cref="ShowSampleAsync"/>);
/// <c>stale</c> that reading through a failed refresh; <c>failed</c> is no reading and the service out of
/// reach: the message ([S-6734]); <c>loading</c>, <c>offline</c> nothing held yet; <c>storm</c> the longest words and the widest values; <c>night</c> a clear evening;
/// <c>noPlace</c> no place set: the message that asks for one.
/// </summary>
internal sealed partial class WeatherNowView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "stale", "loading", "offline", "failed", "storm", "night", "noPlace"];

    /// <summary>The state's own config where it is one the card would set up (its place cleared).</summary>
    public WidgetConfig? DrawnConfig { get; private set; }

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "noPlace":
                ApplyConfig(DrawnConfig = new WeatherNowConfig());
                break;

            case "sample":
                return ShowSampleAsync();

            case "stale":
                // [S-7042] The answer on screen, and the last refresh failed: the status's problem glyph.
                _pinned = SampleDay.Now;
                _feed.Preview(SamplePlaceReading().Stale(FetchStatus.Offline, null), FetchStatus.Ok);
                break;

            case "loading":
                SamplePlaceReading();
                _feed.Preview(null, FetchStatus.Loading);
                break;

            case "offline":
                SamplePlaceReading();
                _feed.Preview(null, FetchStatus.Offline);
                break;

            case "storm":
                _pinned = SampleDay.Now;
                var bitter = SamplePlaceReading();
                _config.LocationName = "San Carlos de Bariloche, Argentina";
                _feed.Preview(bitter with { Value = bitter.Value! with { Temperature = -18, FeelsLike = -31, WindKilometresPerHour = 124, Humidity = 100, Code = 67 } }, FetchStatus.Ok);
                break;

            case "night":
                // [S-24913] A clear evening: the moon.
                _pinned = SampleDay.TodayAt(new TimeOnly(21, 10));
                var evening = SamplePlaceReading();
                _feed.Preview(evening with { Value = evening.Value! with { Code = 0 } }, FetchStatus.Ok);
                break;

            case "failed":
                SamplePlaceReading();
                _feed.Preview(null, FetchStatus.Unreachable);
                break;
        }

        return Task.CompletedTask;
    }
}
