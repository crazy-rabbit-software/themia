using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Stock;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-17701] A stock's price or a pair's rate as the item base's item, the readings' own (owner, 2026-12-08: "in the end the
/// stock widget is just a base design with a different datasource"): the device item's anatomy and size, Memory's to the
/// pixel. The lead glyph (the market's for a stock, the currency's for a rate), the title (the symbol or the pair), the day's
/// change as its line (secondary while it rises or holds, Critical while it falls, no green, [S-6706]) and at the end the
/// value block: the number right-aligned at the one place every item's stands (WR-21), the unit small under it, the stock's
/// currency ("USD") or the rate's quote currency ("EUR"). No bar: a price is no share. [S-17702] Its graphs are the item
/// base's (<see cref="ItemGraphs"/>): the price's or the rate's history on the Values scale, in the change's role.
/// </summary>
public static class StockLayout
{
    /// <summary>[S-17701] The item's parts: the readings' item (<see cref="ItemShape.Device"/>) with no bar.</summary>
    public static ItemShape Shape { get; } = ItemShape.Device with { Bar = false, Even = false };

    /// <summary>[S-17704] The shape of <paramref name="items"/> items: every column even where there are several (the meters').</summary>
    public static ItemShape ShapeOf(int items) => Shape with { Even = items > 1 };

    /// <summary>The widest change the item writes, in the language's figures.</summary>
    public static string WorstChange => MarketQuote.ChangePercent(88.88);

    /// <summary>[S-17701] The widest value block: seven figures over a currency code.</summary>
    public static ReadoutText WorstValue { get; } = new("88,888.88", "USD");

    /// <summary>
    /// [S-17701] [S-17702] [S-17704] Its sizing: <see cref="StockConfig.Items"/> items of the item base's one size (60) from the
    /// card's top edge (<see cref="ItemLayout.Face"/>, the measure Memory's is laid by), never narrower than the glyph, the
    /// change and the widest value block; with a graph, the item base's (<see cref="ItemGraphs.Sizing"/>: behind the same,
    /// under a plot of 30 to 180 under the items).
    /// </summary>
    public static WidgetSizing Sizing(StockConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        // [S-18645] The Number style draws its items in the item base the config names; a graph style keeps the row item.
        var itemBase = config.GraphAt is null ? config.Base : Themia.Sdk.Bases.ItemBase.Row;
        var face = Themia.Sdk.Bases.ItemBases.Face(itemBase, ItemShape.Device with { Even = false }, ItemLayout.WidestLine([WorstChange]), ItemLayout.ValueWidth(WorstValue), config.Items);
        return config.GraphAt is { } at ? ItemGraphs.Sizing(face, at) : face;
    }

    /// <summary>
    /// [S-12481] What the price is of, short enough for the item's name: a listed symbol ("MSFT"; the instrument's name is on
    /// the hover); a coin, whose id is no ticker ("bitcoin"), by its name from the search pick, else its id.
    /// </summary>
    public static string Name(StockConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var symbol = config.EffectiveSymbol;
        return (config.Market == QuoteMarket.Crypto || symbol.Length == 0) && !string.IsNullOrWhiteSpace(config.DisplayName)
            ? config.DisplayName.Trim()
            : symbol;
    }

    /// <summary>
    /// [S-17708] The logo the price's item leads with: the quote's, on a live card only (a preview or a render asks the
    /// network for nothing, so its sample, which has none anyway, keeps the glyph).
    /// </summary>
    public static Uri? Logo(TickerQuote quote, bool preview)
    {
        ArgumentNullException.ThrowIfNull(quote);
        return preview ? null : quote.Logo;
    }

    /// <summary>[S-5146] The pair as the item's name: "EUR per CHF".</summary>
    public static string Pair(string baseCode, string quoteCode)
        => $"{quoteCode} {StockStr.Online_Rates_PerBase.Format(("code", baseCode))}";

    /// <summary>[S-5145] A day change, "+0.21%" / "−0.08%", or empty when there is no earlier day.</summary>
    public static string Change(double? percent) => percent is { } p ? MarketQuote.ChangePercent(p) : string.Empty;

    /// <summary>
    /// [S-1311] [S-17701] The price as its item: <paramref name="price"/> at its end over its <paramref name="currency"/>, the
    /// change (<paramref name="changePercent"/>) its line in its role with <paramref name="session"/> after it (empty for none).
    /// [S-17708] <paramref name="logo"/>: the company's logo, the lead's picture (its address the lead's key), the markets glyph
    /// under it until it draws and in its place without one.
    /// </summary>
    public static Item Price(string name, string price, string currency, double? changePercent, string session, Uri? logo = null)
    {
        var line = string.Join(" · ", new[] { Change(changePercent), session }.Where(s => s.Length > 0));
        var unit = currency.Trim();
        return new Item(
            "price",
            name,
            new ItemLead(Glyphs.Market, ColourRole.TextPrimary, Key: logo?.AbsoluteUri),
            line,
            ItemEnd.Reading(price, unit),
            Tooltip: $"{name} · {price} {unit} · {line}",
            SubtitleRole: changePercent < 0 ? ColourRole.Critical : ColourRole.TextSecondary);
    }

    /// <summary>
    /// [S-5146] [S-17701] The rate as its item: the pair its name, the change its line in its role (Critical while falling), else
    /// the rate's day (<paramref name="day"/>); the rate at its end over the quote currency.
    /// </summary>
    public static Item Rate(PairRate rate, string day)
    {
        ArgumentNullException.ThrowIfNull(rate);
        var name = Pair(rate.Base, rate.Quote);
        var change = Change(rate.ChangePercent);
        var value = ExchangeRules.Format(rate.Rate);
        return new Item(
            "rate",
            name,
            new ItemLead(Glyphs.CurrencyExchange, ColourRole.TextPrimary),
            change.Length > 0 ? change : day,
            ItemEnd.Reading(value, rate.Quote),
            Tooltip: $"{name} · {value} {rate.Quote} · {day}",
            SubtitleRole: rate.ChangePercent < 0 ? ColourRole.Critical : ColourRole.TextSecondary);
    }

    /// <summary>
    /// [S-12813] No quote or no rate: the subject's item, "--" and why (<paramref name="why"/>; empty while not set up), its
    /// glyph secondary. A rate's "--" stands over its quote currency, as its rate would.
    /// </summary>
    public static Item Nothing(StockShows shows, string name, string unit, string why)
    {
        var rate = shows == StockShows.ExchangeRate;
        return new Item(
            rate ? "rate" : "price",
            name,
            new ItemLead(rate ? Glyphs.CurrencyExchange : Glyphs.Market, ColourRole.TextSecondary),
            why,
            ItemEnd.Reading("--", unit),
            Tooltip: why.Length > 0 ? $"{name} · {why}" : name);
    }

    /// <summary>
    /// [S-2777] [S-17704] The holding as an item under the price: the amount held its name ("10 held"), the signed move its line
    /// in the change's role, its worth at its end over the quote's currency ("4,202.70" over "USD"); "--" where there is
    /// nothing to price it.
    /// </summary>
    public static Item Holding(Locale locale, double owned, Money? worth, Money? move)
    {
        var name = StockHolding.Held(locale, owned);
        var line = move is { } m ? StockHolding.SignedSum(locale, m) : string.Empty;
        var end = worth is { } w ? ItemEnd.Reading(StockHolding.Sum(locale, w with { Currency = string.Empty }), w.Currency) : ItemEnd.Reading("--", string.Empty);
        return new Item(
            "holding",
            name,
            new ItemLead(Glyphs.Calculator, ColourRole.TextPrimary),
            line,
            end,
            Tooltip: $"{name} · {end.Value} {end.Unit}".TrimEnd(),
            SubtitleRole: move is { Value: < 0 } ? ColourRole.Critical : ColourRole.TextSecondary);
    }

    /// <summary>
    /// [S-1308] [S-17704] The extended-hours print as an item under the price: the session its name ("After hours"), its time and
    /// its change from the close its line, its price at its end over the currency; the dash while there is none.
    /// </summary>
    public static Item Extended(string session, string at, string? price, string currency, double? changePercent)
    {
        var line = string.Join(" · ", new[] { at, price is null ? string.Empty : Change(changePercent) }.Where(s => s.Length > 0));
        return new Item(
            "extended",
            session,
            new ItemLead(Glyphs.Moon, ColourRole.TextPrimary),
            line,
            ItemEnd.Reading(price ?? "--", price is null ? string.Empty : currency.Trim()),
            Tooltip: $"{session} · {price ?? "--"} · {line}",
            SubtitleRole: price is not null && changePercent < 0 ? ColourRole.Critical : ColourRole.TextSecondary);
    }

    /// <summary>
    /// [S-17703] A price's or a rate's history (oldest first) as its item's graph: on the Values scale (the drawn values' own low
    /// to their high), the values spanning the plot, in the role the old charts drew it: the accent while the change rose or
    /// held, Critical while it fell ([S-6706]). Gaps (non-finite values) are left out by the model.
    /// </summary>
    /// <remarks>[S-17720] <paramref name="periods"/>: a stock's real open, high, low and close, one per value, for the candles; a rate has none.</remarks>
    public static ItemGraph Graph(IReadOnlyList<double> history, double? changePercent, IReadOnlyList<Candle>? periods = null)
        => new(history ?? [], Scale: ItemGraphScale.Values, Role: changePercent < 0 ? ColourRole.Critical : ColourRole.Accent, Ohlc: periods);
}
