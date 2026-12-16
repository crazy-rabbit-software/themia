using Themia.App.Services.Web;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2052], [S-14605]): <c>sample</c> is the nowcast's sample, rain starting in a quarter hour
/// (<see cref="ShowSampleAsync"/>); <c>now</c> raining now and stopping later; <c>dry</c> a dry hour; <c>stale</c> the sample
/// kept through a failed refresh; <c>failed</c> no nowcast and the service out of reach (the message base); the base's
/// <c>arrow</c> and <c>line</c> draw the sample with each trend. Nothing needs a place, the network or the sync.
/// </summary>
internal sealed partial class RainNextHourView
{
    /// <summary>The rain under way at the sample moment, easing off within the hour.</summary>
    private static readonly double[] Raining = [0.4, 0.7, 0.5, 0.3, 0.1, 0, 0, 0, 0, 0];

    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "now", "dry", "stale", "failed"];

    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();
            case "now":
                ShowNowcast(Raining, stale: false);
                break;
            case "dry":
                ShowNowcast([.. Enumerable.Repeat(0.0, 10)], stale: false);
                break;
            case "stale":
                ShowNowcast(SampleWeather.NextQuarters, stale: true);
                break;
            case "failed":
                ShowNowcast(SampleWeather.NextQuarters, stale: false);
                _feed.Preview(null, FetchStatus.Unreachable);
                break;
        }

        return Task.CompletedTask;
    }
}
