using Themia.App.Services.Web;
using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2052]): <c>sample</c> is the nowcast's sample, rain on its way (<see cref="ShowSampleAsync"/>); <c>now</c>
/// raining and stopping within the hour; <c>on</c> rain for the whole window; <c>heavy</c> a downpour on its way; <c>dry</c> two dry hours;
/// <c>noDays</c> dry with the days not there; <c>stale</c> the sample kept through a failed refresh; <c>loading</c>, <c>offline</c> nothing held
/// yet; <c>failed</c> the service out of reach; <c>noPlace</c> no place set. Nothing else needs a place, the network or the sync.
/// </summary>
internal sealed partial class RainNextHourView : IWidgetPreviewState
{
    private static readonly double[] Raining = [0.7, 0.7, 0.6, 0.4, 0.1, 0, 0, 0, 0, 0];

    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "now", "on", "heavy", "dry", "noDays", "stale", "loading", "offline", "failed", "noPlace"];

    /// <summary>The state's own config where it is one the card would set up (its place cleared).</summary>
    public WidgetConfig? DrawnConfig { get; private set; }

    public Task ShowPreviewStateAsync(string state)
    {
        double[] none = [.. Enumerable.Repeat(0.0, 10)];
        IReadOnlyList<ForecastDay> dryToday = [.. SampleWeather.Days(7).Select((d, i) => i == 0 ? d with { Code = 3, Precipitation = 0, PrecipitationChance = 10 } : d)];
        switch (state)
        {
            case "noPlace":
                ApplyConfig(DrawnConfig = new RainNextHourConfig());
                break;
            case "sample":
                return ShowSampleAsync();
            case "now":
                ShowNowcast(Raining, chance: 95);
                break;
            case "on":
                ShowNowcast([.. Enumerable.Repeat(0.7, 10)], chance: 95);
                break;
            case "heavy":
                ShowNowcast([0, 0, 0.8, 2.4, 3.1, 1.9, 0.4, 0, 0, 0], chance: 95);
                break;
            case "dry":
                ShowNowcast(none, chance: 5, days: dryToday);
                break;
            case "noDays":
                ShowNowcast(none, chance: 5, days: []);
                break;
            case "stale":
                ShowNowcast(SampleWeather.NextQuarters, stale: true);
                break;
            case "loading":
                _feed.Preview(null, FetchStatus.Loading);
                break;
            case "offline":
                _feed.Preview(null, FetchStatus.Offline);
                break;
            case "failed":
                ShowSampleAsync();
                _feed.Preview(null, FetchStatus.Unreachable);
                break;
        }

        return Task.CompletedTask;
    }
}
