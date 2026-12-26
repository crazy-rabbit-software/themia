using Themia.App.Services.Web;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-1917] [S-2056] The widget's sample, of the subject its card shows: a stock the SDK's sample quote
/// (<see cref="SampleQuote"/>, its own symbol's or, with none chosen, MSFT's, [S-24456]), a rate the sample table (<see cref="SampleRates"/>, at its own pair or CHF/EUR), so the item and
/// the graph draw without a symbol, the network or the sync service. [S-11602] The card's own config (its holding, its graph's type). Nothing is fetched or saved. The quote's bars are the last session
/// before the sample moment, a seeded walk; the table's latest day is the working day before the sample day ([S-2050]).
/// </summary>
internal sealed partial class StockView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        if (_config.Shows == StockShows.ExchangeRate)
        {
            var table = SampleRates.Table();
            var own = _config.BaseCurrency.Length > 0 && _config.QuoteCurrency.Length > 0
                && ExchangeRules.Cross(table.Value!, _config.BaseCurrency, _config.QuoteCurrency) is not null;
            HoldRates(table, own ? _config.BaseCurrency : "CHF", own ? _config.QuoteCurrency : "EUR");
        }
        else
        {
            _quote.Preview(SampleConfig(rising: true), FetchStatus.Ok);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// [S-2448] [S-11602] The card's own config (its symbol, its holding, its graph's type), MSFT where it has no symbol or
    /// falls; the sample quote that goes with it.
    /// </summary>
    private Fetched<TickerQuote> SampleConfig(bool rising)
    {
        var sample = (StockConfig)_config.Clone();
        sample.Symbol = rising && !string.IsNullOrWhiteSpace(sample.Symbol) ? sample.Symbol : "MSFT";
        _config = sample;
        if (_config.WantsRates)
        {
            _rates.Preview(SampleRates.Table(), FetchStatus.Ok);
        }

        // Each bar opens where the last one closed, so the sample has candles too; a coin's service sends its prices alone.
        var quote = rising ? SampleQuote.Of(_config.Symbol) : SampleQuote.Quote(rising: false);
        if (_config.Market == QuoteMarket.Crypto)
        {
            return quote;
        }

        var bars = quote.Value!.Bars;
        return quote with
        {
            Value = quote.Value with
            {
                Bars = [.. bars.Select((b, i) => b with { Ohlc = Period(bars[Math.Max(0, i - 1)].Close, b.Close, i) })],
            },
        };
    }

    /// <summary>A bar's candle, its wicks a little past its body, no two alike.</summary>
    private static Candle Period(double open, double close, int at)
    {
        var reach = close * 0.00144;
        return new(open, Math.Max(open, close) + (reach * (at * 7 % 11) / 11), Math.Min(open, close) - (reach * (at * 5 % 11) / 11), close);
    }

    /// <summary>The card's own config with the sample pair ([S-2448]), and <paramref name="table"/> held as its answer.</summary>
    private void HoldRates(Fetched<RateTable> table, string basis = "CHF", string quote = "EUR")
    {
        var sample = (StockConfig)_config.Clone();
        sample.BaseCurrency = basis;
        sample.QuoteCurrency = quote;
        _config = sample;
        _rates.Preview(table, FetchStatus.Ok);
    }
}
