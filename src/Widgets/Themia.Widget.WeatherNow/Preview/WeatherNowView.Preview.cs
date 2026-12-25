using Themia.App.Services.Web;
using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2052]): <c>sample</c> is the sample (<see cref="ShowSampleAsync"/>);
/// <c>stale</c> that reading through a failed refresh; <c>failed</c> is no reading and the service out of
/// reach: the message ([S-6734]); <c>loading</c>, <c>offline</c> nothing held yet; <c>noHours</c> the reading alone; <c>night</c> a clear evening;
/// <c>noPlace</c> no place set: the message that asks for one.
/// </summary>
internal sealed partial class WeatherNowView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "stale", "loading", "offline", "failed", "noHours", "night", "noPlace"];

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
                ShowHours();
                _feed.Preview(SamplePlaceReading().Stale(FetchStatus.Offline, null), FetchStatus.Ok);
                break;

            case "loading":
                _feed.Preview(null, FetchStatus.Loading);
                break;

            case "offline":
                _feed.Preview(null, FetchStatus.Offline);
                break;

            case "noHours":
                // [S-21192] The second answer is not there: no bars, the title bar says the rest.
                _pinned = SampleDay.Now;
                _hours.Preview(null, FetchStatus.Loading);
                _feed.Preview(SamplePlaceReading(), FetchStatus.Ok);
                break;

            case "night":
                // [S-21190] A clear evening: the moon.
                ShowHours();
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
