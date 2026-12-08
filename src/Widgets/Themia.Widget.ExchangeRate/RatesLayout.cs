using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.ExchangeRate;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-5146] [S-11151] The rate as one item of the item base ([S-16957]; owner, 2026-12-08: "Same anatomy as the device widgets:
/// icon, name + detail line, big value right ... Fixed sizes, no giant icons"): the exchange glyph, the pair as its name
/// ("EUR per CHF"), the day's change as its line (Critical while the rate falls, [S-6706]; with no earlier day the day of the
/// rate), the rate the reading at its end. No bar: a rate is no share. No rate: the face stays, "--" and why.
/// </summary>
public static class RatesLayout
{
    /// <summary>The parts its item has.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End];

    /// <summary>[S-16957] What its face draws: the parts, the rate a reading at the end. The one place its item's shape is said.</summary>
    public static ItemShape Shape { get; } = ItemShape.Of(Parts, [], reading: true);

    /// <summary>[S-11151] The widest rate the widget prints at 28, for its least width.</summary>
    public static double EndWidth => Math.Ceiling(HeroFit.Ems("88,888.88") * FamilyType.Big28.FontSize);

    /// <summary>[S-11151] One item tall, from the least width that holds the pair, the change and the rate to a relaxed most.</summary>
    public static WidgetSizing Sizing() => ItemLayout.Face(Shape, ItemLayout.WidestLine([WorstChange]), EndWidth);

    /// <summary>The widest change the rate prints, in the language's figures.</summary>
    public static string WorstChange => RatesText.Change(88.88);

    /// <summary>[S-5146] The pair as the item's name: "EUR per CHF".</summary>
    public static string Pair(string baseCode, string quoteCode)
        => $"{quoteCode} {ExchangeRateStr.Online_Rates_PerBase.Format(("code", baseCode))}";

    /// <summary>
    /// [S-5146] The rate as its item: the change its line in its role (Critical while falling), else the rate's day
    /// (<paramref name="day"/>); <paramref name="then"/> a moment pointed at on a history ([S-11912]): that day's rate, the day
    /// its line.
    /// </summary>
    public static Item Item(PairRate rate, string day, (string Rate, string Caption)? then = null)
    {
        ArgumentNullException.ThrowIfNull(rate);
        var name = Pair(rate.Base, rate.Quote);
        var change = RatesText.Change(rate.ChangePercent);
        var line = then?.Caption ?? (change.Length > 0 ? change : day);
        var role = then is null && rate.ChangePercent < 0 ? ColourRole.Critical : ColourRole.TextSecondary;
        var value = then?.Rate ?? ExchangeRules.Format(rate.Rate);
        return new Item(
            "rate",
            name,
            new ItemLead(Glyphs.CurrencyExchange, ColourRole.TextPrimary),
            line,
            ItemEnd.Reading(value, string.Empty),
            Tooltip: $"{name} · {value} · {day}",
            SubtitleRole: role);
    }

    /// <summary>[S-12813] No rate: the pair's item, "--" and why (<paramref name="why"/>; empty while not set up).</summary>
    public static Item Nothing(string baseCode, string quoteCode, string why)
    {
        var name = Pair(baseCode, quoteCode);
        return new Item("rate", name, new ItemLead(Glyphs.CurrencyExchange, ColourRole.TextSecondary), why, ItemEnd.Reading("--", string.Empty), Tooltip: why.Length > 0 ? $"{name} · {why}" : name);
    }
}
