using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>[S-16671] One item a list's checklist names: its id, its name, its glyph.</summary>
public readonly record struct ItemChoice(string Id, string Name, string Glyph);

/// <summary>
/// [S-16671]..[S-16673] [S-16950]..[S-16952] An item widget's lines, the same for every kind on the item base ([S-16636]; owner,
/// 2026-11-23: "order and which items are shown should be combined. settings of elements that are shown should be all
/// grouped together under a section. gap between items should be settable as blocks, from 0 to x blocks."; "Table
/// columns: You pick and order"): one reorderable checklist of the items where the user picks them (drives, devices), the
/// parts an item shows as one reorderable checklist in one section (a table's columns in that
/// order), the gap in grid blocks (not in a table), a table's column titles, and how many rows a new card stands.
/// </summary>
public static class ItemMenuLines
{
    /// <summary>[S-16672] A device item's words for its parts: its end is its "Percentage".</summary>
    public static string DevicePartName(ItemPart part) => part == ItemPart.End ? Str.Items_Part_Reading.Text() : ItemParts.Name(part);

    /// <param name="offered">The parts the kind's items have, in its own order.</param>
    /// <param name="choices">Every item of the kind there now, hidden ones too, in its own order; null where the items are data, not picked (mail, meetings).</param>
    /// <param name="name">The kind's word for a part; null for the base's (<see cref="ItemParts.Name"/>).</param>
    public static void List<TConfig>(WidgetMenuLines menu, TConfig config, IReadOnlyList<ItemPart> offered, IReadOnlyList<ItemChoice>? choices = null, Func<ItemPart, string>? name = null)
        where TConfig : IItemList
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(offered);

        if (choices is not null && config is IItemChoice chosen)
        {
            menu.Lines.Add(Checklist(menu, chosen, choices));
        }

        menu.Lines.Add(Parts(menu, config, offered, name));
        menu.Lines.Add(SettingsLine.Separator);
        if (ItemLayout.TakesGap(config.Arrangement))
        {
            menu.Lines.Add(Gap(menu, config.Gap, value => config.Gap = value));
        }
        else
        {
            menu.Lines.Add(menu.Toggle(Glyphs.View, Str.Items_ColumnTitles.Text(), config.ColumnTitles, on => config.ColumnTitles = on));
        }

