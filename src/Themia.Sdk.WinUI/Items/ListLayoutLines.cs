using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-19927] A list widget's Layout tab (<see cref="WidgetMenuLines.StyleLines"/>), the same for every list (owner, 2026-12-22,
/// WR-122): under the page's own "List type" ([S-19926]) the lines of the kind of list held. A widget's own layout lines (its
/// details' card, a folder's columns and sort) it adds to the same lines after these.
/// </summary>
public static class ListLayoutLines
{
    /// <summary>
    /// A List: Density, Each item shows. A Horizontal list and a Grid: Item style, Item size (where they stand icon cells, else
    /// Each item shows). A Table: Columns, Column titles. A line stands only where <paramref name="config"/> holds its contract (<see cref="IListLayout"/>).
    /// </summary>
    /// <param name="parts">The parts the kind's items have, in its own order; null: a list without the item base's parts (<see cref="IItemParts"/>).</param>
    /// <param name="partName">The kind's word for a part; null for the base's.</param>
    public static void Add(WidgetMenuLines menu, IListLayout config, IReadOnlyList<ItemPart>? parts = null, Func<ItemPart, string>? partName = null)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        var lines = menu.StyleLines;
        var shows = parts is null ? null : config as IItemParts;
        if (config.StandsIcons() && config is IListIcons icons)
        {
            lines.Add(ItemMenuLines.IconLayout(menu, icons.IconLayout, value => icons.IconLayout = value));
            lines.Add(ItemMenuLines.IconSize(menu, icons.IconSize, value => icons.IconSize = value));
        }
        else if (config.ListKind == ItemStyle.Table)
        {
            if (shows is not null)
            {
                lines.Add(ItemMenuLines.Columns(menu, shows, parts!, partName));
            }

            if (config is IListTitles titles)
            {
                lines.Add(menu.Toggle(Glyphs.View, Str.Items_ColumnTitles.Text(), titles.ColumnTitles, on => titles.ColumnTitles = on));
            }
        }
        else if (config.ListKind is not null)
        {
            if (config is IListDensity { OffersDensity: true, HeldByStyle: false } dense)
            {
                lines.Add(KitMenuLines.Density(menu, dense));
            }

            if (shows is not null)
            {
                lines.Add(ItemMenuLines.Parts(menu, shows, parts!, partName));
            }
        }
    }
}
