using Themia.App.Services.Web;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-1917] [S-2056] The widget's sample, of the subject its card shows: a stock the SDK's sample quote
/// (<see cref="SampleQuote"/>, rising, at MSFT), a rate the sample table (<see cref="SampleRates"/>, at CHF/EUR), so the item and
/// its graph draw without a symbol, the network or the sync service. [S-11602] The card's own config (its style, its holding):
/// the sample never adds an item the box was not sized for. Nothing is fetched or saved. The quote's bars are the last session
/// before the sample moment, a seeded walk; the table's latest day is the working day before the sample day ([S-2050]).
/// </summary>
internal sealed partial class StockView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        if (_config.Shows == StockShows.ExchangeRate)
        {
            HoldRates(SampleRates.Table());
        }
        else
        {
            _quote.Preview(SampleConfig(rising: true), FetchStatus.Ok);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// [S-2448] [S-11602] The card's own config (its style, its items, its holding) with the sample symbol; the sample quote
    /// that goes with it, rising or falling.
    /// </summary>
    private Fetched<TickerQuote> SampleConfig(bool rising)
    {
        var sample = (StockConfig)_config.Clone();
        sample.Symbol = "MSFT";
        _config = sample;
        return SampleQuote.Quote(rising);
    }

    /// <summary>The card's own config with the sample pair ([S-2448]), and <paramref name="table"/> held as its answer.</summary>
    private void HoldRates(Fetched<RateTable> table)
    {
        var sample = (StockConfig)_config.Clone();
        sample.BaseCurrency = "CHF";
        sample.QuoteCurrency = "EUR";
        _config = sample;
        _rates.Preview(table, FetchStatus.Ok);
    }
}
