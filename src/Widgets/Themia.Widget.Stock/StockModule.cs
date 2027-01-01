using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.Stock;

[assembly: ThemiaWidget("stock", typeof(StockModule))]

namespace Themia.Widget.Stock;

/// <summary>
/// [S-17700] A stock's price or a pair's exchange rate with its history, on the system widgets' card ([S-22630]); offered as
/// two widgets, Stock and Exchange rate (its presets). SPEC.md beside this file.
/// </summary>
public sealed class StockModule : IWidgetModule
{
    /// <summary>[S-2039] A click on the card opens the symbol's own page: Yahoo Finance for a listed symbol, CoinGecko for a coin; a rate nothing.</summary>
    internal static CardOpen? Opens(StockConfig config) => config.Shows == StockShows.Stock ? config.Page() : null;

    private static readonly string[] StockWords = ["shares", "ticker", "market", "finance", "crypto", "bitcoin", "portfolio", "price", "chart", "history"];

    private static readonly string[] RateWords = ["currency", "forex", "fx", "exchange", "exchange rate", "money", "euro", "dollar", "franc", "pound", "ecb", "conversion"];

    /// <summary>[S-17705] Each subject as a widget of its own (the gallery, search, groups, the first-run seed).</summary>
    public static IReadOnlyList<WidgetPreset> Presets { get; } =
    [
        new WidgetPreset
        {
            Key = "stock",
            Label = StockStr.Stocks_Shows_Stock.Local(),
            Description = StockStr.Stocks_Preset_Stock_Desc.Local(),
            Glyph = Glyphs.Stocks,
            Keywords = StockWords,
            Add = new AddPlacement(AddFolderId.Markets, 0, 0),
            Apply = config => ((StockConfig)config).Shows = StockShows.Stock,
            Holds = config => config is StockConfig { Shows: StockShows.Stock },
        },
        new WidgetPreset
        {
            Key = "exchangeRate",
            Label = StockStr.Stocks_Shows_ExchangeRate.Local(),
            Description = StockStr.Online_Rates_Desc.Local(),
            Glyph = Glyphs.CurrencyExchange,
            Keywords = RateWords,
            Add = new AddPlacement(AddFolderId.Markets, 0, 1),
            Apply = config => ((StockConfig)config).Shows = StockShows.ExchangeRate,
            Holds = config => config is StockConfig { Shows: StockShows.ExchangeRate },
        },
    ];

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("stock"),
        ConfigType = typeof(StockConfig),
        CreateDefault = () => new StockConfig(),
        Json = StockJsonContext.Default,
        Keywords = [.. StockWords, .. RateWords],
        Label = StockStr.Widget_Stocks_Label.Local(),
        Description = StockStr.WidgetsA_Catalog_Stocks_Description.Local(),
        Glyph = Glyphs.Stocks,
        Traits = WidgetTraits.None,
        Colours = static _ => [new(ColourRole.Gain, Str.Facts_Level_Rising.Local()), new(ColourRole.Critical, Str.Facts_Level_Falling.Local())],
        Sizing = c => Sizing((StockConfig)c),
        Links = LinkUse.Of([LinkTopicId.HoveredInstant, LinkTopicId.HoveredDate], [LinkTopicId.HoveredInstant]), // [S-17707] its graph's moments
        Sources = c => Sources((StockConfig)c),
        Add = new(AddFolderId.Markets, 0, 0),
        Presets = Presets,
    };

    /// <summary>[S-23849] Whose data it shows: the central bank's rates, a listed symbol's prices or a coin's, with the rates of a chosen currency.</summary>
    internal static IReadOnlyList<DataSource> Sources(StockConfig config)
        => [.. config.Shows == StockShows.Stock ? new[] { config.Market == QuoteMarket.Crypto ? DataSources.CoinGecko : DataSources.YahooFinance } : [], .. config.WantsRates ? new[] { DataSources.EuropeanCentralBank } : []];

    /// <summary>[S-21100] A new card, a system widget's.</summary>
    internal static WidgetSizing Sizing(StockConfig config)
        => HeadLayout.Over(Themia.Sdk.Readings.MeterLayout.Natural, config.Head);

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        StockMenu.Lines(menu, (StockConfig)config);

        // [S-17702] The graph's type.
        ChartMenuLines.Add(menu, (StockConfig)config);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new StockView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(StockConfig))]
internal sealed partial class StockJsonContext : JsonSerializerContext;
