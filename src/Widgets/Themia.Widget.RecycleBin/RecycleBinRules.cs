using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.RecycleBin;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-4862] [S-11201] The Recycle Bin as one item of the item base ([S-16957]; owner, 2026-12-08, of the single readings, the
/// Recycle Bin among them: "Same anatomy as the device widgets: icon, name + detail line, big value right ... Fixed sizes, no
/// giant icons"): the bin's glyph, its name, how many items ("37 items", "No items") and how much it holds as the reading at
/// its end ("1.2 GB"). Empty is the card menu's ([S-4863]): the item's end holds one thing, and that is the value. No bar: the
/// bin has no share of anything.
/// </summary>
public static class RecycleBinLayout
{
    /// <summary>The parts its item has.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End];

    /// <summary>[S-16957] What its face draws: the parts and the size a reading at the end. The one place its item's shape is said.</summary>
    public static ItemShape Shape { get; } = ItemShape.Of(Parts, [], reading: true);

    /// <summary>[S-11201] The size's room at the item's end: the widest value it writes ("1023 MB").</summary>
    public static double EndWidth => ItemLayout.ValueWidth(new ReadoutText("1023", "MB"));

    /// <summary>[S-11201] The widest line it says, for its least width.</summary>
    private static readonly string[] WidestLines = ["9,999 items"];

    /// <summary>[S-11201] One item tall, 220..520 wide: the item base's one face (<see cref="ItemLayout.Face"/>).</summary>
    public static WidgetSizing Sizing(Themia.Sdk.Bases.ItemBase itemBase = Themia.Sdk.Bases.ItemBase.Row) => Themia.Sdk.Bases.ItemBases.Face(itemBase, Shape, ItemLayout.WidestLine(WidestLines), EndWidth);

    /// <summary>[S-4861] "12 items" / "No items", in <paramref name="locale"/>; null before the first answer.</summary>
    public static string? CountText(Locale locale, RecycleBinState? state)
        => state switch
        {
            null => null,
            { IsEmpty: true } => RecycleBinStr.RecycleBin_IsEmpty.Text(locale),
            { } bin => RecycleBinStr.RecycleBin_Items.Plural(locale, bin.Items),
        };

    /// <summary>[S-4861] The item's line: "37 items", "No items" when empty, "Loading…" before the first answer.</summary>
    public static string Line(Locale locale, RecycleBinState? state)
        => CountText(locale, state) ?? Strings.Get(locale, Str.Common_Loading);

    /// <summary>[S-4861] The size as the reading at the item's end ("1.2" "GB", "0" "B" when empty); "--" before the first answer.</summary>
    public static ItemEnd Size(Locale locale, RecycleBinState? state)
    {
        if (state is not { } bin)
        {
            return ItemEnd.Reading("--", string.Empty);
        }

        var split = ReadoutRules.Split(Formatting.Bytes(locale, bin.Bytes));
        return ItemEnd.Reading(split.Value, split.Unit);
    }

    /// <summary>[S-4862] The bin as its item: its count the line, its size the value at the end.</summary>
    public static Item Item(Locale locale, RecycleBinState? state)
    {
        var name = RecycleBinStr.WidgetsC_Location_RecycleBin.Text(locale);
        return new Item(
            "recycleBin",
            name,
            new ItemLead(Glyphs.RecycleBin, state is null ? ColourRole.TextSecondary : ColourRole.TextPrimary),
            Line(locale, state),
            Size(locale, state),
            Tooltip: RecycleBinState.Tooltip(locale, name, state));
    }
}
