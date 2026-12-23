using System.Globalization;
using Themia.Core.Localization;
using Themia.Core.Model;

namespace Themia.Core.Widgets;

/// <summary>What kind of thing a symbol names. Presentation only; it never selects an endpoint.</summary>
public enum AssetClass
{
    Equity = 0,
    Crypto,
    Currency,
    Commodity,
    Index,
}

/// <summary>Which session the listing exchange is in right now.</summary>
public enum MarketPhase
{
    /// <summary>The reply carried no usable schedule. Deliberately not the same as <see cref="Closed"/>.</summary>
    Unknown = 0,

    Pre,
    Open,
    Post,
    Closed,
}

/// <summary>A validated trading window, in epoch seconds, with <c>Start &lt; End</c>.</summary>
public readonly record struct SessionWindow(long Start, long End);

/// <summary>The day's sessions, each present only when the service sent a usable one.</summary>
/// <param name="Pre">Pre-market.</param>
/// <param name="Regular">The regular session. Its absence is what makes the phase unknowable.</param>
/// <param name="Post">After hours.</param>
public sealed record TradingSessions(SessionWindow? Pre, SessionWindow? Regular, SessionWindow? Post)
{
    public static TradingSessions None { get; } = new(null, null, null);
}

/// <summary>
/// Reading a quote: what the symbol is, how many decimals its price needs, and whether its exchange
/// is open.
/// <para>
/// All of it pure and all of it here, because all of it is arithmetic on numbers that arrived over
/// the wire from a service with no contract. The alternative — doing it inside the view — is how a
/// missing field becomes an exception on a render path.
/// </para>
/// </summary>
public static class MarketQuote
{
    /// <summary>
    /// Which kind of instrument a symbol names.
    /// <para>
    /// Two strengths of evidence, in order. A live search result carries the service's own quote
    /// type and it wins; a symbol restored from the state file carries nothing, so the fallback
    /// reads Yahoo's symbol grammar — <c>^</c> for an index, <c>=X</c> for a currency pair,
    /// <c>=F</c> for a futures contract. Which service quotes it (<paramref name="market"/>)
    /// outranks both: a coin id has no Yahoo grammar to read.
    /// </para>
    /// </summary>
    public static AssetClass Classify(string? symbol, QuoteMarket market, string? quoteType = null)
    {
        if (market == QuoteMarket.Crypto)
        {
            return AssetClass.Crypto;
        }

        switch ((quoteType ?? string.Empty).Trim().ToUpperInvariant())
        {
            case "CURRENCY":
                return AssetClass.Currency;
            case "FUTURE":
                return AssetClass.Commodity;
            case "INDEX":
                return AssetClass.Index;
            case "CRYPTOCURRENCY":
                return AssetClass.Crypto;
            case "EQUITY":
            case "ETF":
            case "MUTUALFUND":
                return AssetClass.Equity;
            default:
                break;
        }

        var text = (symbol ?? string.Empty).Trim().ToUpperInvariant();

        if (text.StartsWith('^'))
        {
            return AssetClass.Index;
        }

        if (text.EndsWith("=X", StringComparison.Ordinal))
        {
            return AssetClass.Currency;
        }

        if (text.EndsWith("=F", StringComparison.Ordinal))
        {
            return AssetClass.Commodity;
        }

        return AssetClass.Equity;
    }

    /// <summary>Decimals implied by size alone: two above a unit, four below it.</summary>
    private static int MagnitudeDecimals(double price) => Math.Abs(price) >= 1 ? 2 : 4;

    /// <summary>
    /// How many decimals to print a price with.
    /// <para>
    /// The venue's own tick precision — two for a share, four for an FX pair — is the only thing
    /// that tells EUR/USD at 1.1567 apart from a stock at $1.16, and printing the pair as "1.16"
    /// throws away the entire signal. It is a remote number, so it is validated, and it may only
    /// ever <i>raise</i> precision: a sub-dollar instrument reported with a hint of 2 keeps the four
    /// places the magnitude rule already gave it.
    /// </para>
    /// </summary>
    public static int PriceDecimals(double price, int? priceHint)
    {
        var baseline = MagnitudeDecimals(price);

        if (priceHint is not { } hint || hint is < 0 or > 8)
        {
            return baseline;
        }

        return Math.Max(baseline, hint);
    }

