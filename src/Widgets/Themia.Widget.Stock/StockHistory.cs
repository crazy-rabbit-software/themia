using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Core.Widgets;

/// <summary>One thing of the graph that can be pointed at: a sample (<paramref name="From"/> is <paramref name="To"/>) or a candle's period.</summary>
/// <param name="From">Its first price's moment, in the user's zone.</param>
/// <param name="To">Its last price's moment: the close's.</param>
/// <param name="Candle">Its open, high, low and close; a sample is all four.</param>
/// <param name="Days">Whether it is of whole days: its caption has no time.</param>
public readonly record struct HistorySpan(DateTimeOffset From, DateTimeOffset To, Candle Candle, bool Days = false);

/// <summary>
/// [S-23966] What the graph draws of a history, oldest first, and what the pointer over it is on. A listed symbol's bars bring their open, high,
/// low and close; a history of prices alone (a pair's reference rates, a coin) gets its candles here, each of a period of several prices. Pure.
/// </summary>
public static class StockHistory
{
    /// <summary>How many prices a made candle is of at the least, or it has no wick to show; a little under four, as a service's times are not even.</summary>
    private const double Least = 3.5;

    /// <summary>The most candles made of a history; a longer period then.</summary>
    private const int Most = 100;

    /// <summary>The periods, shortest first: each begins at midnight or divides the day, a week on Monday.</summary>
    private static readonly TimeSpan[] Lengths =
    [
        TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(30), TimeSpan.FromHours(1), TimeSpan.FromHours(2), TimeSpan.FromHours(4),
        TimeSpan.FromHours(8), TimeSpan.FromHours(12), TimeSpan.FromDays(1), TimeSpan.FromDays(7), TimeSpan.FromDays(28),
    ];

    public static TrendLook Look(StockConfig config) => ChartLooks.Effective(config) switch
    {
        ChartType.Area => TrendLook.Area,
        ChartType.Line => TrendLook.Line,
        ChartType.Bars => TrendLook.Bars,
        _ => TrendLook.Candles,
    };

    /// <summary>A quote's: its bars, or the candles of them. The service puts what the change counts from in front of the first bar, at that bar's own time: no trade, so no candle, but what the first made one opens at.</summary>
    public static IReadOnlyList<HistorySpan> Of(StockConfig config, TickerQuote quote, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(quote);
        var bars = quote.Bars;
        DateTimeOffset At(QuoteBar bar) => TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(bar.Time), zone);
        if (Look(config) != TrendLook.Candles || bars.Count < 2)
        {
            return [.. bars.Select(b => new HistorySpan(At(b), At(b), Candle.Point(b.Close)))];
        }

        var traded = Traded(quote);

