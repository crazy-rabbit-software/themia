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
/// company with a long name, down by a tenth; <c>range</c> a history as long as its Timeframe (<c>--config {"range":"FiveYears"}</c>). Its title bar hidden in any of them: <c>--config {"head":{"place":"Hidden"}}</c>.
/// </summary>
internal sealed partial class StockView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "falling", "stale", "held", "extended", "opens", "closes", "loading", "offline", "unset", "long", "range"];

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

            case "range":
                var whole = SampleConfig(rising: true);
                _quote.Preview(whole with { Value = Ranged(whole.Value!, _config.Range, _config.Market == QuoteMarket.Crypto) }, FetchStatus.Ok);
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

    /// <summary>The sample's walk over the time of <paramref name="range"/>, spaced as the service spaces it: a stock's in its trading hours alone.</summary>
    private static TickerQuote Ranged(TickerQuote quote, QuoteRange range, bool always)
    {
        var (step, count) = range switch
        {
            QuoteRange.Day => (TimeSpan.FromMinutes(5), always ? 288 : 78),
            QuoteRange.FiveDays => (TimeSpan.FromMinutes(30), always ? 240 : 65),
            QuoteRange.Month => (TimeSpan.FromDays(1), 22),
            QuoteRange.ThreeMonths => (TimeSpan.FromDays(1), 64),
            QuoteRange.SixMonths => (TimeSpan.FromDays(1), 128),
            QuoteRange.Year => (TimeSpan.FromDays(1), 252),
            QuoteRange.TwoYears => (TimeSpan.FromDays(7), 104),
            QuoteRange.FiveYears => (TimeSpan.FromDays(7), 260),
            _ => (TimeSpan.FromDays(30), 121),
        };
        List<DateTimeOffset> times = [];
        for (var at = SampleDay.TodayAt(new TimeOnly(21, 30)); times.Count < count; at -= step)
        {
            if (always || step.TotalDays > 1 || (at.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && (step.TotalDays >= 1 || at.TimeOfDay.TotalHours is >= 15.5 and < 22)))
            {
                times.Add(at);
            }
        }

        times.Reverse();
        var price = quote.Bars[^1].Close;
        var values = times.Select((_, i) => price * (1 - (0.12 * (count - 1 - i) / count) + (0.03 * (Math.Sin(i / 5.0) + Math.Sin(i / 13.0) - Math.Sin((count - 1) / 5.0) - Math.Sin((count - 1) / 13.0))))).ToList();
        return quote with { Bars = [.. times.Select((t, i) => new QuoteBar(t.ToUnixTimeSeconds(), values[i]) { Ohlc = always ? null : Period(values[Math.Max(0, i - 1)], values[i], i) })] };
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
