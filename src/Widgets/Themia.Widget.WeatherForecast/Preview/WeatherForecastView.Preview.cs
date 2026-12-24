using Themia.App.Services.Web;
using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2052]): <c>sample</c> is the sample (<see cref="ShowSampleAsync"/>) in the card's style; <c>stale</c> the
/// same week through a failed refresh; <c>loading</c>, <c>offline</c> and <c>failed</c> no forecast and why; <c>noPlace</c> no place set.
/// </summary>
internal sealed partial class WeatherForecastView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "stale", "loading", "offline", "failed", "noPlace"];

    /// <summary>The state's own config where it is one the card would set up (its place cleared).</summary>
    public WidgetConfig? DrawnConfig { get; private set; }

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "noPlace")
        {
            ApplyConfig(DrawnConfig = new WeatherForecastConfig { Style = _config.Style });
            return Task.CompletedTask;
        }

        HoldSampleWeek();
        switch (state)
        {
            case "stale":
                _feed.Preview(_feed.Held!.Stale(FetchStatus.Offline, null), FetchStatus.Ok);
                break;
            case "loading":
                _feed.Preview(null, FetchStatus.Loading);
                break;
            case "offline":
                _feed.Preview(null, FetchStatus.Offline);
                break;
            case "failed":
                _feed.Preview(null, FetchStatus.Unreachable);
                break;
        }

        return Task.CompletedTask;
    }
}
