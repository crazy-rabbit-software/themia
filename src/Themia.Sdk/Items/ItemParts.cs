using Themia.Core.Localization;
using Themia.Sdk.Parts;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-19007] The item base's part table: the base's words for each part (a kind may say its own on its checklist: a device's
/// end is its "Percentage") and its group. The item lists show their parts in one reorderable checklist
/// (<c>ItemMenuLines.Parts</c>), not in group cards, so the group only places a part for a kind that ever draws them as cards.
/// An item list may leave every part out: the table then shows its title (<see cref="ItemOrder.Shown"/>).
/// </summary>
public sealed class ItemParts : IPartTable<ItemPart>
{
    private ItemParts()
    {
    }

    /// <summary>
    /// [S-20370] The parts of <paramref name="offered"/> the item draws as <paramref name="config"/> has it now, so the ones its page
    /// offers: no Bar in the one-line row (a list's Compact density, the thin row), which draws none
    /// (<see cref="ItemLayout.DrawsBar"/>). What is stored of the bar stays for when it is drawn again.
    /// </summary>
    public static IReadOnlyList<ItemPart> Drawn(IReadOnlyList<ItemPart> offered, IItemParts config)
    {
        ArgumentNullException.ThrowIfNull(offered);
        var bar = ItemLayout.DrawsBar(Arrangement(config));
        return [.. offered.Where(part => bar || part != ItemPart.Bar)];
    }

    /// <summary>The arrangement the item stands in now: a list's, a single item's base's, else the row item's.</summary>
    private static ItemStyle Arrangement(IItemParts config) => config switch
    {
        IItemList list => list.Arrangement,
        IListLayout { ListKind: { } kind } and IListDensity dense => ListLayouts.Arrangement(kind, dense.Drawn()),
        Themia.Sdk.Bases.IItemBase { OnBase: { } itemBase } => Themia.Sdk.Bases.ItemBases.Style(itemBase),
        _ => ItemStyle.List,
    };

    public static PartGroup Group(ItemPart part) => part switch
    {
        ItemPart.Lead => PartGroup.Content,
        ItemPart.Title => PartGroup.Content,
        ItemPart.Subtitle => PartGroup.Details,
        ItemPart.End => PartGroup.Details,
        ItemPart.Bar => PartGroup.Progress,
        ItemPart.Note => PartGroup.Details,
    };

    public static string Name(ItemPart part) => (part switch
    {
        ItemPart.Lead => Str.Items_Part_Lead,
        ItemPart.Title => Str.Items_Part_Title,
        ItemPart.Subtitle => Str.Items_Part_Subtitle,
        ItemPart.End => Str.Items_Part_End,
        ItemPart.Bar => Str.Items_Part_Bar,
        ItemPart.Note => Str.Items_Part_Note,
    }).Text();
}
