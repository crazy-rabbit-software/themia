using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Widget.Stock;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21101] What the card says of a quote, a rates table or neither, as a system meter's facts ([S-22630]): the price, or what the shares are
/// worth, in its currency, and the change in the title bar, the history the graph. All else is on the hover. Rules, no size and no colour of its own.
/// </summary>
public static class StockFactRules
{
    /// <summary>[S-21109] Under this a rate has not moved in the 90 days.</summary>
    public const double RateMoves = 0.1;

    private const double Thousand = 1_000, Million = 1_000_000;

    // ---- a stock or a coin -----------------------------------------------------------------------------

    /// <summary>
    /// [S-21101] A quote's facts: <paramref name="name"/> its symbol (a coin's name), <paramref name="config"/> the shares owned, the span and
    /// the graph's type, <paramref name="now"/> in the user's own zone, <paramref name="stale"/> its age while a refresh fails (else empty),
    /// <paramref name="rates"/> today's rates for a chosen currency ([S-23961]; null: none are in).
    /// </summary>
    public static MeterFacts Stock(Locale locale, StockConfig config, string name, TickerQuote quote, DateTimeOffset now, TimeZoneInfo zone, string stale = "", RateTable? rates = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(quote);
        ArgumentNullException.ThrowIfNull(zone);
        var worth = StockHolding.Worth(config.SharesOwned, quote.Price, quote.Currency.Trim());
        var shown = StockCurrency.Of(config.Currency, quote.Currency, rates);
        var (figure, price) = Said(locale, config.SharesOwned, quote.Price, quote, shown);
        var percent = Percent(locale, quote.ChangePercent, 2);
        var role = RoleOf(quote.ChangePercent, 2);
        var span = Span(locale, config.Range, config.Market == QuoteMarket.Crypto, LastTrade(quote), now, zone).Long;
        return new MeterFacts(name, Figure(figure, Short(locale, shown.In(worth?.Value ?? quote.Price)), shown.Unit))
        {
            Detail = price.Length == 0 ? null : new MeterWord(price),
            Change = percent.Length == 0 ? null : new MeterChange(percent, Percent(locale, -88.88, 2), role),
            Contexts = percent.Length == 0 ? [] : [$"{percent} {span}".TrimEnd(), percent],
            Lasts = true,
            Trend = Trend(locale, config, quote, role, zone, shown),
            Stale = stale.Length > 0 ? stale : null,
            Tooltip = Tooltip(locale, config, name, quote, worth, shown, span, now, zone),
        };
    }

    /// <summary>
    /// [S-23961] [S-23962] What the title bar's figure is at <paramref name="price"/>, today's or a moment's, in the currency shown: the price, or what
    /// the shares are worth and one share's price beside it (else empty). No currency in either: the figure's unit says it for both.
    /// </summary>
    public static (string Figure, string Price) Said(Locale locale, double? owned, double? price, TickerQuote quote, StockCurrency shown)
    {
        ArgumentNullException.ThrowIfNull(quote);
        var one = MarketQuote.Price(locale, shown.In(price), shown.Hint(quote.PriceHint));
        return StockHolding.Worth(owned, price, string.Empty) is { } sum
            ? (StockHolding.Sum(locale, sum with { Value = shown.In(sum.Value)!.Value }), one)
            : (one, string.Empty);
    }

    /// <summary>A figure and its rounded wording, each held at the widest of its count of digits, and its currency after both.</summary>
    private static MeterWord Figure(string whole, string least, string unit) => new(whole, unit, Least: least) { LeastHeld = FigureTemplate.Of(least) };

    /// <summary>[S-21103] What the holding, or one share without one, moved over the span: signed, and nothing while the change is unknown.</summary>
    public static string Moved(Locale locale, double? owned, TickerQuote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);
        if (owned is > 0)
        {
            return StockHolding.Change(owned, quote.Price, quote.ChangePercent, quote.Currency) is { } held ? Signed(locale, held.Value, StockHolding.MoneyDecimals) : string.Empty;
        }

        if (quote.Price is not { } price || quote.ChangePercent is not { } percent || !double.IsFinite(price) || !double.IsFinite(percent) || percent <= -100)
        {
            return string.Empty;
        }

