using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-16637] [S-16957] One item's widget face (a Drive, a USB stick, a network drive, a Bluetooth device, a Meeting, a Contact): the
/// item itself ([S-16631]; owner, 2026-11-23: "from left to right: icon, then title and subtitle, then right aligned
/// percentage, under all of them the progress bar"), one item of its list's one size from the card's top edge, its card
/// one item tall (<see cref="ItemLayout.Face"/>), so an item looks the same alone as in its list. [S-18645] Drawn in its
/// <see cref="Base"/> (the row item by default, the thin row item, the column item: <see cref="ItemBases"/>), the very item a
/// list of that base draws. A part it has none of, or the user left out, takes no room and is not drawn ([S-16670]). The card
/// lights it under the pointer (its view's <c>OpensLight</c>): the list's own light is off. The end's button (Join) is the
/// list's (<see cref="List"/>).
/// </summary>
public sealed partial class ItemFace : Grid
{
    public ItemFace(IWidgetHost host)
    {
        List = new ItemList(host) { LightsItems = false };
        Children.Add(List);
    }

    /// <summary>The one-item list: its end's action, its lead's own picture.</summary>
    public ItemList List { get; }

    /// <summary>
    /// [S-18645] The base the item is drawn in: its list's arrangement of that base ([S-18647] the narrow column item's the Row
    /// list on its own narrow column).
    /// </summary>
    public ItemBase Base
    {
        get => List.Arrangement == ItemStyle.RowList && List.Cells.AcrossWidth is not null ? ItemBase.NarrowColumn : ItemBases.Of(List.Arrangement) ?? ItemBase.Row;
        set => InBase(List, value);
    }

    /// <summary>[S-18645] [S-18647] Lay <paramref name="list"/>'s items in <paramref name="itemBase"/>: its arrangement and cells.</summary>
    public static void InBase(ItemList list, ItemBase itemBase)
    {
        ArgumentNullException.ThrowIfNull(list);
        list.Cells = ItemBases.Cells(itemBase);
        list.Arrangement = ItemBases.Style(itemBase);
    }

    /// <summary>[S-18647] <paramref name="draw"/> without the parts <paramref name="itemBase"/> leaves out of a single item.</summary>
    public static ItemDraw Drawn(ItemBase itemBase, ItemDraw draw)
    {
        ArgumentNullException.ThrowIfNull(draw);
        var leftOut = ItemBases.LeavesOut(itemBase);
        return leftOut.Count == 0 ? draw : draw with { Hidden = [.. draw.Hidden.Union(leftOut)], Shape = ItemBases.Drawn(itemBase, draw.Shape) };
    }

    /// <summary>
    /// [S-16637] Show <paramref name="item"/> without the parts <paramref name="draw"/> leaves out, nor those its base leaves out
    /// ([S-18647]: the narrow column's subtitle and note).
    /// </summary>
    public void Show(Item item, ItemDraw draw)
    {
        ArgumentNullException.ThrowIfNull(item);
        List.Show([item], Drawn(Base, draw));
    }

    /// <summary>The card's box: the item stands from its top edge.</summary>
    public void Size(WidgetArea area) => List.Size(area);
}
