using Themia.App.Services.Web;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.Widget.AirFacts;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> is the sample; <c>nohours</c> its reading before the hours came; <c>summer</c> a hot day, as the
/// weather's own (<c>poor</c> the same, as the other air cards name a bad day); <c>worst</c> the last step; <c>clean</c> none; <c>stale</c> the sample
/// through a failed refresh; <c>loading</c>, <c>offline</c> and <c>failed</c> no answer. All but the sample are on one fixed day.
/// </summary>
internal sealed partial class AirUvView
{
    private static readonly DateOnly Wednesday = new(2026, 12, 23);

    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "summer", "poor", "worst", "clean", "nohours", "stale", "loading", "offline", "failed"];

    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        Fetched<CurrentWeather> Of(double index) => Reading() with { Value = SampleWeather.Reading() with { UvIndex = index } };
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();
            case "summer" or "poor":
                Hold(Of(7.4), SampleHours.Summer(), day: Wednesday);
                break;
            case "worst":
                Hold(Of(11.4), SampleHours.Summer(), day: Wednesday);
                break;
            case "clean":
                Hold(Of(0), null, day: Wednesday);
                break;
            case "nohours":
                Hold(Reading(), null, day: Wednesday);
                break;
            case "stale":
                Hold(Reading().Stale(FetchStatus.Offline, null), SampleHours.Weather(), day: Wednesday);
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
}
