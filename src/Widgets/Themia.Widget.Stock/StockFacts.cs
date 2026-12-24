using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Widget.Stock;

namespace Themia.Core.Widgets;

/// <summary>[S-21101] A small fact with its name: "Trading hours" and "15:30 to 22:00".</summary>
/// <param name="Name">What it is.</param>
/// <param name="Value">What it says.</param>
/// <param name="Role">Its value's colour.</param>
public sealed record StockFact(string Name, string Value, ColourRole Role = ColourRole.TextPrimary)
{
    /// <summary>The name in a narrow card, where the whole one has no room beside the value; empty: it has no shorter one.</summary>
    public string Brief { get; init; } = string.Empty;

    /// <summary>The value's shorter wording; empty: it has none.</summary>
    public string BriefValue { get; init; } = string.Empty;

    /// <summary>[S-21125] The widest the shortest value can become: whether the fact stands goes by it, not by today's words; empty: the value itself.</summary>
    public string Held { get; init; } = string.Empty;
}

/// <summary>[S-21103] The change over the span shown: the money, the percentage and the span in words, or one sentence in their place.</summary>
/// <param name="Money">The money moved, signed; empty where only the percentage is known.</param>
/// <param name="Percent">The percentage, signed: "+1.51 %".</param>
/// <param name="Span">What it is over: "yesterday", "in 3 months".</param>
/// <param name="Brief">The same, short: "Tue", "3 months".</param>
/// <param name="Role">Gain, Critical, or secondary while it is nothing.</param>
/// <param name="Instead">A sentence in place of all of it: an unmoved rate, a moment pointed at, why there is no price.</param>
/// <param name="InsteadBrief">The same, short.</param>
public sealed record StockChange(string Money, string Percent, string Span, string Brief, ColourRole Role, string Instead = "", string InsteadBrief = "")
{
    /// <summary>[S-21125] The widest each of its words can become: what a card has room for goes by them, never by today's digits or weekday; null: the words themselves.</summary>
    public StockChange? Held { get; init; }

    /// <summary>Nothing to say.</summary>
    public static StockChange None { get; } = Says(string.Empty);

    /// <summary>The one sentence.</summary>
    public static StockChange Says(string sentence, string brief = "")
        => new(string.Empty, string.Empty, string.Empty, string.Empty, ColourRole.TextSecondary, sentence, brief);
}

/// <summary>[S-21104] The highest or the lowest of the span: its value, where it is in the history, and its words without and with its time.</summary>
public sealed record StockMark(double Value, int Index, string Text, string Timed);

/// <summary>[S-21104] The history as the graph draws it, oldest first.</summary>
/// <param name="Values">The prices or the rates, the one the change counts from first.</param>
/// <param name="Periods">Each period's open, high, low and close; null: there are none, and candles are drawn as the line.</param>
/// <param name="High">The highest; null where nothing moved.</param>
/// <param name="Low">The lowest.</param>
/// <param name="Base">What the change counts from; null where the source does not say.</param>
/// <param name="BaseFact">The same as a fact: "Previous close" "412.40".</param>
/// <param name="Few">Up to three times along the foot, each at its place in the history.</param>
/// <param name="Many">Up to five.</param>
public sealed record StockHistory(
    IReadOnlyList<double> Values,
    IReadOnlyList<Candle>? Periods,
    StockMark? High,
    StockMark? Low,
    double? Base,
    StockFact? BaseFact,
    IReadOnlyList<ChartTick> Few,
    IReadOnlyList<ChartTick> Many)
{
    /// <summary>No history: no graph.</summary>
    public static StockHistory None { get; } = new([], null, null, null, null, null, [], []);

    /// <summary>Two values make a line.</summary>
    public bool Draws => Values.Count > 1;
}

/// <summary>
/// [S-21101] What the card can say, every number written, before any size is known. <see cref="StockForms"/> picks from it
/// what a card of a size has room for. The same record is a stock's, a coin's and a rate's.
/// </summary>
public sealed record StockFacts
{
    /// <summary>What it is of, in the body of a card too small for a title bar: "MSFT", "1 CHF".</summary>
    public required string Title { get; init; }

    /// <summary>The same over a headline of its own: "MSFT", "1 CHF in EUR".</summary>
    public required string Heading { get; init; }

    /// <summary>The title bar's name: "MSFT", "CHF to EUR".</summary>
    public required string Bar { get; init; }

    /// <summary>What stands after the bar's name where it fits whole: the company. Also a row's second line without shares.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>[S-21127] The name is fixed words that name one of two currencies: it is never cut, and the other stands wherever the headline does.</summary>
    public bool Pair { get; init; }

