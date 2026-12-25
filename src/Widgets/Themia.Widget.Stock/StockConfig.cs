using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Widget.Stock;

namespace Themia.Core.Model;

/// <summary>
/// [S-17700] What a Stocks widget shows (owner, 2026-12-08: "the stock and exchange rate widget should be unified into one"):
/// a stock's or a coin's price, or a pair of the ECB's reference rates. Each is offered as a widget of its own (its preset).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<StockShows>))]
public enum StockShows
{
    /// <summary>A listed symbol's or a coin's price ([S-1311]).</summary>
    Stock = 0,

    /// <summary>A currency pair's reference rate ([S-5146]).</summary>
    ExchangeRate = 1,
}

/// <summary>
/// [S-17700] One instrument's price or one pair's rate, under the lists' title bar ([S-21100]). The instrument and its period are the SDK's
/// <see cref="StockQuoteConfig"/>; the pair is an <see cref="IExchangePair"/>. Its <see cref="Shows"/> says which it asks for,
/// waits for and offers on its page; the other's settings are kept for when it is shown again.
/// </summary>
public sealed class StockConfig : StockQuoteConfig, IInterests, ISetupRule, IExchangePair, IOffersShared, IChartLooks, IHeaded
{
    /// <summary>[S-20290] What its title bar remembers.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-17700] What it shows: a stock (the default) or an exchange rate.</summary>
    public StockShows Shows { get; set; } = StockShows.Stock;

    /// <summary>[S-17702] How its graph draws the history: candles (a stock's own periods), bars as the system widgets', a filled line, or the line alone.</summary>
    public ChartType Chart { get; set; } = ChartType.Candles;

    /// <summary>Nothing is written in the graph (WR-187).</summary>
    ChartDetail IChartLooks.Detail
    {
        get => ChartDetail.Simple;
        set { }
    }

    IReadOnlyList<ChartType> IChartLooks.ChartTypes => HasPeriods ? Types : ChartLooks.Graphs;

    /// <summary>[S-17702] A stock's; a history without periods has every graph's.</summary>
    private static readonly IReadOnlyList<ChartType> Types = [ChartType.Candles, .. ChartLooks.Graphs];

    ChartType IChartLooks.DefaultChart => HasPeriods ? ChartType.Candles : ChartType.Bars;

    bool IChartLooks.OffersDetail => false;

    /// <inheritdoc />
    public string BaseCurrency { get; set; } = string.Empty;

    /// <inheritdoc />
    public string QuoteCurrency { get; set; } = string.Empty;

    /// <summary>[S-5143] The base in force.</summary>
    [JsonIgnore]
    public string EffectiveBase => ExchangePairs.EffectiveBase(this);

    /// <summary>[S-5143] The quote in force.</summary>
    [JsonIgnore]
    public string EffectiveQuote => ExchangePairs.EffectiveQuote(this);

    /// <summary>
    /// [S-2776] How many of the instrument the user owns: its headline is then what they are worth ([S-20091]). Null
    /// (the default) is none, the headline the price; a stored 0, negative or unusable amount is repaired to none at
    /// load (<see cref="StockHolding.Normalise"/>).
    /// </summary>
    public double? SharesOwned { get; set; }

    /// <summary>[S-23961] The published currency its figures are shown in; empty (the default): the one it is quoted in.</summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>[S-23964] Whether it needs the rates table: a rate, and a stock shown in a chosen currency.</summary>
    [JsonIgnore]
    public bool WantsRates => Shows == StockShows.ExchangeRate || (Currency.Length > 0 && !string.IsNullOrWhiteSpace(Symbol));

    /// <summary>[S-20660] The quotes' shared cadence; a rate's table is asked at a fixed interval ([S-5147]).</summary>
    CadenceUse? IInterests.Cadence => Shows == StockShows.ExchangeRate ? null : new(HostCadences.Markets);

    /// <summary>[S-17700] [S-2608] What the sync keeps fresh for it: the quote of a stock, the one rates table for a rate and for a chosen currency ([S-23964]).</summary>
    void IInterests.AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        if (WantsRates)
        {
            interests.Of<RatesInterest>().Add(new RatesInterest(OnlineCadence.Rates));
        }

        if (Shows == StockShows.Stock)
        {
            AddInterests(interests);
        }
    }

    /// <summary>[S-17700] A stock waits for its symbol; a rate needs no setup ([S-5140]).</summary>
    bool ISetupRule.NeedsSetup(FeatureSet signedIn) => Shows == StockShows.Stock && NeedsSetup(signedIn);

    /// <summary>[S-1862] "Choose a symbol" while a stock waits for it.</summary>
    string? ISetupRule.SetupSentence => Str.Stocks_Setup.Text();

    /// <summary>[S-17700] A group's page sets the subject's own settings: a stock's symbol, period and graph type, a rate's pair.</summary>
    bool IOffersShared.Offers(string key) => key == SharedSettings.ExchangePair.Key
        ? Shows == StockShows.ExchangeRate
        : key is not ("stockSymbol" or "stockTimeframe") || Shows == StockShows.Stock;

    /// <summary>[S-17702] Whether its history has each period's open, high, low and close: a listed symbol's; a coin's and a rate's has no candles.</summary>
    [JsonIgnore]
    public bool HasPeriods => Shows == StockShows.Stock && Market != QuoteMarket.Crypto;

    /// <summary>An unusable amount owned goes to none, an unpublished currency to its default, a subject or graph type this build does not draw to the default, each logged.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var problems = new List<string>();
        SharesOwned = StockHolding.Normalise(SharesOwned, out var problem);
        if (problem is not null)
        {
            problems.Add(problem);
        }

        if (!Enum.IsDefined(Shows))
        {
            problems.Add($"stock: shows {(int)Shows} is none; a stock");
            Shows = StockShows.Stock;
        }

        problems.AddRange(ExchangePairs.Repair(this));
        var currency = Currency;
        Currency = ExchangeRules.Normalise(currency) ?? string.Empty;
        if (Currency.Length == 0 && !string.IsNullOrEmpty(currency))
        {
            problems.Add($"stock: currency '{(currency.Length <= 8 ? currency : currency[..8])}' is not a published one; its own");
        }

        // Candles are kept while a coin or a rate is shown, for when a stock is again.
        if (!Types.Contains(Chart))
        {
            problems.AddRange(ChartLooks.Repair(this, "stock"));
        }

        problems.AddRange(RollUps.Repair(this, "stock"));
        return problems;
    }

    public override WidgetConfig Clone() => CopyQuoteTo(new StockConfig
    {
        Shows = Shows,
        Head = Head.Clone(),
        Chart = Chart,
        BaseCurrency = BaseCurrency,
        QuoteCurrency = QuoteCurrency,
        SharesOwned = SharesOwned,
        Currency = Currency,
    });
}
