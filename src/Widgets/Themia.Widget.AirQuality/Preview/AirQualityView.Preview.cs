using Themia.App.Services.Web;
using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2052]): <c>sample</c> is the index's sample (<see cref="ShowSampleAsync"/>);
/// <c>poor</c> a bad day's readings, <c>verypoor</c> and <c>extreme</c> the same in the two worst bands, <c>steady</c> hours without a change. <c>stale</c> is the sample kept through a failed refresh, <c>failed</c>
/// no answer at all, <c>loading</c> and <c>offline</c> none yet; <c>nohours</c> the reading without its hours.
/// </summary>
internal sealed partial class AirQualityView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "poor", "verypoor", "extreme", "steady", "nohours", "stale", "loading", "offline", "failed"];

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();
            case "poor":
                HoldSample(SampleReading(poor: true), SampleAhead(poor: true), FetchStatus.Ok);
                break;
            case "verypoor":
                HoldWorse(92, 240);
                break;
            case "extreme":
                HoldWorse(130, 340);
                break;
            case "steady":
                // [S-21230] No change in the hours held: "through" the last day they reach.
                HoldSample(SampleReading(poor: false), Mapped(SampleAhead(poor: false), h => h with { EuropeanAqi = 25, UsAqi = 36 }), FetchStatus.Ok);
                break;
            case "stale":
                // [S-7042] The answer on screen, and the last refresh failed: the status's problem glyph.
                HoldSample(SampleReading(poor: false).Stale(FetchStatus.Offline, null), SampleAhead(poor: false), FetchStatus.Ok);
                break;
            case "nohours":
                // [S-21230] The reading alone: no until, no curve.
                HoldSample(SampleReading(poor: false), null, FetchStatus.Ok);
                break;
            case "loading":
                HoldSample(null, null, FetchStatus.Loading);
                break;
            case "offline":
                HoldSample(null, null, FetchStatus.Offline);
                break;
            case "failed":
                // [S-6734] failed: no answer, and the service out of reach: the Status row.
                HoldSample(null, null, FetchStatus.Unreachable);
                break;
        }

        return Task.CompletedTask;
    }

    /// <summary>The bad day with its indexes raised to these, its hours by the same measure.</summary>
    private void HoldWorse(double european, double us)
    {
        var reading = SampleReading(poor: true);
        var (fromEuropean, fromUs) = (european / reading.Value!.EuropeanAqi!.Value, us / reading.Value.UsAqi!.Value);
        HoldSample(
            reading with { Value = reading.Value with { EuropeanAqi = european, UsAqi = us } },
            Mapped(SampleAhead(poor: true), h => h with { EuropeanAqi = Math.Round(h.EuropeanAqi!.Value * fromEuropean), UsAqi = Math.Round(h.UsAqi!.Value * fromUs) }),
            FetchStatus.Ok);
    }

    private static Fetched<AirHours> Mapped(Fetched<AirHours> hours, Func<AirHour, AirHour> change)
        => hours with { Value = new AirHours([.. hours.Value!.Hours.Select(change)]) };
}