    /// <summary>A price with grouped thousands and the decimals <see cref="PriceDecimals"/> chose.</summary>
    public static string Price(double? price, int? priceHint = null) => Price(Strings.Current, price, priceHint);

    /// <summary>The same, with <paramref name="locale"/>'s separators: "1,234.50" / "1.234,50".</summary>
    public static string Price(Locale locale, double? price, int? priceHint = null)
    {
        if (price is not { } value || !double.IsFinite(value))
        {
            return "--";
        }

        return LocaleFormat.Number(locale, value, PriceDecimals(value, priceHint));
    }

    /// <summary>
    /// A percentage move, always signed: <c>+1.24%</c>, <c>-0.30%</c>, <c>0.00%</c>.
    /// <para>
    /// The sign is carried in the text as well as in the colour, because a state a reader can only
    /// get from a colour is a state some readers do not get at all.
    /// </para>
    /// </summary>
    public static string ChangePercent(double? percent) => ChangePercent(Strings.Current, percent);

    public static string ChangePercent(Locale locale, double? percent)
    {
        if (percent is not { } value || !double.IsFinite(value))
        {
            return "--";
        }

        var sign = value > 0 ? "+" : value < 0 ? "-" : string.Empty;
        return sign + LocaleFormat.Percent(locale, Math.Abs(value), 2);
    }

    /// <summary>
    /// The percentage move from <paramref name="previousClose"/> to <paramref name="price"/>, or
    /// null when the baseline cannot carry one.
    /// </summary>
    public static double? PercentChange(double? price, double? previousClose)
    {
        if (price is not { } now || previousClose is not { } before)
        {
            return null;
        }

        if (!double.IsFinite(now) || !double.IsFinite(before) || before == 0)
        {
            return null;
        }

        var change = (now - before) / Math.Abs(before) * 100;
        return double.IsFinite(change) ? change : null;
    }

    /// <summary>
    /// [S-2775] The baseline of a listed symbol's range: Yahoo's <c>chartPreviousClose</c>, the close
    /// just before the range's first bar (for one day, the previous session's close). The plain
    /// <c>previousClose</c> is yesterday's close, so it may stand in only on the one-day chart; a longer
    /// range without its own baseline falls back to its first bar (<see cref="Trace"/>).
    /// </summary>
    public static double? ListedBaseline(QuoteRange range, double? chartPreviousClose, double? previousClose)
    {
        if (Positive(chartPreviousClose) is { } chart)
        {
            return chart;
        }

        return range == QuoteRange.Day ? Positive(previousClose) : null;
    }

    /// <summary>
    /// [S-2775] The line and the change on one baseline, so the colour, the signed figure and the
    /// drawn line always agree. The change is <paramref name="price"/> against
    /// <paramref name="baseline"/> (the first bar without one), and the line starts at that baseline:
    /// a point at the baseline is put before the first bar (at its time) when the two differ. Without
    /// it a day that opened below the previous close and climbed back part of the way drew a rising
    /// line in the falling colour.
    /// </summary>
    public static QuoteTrace Trace(IReadOnlyList<QuoteBar> bars, double? price, double? baseline)
    {
        ArgumentNullException.ThrowIfNull(bars);

        var from = Positive(baseline) ?? (bars.Count > 0 ? Positive(bars[0].Close) : null);

        if (from is not { } start || bars.Count == 0 || bars[0].Close == start)
        {
            return new QuoteTrace(bars, PercentChange(price, from));
        }

        var anchored = new List<QuoteBar>(bars.Count + 1) { new(bars[0].Time, start) };
        anchored.AddRange(bars);
        return new QuoteTrace(anchored, PercentChange(price, start));
    }

