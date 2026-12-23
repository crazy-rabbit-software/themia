using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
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
/// <remarks>
/// [S-20090] One item in every style (owner, 2026-12-22, WR-133: "the stock widget should show its holdings as the main entry
/// and then the price somewhere smaller. it should not show two rows in any of the cases"): with shares owned the end is what
/// they are worth and the price starts the line under the name.
/// </remarks>
public static class StockLayout
{
    /// <summary>[S-17701] The item's parts: the readings' item (<see cref="ItemShape.Device"/>) with no bar.</summary>
    public static ItemShape Shape { get; } = ItemShape.Device with { Bar = false, Even = false };

    /// <summary>The widest change the item writes, in the language's figures.</summary>
    public static string WorstChange => MarketQuote.ChangePercent(88.88);

    /// <summary>[S-17701] The widest value block: seven figures over a currency code.</summary>
    public static ReadoutText WorstValue { get; } = new("88,888.88", "USD");

    /// <summary>[S-20610] What its price holds room for: as many figures as it has now, at their widest, so a tick draws no other size.</summary>
    public static ReadoutText? Held(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.End is { Kind: ItemEndKind.Reading } end ? new ReadoutText(FigureTemplate.Of(end.Value), end.Unit) : null;
    }

    /// <summary>[S-18645] The item base its item is drawn in: the config's in the Number style, the row item in a graph style.</summary>
    public static ItemBase BaseOf(StockConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.GraphAt is null ? config.Base : ItemBase.Row;
    }

    /// <summary>
    /// [S-20092] Whether its item is drawn on a base with no room for a detail beside its reading (the thin row's one line, the
    /// tile's 110, as the single metrics', [S-19844]): the line then says one thing.
    /// </summary>
    public static bool IsBrief(StockConfig config) => BaseOf(config) != ItemBase.Row;

    /// <summary>
    /// [S-17701] [S-17702] [S-20090] Its sizing: one item of the item base's one size (60) from the card's top edge
    /// (<see cref="ItemLayout.Face"/>, the measure Memory's is laid by), never narrower than the glyph, its line and the widest
    /// value block; with a graph, the item base's (<see cref="ItemGraphs.Sizing"/>: behind the same, under a plot of 30 to 180
    /// under the item). [S-20091] [S-20093] A row whose line holds a price (the held stock's, the extended print's) holds that line
    /// whole, as a price cut short reads as another; the change alone keeps its start. The price and its move alone fit a new
    /// card's 300 (106 at their widest in Segoe UI, 115 beside the widest value block; the estimate says more), so a
    /// held stock stands at every single item's one size (WR-19).
    /// </summary>
    public static WidgetSizing Sizing(StockConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var stock = config.Shows == StockShows.Stock;
        var held = stock && config.SharesOwned is not null;
        var row = !IsBrief(config);
        var prints = row && stock && config.WantsPrePost;
        var tail = prints ? Printed(Str.Stocks_AfterHours.Text(), WorstValue.Value)
            : held && config.ShowsSession ? MarketQuote.SessionLine(MarketPhase.Closed)
            : string.Empty;
        var line = held && !row ? WorstValue.Value : Join(held ? WorstValue.Value : string.Empty, WorstChange, tail);
        var face = ItemBases.Face(BaseOf(config), Shape, ItemLayout.WidestLine([line]), ItemLayout.ValueWidth(WorstValue), whole: row && (held || prints));
        if (row && held && tail.Length == 0)
        {
            face = WidgetSizing.Of(ItemLayout.NaturalWidth, face.Natural.Height);
        }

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
    /// change (<paramref name="changePercent"/>) its line in its role with <paramref name="session"/> after it (empty for none),
    /// [S-20093] or the extended <paramref name="print"/> in the session's place; <paramref name="brief"/> ([S-20092]): no print.
    /// [S-17708] <paramref name="logo"/>: the company's logo, the lead's picture (its address the lead's key), the markets glyph
    /// under it until it draws and in its place without one.
    /// </summary>
    public static Item Price(string name, string price, string currency, double? changePercent, string session, Uri? logo = null, StockPrint? print = null, bool brief = false)
    {
        var line = Join(Change(changePercent), print is null || brief ? session : Printed(print.Session, print.Price));
        var unit = currency.Trim();
        return new Item(
            "price",
            name,
            Lead(logo, changePercent),
            line,
            ItemEnd.Reading(price, unit),
            Tooltip: Join(name, $"{price} {unit}".TrimEnd(), Change(changePercent), print is null ? session : Told(print, unit)),
            SubtitleRole: RoleOf(changePercent));
    }

    /// <summary>
    /// [S-20091] A stock with shares owned as its item (WR-133): what they are worth at its end ("4,202.70" "USD"), and under the
    /// name the price and its move ("420.27 · +1.51%": the shares moved by the same percentage), then the session or the extended
    /// print as <see cref="Price"/>'s. The price names its unit only where the worth is counted in another (pence beside pounds).
    /// [S-20092] <paramref name="brief"/>: the price alone, in its move's role. How many are held and how much money they moved
    /// are on the hover.
    /// </summary>
    public static Item Holding(Locale locale, StockHeld held, string name, string price, string currency, double? changePercent, string session, Uri? logo = null, StockPrint? print = null, bool brief = false)
    {
        ArgumentNullException.ThrowIfNull(held);
        var unit = currency.Trim();
        var priced = $"{price} {unit}".TrimEnd();
        var shown = StockHolding.Currency(unit).Factor == 1 ? price : priced;
        var worth = StockHolding.Sum(locale, held.Worth with { Currency = string.Empty });
        return new Item(
            "price",
            name,
            Lead(logo, changePercent),
            brief ? shown : Join(shown, Change(changePercent), print is null ? session : Printed(print.Session, print.Price)),
            ItemEnd.Reading(worth, held.Worth.Currency),
            Tooltip: Join(
                name,
                StockHolding.Sum(locale, held.Worth),
                StockHolding.Held(locale, held.Owned),
                held.Move is { } move ? StockHolding.SignedSum(locale, move) : string.Empty,
                priced,
                Change(changePercent),
                print is null ? session : Told(print, unit)),
            SubtitleRole: RoleOf(changePercent));
    }

    /// <summary>
    /// [S-11912] [S-20094] <paramref name="item"/> at a moment pointed at: <paramref name="value"/>, what its end was then, and
    /// the moment (<paramref name="caption"/>) its line, after the price then where the end is a worth (<paramref name="price"/>,
    /// empty for none).
    /// </summary>
    public static Item At(Item item, string value, string price, string caption)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.End is not { } end ? item : item with
        {
            End = end with { Value = value },
            Subtitle = Join(price, caption),
            SubtitleRole = ColourRole.TextSecondary,
        };
    }