        menu.Lines.AddRange(KitMenuLines.Rows(menu, config));
    }

    /// <summary>
    /// [S-16671] The items of the kind as one list in the list's order: each its name with its box at its end (ticked: shown;
    /// empty: left out), dragged up and down (or Ctrl+Up/Down) to order them; an item not there keeps its place.
    /// </summary>
    public static SettingsLine Checklist(WidgetMenuLines menu, IItemChoice config, IReadOnlyList<ItemChoice> items)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(items);

        var ordered = ItemOrder.Ordered(items, d => d.Id, config.Order);
        var ids = ordered.Select(d => d.Id).ToList();
        void Move(int from, int to)
        {
            if (from < 0 || from >= ids.Count || to < 0 || to >= ids.Count || from == to)
            {
                return;
            }

            var id = ids[from];
            ids.RemoveAt(from);
            ids.Insert(to, id);
            config.Order = ItemOrder.Reordered(config.Order, ids);
        }

        var lines = new List<SettingsLine>(ordered.Count);
        for (var i = 0; i < ordered.Count; i++)
        {
            var item = ordered[i];
            var shown = !config.Hidden.Contains(item.Id, StringComparer.OrdinalIgnoreCase);
            var flip = menu.Command(null, item.Name, () =>
            {
                config.Hidden.RemoveAll(h => string.Equals(h, item.Id, StringComparison.OrdinalIgnoreCase));
                if (shown)
                {
                    config.Hidden.Add(item.Id);
                }
            });
            var moved = new Action<int, int>((from, to) => menu.Command(null, item.Name, () => Move(from, to)).Run());
            lines.Add(new SettingsItem(item.Id, item.Name, item.Glyph,
            [
                new SettingsTool("show", shown ? Glyphs.Checked : Glyphs.Unchecked, Str.Items_Show.Text(), SettingsToolKey.None) { Run = flip.Run },
            ])
            {
                Order = new SettingsOrder(i, ordered.Count, moved),
            });
        }

        if (lines.Count == 0)
        {
            lines.Add(WidgetMenuLines.Note(Str.Items_None.Text()));
        }

        return WidgetMenuLines.Submenu(Glyphs.View, Str.Items_Shown.Text(), lines);
    }

    /// <summary>
    /// [S-16672] [S-16950] The parts an item shows, together in one section: the kind's parts as one checklist in the parts' order
    /// (ticked shown; dragged or Ctrl+Up/Down to order them: a table's columns). A part left out takes no room and is not
    /// drawn. A kind's own pieces beside the slots are its details, on the Style tab's cards ([S-19010]), never lines here.
    /// </summary>
    /// <param name="title">The checklist's own words; null for "Each item shows" (a table's: <see cref="Columns"/>).</param>
    public static SettingsLine Parts(WidgetMenuLines menu, IItemParts config, IReadOnlyList<ItemPart> offered, Func<ItemPart, string>? name = null, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(offered);
        name ??= ItemParts.Name;

        var ordered = ItemOrder.Parts(offered, config.PartOrder).ToList();
        void Move(int from, int to)
        {
            if (from < 0 || from >= ordered.Count || to < 0 || to >= ordered.Count || from == to)
            {
                return;
            }

            var part = ordered[from];
            ordered.RemoveAt(from);
            ordered.Insert(to, part);
            config.PartOrder = [.. ordered];
        }

        var lines = new List<SettingsLine>(ordered.Count);
        for (var i = 0; i < ordered.Count; i++)
        {
            var part = ordered[i];
            var shown = Themia.Sdk.Parts.PartRules.Shows(config, part);
            var flip = menu.Command(null, name(part), () => Themia.Sdk.Parts.PartRules.Set<ItemPart, ItemParts>(config, part, !shown));
            var moved = new Action<int, int>((from, to) => menu.Command(null, name(part), () => Move(from, to)).Run());
            lines.Add(new SettingsItem($"part:{part}", name(part), null,
            [
                new SettingsTool("show", shown ? Glyphs.Checked : Glyphs.Unchecked, Str.Items_Show.Text(), SettingsToolKey.None) { Run = flip.Run },
            ])
            {
                Order = new SettingsOrder(i, ordered.Count, moved),
            });
        }

        return WidgetMenuLines.Submenu(Glyphs.Preview, title ?? Str.Items_Parts.Text(), lines);
    }

    /// <summary>
    /// [S-19902] A table's item style is its columns (owner, 2026-12-22, WR-117: "select the item style, like Icon only, etc...
    /// (or the columns that are shown for example)"): the parts' checklist under the table's own word, "Columns".
    /// </summary>
    public static SettingsLine Columns(WidgetMenuLines menu, IItemParts config, IReadOnlyList<ItemPart> offered, Func<ItemPart, string>? name = null)
        => Parts(menu, config, offered, name, Str.Items_Columns.Text());

    /// <summary>
    /// [S-19902] A grid's item style, the desktop's icon layouts (WR-117: "the item style, like Icon only"): the icon with its
    /// name below it, the name beside the icon, or the icon alone.
    /// </summary>
    public static SettingsLine IconLayout(WidgetMenuLines menu, DesktopIconLayout layout, Action<DesktopIconLayout> set)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(set);
        (int, string)[] options =
        [
            ((int)DesktopIconLayout.Below, Str.Items_ItemStyle_Below.Text()),
            ((int)DesktopIconLayout.Beside, Str.Items_ItemStyle_Beside.Text()),
            ((int)DesktopIconLayout.IconOnly, Str.Items_ItemStyle_IconOnly.Text()),
        ];
        return menu.Choice(Glyphs.View, Str.Items_ItemStyle.Text(), options, (int)layout,
            v => set(Enum.IsDefined((DesktopIconLayout)v) ? (DesktopIconLayout)v : DesktopIconLayout.Below));
    }

    /// <summary>
    /// [S-19901] A grid's item size, the desktop's own choice (owner, 2026-12-22, WR-116: "including the size selector that
    /// the ones on the desktop have as well"; WR-119: "Icon size should be Item Size"): Small, Medium, Large, smallest first.
    /// </summary>
    public static SettingsLine IconSize(WidgetMenuLines menu, DesktopIconSize size, Action<DesktopIconSize> set)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(set);
        (int, string)[] options =
        [
            ((int)DesktopIconSize.Small, Str.Items_ItemSize_Small.Text()),
            ((int)DesktopIconSize.Medium, Str.Items_ItemSize_Medium.Text()),
            ((int)DesktopIconSize.Large, Str.Items_ItemSize_Large.Text()),
        ];
        return menu.Choice(Glyphs.Grid, Str.Items_ItemSize.Text(), options, (int)size,
            v => set(Enum.IsDefined((DesktopIconSize)v) ? (DesktopIconSize)v : DesktopIconSize.Medium));
    }

    /// <summary>[S-16673] The gap between items in grid blocks: none to <see cref="ItemLayout.MostGap"/>.</summary>
    public static SettingsLine Gap(WidgetMenuLines menu, int gap, Action<int> set)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(set);
        var options = Enumerable.Range(0, ItemLayout.MostGap + 1).Select(n => (n, n switch
        {
            0 => Str.Items_Gap_None.Text(),
            1 => Str.Items_Gap_One.Text(),
            _ => Str.Items_Gap_Blocks.Format(("count", n.ToString(System.Globalization.CultureInfo.InvariantCulture))),
        })).ToList();
        return menu.Choice(Glyphs.Grid, Str.Items_Gap.Text(), options, Math.Clamp(gap, 0, ItemLayout.MostGap), set);
    }

    /// <summary>
    /// [S-18645] The base a single item is drawn in, the one shared setting every single-item kind holds (owner, 2026-12-09: "also
    /// add a thinner version of the "row item/normal item""; WR-40: "remove the column design"): Row (the default), Thin row,
    /// Tile. The card takes the base's size. [S-18686] Named "Style" as the Style picker is everywhere else (WR-60); a styled
    /// kind folds its base into its one Style picker instead of adding this line (the stock).
    /// </summary>
    public static SettingsLine Base(WidgetMenuLines menu, IItemBase config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        var options = ItemBases.All.Select(b => ((int)b, BaseName(b))).ToList();
        return WidgetMenuLines.Shared(SharedSettings.ItemBase, menu.Choice(
            Glyphs.View,
            Str.Styles_Label.Text(),
            options,
            (int)config.Base,
            v => config.Base = Enum.IsDefined((ItemBase)v) ? (ItemBase)v : ItemBase.Row));
    }

    /// <summary>[S-18645] A base's words.</summary>
    public static string BaseName(ItemBase itemBase) => (itemBase switch
    {
        ItemBase.Thin => Str.Items_Base_Thin,
        ItemBase.Tile => Str.Items_Base_Tile,
        _ => Str.Items_Base_Row,
    }).Text();
}
