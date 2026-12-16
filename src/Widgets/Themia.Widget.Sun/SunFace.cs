using Themia.App.Shell;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Sun;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-19860] The sun as one item on the bases (Thin row, Row, Tile; WR-25, WR-59): the sun glyph, what comes next (Sunrise or
/// Sunset) its title, that event's time its value, the one after it and the length of the day they bound its detail
/// ("Sunset 8:41 PM · 15h 12m daylight"); inside the polar circles, where nothing rises or sets, the day's length is the value
/// under "Daylight". The sun times family's kinds each show one time; this one says what is next and puts the rest beside it.
/// </summary>
public static class SunFace
{
    /// <summary>Its item's parts: the lead, the detail, the time; no bar, no controls.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: true, End: true, Bar: false, Note: false, Reading: true);

    /// <summary>The widest times of day a value is sized on, in either clock (WR-51: one value width).</summary>
    private static readonly TimeOnly[] WidestTimes = [new(12, 58), new(22, 58)];

    /// <summary>[S-19860] The base its item stands on, for one of the base styles; null for the arc and the day bar (their plot).</summary>
    public static ItemBase? BaseOf(SunStyle style) => style switch
    {
        SunStyle.ThinRow => ItemBase.Thin,
        SunStyle.Row => ItemBase.Row,
        SunStyle.Tile => ItemBase.Tile,
        _ => null,
    };

    /// <summary>[S-19860] An event's name: Sunrise, Sunset.</summary>
    public static string Name(Locale locale, SunEventKind kind)
        => Strings.Get(locale, kind == SunEventKind.Sunrise ? Str.WidgetUi_Sunrise : Str.WidgetUi_Sunset);

    /// <summary>[S-19860] A time of day in the language's clock, in <paramref name="zone"/>.</summary>
    public static string Clock(Locale locale, DateTimeOffset at, TimeZoneInfo zone)
        => LocaleFormat.Time(locale, TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime));

    /// <summary>The detail: the event after the next at its time, and the day's length.</summary>
    private static string Detail(Locale locale, string then, string daylight)
        => SunStr.Sun_Item_Detail.Format(locale, ("then", then), ("daylight", daylight));

    /// <summary>
    /// [S-19860] The one item at <paramref name="now"/> at the place: the next event its title and value; the one after it and
    /// the length of the daylight they bound (the next event's day) its detail. Polar day or night: "Daylight", "24h" or "0h".
    /// </summary>
    public static Item Item(Locale locale, DateTimeOffset now, double latitude, double longitude, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var lead = new ItemLead(Glyphs.Sun);
        if (SolarPosition.NextEvent(now, latitude, longitude) is not { } next)
        {
            var title = SunStr.Sun_Item_Daylight.Text(locale);
            var length = SkyText.Daylight(locale, SolarPosition.TimesFor(now, latitude, longitude));
            var polar = ReadoutRules.Split(length);
            return new Item("sun", title, lead, End: new ItemEnd(ItemEndKind.Reading, polar.Value, polar.Unit, ColourRole.TextPrimary), Tooltip: $"{title} {length}");
        }

        var name = Name(locale, next.Kind);
        var time = Clock(locale, next.At, zone);
        var (value, unit) = Split(time);

        // The event after it (a minute on, so never the same one) and the day the next one is on.
        var after = SolarPosition.NextEvent(next.At.AddMinutes(1), latitude, longitude);
        var then = after is { } a ? $"{Name(locale, a.Kind)} {Clock(locale, a.At, zone)}" : string.Empty;
        var daylight = SkyText.Daylight(locale, SolarPosition.TimesFor(next.At, latitude, longitude));
        var detail = then.Length > 0 ? Detail(locale, then, daylight) : SunStr.Sun_Item_DaylightOnly.Format(locale, ("daylight", daylight));
        return new Item("sun", name, lead, detail, new ItemEnd(ItemEndKind.Reading, value, unit, ColourRole.TextPrimary), Tooltip: $"{name} {time} · {detail}");
    }

    /// <summary>
    /// [S-19860] A time of day as the value draws it: the figures, and the meridiem after them as its unit with the space that
    /// stood between ("8:41 PM" is "8:41" and " PM", as the alarm's, [S-4628]); a 24-hour time is all value.
    /// </summary>
    public static (string Value, string Unit) Split(string time)
    {
        ArgumentNullException.ThrowIfNull(time);
        var space = time.LastIndexOfAny([' ', '\u00A0', '\u202F']);
        if (space <= 0 || space == time.Length - 1 || time[(space + 1)..].Any(char.IsDigit) || !char.IsDigit(time[space - 1]))
        {
            return (time, string.Empty);
        }

        return (time[..space], time[space..]);
    }

    /// <summary>[S-19860] The widest value it is sized on: the widest time of day in the language's clock.</summary>
    public static ReadoutText Worst(Locale locale)
    {
        var (value, unit) = Split(WidestTimes.Select(t => LocaleFormat.Time(locale, t)).MaxBy(HeroFit.Ems)!);
        return new ReadoutText(value, unit, LineUnder: true, OneReadout: true);
    }

    /// <summary>
    /// [S-19860] Its card on <paramref name="itemBase"/>: the base's own sizing (<see cref="BaseStyles.Sizing"/>) holding its
    /// widest title and detail whole (WR-10) and its widest time.
    /// </summary>
    public static WidgetSizing Sizing(ItemBase itemBase, Locale locale)
    {
        var widest = WidestTimes.Select(t => LocaleFormat.Time(locale, t)).MaxBy(HeroFit.Ems)!;
        var day = SkyText.Daylight(locale, new SunTimes(new DateTimeOffset(2026, 6, 21, 4, 2, 0, TimeSpan.Zero), new DateTimeOffset(2026, 6, 21, 22, 58, 0, TimeSpan.Zero), PolarState.None));
        string[] names = [Name(locale, SunEventKind.Sunrise), Name(locale, SunEventKind.Sunset), SunStr.Sun_Item_Daylight.Text(locale)];
        var details = names.Take(2).Select(n => Detail(locale, $"{n} {widest}", day));
        var worst = Worst(locale);

        // The row holds its detail whole; the thin row's one line and the tile carry the title alone (Detailed).
        var detailed = Detailed(itemBase);
        var lines = ItemLayout.WidestLine(detailed ? [.. names, .. details] : names);
        return BaseStyles.Sizing(itemBase, detailed ? Shape : Shape with { Subtitle = false }, lines, ItemLayout.ValueWidth(worst), new GaugeSpec(worst), whole: detailed);
    }

    /// <summary>
    /// [S-19860] Whether <paramref name="itemBase"/> draws the detail: the row alone. The thin row is one line; the tile's 110 cuts
    /// any of it (WR-10: held whole or not drawn).
    /// </summary>
    public static bool Detailed(ItemBase itemBase) => itemBase == ItemBase.Row;

    /// <summary>[S-19860] The item as <paramref name="itemBase"/> draws it, and its parts: without the detail where it has none.</summary>
    public static (Item Item, ItemShape Shape) On(ItemBase itemBase, Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return Detailed(itemBase) ? (item, Shape) : (item with { Subtitle = string.Empty }, Shape with { Subtitle = false });
    }
}
