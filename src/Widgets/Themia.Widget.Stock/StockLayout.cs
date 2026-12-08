using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-1311] [S-11161] The price as one item of the item base ([S-16957]; owner, 2026-12-08: "Same anatomy as the device
/// widgets: icon, name + detail line, big value right ... Fixed sizes, no giant icons"): the markets glyph, the instrument's
/// name (a listed symbol, a coin's name), the day's change as its line (Critical while it falls, no green, [S-6706]; the
/// session after it where the config asks, [S-11800]) and the price with its currency as the reading at its end. No bar:
/// a price is no share. Under the item a fact row each for the holding and the extended print where the config has them.
/// </summary>
public static class StockLayout
{
    /// <summary>The parts its item has.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End];

    /// <summary>[S-16957] What its face draws: the parts, the price a reading at the end. The one place its item's shape is said.</summary>
    public static ItemShape Shape { get; } = ItemShape.Of(Parts, [], reading: true);

    /// <summary>The widest change the price prints, in the language's figures.</summary>
    public static string WorstChange => MarketQuote.ChangePercent(88.88);

    /// <summary>[S-11161] The widest price at 28 with its currency after it, for the least width.</summary>
    public static double EndWidth => Math.Ceiling((HeroFit.Ems("88,888.88") * FamilyType.Big28.FontSize) + (HeroFit.Ems(" USD") * FamilyType.Unit(FamilyType.Big28).FontSize));

    /// <summary>
    /// [S-11161] The price's sizing: one item tall (the item base's one face, <see cref="ItemLayout.Face"/>), its least holding
    /// the glyph, the change and the widest price, a relaxed most; with rows, each row's optimal under it, the card as tall as
    /// they are.
    /// </summary>
    public static WidgetSizing Sizing(StockConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var face = ItemLayout.Face(Shape, ItemLayout.WidestLine([WorstChange]), EndWidth);
        if (config.Rows == 0)
        {
            return face;
        }

        var height = face.Natural.Height + RowsHeight(config.Rows);
        return WidgetSizing.Range(face.Min with { Height = height }, face.Natural with { Height = height }, face.Max with { Height = height }) with { KeepsHeight = true };
    }

    /// <summary>[S-14500] The rows under the item, each at its optimal on the grid.</summary>
    public static double RowsHeight(int rows) => rows * ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default());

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
    /// [S-1311] The price as its item: <paramref name="price"/> and its <paramref name="currency"/> at its end, the change
    /// (<paramref name="changePercent"/>) its line in its role with <paramref name="session"/> after it (empty for none);
    /// <paramref name="then"/> a moment pointed at on a history ([S-11912]): the price then, the moment its line.
    /// </summary>
    public static Item Item(string name, string price, string currency, double? changePercent, string session, (string Price, string Caption)? then = null)
    {
        var change = MarketQuote.ChangePercent(changePercent);
        var line = then?.Caption ?? string.Join(" · ", new[] { change, session }.Where(s => s.Length > 0));
        var falling = then is null && changePercent < 0;
        var value = then?.Price ?? price;
        var unit = currency.Length > 0 ? " " + currency : string.Empty;
        return new Item(
            "price",
            name,
            new ItemLead(Glyphs.Market, ColourRole.TextPrimary),
            line,
            ItemEnd.Reading(value, unit),
            Tooltip: $"{name} · {value}{unit} · {line}",
            SubtitleRole: falling ? ColourRole.Critical : ColourRole.TextSecondary);
    }

    /// <summary>[S-12813] No quote: the instrument's item, "--" and why (<paramref name="why"/>; empty while not set up).</summary>
    public static Item Nothing(string name, string why)
        => new("price", name, new ItemLead(Glyphs.Market, ColourRole.TextSecondary), why, ItemEnd.Reading("--", string.Empty), Tooltip: why.Length > 0 ? $"{name} · {why}" : name);
}
