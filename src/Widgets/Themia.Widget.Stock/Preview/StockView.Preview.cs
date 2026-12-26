using Themia.App.Services.Web;
using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> is the sample of the card's subject (<see cref="ShowSampleAsync"/>);
/// <c>falling</c> the falling session (a stock), a pair that moved (a rate); <c>stale</c> the sample through a failed refresh; <c>held</c> the stock's
/// sample with ten shares held and what they cost; <c>extended</c> its sample with an after-hours print ([S-20093]); <c>opens</c> and <c>closes</c>
/// ten shares held as the service answers with its hours and the previous close, before today's opening and inside the hours;
/// <c>loading</c> no answer yet; <c>offline</c> none at all; <c>unset</c> no symbol chosen; <c>long</c> a long symbol of a
/// company with a long name, down by a tenth. Its title bar hidden in any of them: <c>--config {"head":{"place":"Hidden"}}</c>.
/// </summary>
internal sealed partial class StockView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "falling", "stale", "held", "extended", "opens", "closes", "loading", "offline", "unset", "long"];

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

            case "extended":
                var day = SampleConfig(rising: true);
                (_config.Range, _config.ShowExtendedHours) = (QuoteRange.Day, true);
                DrawnConfig = _config;
                _quote.Preview(day with { Value = AfterHours(day.Value!) }, FetchStatus.Ok);
                break;

            case "opens" or "closes" or "loading" or "offline":
                var known = SampleConfig(rising: true);
                (_config.SharesOwned, _config.DisplayName) = (10, known.Value!.Name);
                DrawnConfig = _config;
                if (state is "loading" or "offline")
                {
                    _quote.Preview(null, state == "loading" ? FetchStatus.Loading : FetchStatus.Offline);
                    break;
                }

                _quote.Preview(known with { Value = WithHours(known.Value, open: state == "closes") }, FetchStatus.Ok);
                break;

            case "unset":
                _config = (StockConfig)_config.Clone();
                (_config.Shows, _config.Symbol, _config.DisplayName) = (StockShows.Stock, string.Empty, string.Empty);
                DrawnConfig = _config;
                _quote.Preview(null, FetchStatus.NotConfigured);
                break;

            case "long":
                var wide = SampleConfig(rising: false);
                _config.Symbol = "NVRZE-PA.TO";
                DrawnConfig = _config;
                _quote.Preview(wide with { Value = wide.Value! with { Symbol = _config.Symbol, Name = "Northern Valley Renewable Zero Emission Holdings", ChangePercent = -12.34 } }, FetchStatus.Ok);
                break;

            case "sample":
                return ShowSampleAsync();

            case "falling" when _config.Shows == StockShows.ExchangeRate:
                // A pair that moved, so its change shows.
                HoldRates(SampleRates.Table(), "USD", "JPY");
                break;

            case "falling":
                _quote.Preview(SampleConfig(rising: false), FetchStatus.Ok);
                break;

            case "stale" when _config.Shows == StockShows.ExchangeRate:
                // [S-7042] The answer on screen, and the last refresh failed: the status's problem glyph.
                HoldRates(Old(SampleRates.Table()));
                break;

            case "stale":
                _quote.Preview(Old(SampleConfig(rising: true)), FetchStatus.Ok);
                break;
        }

        return Task.CompletedTask;
    }

    /// <summary>The answer 38 minutes old, and its refresh offline.</summary>
    private static Fetched<T> Old<T>(Fetched<T> held)
        where T : class
        => held.Stale(FetchStatus.Offline, null) with { At = SampleDay.MinutesAgo(38) };

    /// <summary>The sample with what the service adds: the previous close in front of the bars, and today's hours, from now on or since two hours.</summary>
    private static TickerQuote WithHours(TickerQuote quote, bool open)
    {
        var start = open ? SampleDay.HoursAgo(2) : SampleDay.TodayAt(new TimeOnly(15, 30));
        return quote with
        {
            Bars = [new QuoteBar(quote.Bars[0].Time, quote.Bars[0].Close), .. quote.Bars],
            Sessions = new TradingSessions(null, new SessionWindow(start.ToUnixTimeSeconds(), start.AddHours(6.5).ToUnixTimeSeconds()), null),
        };
    }

    /// <summary>The sample session with two hours after it, each bar a little under the close.</summary>
    private static TickerQuote AfterHours(TickerQuote quote)
    {
        var (first, last) = (quote.Bars[0].Time, quote.Bars[^1].Time);
        var close = quote.Bars[^1].Close;
        var after = Enumerable.Range(1, 24).Select(i => new QuoteBar(last + (i * 300), Math.Round(close - (i * 0.06), 2)));
        return quote with
        {
            Bars = [.. quote.Bars, .. after],
            HasPrePost = true,
            Sessions = new TradingSessions(null, new SessionWindow(first, last + 300), new SessionWindow(last + 300, last + 14_700)),
        };
    }
}