    /// <summary>[S-21127] A pair at its shortest: "CHF/EUR"; empty for a stock.</summary>
    public string Codes { get; init; } = string.Empty;

    /// <summary>The bar's right end: "Opens 15:30", "Rate of 22 Dec"; empty where the source says nothing.</summary>
    public string State { get; init; } = string.Empty;

    /// <summary>[S-21108] The least a narrow bar says of it, the rate's day ("Dec 23"); empty where it says all or nothing (an hour alone names nothing).</summary>
    public string StateBrief { get; init; } = string.Empty;

    /// <summary>[S-21107] How old the answer is while a refresh fails: "38 min ago"; empty while it is fresh.</summary>
    public string Stale { get; init; } = string.Empty;

    /// <summary>The headline: what the shares are worth, the price without shares, the rate.</summary>
    public required string Figure { get; init; }

    /// <summary>[S-21125] The widest <see cref="Figure"/>, <see cref="Short"/> and <see cref="Detail"/> can become; empty: themselves.</summary>
    public string FigureHeld { get; init; } = string.Empty;

    /// <inheritdoc cref="FigureHeld"/>
    public string ShortHeld { get; init; } = string.Empty;

    /// <inheritdoc cref="FigureHeld"/>
    public string DetailHeld { get; init; } = string.Empty;

    /// <summary>The headline's currency.</summary>
    public string Unit { get; init; } = string.Empty;

    /// <summary>The headline in a narrow card, rounded: "4,186".</summary>
    public required string Short { get; init; }

    /// <summary>The one figure of a card with room for one: the change ("+1.5 %"), a rate ("1.074").</summary>
    public required string Tight { get; init; }

    /// <summary>The same in the least card: "1.5", its colour the direction.</summary>
    public required string Tiny { get; init; }

    /// <summary>[S-21106] The headline's colour: tertiary while there is no price.</summary>
    public ColourRole FigureRole { get; init; } = ColourRole.TextPrimary;

    /// <summary>[S-21125] The widest <see cref="Tight"/> and <see cref="Tiny"/> can become; empty: themselves.</summary>
    public string TightHeld { get; init; } = string.Empty;

    /// <inheritdoc cref="TightHeld"/>
    public string TinyHeld { get; init; } = string.Empty;

    /// <summary><see cref="Tight"/>'s colour.</summary>
    public ColourRole TightRole { get; init; } = ColourRole.TextPrimary;

    /// <summary>The third line of a narrow block: the change, a rate's currency.</summary>
    public string Third { get; init; } = string.Empty;

    /// <summary><see cref="Third"/>'s colour.</summary>
    public ColourRole ThirdRole { get; init; } = ColourRole.TextSecondary;

    /// <summary>The change over the span.</summary>
    public StockChange Change { get; init; } = StockChange.None;

    /// <summary>One more fact beside the change: "10 × 418.62", "1 EUR = 0.9312 CHF".</summary>
    public string Detail { get; init; } = string.Empty;

    /// <summary>The history.</summary>
    public StockHistory History { get; init; } = StockHistory.None;

    /// <summary>The graph's colour: the change's.</summary>
    public ColourRole Trend => Change.Role;

    /// <summary>[S-21105] The named facts a tall or a wide card adds.</summary>
    public IReadOnlyList<StockFact> Facts { get; init; } = [];

    /// <summary>[S-21109] What one of a rate's currency is in four others.</summary>
    public IReadOnlyList<StockFact> Others { get; init; } = [];

    /// <summary>Everything on the hover.</summary>
    public string Tooltip { get; init; } = string.Empty;
}

/// <summary>[S-21101]..[S-21109] The facts from a quote, a rates table or neither: rules, no size and no colour of its own.</summary>
public static class StockFactRules
{
    /// <summary>[S-21109] Under this a rate has not moved in the 90 days.</summary>
    public const double RateMoves = 0.1;

    private const double Thousand = 1_000, Million = 1_000_000;

    // ---- a stock or a coin -----------------------------------------------------------------------------

