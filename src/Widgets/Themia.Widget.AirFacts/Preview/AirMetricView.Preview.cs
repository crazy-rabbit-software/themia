using Themia.App.Services.Web;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.Widget.AirFacts;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> is the air index's sample (<see cref="ShowSampleAsync"/>); <c>poor</c> a bad day's readings,
/// <c>worst</c> every reading past its last level, <c>clean</c> none of it at its first; <c>overseas</c> a place with the US index and no pollen;
/// <c>nohours</c> the reading without the coming hours; <c>stale</c> the sample through a failed refresh; <c>loading</c>, <c>offline</c> and
/// <c>failed</c> no answer at all.
/// </summary>
internal sealed partial class AirMetricView
{
    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "poor", "worst", "clean", "overseas", "nohours", "stale", "loading", "offline", "failed"];

    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();
            case "poor":
                HoldSample(SampleReading(poor: true), SampleAhead(poor: true), FetchStatus.Ok);
                break;
            case "worst":
                HoldSample(Every(620, 310, 11.4, 230), null, FetchStatus.Ok);
                break;
            case "clean":
                HoldSample(Every(2.4, 12, 0, 0), null, FetchStatus.Ok);
                break;
            case "overseas":
                var poor = SampleReading(poor: true);
                HoldSample(poor with { Value = poor.Value! with { Pollen = new Dictionary<PollenType, double>() } }, SampleAhead(poor: true), FetchStatus.Ok, longitude: -100);
                break;
            case "nohours":
                HoldSample(SampleReading(poor: false), null, FetchStatus.Ok);
                break;
            case "stale":
                HoldSample(SampleReading(poor: false).Stale(FetchStatus.Offline, null), SampleAhead(poor: false), FetchStatus.Ok);
                break;
            case "loading":
                HoldSample(null, null, FetchStatus.Loading);
                break;
            case "offline":
                HoldSample(null, null, FetchStatus.Offline);
                break;
            case "failed":
                HoldSample(null, null, FetchStatus.Unreachable);
                break;
        }

        return Task.CompletedTask;
    }

    private static Fetched<AirReading> Every(double dust, double index, double uv, double grains)
    {
        var sample = SampleReading(poor: false);
        return sample with
        {
            Value = sample.Value! with
            {
                EuropeanAqi = index, UsAqi = index, Pm25 = dust, Pm10 = dust, Ozone = dust, Uv = uv,
                Pollen = Enum.GetValues<PollenType>().ToDictionary(t => t, _ => grains),
            },
        };
    }
}