        // [S-21112] A bar the service left without its prices is a flat candle: it never takes the others' away.
        return traded.Any(b => b.Ohlc is { IsFinite: true })
            ? [.. traded.Select(b => new HistorySpan(At(b), At(b), b.Ohlc is { IsFinite: true } whole ? whole : Candle.Point(b.Close)))]
            : Made([.. traded.Select(b => (At(b), b.Close))], traded.Count < bars.Count ? bars[0].Close : null);
    }

    /// <summary>A pair's: its days, or the candles of them; a day is its noon on <paramref name="offset"/> ([S-11913]).</summary>
    public static IReadOnlyList<HistorySpan> Of(StockConfig config, PairRate rate, TimeSpan offset)
    {
        ArgumentNullException.ThrowIfNull(rate);
        if (rate.Days is not { } days || days.Count != rate.History.Count)
        {
            return [];
        }

        var rates = days.Select((day, i) => (At: PairRate.Noon(day, offset), rate.History[i])).ToList();
        return Look(config) == TrendLook.Candles
            ? Made(rates, null)
            : [.. rates.Select(r => new HistorySpan(r.At, r.At, Candle.Point(r.Item2), Days: true))];
    }

    /// <summary>The bars that are trades of the span.</summary>
    public static IReadOnlyList<QuoteBar> Traded(TickerQuote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);
        var bars = quote.Bars;
        return bars.Count > 1 && bars[0].Time == bars[1].Time ? [.. bars.Skip(1)] : bars;
    }

    /// <summary>
    /// [S-23966] The candles of prices alone: each opens at the last price before its period (<paramref name="before"/> the first), closes at its own
    /// last, and reaches the highest and lowest of both and all between. Fewer prices than make two such periods: a candle a price.
    /// </summary>
    public static IReadOnlyList<HistorySpan> Made(IReadOnlyList<(DateTimeOffset At, double Price)> prices, double? before)
    {
        ArgumentNullException.ThrowIfNull(prices);
        if (prices.Count < 2)
        {
            return [];
        }

        var step = prices.Skip(1).Zip(prices, (later, earlier) => later.At - earlier.At).Order().ElementAt((prices.Count - 1) / 2);
        var length = prices.Count < 2 * Least || step <= TimeSpan.Zero
            ? TimeSpan.Zero
            : Lengths.FirstOrDefault(l => l / step >= Least && (prices[^1].At - prices[0].At) / l <= Most);
        long Period(int i) => length > TimeSpan.Zero ? prices[i].At.DateTime.Ticks / length.Ticks : i;

        var candles = new List<HistorySpan>();
        var open = before ?? prices[0].Price;
        for (var first = 0; first < prices.Count;)
        {
            var (last, high, low) = (first, open, open);
            for (var i = first; i < prices.Count && Period(i) == Period(first); i++)
            {
                (last, high, low) = (i, Math.Max(high, prices[i].Price), Math.Min(low, prices[i].Price));
            }

            var close = prices[last].Price;
            candles.Add(new(prices[first].At, prices[last].At, new Candle(open, high, low, close), Days: Math.Max(length.TotalDays, step.TotalDays) >= 1));
            (open, first) = (close, last + 1);
        }

        return candles;
    }

    /// <summary>[S-23967] Which of <paramref name="count"/> is under <paramref name="x"/> of the graph's <paramref name="width"/>: a bar or a candle has its own part of it, a line's points stand from side to side.</summary>
    public static int? Under(TrendLook look, double x, double width, int count)
        => look is TrendLook.Area or TrendLook.Line ? LinkInstants.IndexAt(x, width, count)
            : count <= 0 || !(width > 0) || double.IsNaN(x) ? null
            : Math.Min(count - 1, (int)(Math.Clamp(x / width, 0, 1) * count));

    /// <summary>[S-23967] The one <paramref name="at"/> is in, else the nearest; null outside the history.</summary>
    public static int? Nearest(IReadOnlyList<HistorySpan> spans, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(spans);
        if (spans.Count == 0 || at < spans[0].From || at > spans[^1].To)
        {
            return null;
        }

        TimeSpan Off(HistorySpan s) => at < s.From ? s.From - at : at > s.To ? at - s.To : TimeSpan.Zero;
        return Enumerable.Range(0, spans.Count).MinBy(i => Off(spans[i]));
    }

    /// <summary>[S-23967] A sample's moment as every market's ([S-11914]), a period's first and last: "Dec 14 – Dec 18", "Today, 14:00 – 14:25".</summary>
    public static string Caption(Locale locale, HistorySpan span, DateTimeOffset now)
    {
        var (from, to) = (span.From.DateTime, span.To.DateTime);
        if (from == to || (span.Days && from.Date == to.Date))
        {
            return LinkInstants.Caption(locale, span.To, now, span.Days ? InstantCaption.Day : InstantCaption.DayAndTime);
        }

        return from.Date != to.Date
            ? CalendarRules.Range(DateOnly.FromDateTime(from), DateOnly.FromDateTime(to), locale)
            : Strings.Format(locale, Str.Links_DayAndTime, ("day", LinkInstants.Caption(locale, span.To, now, InstantCaption.Day)), ("time", $"{LocaleFormat.Time(locale, from)} – {LocaleFormat.Time(locale, to)}"));
    }
}