    /// <summary>
    /// [S-21101] A quote's facts: <paramref name="name"/> its symbol (a coin's name), <paramref name="config"/> the shares owned,
    /// the span and the graph's type, <paramref name="now"/> in the user's own zone, <paramref name="stale"/> its age while a
    /// refresh fails (else empty).
    /// </summary>
    public static StockFacts Stock(Locale locale, StockConfig config, string name, TickerQuote quote, DateTimeOffset now, TimeZoneInfo zone, string stale = "")
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(quote);
        ArgumentNullException.ThrowIfNull(zone);
        var coin = config.Market == QuoteMarket.Crypto;
        var unit = quote.Currency.Trim();
        var owned = config.SharesOwned;
        var worth = StockHolding.Worth(owned, quote.Price, unit);
        var price = MarketQuote.Price(locale, quote.Price, quote.PriceHint);
        var role = RoleOf(quote.ChangePercent, 2);
        var percent = Percent(locale, quote.ChangePercent, 2);
        var (span, brief) = Span(locale, config.Range, coin, LastTrade(quote), now, zone);
        var money = Moved(locale, owned, quote);
        var figure = worth is { } sum ? StockHolding.Sum(locale, sum with { Currency = string.Empty }) : price;
        var shown = worth?.Value ?? quote.Price;
        var tight = Rounded(locale, quote.ChangePercent);
        var amount = worth is null ? string.Empty : StockHolding.AmountShown(locale, owned!.Value);
        var rounded = Short(locale, shown);
        var state = State(locale, config, quote, now, zone);
        return new StockFacts
        {
            Title = name,
            Heading = name,
            Bar = name,
            Name = string.Equals(quote.Name.Trim(), name, StringComparison.OrdinalIgnoreCase) ? string.Empty : quote.Name.Trim(),
            State = state,
            Stale = stale,
            Figure = figure,
            FigureHeld = Wider(LocaleFormat.Number(locale, HeldSum, 2), figure),
            Unit = unit,
            Short = rounded,
            ShortHeld = Wider(LocaleFormat.Number(locale, Math.Floor(HeldSum), 0), rounded),
            Tight = tight,
            TightRole = role,
            Tiny = Tiny(locale, quote.ChangePercent),
            TightHeld = Rounded(locale, -8.8),
            TinyHeld = Tiny(locale, -8.8),
            Third = tight,
            ThirdRole = role,
            Change = percent.Length == 0 ? StockChange.None : new StockChange(money, percent, span, brief, role) { Held = Widest(locale, config, coin, worth is null ? MarketQuote.PriceDecimals(quote.Price ?? 0, quote.PriceHint) : StockHolding.MoneyDecimals, shown, money, span, brief) },
            Detail = worth is null ? string.Empty : StockStr.Stocks_Detail_Shares.Format(locale, ("amount", amount), ("price", price)),
            DetailHeld = worth is null ? string.Empty : StockStr.Stocks_Detail_Shares.Format(locale, ("amount", amount), ("price", Wider(LocaleFormat.Number(locale, HeldSum, 2), price))),
            History = History(locale, config, quote, coin, worth is not null, zone),
            Facts = Facts(locale, config, quote, coin, now, zone),
            Tooltip = Tooltip(locale, config, name, quote, worth, now, zone),
        };
    }

    /// <summary>[S-21125] The room every sum under 100,000 is given.</summary>
    private const double HeldSum = 88_888.88;

    /// <summary>The wider of a class's widest number and <paramref name="text"/> at its own count of digits.</summary>
    private static string Wider(string held, string text) => FigureTemplate.Of(text) is var own && own.Length > held.Length ? own : held;

    /// <summary>
    /// [S-21125] The change at its widest: a percentage of two figures and two decimals, in money a tenth of what every sum under 100,000 is held
    /// at (of a larger one, a tenth of what is <paramref name="shown"/>), the longest weekday. A rarer, wider change counts as itself.
    /// </summary>
    private static StockChange Widest(Locale locale, StockConfig config, bool coin, int decimals, double? shown, string money, string span, string brief)
    {
        var figures = Math.Max(1, (int)Math.Floor(Math.Log10(Math.Max(1, Math.Abs(shown ?? 0)))));
        var most = Wider(Signed(locale, -8_888.88, 2), Signed(locale, -Math.Round(8.0 / 9 * Math.Pow(10, figures), decimals, MidpointRounding.ToZero), decimals));
        var day = config.Range == QuoteRange.Day && !coin && span.Length > 0;
        var today = StockStr.Stocks_Span_Today.Text(locale);
        return new StockChange(
            money.Length > 0 ? most : string.Empty,
            Percent(locale, -88.88, 2),
            day ? HeldTime.Widest([today, StockStr.Stocks_Span_Yesterday.Text(locale), HeldTime.Weekday(locale)]) : span,
            day ? HeldTime.Widest([today, StockStr.Stocks_Span_Yesterday.Text(locale), HeldTime.Weekday(locale, NameWidth.Short)]) : brief,
            ColourRole.TextSecondary);
    }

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

    /// <summary>
    /// [S-21102] The market's state for the bar's end, in the user's own time: "Opens 15:30" on the day it opens, "Closes 22:00",
    /// "Closed"; with Extended hours on the print outside them. Empty where the source has no hours: never a guess.
    /// </summary>
    public static string State(Locale locale, StockConfig config, TickerQuote quote, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(quote);
        if (config.Market == QuoteMarket.Crypto)
        {
            return string.Empty;
        }

        var phase = MarketQuote.Phase(quote.Sessions, now);
        if (config.WantsPrePost && Print(quote, phase) is { } print)
        {
            return Outside(locale, quote, print, phase);
        }

        if (!config.ShowsSession || quote.Sessions?.Regular is not { } regular)
        {
            return string.Empty;
        }

        if (phase == MarketPhase.Open)
        {
            return StockStr.Stocks_State_Closes.Format(locale, ("time", Time(locale, regular.End, zone)));
        }

        var opens = DateTimeOffset.FromUnixTimeSeconds(regular.Start);
        return opens > now && Day(opens, zone) == Day(now, zone)
            ? StockStr.Stocks_State_Opens.Format(locale, ("time", Time(locale, regular.Start, zone)))
            : StockStr.Stocks_State_Closed.Text(locale);
    }

    /// <summary>[S-21105] The gain since the shares were bought, the regular hours and the last trade, each only where the source has it: a week's bars and shorter are trades, a longer span's are days.</summary>
    private static List<StockFact> Facts(Locale locale, StockConfig config, TickerQuote quote, bool coin, DateTimeOffset now, TimeZoneInfo zone)
    {
        var facts = new List<StockFact>();

        // [S-21111] What the holding gained comes first.
        if (StockHolding.Gain(config.SharesOwned, quote.Price, config.BuyPrice, quote.Currency) is { } gain)
        {
            facts.Add(new(StockStr.Stocks_Fact_TotalGain.Text(locale), $"{Signed(locale, gain.Sum.Value, StockHolding.MoneyDecimals)} · {Percent(locale, gain.Percent, 2)}", RoleOf(gain.Percent, 2)) { Brief = StockStr.Stocks_Fact_TotalGainBrief.Text(locale), BriefValue = Signed(locale, gain.Sum.Value, StockHolding.MoneyDecimals), Held = Wider(Signed(locale, -HeldSum, StockHolding.MoneyDecimals), Signed(locale, -(config.SharesOwned!.Value * quote.Price!.Value), StockHolding.MoneyDecimals)) });
            facts.Add(new(StockStr.Stocks_Fact_BoughtAt.Text(locale), MarketQuote.Price(locale, config.BuyPrice, quote.PriceHint)));
        }

        if (coin)
        {
            return facts;
        }

        if (quote.Sessions?.Regular is { } regular)
        {
            facts.Add(new(StockStr.Stocks_Fact_Hours.Text(locale), StockStr.Stocks_Fact_FromTo.Format(locale, ("from", Time(locale, regular.Start, zone)), ("to", Time(locale, regular.End, zone))))
            {
                Brief = StockStr.Stocks_Fact_HoursBrief.Text(locale),
                BriefValue = $"{Time(locale, regular.Start, zone)}–{Time(locale, regular.End, zone)}",
                Held = $"{HeldTime.Clock(locale)}–{HeldTime.Clock(locale)}",
            });
        }

        if (config.Range <= QuoteRange.FiveDays && LastTrade(quote) is { } last)
        {
            facts.Add(new(StockStr.Stocks_Fact_LastTrade.Text(locale), Moment(locale, last, now, zone))
            {
                Brief = StockStr.Stocks_Fact_LastTradeBrief.Text(locale),
                Held = Strings.Format(locale, Str.WidgetsC_Stocks_WeekdayTime, ("weekday", HeldTime.Widest([StockStr.Stocks_Span_Yesterday.Text(locale), HeldTime.Weekday(locale, NameWidth.Short)])), ("time", HeldTime.Clock(locale))),
            });
        }

        return facts;
    }

    /// <summary>
    /// [S-21104] The bars as the graph's history. The service puts what the change counts from in front of the first bar, at that bar's own time.
    /// <paramref name="held"/>: the headline is a worth, so the highest says it is one share's.
    /// </summary>
    private static StockHistory History(Locale locale, StockConfig config, TickerQuote quote, bool coin, bool held, TimeZoneInfo zone)
    {
        var bars = quote.Bars;
        if (bars.Count < 2)
        {
            return StockHistory.None;
        }

        var anchored = bars[0].Time == bars[1].Time;
        var traded = anchored ? [.. bars.Skip(1)] : bars;
        var candles = ChartLooks.Effective(config) == ChartType.Candles && traded.All(b => b.Ohlc is { IsFinite: true });
        var periods = candles ? traded.Select(b => b.Ohlc!.Value).ToList() : null;
        var offset = anchored ? 1 : 0;
        string Written(double value) => MarketQuote.Price(locale, value, quote.PriceHint);
        string When(int index)
        {
            var at = Local(DateTimeOffset.FromUnixTimeSeconds(traded[index].Time), zone);
            return config.Range == QuoteRange.Day ? LocaleFormat.Time(locale, at) : LocaleFormat.Date(locale, at, ExchangeTime.WithYear(config.Range) ? DateStyle.Medium : DateStyle.MonthDayShort);
        }

        var (high, low) = Ends(
            periods is null ? [.. traded.Select(b => b.Close)] : [.. periods.Select(p => p.High)],
            periods is null ? [.. traded.Select(b => b.Close)] : [.. periods.Select(p => p.Low)],
            offset, Written, When, config.Range == QuoteRange.Day, locale, held);
        var counted = config.Range != QuoteRange.Day || anchored || coin;
        var word = config.Range != QuoteRange.Day ? Ago(locale, config.Range)
            : coin ? LocaleFormat.Relative(locale, RelativeUnit.Hour, -24)
            : StockStr.Stocks_Fact_PreviousClose.Text(locale);
        var times = traded.Select(b => Local(DateTimeOffset.FromUnixTimeSeconds(b.Time), zone)).ToList();
        return new StockHistory(
            [.. bars.Select(b => b.Close)],
            periods,
            high,
            low,
            counted ? bars[0].Close : null,
            counted ? new StockFact(word, Written(bars[0].Close)) : null,
            Ticks(locale, config.Range, times, offset, 3),
            Ticks(locale, config.Range, times, offset, 5));
    }

    /// <summary>
    /// [S-21104] The times along the foot, each where its bar stands: a day's full hours and a year's months in even steps, the
    /// years of a longer span, the days between spread from the first to the last.
    /// </summary>
    public static IReadOnlyList<ChartTick> Ticks(Locale locale, QuoteRange range, IReadOnlyList<DateTime> times, int offset, int most)
    {
        ArgumentNullException.ThrowIfNull(times);
        if (times.Count == 0 || most < 1)
        {
            return [];
        }

        Func<DateTime, int> unit = range switch
        {
            QuoteRange.Day => t => (t.DayOfYear * 24) + t.Hour,
            QuoteRange.Year => t => (t.Year * 12) + t.Month,
            >= QuoteRange.TwoYears => t => t.Year,
            _ => t => DateOnly.FromDateTime(t).DayNumber,
        };
        var spread = range is not QuoteRange.Day and < QuoteRange.Year;
        var starts = new List<int>();
        for (var i = spread ? 0 : 1; i < times.Count; i++)
        {
            if (i == 0 || unit(times[i]) != unit(times[i - 1]))
            {
                starts.Add(i);
            }
        }

        // The first bar on a full hour begins one too.
        if (range == QuoteRange.Day && times[0].Minute == 0)
        {
            starts.Insert(0, 0);
        }

        if (starts.Count == 0)
        {
            return [];
        }

        IEnumerable<int> picked;
        if (starts.Count <= most)
        {
            picked = starts;
        }
        else if (spread && most > 1)
        {
            picked = Enumerable.Range(0, most).Select(k => starts[(int)Math.Round(k * (starts.Count - 1) / (double)(most - 1))]);
        }
        else
        {
            var stride = (starts.Count + most - 1) / most;
            picked = starts.Where((_, k) => k % stride == 0);
        }

        return
        [
            .. picked.Select(i => new ChartTick(i + offset, range switch
            {
                QuoteRange.Day => LocaleFormat.Hour(locale, times[i].Hour),
                QuoteRange.FiveDays => LocaleFormat.WeekdayName(locale, times[i].DayOfWeek, NameWidth.Short),
                QuoteRange.Year => LocaleFormat.MonthName(locale, times[i].Month, NameWidth.Short),
                >= QuoteRange.TwoYears => LocaleFormat.Digits(locale, times[i].Year.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                _ => LocaleFormat.Date(locale, times[i], DateStyle.MonthDayShort),
            })),
        ];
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

    /// <summary>[S-1309] [S-2777] The hover: everything the card may leave out, the session named with the exchange's zone.</summary>
    private static string Tooltip(Locale locale, StockConfig config, string name, TickerQuote quote, Money? worth, DateTimeOffset now, TimeZoneInfo zone)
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
            Percent(locale, quote.ChangePercent, 2),
            outside);
        var label = MarketQuote.PhaseLabel(locale, phase);
        return label.Length == 0 ? said : $"{said} · {StockStr.WidgetsC_Stocks_PhaseTooltip.Format(locale, ("phase", label), ("zone", ExchangeTime.ZoneNote(locale, quote.ZoneName)))}";
    }

    // ---- an exchange rate -------------------------------------------------------------------------------

    /// <summary>[S-21109] The currencies a rate is also told in, first to last; a pair's own are left out.</summary>
    private static readonly string[] Told = ["USD", "EUR", "GBP", "JPY", "CHF", "SEK"];

    /// <summary>
    /// [S-21109] A pair's facts: what one of the base buys, the change over the table's days (never the day's alone, which a
    /// reference rate barely moves), and the same amount in four other currencies.
    /// </summary>
    public static StockFacts Rate(Locale locale, PairRate rate, RateTable table, string stale = "")
    {
        ArgumentNullException.ThrowIfNull(rate);
        ArgumentNullException.ThrowIfNull(table);
        var (basis, quote) = (rate.Base, rate.Quote);
        var one = StockStr.Stocks_Rate_One.Format(locale, ("code", basis));
        var day = LocaleFormat.Date(locale, rate.Date, DateStyle.MonthDayShort);
        var figure = ExchangeRules.Format(locale, rate.Rate);
        var small = LocaleFormat.Number(locale, rate.Rate, rate.Rate < 10 ? 3 : rate.Rate < 100 ? 2 : 1);
        var tiny = LocaleFormat.Number(locale, rate.Rate, rate.Rate < 100 ? 1 : 0);
        var whole = rate.History.Count > 1 ? MarketQuote.PercentChange(rate.History[^1], rate.History[0]) : null;
        var span = Days(locale, rate);
        var ago = LocaleFormat.Relative(locale, RelativeUnit.Day, -DayCount(rate));
        var still = whole is { } moved && Math.Abs(Math.Round(moved, 2, MidpointRounding.AwayFromZero)) < RateMoves;
        var change = whole is null ? StockChange.None
            : still ? StockChange.Says(StockStr.Stocks_Rate_Same.Format(locale, ("ago", ago)), StockStr.Stocks_Rate_SameBrief.Text(locale))
            : new StockChange(string.Empty, Percent(locale, whole, 2), StockStr.Stocks_Span_In.Format(locale, ("period", span)), span, RoleOf(whole, 2)) { Held = new StockChange(string.Empty, Percent(locale, -8.88, 2), string.Empty, string.Empty, ColourRole.TextSecondary) };
        var facts = new List<StockFact>();
        if (rate.ChangePercent is { } since && rate.Days is { Count: > 1 } days)
        {
            facts.Add(new(StockStr.Stocks_Rate_Since.Format(locale, ("date", LocaleFormat.Date(locale, days[^2], DateStyle.MonthDayShort))), Percent(locale, since, 2)));
        }

        var inverse = rate.Rate > 0
            ? StockStr.Stocks_Rate_Inverse.Format(locale, ("code", quote), ("rate", ExchangeRules.Format(locale, 1 / rate.Rate)), ("quote", basis))
            : string.Empty;
        return new StockFacts
        {
            Title = one,
            Heading = StockStr.Stocks_Rate_OneIn.Format(locale, ("code", basis), ("quote", quote)),
            Bar = Pair(locale, basis, quote),
            Pair = true,
            Codes = $"{basis}/{quote}",
            State = StockStr.Stocks_Rate_Of.Format(locale, ("date", day)),
            StateBrief = day,
            Stale = stale,
            Figure = figure,
            FigureHeld = FigureTemplate.Of(figure),
            Unit = quote,
            Short = small,
            ShortHeld = FigureTemplate.Of(small),
            Tight = small,
            TightHeld = FigureTemplate.Of(small),
            Tiny = tiny,
            TinyHeld = FigureTemplate.Of(tiny),
            Third = quote,
            Change = change,
            Detail = inverse,
            DetailHeld = FigureTemplate.Of(inverse),
            History = RateHistory(locale, rate, ago),
            Facts = facts,
            Others = Others(locale, table, basis, quote),
            Tooltip = StockStr.Online_Rates_FixTooltip.Format(locale, ("date", LocaleFormat.Date(locale, rate.Date, DateStyle.Long))),
        };
    }

    /// <summary>[S-21109] The pair as the title bar's name: "CHF to EUR".</summary>
    public static string Pair(Locale locale, string basis, string quote) => StockStr.Stocks_Rate_Pair.Format(locale, ("code", basis), ("quote", quote));

    private static StockHistory RateHistory(Locale locale, PairRate rate, string ago)
    {
        if (rate.History.Count < 2 || rate.Days is not { } days || days.Count != rate.History.Count)
        {
            return StockHistory.None;
        }

        string Written(double value) => ExchangeRules.Format(locale, value);
        var (high, low) = Ends(rate.History, rate.History, 0, Written, i => LocaleFormat.Date(locale, days[i], DateStyle.MonthDayShort), day: false, locale);
        var times = days.Select(d => d.ToDateTime(TimeOnly.MinValue)).ToList();
        return new StockHistory(
            rate.History,
            null,
            high,
            low,
            rate.History[0],
            new StockFact(ago, Written(rate.History[0])),
            Ticks(locale, QuoteRange.ThreeMonths, times, 0, 3),
            Ticks(locale, QuoteRange.ThreeMonths, times, 0, 5));
    }

    private static List<StockFact> Others(Locale locale, RateTable table, string basis, string quote)
        => [.. Told.Where(code => code != basis && code != quote)
            .Select(code => (Code: code, Rate: ExchangeRules.Cross(table, basis, code)))
            .Where(r => r.Rate is not null)
            .Take(4)
            .Select(r => new StockFact(Currency(locale, r.Code), ExchangeRules.Format(locale, r.Rate!.Rate)) { Brief = r.Code })];

    private static string Currency(Locale locale, string code) => (code switch
    {
        "USD" => StockStr.Stocks_Currency_Usd,
        "EUR" => StockStr.Stocks_Currency_Eur,
        "GBP" => StockStr.Stocks_Currency_Gbp,
        "JPY" => StockStr.Stocks_Currency_Jpy,
        "CHF" => StockStr.Stocks_Currency_Chf,
        _ => StockStr.Stocks_Currency_Sek,
    }).Text(locale);

    /// <summary>The table's span: the service's 90 days, less where it holds less.</summary>
    private static string Days(Locale locale, PairRate rate) => Strings.Plural(locale, Str.WidgetsC_Stocks_Period_Days, DayCount(rate));

    private static int DayCount(PairRate rate)
    {
        var held = rate.Days is { Count: > 1 } days ? days[^1].DayNumber - days[0].DayNumber : 0;
        return held >= ExchangeRules.HistoryDays - 7 ? ExchangeRules.HistoryDays : Math.Max(1, held);
    }

    // ---- no answer, and a moment -------------------------------------------------------------------------

    /// <summary>[S-21106] No rate: as <see cref="Nothing"/>, with the pair's names and the room a rate is given.</summary>
    public static StockFacts NoRate(Locale locale, string basis, string quote, string why)
        => Nothing(locale, StockStr.Stocks_Rate_One.Format(locale, ("code", basis)), StockStr.Stocks_Rate_OneIn.Format(locale, ("code", basis), ("quote", quote)), Pair(locale, basis, quote), string.Empty, why) with
        {
            Pair = true,
            Codes = $"{basis}/{quote}",
            FigureHeld = $"8.8888 {quote}",
            ShortHeld = "8.888",
            TightHeld = "8.888",
            Third = quote,
        };

    /// <summary>
    /// [S-21106] No price and no rate: the name, "--" and why (<paramref name="why"/>); no graph. The figure keeps the room a price is given
    /// ([S-21125]), so the card has the form it has with one.
    /// </summary>
    public static StockFacts Nothing(Locale locale, string title, string heading, string bar, string name, string why) => new()
    {
        Title = title,
        Heading = heading,
        Bar = bar,
        Name = name,
        Figure = "--",
        Short = "--",
        Tight = "--",
        Tiny = "--",
        FigureHeld = LocaleFormat.Number(locale, HeldSum, 2),
        ShortHeld = LocaleFormat.Number(locale, Math.Floor(HeldSum), 0),
        TightHeld = Rounded(locale, -8.8),
        FigureRole = ColourRole.TextTertiary,
        TightRole = ColourRole.TextTertiary,
        Change = StockChange.Says(why),
        Tooltip = why.Length > 0 ? Join(bar, why) : bar,
    };

    /// <summary>
    /// [S-11912] [S-21110] <paramref name="facts"/> at a moment pointed at: what the headline was then (<paramref name="value"/>), the
    /// moment (<paramref name="caption"/>) in the change's place, and the price then where the headline is a worth.
    /// </summary>
    public static StockFacts At(StockFacts facts, string value, string price, string caption)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return facts with
        {
            Figure = value,
            Short = value,
            Tight = value,
            TightHeld = string.Empty,
            TightRole = ColourRole.TextPrimary,
            Tiny = string.Empty,
            TinyHeld = string.Empty,
            Third = string.Empty,
            Change = StockChange.Says(caption) with { Role = facts.Change.Role },
            Detail = price,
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

    /// <summary>The change in a small card: one decimal, none from ten up.</summary>
    private static string Rounded(Locale locale, double? percent) => percent is null ? "--" : Percent(locale, percent, TightDecimals(percent.Value));

    private static string Tiny(Locale locale, double? percent)
        => percent is { } value && double.IsFinite(value) ? LocaleFormat.Number(locale, Math.Abs(value), TightDecimals(value)) : "--";

    private static int TightDecimals(double percent) => Math.Abs(percent) >= 9.95 ? 0 : 1;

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

    /// <summary>The highest and the lowest, the first of equals; none where nothing moved.</summary>
    private static (StockMark? High, StockMark? Low) Ends(IReadOnlyList<double> highs, IReadOnlyList<double> lows, int offset, Func<double, string> written, Func<int, string> when, bool day, Locale locale, bool held = false)
    {
        var (high, low) = (0, 0);
        for (var i = 1; i < highs.Count; i++)
        {
            high = highs[i] > highs[high] ? i : high;
            low = lows[i] < lows[low] ? i : low;
        }

        if (highs.Count == 0 || !(highs[high] > lows[low]))
        {
            return (null, null);
        }

        string Timed(string text, int index) => (day ? StockStr.Stocks_Mark_At : StockStr.Stocks_Mark_On).Format(locale, ("mark", text), ("time", when(index)));
        var top = (held ? StockStr.Stocks_Mark_HighShare : StockStr.Stocks_Mark_High).Format(locale, ("value", written(highs[high])));
        var foot = StockStr.Stocks_Mark_Low.Format(locale, ("value", written(lows[low])));
        return (new StockMark(highs[high], high + offset, top, Timed(top, high)), new StockMark(lows[low], low + offset, foot, Timed(foot, low)));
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

    private static string Ago(Locale locale, QuoteRange range)
    {
        var (unit, count) = range switch
        {
            QuoteRange.Month => (RelativeUnit.Month, 1),
            QuoteRange.ThreeMonths => (RelativeUnit.Month, 3),
            QuoteRange.SixMonths => (RelativeUnit.Month, 6),
            QuoteRange.Year => (RelativeUnit.Year, 1),
            QuoteRange.TwoYears => (RelativeUnit.Year, 2),
            QuoteRange.FiveYears => (RelativeUnit.Year, 5),
            QuoteRange.TenYears => (RelativeUnit.Year, 10),
            _ => (RelativeUnit.Day, 5),
        };
        return LocaleFormat.Relative(locale, unit, -count);
    }

    /// <summary>When it last traded: the time today, "Tue 21:55" in the week before, else the day.</summary>
    private static string Moment(Locale locale, DateTimeOffset at, DateTimeOffset now, TimeZoneInfo zone)
    {
        var (local, ago) = (Local(at, zone), Day(now, zone).DayNumber - Day(at, zone).DayNumber);
        return ago <= 0 ? LocaleFormat.Time(locale, local)
            : ago > 6 ? LocaleFormat.Date(locale, local, DateStyle.MonthDayShort)
            : Strings.Format(locale, Str.WidgetsC_Stocks_WeekdayTime, ("weekday", ago == 1 ? StockStr.Stocks_Span_Yesterday.Text(locale) : LocaleFormat.WeekdayName(locale, local.DayOfWeek, NameWidth.Short)), ("time", LocaleFormat.Time(locale, local)));
    }

    private static string Time(Locale locale, long seconds, TimeZoneInfo zone) => LocaleFormat.Time(locale, Local(DateTimeOffset.FromUnixTimeSeconds(seconds), zone));

    private static DateTime Local(DateTimeOffset at, TimeZoneInfo zone) => TimeZoneInfo.ConvertTime(at, zone).DateTime;

    private static DateOnly Day(DateTimeOffset at, TimeZoneInfo zone) => DateOnly.FromDateTime(Local(at, zone));

    private static string Join(params string[] parts) => string.Join(" · ", parts.Where(p => p.Length > 0));
}
