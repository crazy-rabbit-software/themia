using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-19925] A widget that lists items, whatever draws them (the item base, the kit's rows, a view of its own): its page's
/// Layout tab is a list's (owner, 2026-12-22, WR-122: "now go ahead and apply this to all the other list widgets as well."):
/// the dropdown "List type" in place of the picture cards ([S-19926]), then the lines of the kind held
/// (<c>ListLayoutLines.Add</c>, [S-19927]). What a kind of list can be set to it says by the other contracts it holds:
/// <see cref="IListDensity"/>, <see cref="IListIcons"/>, <see cref="IItemParts"/>, <see cref="IListTitles"/>; a contract it does
/// not hold has no line. An item base list holds them all: <see cref="IItemListLayout"/>.
/// </summary>
public interface IListLayout
{
    /// <summary>
    /// The kind of list it draws now, in the item base's words: <see cref="ItemStyle.List"/>, <see cref="ItemStyle.RowList"/>
    /// (the Horizontal list), <see cref="ItemStyle.Grid"/> or <see cref="ItemStyle.Table"/>; null while its style is no list
    /// (the forecast's curve). A widget of one kind, rows, says nothing.
    /// </summary>
    ItemStyle? ListKind => ItemStyle.List;

    /// <summary>[S-16953] Its items' own cells where its kind stands no icon cells (a kind's own column or tile); the base's unless it has one.</summary>
    ItemCells BaseCells => ItemCells.Base;
}

/// <summary>
/// [S-19901] [S-19902] A list whose Grid and Horizontal list stand their items as desktop icons (<see cref="ItemCells.Icons"/>):
/// how the name stands by the icon and how large it is, the widget's own and never the desktop's.
/// </summary>
public interface IListIcons
{
    /// <summary>The line "Item style": the name below the icon, beside it, or the icon alone.</summary>
    DesktopIconLayout IconLayout { get; set; }

    /// <summary>
    /// [S-22482] The item styles it offers, in the line's order; all three unless the kind says fewer: one whose icon alone says nothing (a drive, a
    /// network adapter, a process) leaves the icon alone out.
    /// </summary>
    IReadOnlyList<DesktopIconLayout> IconLayouts => ListLayouts.IconLayouts;

    /// <summary>The line "Item size": Small, Medium or Large.</summary>
    DesktopIconSize IconSize { get; set; }

    /// <summary>Whether the kind held stands icon cells (a kind with cells of its own says no); asked of a Grid and a Horizontal list only.</summary>
    bool OffersIcons => true;

    /// <summary>[S-19941] Whether its icon cells show the items' value under the name: a kind whose items carry one (a drive's share, a battery, a process's load) says yes.</summary>
    bool ShowsValue => false;
}

/// <summary>[S-16952] A list whose table has column titles over its rows, or none.</summary>
public interface IListTitles
{
    bool ColumnTitles { get; set; }
}

/// <summary>
/// [S-19925] A list on the item base with the kinds of list as its style: the one shape such a config has. It stores
/// <see cref="Style"/>, its density, its item style and size, its column titles and its parts; what follows from them
/// (the arrangement drawn, whether the density is offered, the style registry's members) is here, the cells in
/// <see cref="ListLayouts"/>. [S-19929] It stores no rows and has one face an item: its card decides how many are seen.
/// </summary>
public interface IItemListLayout : IItemList, IListLayout, IListDensity, IListIcons, IStyled
{
    /// <summary>The kind of list, stored as <c>"style"</c>: one of <see cref="Kinds"/>.</summary>
    ItemStyle Style { get; set; }

    /// <summary>[S-19926] The kinds it offers, a new widget's first; all four unless it says fewer.</summary>
    IReadOnlyList<StyleOption> Kinds => ItemStyles.Kinds;

    /// <summary>[S-19929] Five on a new card unless the kind says otherwise.</summary>
    int IKitRows.Rows => 5;

    bool IKitRows.OffersLines => false;

    int IKitRows.Lines
    {
        get => 1;
        set
        {
            // ignore: an item has its one face; the page offers no lines.
        }
    }

    /// <summary>[S-21607] The kind of list it draws: the stored one where it offers it, else the nearest (<see cref="ListLayouts.Nearest"/>).</summary>
    ItemStyle Kind => ListLayouts.Nearest(Kinds, Style);

    ItemStyle? IListLayout.ListKind => ItemDensities.IsRow(Kind) ? ItemStyle.List : Kind;

    IReadOnlyList<StyleOption> IStyled.Styles => Kinds;

    int IStyled.StyleValue
    {
        get => (int)Kind;
        set => Style = (ItemStyle)value;
    }

    ItemStyle IItemList.Arrangement => ListLayouts.Arrangement(Kind, this.Drawn());

    bool IListDensity.OffersDensity => Kind == ItemStyle.List;
}

/// <summary>[S-19925] What a list's stored layout draws, and its repair: one rule for every list widget.</summary>
public static class ListLayouts
{
    /// <summary>[S-19902] Every item style, in the line's order: what a kind offers unless it says fewer (<see cref="IListIcons.IconLayouts"/>).</summary>
    public static IReadOnlyList<DesktopIconLayout> IconLayouts { get; } = [DesktopIconLayout.Below, DesktopIconLayout.Beside, DesktopIconLayout.IconOnly];

    /// <summary>
    /// [S-21607] The kind of list drawn for a <paramref name="stored"/> one that is not among <paramref name="kinds"/>: a Horizontal list reads as the
    /// Grid where there is one, everything else as the List. What is no kind of list at all stays what it is, so the load repairs it.
    /// </summary>
    public static ItemStyle Nearest(IReadOnlyList<StyleOption> kinds, ItemStyle stored)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        bool Has(ItemStyle kind) => kinds.Any(k => k.Value == (int)kind);
        return Has(stored) || stored is not (ItemStyle.List or ItemStyle.RowList or ItemStyle.Grid or ItemStyle.Table) ? stored
            : stored == ItemStyle.RowList && Has(ItemStyle.Grid) ? ItemStyle.Grid
            : Has(ItemStyle.List) ? ItemStyle.List : (ItemStyle)kinds[0].Value;
    }

    /// <summary>The item base's arrangement of a <paramref name="kind"/> of list: a List's is its density's (<see cref="ItemDensities.Style"/>), every other its own.</summary>
    public static ItemStyle Arrangement(ItemStyle kind, ItemDensity density) => kind == ItemStyle.List ? ItemDensities.Style(density) : kind;

    /// <summary>[S-19900] Whether its items stand in desktop icon cells now: a Grid or a Horizontal list whose kind has them.</summary>
    public static bool StandsIcons(this IListLayout config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.ListKind is ItemStyle.Grid or ItemStyle.RowList && config is IListIcons { OffersIcons: true };
    }

    /// <summary>The cells its items stand in: the icon cells at its item size and style (<see cref="StandsIcons"/>), else its own (<see cref="IListLayout.BaseCells"/>).</summary>
    public static ItemCells Cells(this IListLayout config)
        => config.StandsIcons() && config is IListIcons icons ? ItemCells.Icons(icons.IconSize, icons.IconLayout, icons.ShowsValue) : config.BaseCells;

    /// <summary>
    /// [S-19928] The stored layout made whole, a note each: a density, item style or item size this build does not know is a new
    /// widget's (<paramref name="density"/>, the name below, Medium); on the item base its shared keys too (<see cref="ItemOrder.Repair"/>), its head's where it has one (<see cref="Themia.Sdk.Bases.Head.RollUps.Repair"/>). The kind of list is the style registry's to repair ([S-6004]).
    /// </summary>
    public static IReadOnlyList<string> Repair(IListLayout config, string kind, ItemDensity density = ItemDensity.Dense)
    {
        ArgumentNullException.ThrowIfNull(config);
        var notes = new List<string>();
        if (config is IListDensity dense && !Enum.IsDefined(dense.Density))
        {
            notes.Add($"{kind}: density {(int)dense.Density} is unknown; using {density}");
            dense.Density = density;
        }

        if (config is IListIcons icons)
        {
            // [S-22482] One this build does not know, or one the kind no longer offers: the name below, or the kind's first where it has none.
            if (!icons.IconLayouts.Contains(icons.IconLayout))
            {
                var successor = icons.IconLayouts.Contains(DesktopIconLayout.Below) ? DesktopIconLayout.Below : icons.IconLayouts[0];
                notes.Add(Enum.IsDefined(icons.IconLayout)
                    ? $"{kind}: item style {icons.IconLayout} retired; using {successor}"
                    : $"{kind}: item style {(int)icons.IconLayout} is unknown; using {successor}");
                icons.IconLayout = successor;
            }

            if (!Enum.IsDefined(icons.IconSize))
            {
                notes.Add($"{kind}: item size {(int)icons.IconSize} is unknown; using {DesktopIconSize.Medium}");
                icons.IconSize = DesktopIconSize.Medium;
            }
        }

        if (config is IItemList list)
        {
            notes.AddRange(ItemOrder.Repair(list, kind));
        }

        // [S-20160] Its head's own values, of every list that has one.
        if (config is IHeaded headed)
        {
            notes.AddRange(Themia.Sdk.Bases.Head.RollUps.Repair(headed, kind));
        }

        return notes;
    }
}
