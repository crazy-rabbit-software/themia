using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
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
/// [S-17702] The Stocks widget's drawings, the readings' three (owner, 2026-12-08: "same graph design should be done for the
/// stocks and exchange rates widget"): the item alone, the item over its history, the item over its history under it.
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<StockStyle>))]
public enum StockStyle
{
    /// <summary>[S-17701] The item alone.</summary>
    Number = 0,

    /// <summary>[S-17702] The item with the price's or the rate's history faint behind it, edge to edge.</summary>
    GraphBehind = 1,

    /// <summary>[S-17702] The item with the history under it, to the card's foot.</summary>
    GraphBelow = 2,
}

/// <summary>
/// [S-17700] One instrument's price or one pair's rate as the item base's item. The instrument and its period are the SDK's
/// <see cref="StockQuoteConfig"/>; the pair is an <see cref="IExchangePair"/>. Its <see cref="Shows"/> says which it asks for,
/// waits for and offers on its page; the other's settings are kept for when it is shown again.
/// </summary>
public sealed class StockConfig : StockQuoteConfig, IInterests, ISetupRule, IStyled, IExchangePair, IOffersShared, IChartLooks, Themia.Sdk.Bases.IItemBase, IHasParts<StockPart>
{
    /// <summary>[S-18649] Its tiles' widest value (WR-51): a price, a holding's worth or a rate, "99,999.99", without its currency ([S-18681], WR-56).</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => Themia.Sdk.Bases.TileValues.Price(locale);

    /// <summary>[S-18645] The item base the Number style's items are drawn in; a graph style keeps the row item.</summary>
    public Themia.Sdk.Bases.ItemBase Base { get; set; }

    /// <summary>[S-18686] Its base is a choice of its one Style picker, never the shared base line (a second line called Style).</summary>
    bool Themia.Sdk.Bases.IItemBase.OffersBase => false;

    /// <summary>[S-17700] What it shows: a stock (the default) or an exchange rate.</summary>
    public StockShows Shows { get; set; } = StockShows.Stock;

    /// <summary>[S-17702] Its drawing.</summary>
    public StockStyle Style { get; set; } = StockStyle.Number;

    /// <summary>[S-17720] How its graph draws the history: the filled area, the line, columns or candles (a stock's real periods).</summary>
    public ChartType Chart { get; set; } = ChartType.Area;

    /// <summary>An item's graph is Simple: it writes no grid, values or times.</summary>
    ChartDetail IChartLooks.Detail
    {
        get => ChartDetail.Simple;
        set { }
    }

    IReadOnlyList<ChartType> IChartLooks.ChartTypes => ChartLooks.Graphs;

    ChartType IChartLooks.DefaultChart => ChartType.Area;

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

    /// <summary>[S-19000] The parts left out; a new card leaves out MarketState.</summary>
    [JsonConverter(typeof(PartsJsonConverter<StockPart>))]
    public List<StockPart> HiddenParts { get; set; } = PartRules.Initial<StockPart, StockParts>();

    /// <summary>[S-6074] [S-19002] Only where the market closes: a coin trades all week.</summary>
    bool IHasParts<StockPart>.Offers(StockPart part) => Market != QuoteMarket.Crypto;

    /// <summary>[S-11800] Whether the card has the session's line: asked for, on a market that closes.</summary>
    [JsonIgnore]
    public bool ShowsSession => PartRules.Shows(this, StockPart.MarketState);

    /// <summary>
    /// [S-2776] How many of the instrument the user owns, for the holding's item under the price. Null
    /// (the default) is none and no item; a stored 0, negative or unusable amount is repaired to none at
    /// load (<see cref="StockHolding.Normalise"/>).
    /// </summary>
    public double? SharesOwned { get; set; }

    /// <summary>
    /// [S-17704] The items it draws: the price, then the holding's where one is set and the extended print's where it is
    /// asked for (a stock's alone); a rate is one item.
    /// </summary>
    [JsonIgnore]
    public int Items => Shows == StockShows.ExchangeRate ? 1 : 1 + (SharesOwned is not null ? 1 : 0) + (WantsPrePost ? 1 : 0);

