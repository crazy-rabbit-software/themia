using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Clock;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-6026] The clock as one item on the bases (its Thin row, Row and Tile styles, [S-6025]), filled as a single metric's
/// (<c>MetricRules.Item</c>): the clock glyph its lead, what the reading is its title (the place of a clock of another zone,
/// "Local time" on this PC's own), its offset (and a zone this Windows does not resolve) its subtitle, the time its value with
/// the meridiem as its unit, the seconds as the clock's part says. The date is the Date widget's ([S-12805]). Pure.
/// </summary>
public static class ClockItem
{
    /// <summary>[S-6026] Its item's parts: the lead, the title with its subtitle, the time as a reading; no bar, no controls.</summary>
    public static ItemShape Shape { get; } = ItemShape.Device with { Bar = false, Even = false };

    /// <summary>[S-6026] The offsets its subtitle is sized on: the furthest from UTC either way, with minutes.</summary>
    private static readonly TimeSpan[] WidestOffsets = [new(12, 45, 0), new(-9, -30, 0)];

    /// <summary>[S-6026] What the reading is: the city of a clock of another zone, else "Local time".</summary>
    public static string Title(ClockConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        return ClockFormatter.Label(config) ?? ClockStr.Clock_LocalTime.Text(locale);
    }

    /// <summary>
    /// [S-6026] The line under the title: a zone this Windows does not resolve (WR-10: the item says why it tells local time) and
    /// the offset where the clock states one, " · " between; empty for neither.
    /// </summary>
    public static string Subtitle(DateTimeOffset utcNow, ClockConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        string?[] parts = [config.ZoneMissing ? ClockStr.Clock_ZoneMissing.Text(locale) : null, ClockFormatter.OffsetLine(utcNow, config, locale)];
        return string.Join(" · ", parts.Where(p => !string.IsNullOrEmpty(p)));
    }

    /// <summary>
    /// [S-6026] [S-14319] The widest value it is sized on (WR-51: one value width): the time with every figure an 8 in the
    /// language's digits, its seconds where it draws them, the language's wider meridiem as its unit in a 12-hour clock.
    /// </summary>
    public static ReadoutText Worst(ClockConfig config, Locale locale, bool use24Hour)
    {
        ArgumentNullException.ThrowIfNull(config);
        var unit = use24Hour ? string.Empty : " " + ClockFormatter.WidestMeridiem(locale);
        return new ReadoutText(ClockFormatter.Template(config, locale), unit, LineUnder: true, OneReadout: true);
    }

    /// <summary>
    /// [S-6026] Whether its item has its lead on <paramref name="itemBase"/>: always on a row; on the tile only where its widest time
    /// (<see cref="Worst"/>) fits the band beside it at the tile's smallest value step (<see cref="TileLayout.Fits"/>). A 12-hour
    /// time with its meridiem does not ("10:42 AM" was cut to "10:42..."), so there the glyph gives way and the time takes the
    /// band's whole width: the time is the widget, the glyph only says what it is, which its title says too. The item keeps its
    /// lead either way: [S-20700] the tile's other shapes have the room for it, and the least card has room for it alone.
    /// </summary>
    public static bool Lead(ClockConfig config, ItemBase itemBase, Locale locale, bool use24Hour)
        => itemBase != ItemBase.Tile || TileLayout.Fits(Worst(config, locale, use24Hour), lead: true);

    /// <summary>[S-6026] Its item's parts on <paramref name="itemBase"/>: <see cref="Shape"/>, its lead as <see cref="Lead"/> says of the base's own shape.</summary>
    public static ItemShape ShapeOn(ClockConfig config, ItemBase itemBase, Locale locale, bool use24Hour)
        => Shape with { Lead = Lead(config, itemBase, locale, use24Hour) };

    /// <summary>[S-6026] Its one item at <paramref name="utcNow"/> on <paramref name="itemBase"/>.</summary>
    public static Item Item(DateTimeOffset utcNow, ClockConfig config, ItemBase itemBase, Locale locale, bool use24Hour)
    {
        ArgumentNullException.ThrowIfNull(config);
        var reading = ClockFormatter.Read(utcNow, config, locale, use24Hour);
        var unit = reading.Meridiem is { Length: > 0 } meridiem ? " " + meridiem : string.Empty;
        var title = Title(config, locale);
        var subtitle = Subtitle(utcNow, config, locale);
        var tip = string.Join(" · ", new[] { title, reading.Time + unit, subtitle }.Where(s => s.Length > 0));
        return new Item(
            "clock",
            title,
            new ItemLead(Themia.App.Shell.Glyphs.Clock, ColourRole.TextPrimary),
            subtitle,
            ItemEnd.Reading(reading.Time, unit),
            Tooltip: tip);
    }

    /// <summary>
    /// [S-6026] The room its texts take, held whole (WR-10, WR-18): the title and its widest subtitle after it on the thin row's one
    /// line (8 apart, in its type), the wider of the two on the row's (Caption); the subtitle sized on the furthest offset its
    /// mode writes. Estimated in DIPs.
    /// </summary>
    public static double LineWidth(ClockConfig config, ItemBase itemBase, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        var title = HeroFit.Ems(Title(config, locale));
        var missing = config.ZoneMissing ? ClockStr.Clock_ZoneMissing.Text(locale) : null;
        IEnumerable<string?> offsets = config.OffsetMode == ClockOffsetMode.None
            ? [null]
            : WidestOffsets.Select(o => ClockFormatter.OffsetText(o, TimeSpan.Zero, config.OffsetMode, locale));
        var subtitle = offsets
            .Select(o => string.Join(" · ", new[] { missing, o }.Where(p => !string.IsNullOrEmpty(p))))
            .Select(HeroFit.Ems)
            .DefaultIfEmpty(0)
            .Max();
        return itemBase == ItemBase.Thin
            ? Math.Ceiling((title * FamilyType.Body.FontSize) + (subtitle > 0 ? FamilySpace.S2 + (subtitle * FamilyType.Body.FontSize) : 0))
            : Math.Ceiling(Math.Max(title * FamilyType.Body.FontSize, subtitle * FamilyType.Caption.FontSize));
    }

    /// <summary>
    /// [S-6027] Its card in a base style: the base's own (<see cref="BaseStyles.Sizing"/>: a thin row 30 and a row 60 tall, as
    /// wide as its texts and its widest time take, the tile 110 x 100 scaled as one), never one of the clock's.
    /// </summary>
    public static WidgetSizing Sizing(ClockConfig config, ItemBase itemBase, Locale locale, bool use24Hour)
    {
        ArgumentNullException.ThrowIfNull(config);
        var worst = Worst(config, locale, use24Hour);
        var line = itemBase == ItemBase.Tile ? 0 : LineWidth(config, itemBase, locale);
        return BaseStyles.Sizing(itemBase, Shape, line, ItemLayout.ValueWidth(worst), new Themia.Sdk.Bases.Gauge.GaugeSpec(worst), whole: line > 0);
    }
}