    /// <summary>
    /// [S-20920] A listed symbol's reply as the app keeps it: its price (the last bar's without one), the change and
    /// the line on one baseline ([S-2775]), all in the whole currency. A venue that quotes in hundredths (London's pence
    /// "GBp") is counted over here, where the quote enters, so nothing after it sees a minor unit. Null without a price.
    /// </summary>
    public static ListedQuote? Listed(
        QuoteRange range,
        string? currency,
        int? priceHint,
        double? price,
        double? chartPreviousClose,
        double? previousClose,
        IReadOnlyList<QuoteBar> bars)
    {
        ArgumentNullException.ThrowIfNull(bars);

        // A quote with no price at all is not a quote. Falling back to the last bar is the
        // documented behaviour and covers an instrument between sessions.
        if ((price ?? (bars.Count > 0 ? bars[^1].Close : null)) is not { } last)
        {
            return null;
        }

        var trace = Trace(bars, last, ListedBaseline(range, chartPreviousClose, previousClose));
        var (code, hundredths) = WholeCurrency(currency);

        if (!hundredths)
        {
            return new ListedQuote(last, trace.ChangePercent, code, priceHint, trace.Bars);
        }

        // The tick keeps its size: two decimals of a penny are four of a pound.
        var hint = priceHint is >= 0 and <= 6 ? priceHint + 2 : priceHint;
        return new ListedQuote(last / 100, trace.ChangePercent, code, hint, [.. trace.Bars.Select(Whole)]);

        static QuoteBar Whole(QuoteBar bar) => new(
            bar.Time,
            bar.Close / 100,
            bar.Ohlc is { } c ? new Themia.Sdk.Kit.Candle(c.Open / 100, c.High / 100, c.Low / 100, c.Close / 100) : null);
    }

    /// <summary>
    /// [S-20920] The whole currency behind the code a venue quotes in, and whether its prices are hundredths of it. The
    /// case matters before it is folded: "GBp" is pence and "GBP" pounds.
    /// </summary>
    private static (string Code, bool Hundredths) WholeCurrency(string? currency)
    {
        var code = (currency ?? "USD").Trim();
        return code switch
        {
            "GBp" or "GBX" => ("GBP", true),
            "ZAc" or "ZAC" => ("ZAR", true),
            "ILA" => ("ILS", true),
            "USX" => ("USD", true),
            _ => (code.ToUpperInvariant(), false),
        };
    }

    /// <summary>
    /// [S-2775] A coin's change over the chart it draws: from the series' first price. CoinGecko's
    /// 24-hour change is the stand-in only on the one-day range and only without a series.
    /// </summary>
    public static QuoteTrace CoinTrace(QuoteRange range, IReadOnlyList<QuoteBar> bars, double? price, double? change24H)
    {
        ArgumentNullException.ThrowIfNull(bars);

        if (bars.Count >= 2)
        {
            return Trace(bars, price, null);
        }

        var change = range == QuoteRange.Day && change24H is { } c && double.IsFinite(c) ? c : (double?)null;
        return new QuoteTrace(bars, change);
    }

    private static double? Positive(double? value)
        => value is { } v && double.IsFinite(v) && v > 0 ? v : null;

    /// <summary>
    /// A trading window, if the two numbers describe one.
    /// <para>
    /// Both bounds finite, and the end strictly after the start. Windows are validated
    /// independently by the caller so a broken after-hours window does not cost the regular one.
    /// </para>
    /// </summary>
    public static SessionWindow? Window(double? startEpochSeconds, double? endEpochSeconds)
    {
        if (startEpochSeconds is not { } start || endEpochSeconds is not { } end)
        {
            return null;
        }

        if (!double.IsFinite(start) || !double.IsFinite(end) || end <= start)
        {
            return null;
        }

        // Epoch seconds outside this range are not a schedule, they are a units mistake — a
        // millisecond timestamp, or a sentinel. Roughly 1970 to 2100.
        if (start is < 0 or > 4_102_444_800 || end is < 0 or > 4_102_444_800)
        {
            return null;
        }

        return new SessionWindow((long)start, (long)end);
    }

    /// <summary>
    /// Which session <paramref name="now"/> falls in.
    /// <para>
    /// Absolute instants only: the windows arrive already resolved for the exchange's own calendar,
    /// holidays and daylight saving, so there is no local time and no assumption that the reader
    /// sits in the exchange's zone. Windows are half-open, <c>[start, end)</c>, so the adjacent
    /// pre/regular/post bounds cannot both claim the same second.
    /// </para>
    /// <para>
    /// Without a usable regular window the answer is <see cref="MarketPhase.Unknown"/>, never
    /// <see cref="MarketPhase.Closed"/>. Saying "market closed" because the payload said nothing is
    /// the bug the original app filed: it showed a permanent closed badge on every symbol, all day,
    /// including mid-session.
    /// </para>
    /// </summary>
    public static MarketPhase Phase(TradingSessions? sessions, DateTimeOffset now)
    {
        if (sessions is null)
        {
            return MarketPhase.Unknown;
        }

        var seconds = now.ToUnixTimeSeconds();

        if (Contains(sessions.Regular, seconds))
        {
            return MarketPhase.Open;
        }

        if (Contains(sessions.Pre, seconds))
        {
            return MarketPhase.Pre;
        }

        if (Contains(sessions.Post, seconds))
        {
            return MarketPhase.Post;
        }

        // Knowing today's regular window is exactly what makes "closed" a statement rather than a
        // guess: outside it, and outside any extended window, nothing is trading.
        return sessions.Regular is not null ? MarketPhase.Closed : MarketPhase.Unknown;
    }