    /// <summary>[S-17702] Where its graph stands: null for the item alone.</summary>
    [JsonIgnore]
    public ItemGraphAt? GraphAt => Style switch
    {
        StockStyle.GraphBehind => ItemGraphAt.Behind,
        StockStyle.GraphBelow => ItemGraphAt.Under,
        _ => null,
    };

    /// <summary>[S-18686] The Style choice of the Number style in the thin row item (the row item's is Number's own value, 0).</summary>
    private const int ThinValue = 3;

    /// <summary>[S-18686] The Style choice of the Number style in the tile.</summary>
    private const int TileValue = 4;

    /// <summary>
    /// [S-18686] Its one Style picker (WR-60, the lead's call: a kind never shows two lines called Style): the Number style in each
    /// item base (Row, Thin row, Tile, named and marked as the base's own and the arrangement it repeats) and the two graph
    /// styles. Stored as today: <see cref="Style"/> and <see cref="Base"/>; the five choices are a view of that pair.
    /// </summary>
    private static readonly StyleOption[] StockStyles =
    [
        new((int)StockStyle.Number, "row", Str.Items_Base_Row.Local(), 0xEA37),
        new(ThinValue, "thinRow", Str.Items_Base_Thin.Local(), 0xE8FD),
        new(TileValue, "tile", Str.Items_Base_Tile.Local(), 0xF0E2),
        StyleOption.Of(StockStyle.GraphBehind, Str.Styles_Reading_GraphBehind.Local(), 0xE9D2),
        StyleOption.Of(StockStyle.GraphBelow, Str.Styles_Reading_GraphBelow.Local(), 0xE9D9),
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => StockStyles;

    /// <summary>
    /// [S-18686] The choice the stored pair is: a graph style whatever the base (a graph keeps the row item), else the Number
    /// style's base. Set: a graph choice leaves the base as stored; a base choice sets Number and that base; anything else is
    /// stored as the style for load repair to report ([S-6004]).
    /// </summary>
    int IStyled.StyleValue
    {
        get => Style switch
        {
            StockStyle.Number => Base switch
            {
                Themia.Sdk.Bases.ItemBase.Thin => ThinValue,
                Themia.Sdk.Bases.ItemBase.Tile => TileValue,
                _ => (int)StockStyle.Number,
            },
            _ => (int)Style,
        };
        set
        {
            (Style, Base) = value switch
            {
                (int)StockStyle.Number => (StockStyle.Number, Themia.Sdk.Bases.ItemBase.Row),
                ThinValue => (StockStyle.Number, Themia.Sdk.Bases.ItemBase.Thin),
                TileValue => (StockStyle.Number, Themia.Sdk.Bases.ItemBase.Tile),
                _ => ((StockStyle)value, Base),
            };
        }
    }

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

    /// <summary>[S-17700] A group's page sets the subject's own settings: a stock's symbol and period, a rate's pair.</summary>
    /// <remarks>[S-17720] The graph's type only while the style draws the graph.</remarks>
    bool IOffersShared.Offers(string key) => key == SharedSettings.ExchangePair.Key
        ? Shows == StockShows.ExchangeRate
        : key == SharedSettings.ChartType.Key
            ? GraphAt is not null
            : key is not ("stockSymbol" or "stockTimeframe") || Shows == StockShows.Stock;

    /// <summary>An unusable amount owned goes to none, an unpublished currency to its default, a subject or style this build does not know to the default, each logged.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var problems = new List<string>();
        problems.AddRange(PartRules.Repair<StockPart, StockParts>(this, "stock"));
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
        problems.AddRange(ChartLooks.Repair(this, "stock"));
        return problems;
    }

    public override WidgetConfig Clone() => CopyQuoteTo(new StockConfig
    {
        Shows = Shows,
        Style = Style,
        Chart = Chart,
        BaseCurrency = BaseCurrency,
        QuoteCurrency = QuoteCurrency,
        HiddenParts = [.. HiddenParts ?? []],
        SharesOwned = SharesOwned,
        Base = Base,
    });
}

/// <summary>[S-19000] A part of the stock's face that can be left out.</summary>
public enum StockPart
{
    /// <summary>[S-11800] The "Market hours" line under the price: the listing's session; left out on a new card, never a spare line kept empty.</summary>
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

    public static bool StartsHidden(StockPart part) => part is StockPart.MarketState;
}