        return Signed(locale, price - (price / (1 + (percent / 100))), MarketQuote.PriceDecimals(price, quote.PriceHint));
    }

    /// <summary>
    /// [S-21103] The span in words, long and short. A day is named by the last trade's own day in the user's zone: "yesterday"
    /// on a Wednesday morning, in every card alike; "Friday" on a Sunday, short "Fri": one word for a day, whole or shortened. A coin trades all day: its day is 24 hours.
    /// </summary>
    public static (string Long, string Brief) Span(Locale locale, QuoteRange range, bool coin, DateTimeOffset? last, DateTimeOffset now, TimeZoneInfo zone)
    {
        if (range != QuoteRange.Day)
        {
            var period = Period(locale, range);
            return (StockStr.Stocks_Span_In.Format(locale, ("period", period)), period);
        }

        if (coin)
        {
            var hours = StockStr.Stocks_Span_Hours.Text(locale);
            return (StockStr.Stocks_Span_In.Format(locale, ("period", hours)), hours);
        }

        if (last is not { } traded)
        {
            return (string.Empty, string.Empty);
        }

        var (day, today) = (Day(traded, zone), Day(now, zone));
        var ago = today.DayNumber - day.DayNumber;
        if (ago <= 0)
        {
            var word = StockStr.Stocks_Span_Today.Text(locale);
            return (word, word);
        }

        if (ago > 6)
        {
            var date = LocaleFormat.Date(locale, day, DateStyle.MonthDayShort);
            return (date, date);
        }

        if (ago == 1)
        {
            var word = StockStr.Stocks_Span_Yesterday.Text(locale);
            return (word, word);
        }

        return (LocaleFormat.WeekdayName(locale, day.DayOfWeek), LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short));
    }

    /// <summary>[S-21104] The bars as the graph's history, in the change's colour (WR-168), with [S-24230] the prices beside it in the currency shown and the times under it.</summary>
    private static MeterTrend? Trend(Locale locale, StockConfig config, TickerQuote quote, ColourRole role, TimeZoneInfo zone, StockCurrency shown)
    {
        if (quote.Bars.Count < 2)
        {
            return null;
        }

        var spans = StockHistory.Of(config, quote, zone);
        var traded = StockHistory.Traded(quote);
        var ahead = config.Range == QuoteRange.Day ? Ahead(traded, quote, config.WantsPrePost) : 0;
        var axis = new TrendAxis([.. spans.Select(s => s.From)], locale, shown.Rate, MarketQuote.Price(locale, shown.In(quote.Price), shown.Hint(quote.PriceHint)));
        return Drawn(config, spans, role, axis) with { Ahead = StockHistory.Look(config) == TrendLook.Candles ? (int)Math.Round((double)ahead * spans.Count / traded.Count) : ahead };
    }

    /// <summary>[S-23966] The graph of what can be pointed at on it.</summary>
    private static MeterTrend Drawn(StockConfig config, IReadOnlyList<HistorySpan> spans, ColourRole role, TrendAxis axis)
    {
        var look = StockHistory.Look(config);
        return new MeterTrend([.. spans.Select(s => s.Candle.Close)], role, look) { Periods = look == TrendLook.Candles ? [.. spans.Select(s => s.Candle)] : [], Axis = axis };
    }

    /// <summary>[S-21112] How many bars of the trading day under way are still to come; 0 after it, and where its hours are unknown.</summary>
    private static int Ahead(IReadOnlyList<QuoteBar> traded, TickerQuote quote, bool extended)
    {
        if (quote.Sessions.Regular is not { } regular || traded.Count < 2)
        {
            return 0;
        }

        var end = extended && quote.Sessions.Post is { } post ? post.End : regular.End;
        var start = extended && quote.Sessions.Pre is { } pre ? pre.Start : regular.Start;
        var last = traded[^1].Time;
        var step = traded.Skip(1).Zip(traded, (later, earlier) => later.Time - earlier.Time).Where(gap => gap > 0).DefaultIfEmpty(0).Min();
        return step <= 0 || last < start || last >= end ? 0 : (int)Math.Clamp(((end - last) / step) - 1, 0, 1000);
    }

    /// <summary>The last bar of the regular hours where they are known, else the last.</summary>
    private static DateTimeOffset? LastTrade(TickerQuote quote)
    {
        if (quote.Bars.Count == 0)
        {
            return null;
        }

        var last = quote.Bars[^1];
        if (quote.Sessions?.Regular is { } regular)
        {
            for (var i = quote.Bars.Count - 1; i >= 0; i--)
            {
                if (quote.Bars[i].Time >= regular.Start && quote.Bars[i].Time < regular.End)
                {
                    last = quote.Bars[i];
                    break;
                }
            }
        }

        return DateTimeOffset.FromUnixTimeSeconds(last.Time);
    }

    private static ExtendedPrint? Print(TickerQuote quote, MarketPhase phase)
        => MarketQuote.CurrentExtended(MarketQuote.ExtendedQuotesOf(quote.Bars, quote.Sessions, quote.Price), phase);

    /// <summary>[S-20093] "After hours 419.10": the print and which side of the day it is from.</summary>
    private static string Outside(Locale locale, TickerQuote quote, ExtendedPrint print, MarketPhase phase)
    {
        var before = phase == MarketPhase.Pre || (phase != MarketPhase.Post && quote.Sessions.Pre is { } pre && print.At >= pre.Start && print.At < pre.End);
        return $"{Strings.Get(locale, before ? Str.Stocks_PreMarket : Str.Stocks_AfterHours)} {MarketQuote.Price(locale, print.Price, quote.PriceHint)}";
    }

    /// <summary>[S-1309] [S-2777] [S-21105] The hover: everything the card leaves out, the session named with the exchange's zone; [S-23962] all of it in the stock's own currency, then the rate of the one shown.</summary>
    private static string Tooltip(Locale locale, StockConfig config, string name, TickerQuote quote, Money? worth, StockCurrency shown, string span, DateTimeOffset now, TimeZoneInfo zone)
    {
        var price = $"{MarketQuote.Price(locale, quote.Price, quote.PriceHint)} {quote.Currency.Trim()}".TrimEnd();
        var phase = MarketQuote.Phase(quote.Sessions, now);
        var print = config.WantsPrePost ? Print(quote, phase) : null;
        var outside = print is { } p
            ? Join($"{Outside(locale, quote, p, phase)} {quote.Currency.Trim()}".TrimEnd(), Time(locale, p.At, zone), Percent(locale, p.ChangePercent, 2))
            : string.Empty;
        var full = quote.Name.Trim();
        var said = Join(
            name,
            string.Equals(full, name, StringComparison.OrdinalIgnoreCase) ? string.Empty : full,
            worth is { } sum ? StockHolding.Sum(locale, sum) : string.Empty,
            worth is null ? string.Empty : StockHolding.Held(locale, config.SharesOwned!.Value),
            price,
            Moved(locale, config.SharesOwned, quote),
            $"{Percent(locale, quote.ChangePercent, 2)} {(quote.ChangePercent is null ? string.Empty : span)}".Trim(),
            outside,
            shown.Day is not null ? StockStr.Stocks_Rate_Inverse.Format(locale, ("code", quote.Currency.Trim()), ("rate", ExchangeRules.Format(locale, shown.Rate)), ("quote", shown.Code)) : string.Empty,
            shown.Day is { } fixedOn ? StockStr.Online_Rates_FixTooltip.Format(locale, ("date", LocaleFormat.Date(locale, fixedOn, DateStyle.Long))) : string.Empty);
        var label = MarketQuote.PhaseLabel(locale, phase);
        return label.Length == 0 ? said : $"{said} · {StockStr.WidgetsC_Stocks_PhaseTooltip.Format(locale, ("phase", label), ("zone", ExchangeTime.ZoneNote(locale, quote.ZoneName)))}";
    }

    // ---- an exchange rate -------------------------------------------------------------------------------

    /// <summary>
    /// [S-21109] A pair's facts: what one of the base buys, and the change over the table's days (never the day's alone, which a reference rate
    /// barely moves); one that has hardly moved in them has no change.
    /// </summary>
    public static MeterFacts Rate(Locale locale, StockConfig config, PairRate rate, string stale = "")
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(rate);
        var (basis, quote) = (rate.Base, rate.Quote);
        var figure = ExchangeRules.Format(locale, rate.Rate);
        var whole = rate.History.Count > 1 ? MarketQuote.PercentChange(rate.History[^1], rate.History[0]) : null;
        var still = whole is { } moved && Math.Abs(Math.Round(moved, 2, MidpointRounding.AwayFromZero)) < RateMoves;
        var role = still ? ColourRole.TextSecondary : RoleOf(whole, 2);
        var percent = still ? string.Empty : Percent(locale, whole, 2);
        var change = whole is null ? string.Empty
            : still ? StockStr.Stocks_Rate_Same.Format(locale, ("ago", LocaleFormat.Relative(locale, RelativeUnit.Day, -DayCount(rate))))
            : $"{percent} {StockStr.Stocks_Span_In.Format(locale, ("period", Days(locale, rate)))}";
        return new MeterFacts(Pair(locale, basis, quote), Figure(figure, LocaleFormat.Number(locale, rate.Rate, rate.Rate < 10 ? 3 : rate.Rate < 100 ? 2 : 1), " " + quote))
        {
            ShortTitles = [$"{basis}/{quote}"],
            Change = percent.Length == 0 ? null : new MeterChange(percent, Percent(locale, -8.88, 2), role),
            Contexts = change.Length == 0 ? [] : [change],
            Lasts = true,
            Trend = StockHistory.Of(config, rate, TimeSpan.Zero) is { Count: > 1 } spans ? Drawn(config, spans, role, new([.. spans.Select(s => s.From)], locale, Last: figure)) : null,
            Stale = stale.Length > 0 ? stale : null,
            Tooltip = Join(
                StockStr.Stocks_Rate_Inverse.Format(locale, ("code", basis), ("rate", figure), ("quote", quote)),
                change,
                StockStr.Online_Rates_FixTooltip.Format(locale, ("date", LocaleFormat.Date(locale, rate.Date, DateStyle.Long)))),
        };
    }

    /// <summary>[S-21109] The pair as the title bar's name: "CHF to EUR".</summary>
    public static string Pair(Locale locale, string basis, string quote) => StockStr.Stocks_Rate_Pair.Format(locale, ("code", basis), ("quote", quote));

    /// <summary>The table's span: the service's 90 days, less where it holds less.</summary>
    private static string Days(Locale locale, PairRate rate) => Strings.Plural(locale, Str.WidgetsC_Stocks_Period_Days, DayCount(rate));

    private static int DayCount(PairRate rate)
    {
        var held = rate.Days is { Count: > 1 } days ? days[^1].DayNumber - days[0].DayNumber : 0;
        return held >= ExchangeRules.HistoryDays - 7 ? ExchangeRules.HistoryDays : Math.Max(1, held);
    }

    // ---- no answer, and a moment -------------------------------------------------------------------------

    /// <summary>[S-21106] No price and no rate: the name, "--" and why (<paramref name="why"/>); no graph.</summary>
    /// <param name="titles">The name, then its shorter wordings.</param>
    public static MeterFacts Nothing(IReadOnlyList<string> titles, string why)
    {
        ArgumentNullException.ThrowIfNull(titles);
        return new MeterFacts(titles[0], new MeterWord("--"))
        {
            ShortTitles = [.. titles.Skip(1)],
            Role = ColourRole.TextTertiary,
            Bare = true,
            Contexts = why.Length > 0 ? [why] : [],
            Tooltip = Join(titles[0], why),
        };
    }

    /// <summary>
    /// [S-11912] [S-21110] <paramref name="facts"/> at a moment pointed at: what the figure was then (<paramref name="value"/>), the moment
    /// (<paramref name="caption"/>) in the change's place, and the price then where the figure is a worth (else empty).
    /// </summary>
    public static MeterFacts At(MeterFacts facts, string value, string price, string caption)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return facts with
        {
            Figure = facts.Figure with { Value = value, Least = value, LeastHeld = null },
            Detail = price.Length > 0 ? new MeterWord(price) : null,
            Change = new MeterChange(caption, caption, ColourRole.TextSecondary),
            Contexts = [caption],
        };
    }

    // ---- the numbers -------------------------------------------------------------------------------------

    /// <summary>[S-21103] A percentage as the app writes it, signed, a true minus: "+1.51%"; nothing for none. Rounded, so it never says more than it is.</summary>
    public static string Percent(Locale locale, double? percent, int decimals)
    {
        if (percent is not { } value || !double.IsFinite(value))
        {
            return string.Empty;
        }

        var rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        return Sign(rounded) + LocaleFormat.Percent(locale, Math.Abs(rounded), decimals);
    }

    private static string Signed(Locale locale, double value, int decimals)
    {
        var rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        return Sign(rounded) + LocaleFormat.Number(locale, Math.Abs(rounded), decimals);
    }

    private static string Sign(double value) => value > 0 ? "+" : value < 0 ? "\u2212" : string.Empty;

    /// <summary>[S-21103] The change's colour, by the change as it is written: one that reads 0.00 is none.</summary>
    public static ColourRole RoleOf(double? percent, int decimals)
        => percent is { } value && double.IsFinite(value) && Math.Round(value, decimals, MidpointRounding.AwayFromZero) is var shown && shown != 0
            ? shown > 0 ? ColourRole.Gain : ColourRole.Critical
            : ColourRole.TextSecondary;

    /// <summary>A sum in a narrow card, four figures or so: "4,186", "418.6", "152k", "1.52M".</summary>
    public static string Short(Locale locale, double? sum)
    {
        if (sum is not { } value || !double.IsFinite(value))
        {
            return "--";
        }

        return value switch
        {
            >= 999.5 * Million => LocaleFormat.Number(locale, value / Million, 0) + "M",
            >= 999.5 * Thousand => LocaleFormat.Number(locale, value / Million, value >= 99.5 * Million ? 0 : value >= 9.995 * Million ? 1 : 2) + "M",
            >= 99_999.5 => LocaleFormat.Number(locale, value / Thousand, 0) + "k",
            >= 999.5 => LocaleFormat.Number(locale, value, 0),
            >= 99.995 => LocaleFormat.Number(locale, value, 1),
            _ => LocaleFormat.Number(locale, value, MarketQuote.PriceDecimals(value, null)),
        };
    }

    private static string Period(Locale locale, QuoteRange range) => range switch
    {
        QuoteRange.Month => Strings.Plural(locale, Str.WidgetsC_Stocks_Period_Months, 1),
        QuoteRange.ThreeMonths => Strings.Plural(locale, Str.WidgetsC_Stocks_Period_Months, 3),
        QuoteRange.SixMonths => Strings.Plural(locale, Str.WidgetsC_Stocks_Period_Months, 6),
        QuoteRange.Year => Strings.Plural(locale, Str.WidgetsC_Stocks_Period_Years, 1),
        QuoteRange.TwoYears => Strings.Plural(locale, Str.WidgetsC_Stocks_Period_Years, 2),
        QuoteRange.FiveYears => Strings.Plural(locale, Str.WidgetsC_Stocks_Period_Years, 5),
        QuoteRange.TenYears => Strings.Plural(locale, Str.WidgetsC_Stocks_Period_Years, 10),
        _ => Strings.Plural(locale, Str.WidgetsC_Stocks_Period_Days, 5),
    };

    private static string Time(Locale locale, long seconds, TimeZoneInfo zone) => LocaleFormat.Time(locale, Local(DateTimeOffset.FromUnixTimeSeconds(seconds), zone));

    private static DateTime Local(DateTimeOffset at, TimeZoneInfo zone) => TimeZoneInfo.ConvertTime(at, zone).DateTime;

    private static DateOnly Day(DateTimeOffset at, TimeZoneInfo zone) => DateOnly.FromDateTime(Local(at, zone));

    private static string Join(params string[] parts) => string.Join(" · ", parts.Where(p => p.Length > 0));
}
