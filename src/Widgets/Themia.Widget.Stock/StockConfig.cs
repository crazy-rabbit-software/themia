using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Widget.Stock;
using Themia.Sdk.Parts;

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
public sealed class StockConfig : StockQuoteConfig, IInterests, ISetupRule, IExchangePair, IOffersShared, IChartLooks, IHeaded, IHasParts<StockPart>
{
    /// <summary>[S-20290] What its title bar remembers.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-17700] What it shows: a stock (the default) or an exchange rate.</summary>
    public StockShows Shows { get; set; } = StockShows.Stock;

    /// <summary>[S-21121] How its graph draws the history: the line over its wash, or candles (a stock's own periods).</summary>
    public ChartType Chart { get; set; } = ChartType.Line;

    /// <summary>The shared chart's own grid, values and times are not drawn: what is written over it is <see cref="StockForms"/>'.</summary>
    ChartDetail IChartLooks.Detail
    {
        get => ChartDetail.Simple;
        set { }
    }

    IReadOnlyList<ChartType> IChartLooks.ChartTypes => Types;

    /// <summary>[S-21121] The two it offers.</summary>
    private static readonly IReadOnlyList<ChartType> Types = [ChartType.Line, ChartType.Candles];

    ChartType IChartLooks.DefaultChart => ChartType.Line;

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

    /// <summary>[S-19000] The parts left out; none on a new card.</summary>
    [JsonConverter(typeof(PartsJsonConverter<StockPart>))]
    public List<StockPart> HiddenParts { get; set; } = PartRules.Initial<StockPart, StockParts>();

    /// <summary>[S-6074] [S-19002] Only where the market closes: a coin trades all week.</summary>
    bool IHasParts<StockPart>.Offers(StockPart part) => Market != QuoteMarket.Crypto;

    /// <summary>[S-11800] Whether the title bar says the market's hours: on unless switched off, on a market that closes.</summary>
    [JsonIgnore]
    public bool ShowsSession => PartRules.Shows(this, StockPart.MarketState);

    /// <summary>
    /// [S-2776] How many of the instrument the user owns: its headline is then what they are worth ([S-20091]). Null
    /// (the default) is none, the headline the price; a stored 0, negative or unusable amount is repaired to none at
    /// load (<see cref="StockHolding.Normalise"/>).
    /// </summary>
    public double? SharesOwned { get; set; }

    /// <summary>
    /// [S-21111] What one share cost, in the price's own currency: with <see cref="SharesOwned"/> the card can say the gain since.
    /// Null (the default) is not said; an unusable one is repaired to none at load, as the shares are.
    /// </summary>
    public double? BuyPrice { get; set; }

    /// <summary>[S-20660] The quotes' shared cadence; a rate's table is asked at a fixed interval ([S-5147]).</summary>
    CadenceUse? IInterests.Cadence => Shows == StockShows.ExchangeRate ? null : new(HostCadences.Markets);

    /// <summary>[S-17700] [S-2608] What the sync keeps fresh for it: the quote of a stock, the one rates table for a rate.</summary>
    void IInterests.AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        if (Shows == StockShows.ExchangeRate)
        {
            interests.Of<RatesInterest>().Add(new RatesInterest(OnlineCadence.Rates));
            return;
        }

        AddInterests(interests);
    }

    /// <summary>[S-17700] A stock waits for its symbol; a rate needs no setup ([S-5140]).</summary>
    bool ISetupRule.NeedsSetup(FeatureSet signedIn) => Shows == StockShows.Stock && NeedsSetup(signedIn);

    /// <summary>[S-1862] "Choose a symbol" while a stock waits for it.</summary>
    string? ISetupRule.SetupSentence => Str.Stocks_Setup.Text();

    /// <summary>[S-17700] A group's page sets the subject's own settings: a stock's symbol, period and graph type, a rate's pair.</summary>
    bool IOffersShared.Offers(string key) => key == SharedSettings.ExchangePair.Key
        ? Shows == StockShows.ExchangeRate
        : key == SharedSettings.ChartType.Key ? HasPeriods
        : key is not ("stockSymbol" or "stockTimeframe") || Shows == StockShows.Stock;

    /// <summary>[S-17702] Whether its history has each period's open, high, low and close: a listed symbol's; a coin's and a rate's is always the line.</summary>
    [JsonIgnore]
    public bool HasPeriods => Shows == StockShows.Stock && Market != QuoteMarket.Crypto;

    /// <summary>An unusable amount owned goes to none, an unpublished currency to its default, a subject or graph type this build does not draw to the default, each logged.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var problems = new List<string>();
        problems.AddRange(PartRules.Repair<StockPart, StockParts>(this, "stock"));
        SharesOwned = StockHolding.Normalise(SharesOwned, out var problem);
        if (problem is not null)
        {
            problems.Add(problem);
        }

        BuyPrice = StockHolding.Normalise(BuyPrice, out var cost, "a buy price");
        if (cost is not null)
        {
            problems.Add(cost);
        }

        if (!Enum.IsDefined(Shows))
        {
            problems.Add($"stock: shows {(int)Shows} is none; a stock");
            Shows = StockShows.Stock;
        }

        problems.AddRange(ExchangePairs.Repair(this));
        problems.AddRange(ChartLooks.Repair(this, "stock"));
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
        HiddenParts = [.. HiddenParts ?? []],
        SharesOwned = SharesOwned,
        BuyPrice = BuyPrice,
    });
}

/// <summary>[S-19000] A part of the stock's face that can be left out.</summary>
public enum StockPart
{
    /// <summary>[S-11800] "Market hours", the title bar's right end: when the market opens or closes, in the user's own time ([S-21102]).</summary>
    MarketState = 0,
}

/// <summary>[S-19001] The stock's part table: the market's hours are a detail.</summary>
public sealed class StockParts : IPartTable<StockPart>
{
    private StockParts()
    {
    }

    public static PartGroup Group(StockPart part) => part switch
    {
        StockPart.MarketState => PartGroup.Details,
    };

    public static string Name(StockPart part) => part switch
    {
        StockPart.MarketState => StockStr.Stocks_MarketHours.Text(),
    };

    public static bool StartsHidden(StockPart part) => false;
}
