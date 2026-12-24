using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Parts;
using Themia.Widget.Stock;
using Themia.Sdk.Parts;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-2778] The price's options, all on its page ([S-3719]): Appearance, the symbol as a
/// search ([S-1307], [S-3722]) and the shares owned ([S-20091]); after a divider the period, the
/// extended hours where they apply ([S-1308]) and the closed market's line. How often the markets are
/// asked is the settings' and the price just follows it ([S-3590]). It has no settings page.
/// </summary>
internal static class StockMenu
{
    public static void Lines(WidgetMenuLines menu, StockConfig config) => Lines(menu, config, SymbolLookup.FindAsync);

    /// <summary>The lines, with the symbol search's lookup given (a test's in place of the host's two services).</summary>
    internal static void Lines(WidgetMenuLines menu, StockConfig config, Func<string, CancellationToken, Task<IReadOnlyList<SymbolHit>>> lookup)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        var lines = menu.Lines;

        // [S-17700] What it shows first; under it that subject's own lines (the other's are kept for when it is shown again).
        (StockShows, string)[] shows = [(StockShows.Stock, StockStr.Stocks_Shows_Stock.Text()), (StockShows.ExchangeRate, StockStr.Stocks_Shows_ExchangeRate.Text())];
        var glyph = config.Shows == StockShows.ExchangeRate ? Glyphs.CurrencyExchange : Glyphs.Market;
        lines.Add(menu.Choice(glyph, StockStr.Stocks_Shows.Text(), shows, config.Shows, value => config.Shows = value));
        if (config.Shows == StockShows.ExchangeRate)
        {
            // [S-5148] The pair: the base and the currency priced in it, the source's credit.
            lines.AddRange(ExchangePairLines.Lines(menu, config, Glyphs.CurrencyExchange));
            return;
        }

        lines.Add(StockQuoteLines.Symbol(menu, config, lookup));

        // [S-2776] How many the user owns: the item then reads what they are worth.
        lines.Add(HoldingLine(menu, config));
        if (config.SharesOwned is not null)
        {
            lines.Add(CostLine(menu, config));
        }

        lines.Add(SettingsLine.Separator);
        lines.AddRange(StockQuoteLines.Period(menu, config));

        // [S-6074] [S-19003] Its part, the market's hours: only where the market closes, not a coin.
        PartLines.Add<StockPart, StockParts>(menu, config);

    }

    /// <summary>
    /// [S-2776] [S-20466] "Shares owned", a number box: − and + a share at a time, typed to 8 decimals in the language's own
    /// (<see cref="StockHolding.TryParse"/>: what it refuses is put back, never coerced). Empty or 0 is no holding.
    /// </summary>
    private static SettingsSlider HoldingLine(WidgetMenuLines menu, StockConfig config) => menu.Number(
        Glyphs.Calculator,
        StockStr.WidgetsC_Stocks_Settings_Holding_Label.Text(),
        config.SharesOwned ?? 0,
        0,
        StockHolding.MaxAmount,
        1,
        amount => StockHolding.Amount(Strings.Current, amount),
        amount => config.SharesOwned = StockHolding.Normalise(amount, out _), // ignore: the box holds it inside the range
        grain: StockHolding.Grain,
        read: typed => StockHolding.TryParse(Strings.Current, typed, out var amount) ? amount ?? 0 : null);

    /// <summary>[S-21111] "Buy price", what one share cost: the same number box, only while shares are owned. Empty or 0 is not said.</summary>
    private static SettingsSlider CostLine(WidgetMenuLines menu, StockConfig config) => menu.Number(
        Glyphs.Calculator,
        StockStr.Stocks_BuyPrice.Text(),
        config.BuyPrice ?? 0,
        0,
        StockHolding.MaxAmount,
        1,
        amount => StockHolding.Amount(Strings.Current, amount),
        amount => config.BuyPrice = StockHolding.Normalise(amount, out _), // ignore: the box holds it inside the range
        grain: StockHolding.Grain,
        read: typed => StockHolding.TryParse(Strings.Current, typed, out var amount) ? amount ?? 0 : null);
}
