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
/// [S-11120] [S-11121] The moon's two looks and their sizes. Disc: one item of the item base ([S-16957]; owner, 2026-12-08:
/// "Same anatomy as the device widgets: icon, name + detail line, big value right ... Fixed sizes, no giant icons"): the moon
/// drawn at its phase as its lead (its own picture), the kind's own name ("Moon") as its name, the phase's name and the next
/// full or new moon as its line, how
/// much of it is lit at its end and as its bar: the item base's one face. Phase month: a disc a day of the month holding now
/// on the card's grid, the month's name over it.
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
        var line = $"{MoonPhase.Label(locale, moon.Name)} · {Next(locale, MoonPhase.NextMajor(moment), zone)}";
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

    /// <summary>[S-11121] A day's cell on the month's grid, and its disc in it (the gap round it holds today's ring).</summary>
    public const double Pitch = FamilyShape.Row1;

    public const double Disc = Pitch - FamilySpace.S2;

    public const int Columns = 7;

    public const int Rows = 5;

    /// <summary>[S-11121] The discs of a full month at a new card's size on their pitch: 188 × 132, what its natural size is made for.</summary>
    public static SizeDip Grid => new(((Columns - 1) * Pitch) + Disc, ((Rows - 1) * Pitch) + Disc);

    /// <summary>[S-11121] The month's grid, its name over it: its width and height.</summary>
    public static SizeDip Month => new(Grid.Width, FamilyType.Caption.LineHeight + FamilySpace.S2 + Grid.Height);

    /// <summary>
    /// [S-15805] The month's day cells as the card's grid (WR-9, owner 2026-11-19: "the calendar does not follow this design
    /// philosophy"; WR-2, WR-3): seven columns across the whole <paramref name="width"/> and a line a week of the month's
    /// <paramref name="days"/> down the whole <paramref name="height"/>, every cell the same, touching; each holds its day's
    /// disc in the middle, the share of its cell a disc had of its 28 pitch (20), the gap round it today's ring's. Before, the
    /// discs stood on a fixed 28 pitch, centred: 275 DIP of a 900 card empty either side.
    /// </summary>
    public static MoonCells Cells(double width, double height, int days)
    {
        var rows = Math.Max(1, (Math.Max(1, days) + Columns - 1) / Columns);
        var cellWidth = double.IsFinite(width) && width > 0 ? width / Columns : 0;
        var cellHeight = double.IsFinite(height) && height > 0 ? height / rows : 0;
        var room = Math.Min(cellWidth, cellHeight);
        return new MoonCells(rows, cellWidth, cellHeight, room * Disc / Pitch, room);
    }

    /// <summary>[S-11121] The moon's sizing.</summary>
    public static WidgetSizing Sizing(MoonConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Style == MoonStyle.PhaseMonth)
        {
            // [S-15805] Down to where a cell's disc is the glyph floor (12, WR-14), the name over the cells kept.
            var natural = new SizeDip((2 * FamilySpace.Inset) + Month.Width, FamilySpace.ContentTop + Month.Height + FamilySpace.Inset);
            var room = Math.Ceiling(ScaleFloor.Glyph * Pitch / Disc);
            var least = new SizeDip(Columns * room, FamilySpace.ContentTop + FamilyType.Caption.LineHeight + (Rows * room));
            return WidgetSizing.Range(least, natural, natural);
        }

        // [S-11121] Disc: one item tall (the item base's one face), from the least that holds the moon, the line's start and
        // "100%" to a relaxed most.
        return ItemLayout.Face(Shape, ItemLayout.WidestLine(Lines(Strings.Current)), ItemLayout.ReadingWidth);
    }
}

/// <summary>[S-15805] The moon month's cells: its lines, a cell's width and height, the disc in it and today's ring round it.</summary>
public readonly record struct MoonCells(int Rows, double CellWidth, double CellHeight, double Disc, double Ring);