    /// <summary>The badge text for a phase, or empty when there is nothing worth saying.</summary>
    public static string PhaseLabel(MarketPhase phase) => PhaseLabel(Strings.Current, phase);

    /// <summary>
    /// [S-11800] The stock's "Market hours" line: the phase in words, an open market too ("Market open");
    /// a reply with no schedule says nothing.
    /// </summary>
    public static string SessionLine(MarketPhase phase) => SessionLine(Strings.Current, phase);

    /// <inheritdoc cref="SessionLine(MarketPhase)"/>
    public static string SessionLine(Locale locale, MarketPhase phase)
        => phase == MarketPhase.Open ? Strings.Get(locale, Str.Stocks_MarketOpen) : PhaseLabel(locale, phase);

    public static string PhaseLabel(Locale locale, MarketPhase phase) => phase switch
    {
        MarketPhase.Pre => Strings.Get(locale, Str.Stocks_PreMarket),
        MarketPhase.Post => Strings.Get(locale, Str.Stocks_AfterHours),
        MarketPhase.Closed => Strings.Get(locale, Str.Stocks_MarketClosed),
        _ => string.Empty,
    };

    private static bool Contains(SessionWindow? window, long seconds)
        => window is { } w && seconds >= w.Start && seconds < w.End;

    /// <summary>
    /// Pair up the parallel timestamp and close arrays a chart endpoint returns, dropping any
    /// sample where either half is missing.
    /// <para>
    /// Both halves or neither. These services pad illiquid minutes with nulls, and dropping a close
    /// while keeping its timestamp shears the two arrays out of alignment for every later point —
    /// which draws a plausible-looking line that is wrong. A series out of time order is put back
    /// in order rather than drawn backwards.
    /// </para>
    /// </summary>
    /// <para>
    /// [S-6750] With the opens, highs and lows beside them (Yahoo's chart sends them), each bar keeps its period's
    /// candle where all three are there and finite, its high and low widened to take its open and close.
    /// </para>
    public static IReadOnlyList<QuoteBar> Bars(
        IReadOnlyList<long?>? timestamps,
        IReadOnlyList<double?>? closes,
        IReadOnlyList<double?>? opens = null,
        IReadOnlyList<double?>? highs = null,
        IReadOnlyList<double?>? lows = null)
    {
        if (timestamps is null || closes is null)
        {
            return [];
        }

        var count = Math.Min(timestamps.Count, closes.Count);
        var kept = new List<QuoteBar>(count);

        for (var i = 0; i < count; i++)
        {
            if (timestamps[i] is { } time && time is > 0 and < 4_102_444_800
                && closes[i] is { } close && double.IsFinite(close))
            {
                kept.Add(new QuoteBar(time, close, Candle(close, At(opens, i), At(highs, i), At(lows, i))));
            }
        }

        if (!IsOrdered(kept))
        {
            kept.Sort(static (x, y) => x.Time.CompareTo(y.Time));
        }

        return kept;
    }

    /// <summary>[S-6750] A bar's candle from its parts, or null without all of them finite.</summary>
    public static Themia.Sdk.Kit.Candle? Candle(double close, double? open, double? high, double? low)
        => open is { } o && high is { } h && low is { } l && double.IsFinite(o) && double.IsFinite(h) && double.IsFinite(l) && double.IsFinite(close)
            ? new Themia.Sdk.Kit.Candle(o, Math.Max(h, Math.Max(o, close)), Math.Min(l, Math.Min(o, close)), close)
            : null;

    private static double? At(IReadOnlyList<double?>? values, int i) => values is not null && i < values.Count ? values[i] : null;

    /// <summary>The closes of a series, for scaling.</summary>
    public static IReadOnlyList<double> Closes(IReadOnlyList<QuoteBar> bars)
        => [.. (bars ?? []).Select(static bar => bar.Close)];

