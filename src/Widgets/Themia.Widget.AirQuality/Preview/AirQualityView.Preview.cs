using Themia.App.Services.Web;
using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2052]): <c>sample</c> is the index's sample (<see cref="ShowSampleAsync"/>);
/// <c>poor</c> a bad day's readings, <c>verypoor</c> and <c>extreme</c> the same in the two worst bands. <c>stale</c> is the sample kept through a failed refresh, <c>failed</c>
/// no answer at all, <c>loading</c> and <c>offline</c> none yet.
/// </summary>
internal sealed partial class AirQualityView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "poor", "verypoor", "extreme", "stale", "loading", "offline", "failed"];

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();
            case "poor":
                HoldSample(SampleReading(poor: true), FetchStatus.Ok);
                break;
            case "verypoor":
                HoldWorse(92, 240);
                break;
            case "extreme":
                HoldWorse(130, 340);
                break;
            case "stale":
                // [S-7042] The answer on screen, and the last refresh failed: the status's problem glyph.
                HoldSample(SampleReading(poor: false).Stale(FetchStatus.Offline, null), FetchStatus.Ok);
                break;
            case "loading":
                HoldSample(null, FetchStatus.Loading);
                break;
            case "offline":
                HoldSample(null, FetchStatus.Offline);
                break;
            case "failed":
                // [S-6734] failed: no answer, and the service out of reach: the Status row.
                HoldSample(null, FetchStatus.Unreachable);
                break;
        }

        return Task.CompletedTask;
    }

    /// <summary>The bad day with its indexes raised to these.</summary>
    private void HoldWorse(double european, double us)
    {
        var reading = SampleReading(poor: true);
        HoldSample(reading with { Value = reading.Value! with { EuropeanAqi = european, UsAqi = us } }, FetchStatus.Ok);
    }
}
