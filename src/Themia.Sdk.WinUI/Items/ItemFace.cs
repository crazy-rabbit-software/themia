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
/// <see cref="Base"/> (the row item by default, the thin row item, the tile: <see cref="ItemBases"/>), the very item a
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

    /// <summary>[S-18645] The base the item is drawn in: its list's arrangement of that base.</summary>
    public ItemBase Base => ItemBases.Of(List.Arrangement) ?? ItemBase.Row;

    /// <summary>[S-18645] [S-18649] Draw the item as <paramref name="config"/> says: in its base, a tile's value at its kind's one size.</summary>
    public void In(IItemBase config) => InBase(List, config);

    /// <summary>
    /// [S-18645] Lay <paramref name="list"/>'s items in <paramref name="config"/>'s base: its arrangement; [S-18649] a tile's value
    /// at the one size its kind's widest value fits (WR-51); [S-18685] its tiles scaled as one to the card (WR-60).
    /// </summary>
    public static void InBase(ItemList list, IItemBase config)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(config);
        list.Arrangement = ItemBases.Style(config.Base);

        // [S-18685] WR-60: the item alone, so a tile scales as one to its card.
        list.Alone = true;
        list.TileWidest = config.TileWidest(Themia.Core.Localization.Strings.Current);
    }

    /// <summary>[S-16637] Show <paramref name="item"/> without the parts <paramref name="draw"/> leaves out.</summary>
    public void Show(Item item, ItemDraw draw)
    {
        ArgumentNullException.ThrowIfNull(item);
        List.Show([item], draw);
    }

    /// <summary>The card's box: the item stands from its top edge.</summary>
    public void Size(WidgetArea area) => List.Size(area);
}
