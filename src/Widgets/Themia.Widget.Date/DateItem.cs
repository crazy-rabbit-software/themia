using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-10806] Today as one item on the bases (the date's Thin row, Row and Tile styles, [S-10805]), filled as the page is
/// ([S-10801]) and as a single metric's item (<c>MetricRules.Item</c>): the calendar glyph its lead, the weekday its title, the
/// month its subtitle, the day of the month its value; the whole date its tooltip. Pure.
/// </summary>
public static class DateItem
{
    /// <summary>[S-10806] Its item's parts: the lead, the title with its subtitle, the day as a reading; no bar, no controls.</summary>
    public static ItemShape Shape { get; } = ItemShape.Device with { Bar = false, Even = false };

    /// <summary>[S-10806] [S-15804] The widest value it is sized on (WR-51): the language's widest day of the month.</summary>
    public static ReadoutText Worst(Locale locale) => new(DateLayout.HeldPage(locale).Number, OneReadout: true);

    /// <summary>[S-10806] The item of <paramref name="day"/>: its weekday, its month, its number, the whole date as its tooltip.</summary>
    public static Item Item(Locale locale, DateOnly day)
    {
        var (weekday, number, month) = DateLayout.Page(locale, day);
        return new Item(
            "date",
            weekday,
            new ItemLead(Themia.App.Shell.Glyphs.Calendar, ColourRole.TextPrimary),
            month,
            ItemEnd.Reading(number, string.Empty),
            Tooltip: DateLayout.Full(locale, day));
    }

    /// <summary>
    /// [S-10806] [S-15804] The room its texts take, held whole (WR-10, WR-18) on the language's widest weekday and month: the
    /// month after the weekday on the thin row's one line (8 apart, in its type), the wider of the two on the row's (the month on
    /// Caption). Estimated in DIPs.
    /// </summary>
    public static double LineWidth(ItemBase itemBase, Locale locale)
    {
        var held = DateLayout.HeldPage(locale);
        var weekday = HeroFit.Ems(held.Weekday) * FamilyType.Body.FontSize;
        var month = HeroFit.Ems(held.Month);
        return itemBase == ItemBase.Thin
            ? Math.Ceiling(weekday + FamilySpace.S2 + (month * FamilyType.Body.FontSize))
            : Math.Ceiling(Math.Max(weekday, month * FamilyType.Caption.FontSize));
    }

    /// <summary>
    /// [S-10805] Its card in a base style: the base's own (<see cref="BaseStyles.Sizing"/>: a thin row 30 and a row 60 tall, as
    /// wide as its texts and its widest day take, the tile 110 x 100 scaled as one), never one of the date's.
    /// </summary>
    public static WidgetSizing Sizing(ItemBase itemBase, Locale locale)
    {
        var worst = Worst(locale);
        var line = itemBase == ItemBase.Tile ? 0 : LineWidth(itemBase, locale);
        return BaseStyles.Sizing(itemBase, Shape, line, ItemLayout.ValueWidth(worst), new Themia.Sdk.Bases.Gauge.GaugeSpec(worst), whole: line > 0);
    }
}