    private static bool IsOrdered(List<QuoteBar> bars)
    {
        for (var i = 1; i < bars.Count; i++)
        {
            if (bars[i].Time < bars[i - 1].Time)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// [S-1308] The last bar inside <paramref name="window"/>, against the regular close — the
    /// original's <c>extendedQuoteIn</c>. Null without a window, without a positive close, or with
    /// no bar in the window.
    /// </summary>
    public static ExtendedPrint? ExtendedQuoteIn(IReadOnlyList<QuoteBar> bars, SessionWindow? window, double? regularClose)
    {
        if (window is not { } w || regularClose is not { } close || !double.IsFinite(close) || close <= 0)
        {
            return null;
        }

        for (var i = bars.Count - 1; i >= 0; i--)
        {
            var bar = bars[i];

            if (bar.Time >= w.Start && bar.Time < w.End)
            {
                return new ExtendedPrint(bar.Close, (bar.Close - close) / close * 100, bar.Time);
            }
        }

        return null;
    }

    /// <summary>[S-1308] Today's pre-market and after-hours prints, each when one exists.</summary>
    public static ExtendedPrints ExtendedQuotesOf(IReadOnlyList<QuoteBar> bars, TradingSessions? sessions, double? regularClose)
        => sessions is null
            ? default
            : new ExtendedPrints(ExtendedQuoteIn(bars, sessions.Pre, regularClose), ExtendedQuoteIn(bars, sessions.Post, regularClose));

    /// <summary>
    /// [S-1308] The print to show under the price for the phase the market is in: the pre-market
    /// one before the bell, the after-hours one after it (and while closed, the latest of the two).
    /// </summary>
    public static ExtendedPrint? CurrentExtended(ExtendedPrints prints, MarketPhase phase) => phase switch
    {
        MarketPhase.Pre => prints.Pre,
        MarketPhase.Post => prints.Post,
        MarketPhase.Closed => prints.Post ?? prints.Pre,
        _ => null,
    };

    /// <summary>
    /// [S-1308] Split a series into runs inside and outside the regular session (half-open bounds),
    /// so an extended-hours stretch can be drawn dashed. One regular run without a usable window.
    /// </summary>
    public static IReadOnlyList<(int From, int To, bool Extended)> Segments(IReadOnlyList<QuoteBar> bars, TradingSessions? sessions)
    {
        if (bars.Count == 0)
        {
            return [];
        }

        if (sessions?.Regular is not { } regular)
        {
            return [(0, bars.Count, false)];
        }

        var segments = new List<(int, int, bool)>();
        var from = 0;
        var current = !Contains(regular, bars[0].Time);

        for (var i = 1; i < bars.Count; i++)
        {
            var extended = !Contains(regular, bars[i].Time);

            if (extended != current)
            {
                segments.Add((from, i, current));
                from = i;
                current = extended;
            }
        }

        segments.Add((from, bars.Count, current));
        return segments;
    }

    /// <summary>[S-1310] Where the series is lowest and highest (first occurrence of each), or null for none.</summary>
    public static (int Low, int High)? Extremes(IReadOnlyList<QuoteBar> bars)
    {
        if (bars is null || bars.Count == 0)
        {
            return null;
        }

        var low = 0;
        var high = 0;

        for (var i = 1; i < bars.Count; i++)
        {
            if (bars[i].Close < bars[low].Close)
            {
                low = i;
            }

            if (bars[i].Close > bars[high].Close)
            {
                high = i;
            }
        }

        return (low, high);
    }

    /// <summary>
    /// Where each close sits in 0..1 against the extremes of the series, for a sparkline.
    /// <para>
    /// Scaled to the series, not to zero: a share that spent the day between 181.20 and 182.40
    /// drawn against a zero baseline is a flat line, and the shape of the day is the only thing a
    /// sparkline has to say. A series with no spread draws down the middle rather than dividing by
    /// zero.
    /// </para>
    /// </summary>
    public static IReadOnlyList<double> Normalise(IReadOnlyList<double> closes)
    {
        if (closes.Count == 0)
        {
            return [];
        }

        var low = double.MaxValue;
        var high = double.MinValue;

        foreach (var close in closes)
        {
            low = Math.Min(low, close);
            high = Math.Max(high, close);
        }

        var span = high - low;
        var scaled = new double[closes.Count];

        for (var i = 0; i < closes.Count; i++)
        {
            scaled[i] = span > 0 ? (closes[i] - low) / span : 0.5;
        }

        return scaled;
    }
}
