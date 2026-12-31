using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Widget.Stock;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-2778] The price's options, all on its page ([S-3719]): Appearance, the symbol as a
/// search ([S-1307], [S-3722]), the shares owned ([S-2776]) and the currency shown ([S-23961]); after a divider the period, the
/// extended hours where they apply ([S-1308]). How often the markets are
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
        lines.Add(menu.Choice(glyph, StockStr.Stocks_Shows.Text(), shows, config.Shows, value => config.Shows = value, glyphs: shown => shown == StockShows.ExchangeRate ? Glyphs.CurrencyExchange : Glyphs.Market));
        if (config.Shows == StockShows.ExchangeRate)
        {
            // [S-5148] The pair: the base and the currency priced in it.
            lines.AddRange(ExchangePairLines.Lines(menu, config, Glyphs.CurrencyExchange));
            return;
        }

        lines.Add(StockQuoteLines.Symbol(menu, config, lookup));

        // [S-2776] How many the user owns: the item then reads what they are worth.
        lines.Add(HoldingLine(menu, config));

        // [S-23961] The currency its figures are shown in: the stock's own first.
        lines.Add(ExchangePairLines.Currency(menu, Glyphs.CurrencyExchange, Str.Online_Rates_Settings_Quote_Label.Text(), StockStr.Stocks_Currency_Own.Text(), () => config.Currency, code => config.Currency = code));
        lines.Add(SettingsLine.Separator);
        lines.AddRange(StockQuoteLines.Period(menu, config));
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
}
