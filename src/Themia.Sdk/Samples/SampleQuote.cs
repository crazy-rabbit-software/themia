using Themia.App.Services.Web;
using Themia.Core.Widgets;

namespace Themia.Sdk.Samples;

/// <summary>
/// The sample day ([S-11850], [S-2050], [S-2056]): a sample quote, the last full session before
/// the sample moment (New York opens at 15:30 in Zürich, after 10:42): yesterday's, or Friday's, 9:30 to
/// 16:00 Eastern in five-minute bars, a seeded walk of small moves that ends up (or, falling, down) on
/// the day. The price and its chart atoms both read it, so a recipe's two agree ([S-11171]).
/// [S-24456] Every symbol has a session of its own, the same on every run. All of it is made up.
/// </summary>
public static class SampleQuote
{
    private const int Bars = 78;

    /// <summary>The symbols a view of samples names: a company's name, the price at the close and at the open, a bar's usual move.</summary>
    private static readonly Dictionary<string, (string Name, double Close, double Open, double Move)> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AAPL"] = ("Apple Inc.", 235.43, 232.06, 0.0009),
        ["AMZN"] = ("Amazon.com, Inc.", 216.70, 217.94, 0.0013),
        ["NVDA"] = ("NVIDIA Corporation", 140.22, 143.71, 0.0019),
    };

    /// <summary>MSFT's sample session.</summary>
    public static Fetched<TickerQuote> Quote(bool rising)
        => Session("MSFT", "Microsoft Corporation", rising ? "msft-up" : "msft-down", rising ? 418.62 : 405.37, rising ? 412.40 : 411.85, 0.0011);

    /// <summary>[S-24456] The sample session of <paramref name="symbol"/>; MSFT's, rising, for none.</summary>
    public static Fetched<TickerQuote> Of(string symbol)
    {
        if (string.IsNullOrWhiteSpace(symbol) || string.Equals(symbol, "MSFT", StringComparison.OrdinalIgnoreCase))
        {
            return Quote(rising: true);
        }

        if (Known.TryGetValue(symbol, out var known))
        {
            return Session(symbol, known.Name, symbol.ToUpperInvariant(), known.Close, known.Open, known.Move);
        }

        // Any other: a price and a day's change out of the symbol alone.
        var walk = SampleSeries.Walk(symbol.ToUpperInvariant() + "-price", 2, 1, 0.01);
        var change = Math.Clamp(walk[0] - 1, -0.03, 0.03);
        var close = Math.Round(180 * (1 + (12 * change)), 2);
        return Session(symbol, symbol, symbol.ToUpperInvariant(), close, close * (1 + change), 0.0013);
    }

    private static Fetched<TickerQuote> Session(string symbol, string name, string seed, double close, double open, double move)
    {
        var session = SampleDay.Today.AddDays(-1);
        while (session.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            session = session.AddDays(-1);
        }

        var eastern = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
        var start = SampleDay.At(session, new TimeOnly(9, 30), eastern).ToUnixTimeSeconds();
        var walk = SampleSeries.Walk(seed, Bars, close, move);
        var bars = new List<QuoteBar>();
        for (var i = 0; i < walk.Count; i++)
        {
            // The walk, leaned from the open to the close so the day's change has its sign.
            var lean = (open - walk[0]) * (1 - (i / (double)(walk.Count - 1)));
            bars.Add(new QuoteBar(start + (i * 300), Math.Round(walk[i] + lean, 2)));
        }

        // [S-2775] The change and the line on one baseline, as the service builds them.
        var trace = MarketQuote.Trace(bars, bars[^1].Close, null);
        var quote = new TickerQuote(symbol, name, bars[^1].Close, trace.ChangePercent, "USD", 2, trace.Bars, TradingSessions.None);
        return new Fetched<TickerQuote>(FetchStatus.Ok, quote, null, SampleDay.Now);
    }
}
