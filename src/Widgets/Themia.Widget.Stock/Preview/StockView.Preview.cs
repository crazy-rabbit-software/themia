using Themia.App.Services.Web;
using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> is the sample of the card's subject (<see cref="ShowSampleAsync"/>);
/// <c>falling</c> the falling session (a stock); <c>stale</c> the sample through a failed refresh; <c>held</c> the stock's
/// sample with ten shares held, its holding's item counted in the box it is drawn at ([S-11603]).
/// </summary>
internal sealed partial class StockView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "falling", "stale", "held"];

    /// <inheritdoc />
    public WidgetConfig? DrawnConfig { get; private set; }

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "held":
                var quote = SampleConfig(rising: true);
                _config.SharesOwned = 10;
                DrawnConfig = _config;
                _quote.Preview(quote, FetchStatus.Ok);
                break;

            case "sample":
                return ShowSampleAsync();

            case "falling":
                _quote.Preview(SampleConfig(rising: false), FetchStatus.Ok);
                break;

            case "stale" when _config.Shows == StockShows.ExchangeRate:
                // [S-7042] The answer on screen, and the last refresh failed: the status's problem glyph.
                HoldRates(SampleRates.Table().Stale(FetchStatus.Offline, null));
                break;

            case "stale":
                _quote.Preview(SampleConfig(rising: true).Stale(FetchStatus.Offline, null), FetchStatus.Ok);
                break;
        }

        return Task.CompletedTask;
    }
}