    /// <summary>[S-20746] A price's lead: the market's line, falling and Critical while the price is down, as it may stand alone in a small card.</summary>
    private static ItemLead Lead(Uri? logo, double? changePercent)
        => changePercent < 0
            ? new(Glyphs.MarketDown, ColourRole.Critical, Key: logo?.AbsoluteUri)
            : new(Glyphs.Market, ColourRole.TextPrimary, Key: logo?.AbsoluteUri);

    private static ColourRole RoleOf(double? changePercent) => changePercent < 0 ? ColourRole.Critical : ColourRole.TextSecondary;

    /// <summary>[S-20093] The extended print in the line: "After hours 412.10".</summary>
    private static string Printed(string session, string price) => $"{session} {price}";

    /// <summary>[S-20093] The extended print on the hover: "After hours 412.10 USD · 16:42 · −0.36%".</summary>
    private static string Told(StockPrint print, string unit) => Join(Printed(print.Session, $"{print.Price} {unit}".TrimEnd()), print.At, Change(print.ChangePercent));

    private static string Join(params string[] parts) => string.Join(" · ", parts.Where(p => p.Length > 0));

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
    /// [S-17703] A price's or a rate's history (oldest first) as its item's graph: on the Values scale (the drawn values' own low
    /// to their high), the values spanning the plot, in its change's role (<see cref="GraphRole"/>). Gaps (non-finite values) are left out by the model.
    /// </summary>
    /// <remarks>[S-20693] Its candles rise in Gain and fall in Critical, each by its own open and close. [S-17720] <paramref name="periods"/>: a stock's real open, high, low and close, one per value, for the candles; a rate has none.</remarks>
    public static ItemGraph Graph(IReadOnlyList<double> history, double? changePercent, IReadOnlyList<Candle>? periods = null)
        => new(history ?? [], Scale: ItemGraphScale.Values, Role: GraphRole(changePercent), Ohlc: periods, Rise: ColourRole.Gain);

    /// <summary>
    /// [S-20690] The graph's colour (WR-168), by the change the item states: Gain while it is up, Critical while it is down, the
    /// accent while it is unchanged or unknown.
    /// </summary>
    public static ColourRole GraphRole(double? changePercent) => changePercent switch
    {
        > 0 => ColourRole.Gain,
        < 0 => ColourRole.Critical,
        _ => ColourRole.Accent,
    };
}

/// <summary>[S-20091] The shares owned and what they are worth: the held stock's main reading.</summary>
/// <param name="Owned">How many are held.</param>
/// <param name="Worth">What they are worth at the price.</param>
/// <param name="Move">How much they moved over the period; null without a change.</param>
public sealed record StockHeld(double Owned, Money Worth, Money? Move);

/// <summary>[S-20093] The extended-hours print as the item says it.</summary>
/// <param name="Session">"After hours" or "Pre-market".</param>
/// <param name="At">When it printed, in the exchange's time.</param>
/// <param name="Price">Its price, written.</param>
/// <param name="ChangePercent">Its move from the regular close.</param>
public sealed record StockPrint(string Session, string At, string Price, double? ChangePercent);
