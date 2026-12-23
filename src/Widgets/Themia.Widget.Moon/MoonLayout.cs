using Themia.App.Shell;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Moon;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-11120] [S-11121] The moon's look and its size: one item of the item base ([S-16957]; owner, 2026-12-08:
/// "Same anatomy as the device widgets: icon, name + detail line, big value right ... Fixed sizes, no giant icons"): the moon
/// drawn at its phase as its lead (its own picture), the kind's own name ("Moon") as its name, the phase's name and the next
/// full or new moon as its line, how
/// much of it is lit at its end and as its bar: the item base's one face.
/// </summary>
public static class MoonLayout
{
    /// <summary>The parts the Disc style's item has.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End, ItemPart.Bar];

    /// <summary>[S-11120] [S-17730] Where the lit share's bar lies: under the value at the item's end.</summary>
    public const ItemBarAt BarAt = ItemBarAt.Value;

    /// <summary>[S-16957] What the Disc style's face draws: the parts, the share a reading at the end, its bar.</summary>
    public static ItemShape Shape { get; } = ItemShape.Of(Parts, [], reading: true, barAt: BarAt);

    /// <summary>[S-11120] The lead's key: the moon is the widget's own picture (<see cref="ItemLead.Key"/>), not a glyph.</summary>
    public const string LeadKey = "moon";

    /// <summary>[S-11120] The line: the next full or new moon and its day ("Full moon · Dec 4"), that day in <paramref name="zone"/>.</summary>
    public static string Next(Locale locale, MoonEvent next, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(next.At, zone).DateTime);
        return $"{MoonPhase.Label(locale, next.Name)} · {LocaleFormat.Date(locale, day, DateStyle.MonthDay)}";
    }

    /// <summary>[S-20780] The next event after <paramref name="now"/>'s name: its day alone where the phase is called the same already.</summary>
    public static string Upcoming(Locale locale, MoonPhaseName now, MoonEvent next, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return next.Name != now ? Next(locale, next, zone)
            : LocaleFormat.Date(locale, DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(next.At, zone).DateTime), DateStyle.MonthDay);
    }

    /// <summary>[S-11120] The item's title: the kind's own name ("Moon") in <paramref name="locale"/>.</summary>
    public static string Title(Locale locale) => MoonStr.WidgetsC_Moon_Label.Text(locale);

    /// <summary>
    /// [S-11120] The moon at <paramref name="moment"/> as the Disc style's item: the kind's own name over its phase's name and
    /// the next full or new moon, how much is lit (end and bar). The picture is the view's (<see cref="LeadKey"/>); the glyph
    /// stands until it draws.
    /// </summary>
    public static Item Item(Locale locale, DateTimeOffset moment, TimeZoneInfo zone)
    {
        var moon = MoonPhase.At(moment);
        var title = Title(locale);
        var line = $"{MoonPhase.Label(locale, moon.Name)} · {Upcoming(locale, moon.Name, MoonPhase.NextMajor(moment), zone)}";
        var end = ItemEnd.Percent(locale, moon.Illumination);
        return new Item(
            "moon",
            title,
            new ItemLead(Glyphs.Moon, ColourRole.TextPrimary, Key: LeadKey),
            line,
            end,
            new ItemBar(Math.Clamp(moon.Illumination, 0, 1)),
            Tooltip: $"{title} · {end.Value}{end.Unit} · {line}");
    }

    /// <summary>[S-11121] The widest line the item says: the longest phase before the longer of the two events on the longest day's figures.</summary>
    private static IEnumerable<string> Lines(Locale locale)
    {
        var day = LocaleFormat.Date(locale, new DateOnly(2026, 9, 28), DateStyle.MonthDay);
        return from phase in Enum.GetValues<MoonPhaseName>()
               from next in new[] { MoonPhaseName.FullMoon, MoonPhaseName.NewMoon }
               select $"{MoonPhase.Label(locale, phase)} · {MoonPhase.Label(locale, next)} · {day}";
    }

    /// <summary>[S-11121] The moon's sizing.</summary>
    public static WidgetSizing Sizing(MoonConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        // [S-11121] One item tall (the item base's one face), a new card holding the moon, the line's start and "100%".
        return ItemLayout.Face(Shape, ItemLayout.WidestLine(Lines(Strings.Current)), ItemLayout.ReadingWidth);
    }
}
