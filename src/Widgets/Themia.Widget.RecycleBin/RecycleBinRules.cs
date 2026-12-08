using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.RecycleBin;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-4862] [S-11201] The Recycle Bin as one item of the item base ([S-16957]; owner, 2026-12-08: "Same anatomy as the device
/// widgets: icon, name + detail line, big value right ... Fixed sizes, no giant icons"): the bin's glyph, its name, how many
/// items and how much ("37 items · 1.2 GB", "No items"), and Empty as the item's action at its end, drawn off while there is
/// nothing to empty. No bar: the bin has no share of anything.
/// </summary>
public static class RecycleBinLayout
{
    /// <summary>The parts its item has.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End];

    /// <summary>[S-16957] What its face draws: the parts and Empty at the end. The one place its item's shape is said.</summary>
    public static ItemShape Shape { get; } = ItemShape.Of(Parts, [], action: true);

    /// <summary>[S-11201] Empty's room at the item's end: the button with its words (the meeting's Join's).</summary>
    public const double EndWidth = 96;

    /// <summary>[S-11201] The widest line it says, for its least width.</summary>
    private static readonly string[] WidestLines = ["9,999 items · 1023 MB"];

    /// <summary>[S-11201] One item tall, 220..520 wide: the item base's one face (<see cref="ItemLayout.Face"/>).</summary>
    public static WidgetSizing Sizing() => ItemLayout.Face(Shape, ItemLayout.WidestLine(WidestLines), EndWidth);

    /// <summary>[S-4861] "12 items" / "No items", in <paramref name="locale"/>; null before the first answer.</summary>
    public static string? CountText(Locale locale, RecycleBinState? state)
        => state switch
        {
            null => null,
            { IsEmpty: true } => RecycleBinStr.RecycleBin_IsEmpty.Text(locale),
            { } bin => RecycleBinStr.RecycleBin_Items.Plural(locale, bin.Items),
        };

    /// <summary>[S-4861] The item's line: "37 items · 1.2 GB", "No items" when empty, "Loading…" before the first answer.</summary>
    public static string Line(Locale locale, RecycleBinState? state)
        => state switch
        {
            null => Strings.Get(locale, Str.Common_Loading),
            { IsEmpty: true } bin => CountText(locale, bin)!,
            { } bin => $"{CountText(locale, bin)} · {Formatting.Bytes(locale, bin.Bytes)}",
        };

    /// <summary>[S-4862] The bin as its item: Empty pressable only while <see cref="RecycleBinState.CanEmpty"/> says so.</summary>
    public static Item Item(Locale locale, RecycleBinState? state, bool emptying)
    {
        var name = RecycleBinStr.WidgetsC_Location_RecycleBin.Text(locale);
        return new Item(
            "recycleBin",
            name,
            new ItemLead(Glyphs.RecycleBin, state is null ? ColourRole.TextSecondary : ColourRole.TextPrimary),
            Line(locale, state),
            ItemEnd.Action(RecycleBinStr.RecycleBin_Empty.Text(locale), Glyphs.RecycleBin, RecycleBinState.CanEmpty(state, emptying)),
            Tooltip: RecycleBinState.Tooltip(locale, name, state));
    }
}
