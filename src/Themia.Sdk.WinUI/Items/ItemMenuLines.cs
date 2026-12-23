using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>[S-20115] A kind's own detail as a row of the parts' checklist, under the part whose slot its words stand in (<see cref="ItemMenuLines.Details"/>).</summary>
public readonly record struct ItemDetailRow(ItemPart In, SettingsItem Line);

/// <summary>[S-16671] One item a list's checklist names: its id, its name, its glyph.</summary>
public readonly record struct ItemChoice(string Id, string Name, string Glyph);

/// <summary>
/// [S-16671]..[S-16673] [S-16950]..[S-16952] An item widget's lines, the same for every kind on the item base ([S-16636]; owner,
/// 2026-11-23: "order and which items are shown should be combined. settings of elements that are shown should be all
/// grouped together under a section. gap between items should be settable as blocks, from 0 to x blocks."; "Table
/// columns: You pick and order"): one reorderable checklist of the items where the user picks them (drives, devices), the
/// parts an item shows as one reorderable checklist in one section (a table's columns in that
/// order), a table's column titles, and how many rows a new card stands.
/// </summary>
public static class ItemMenuLines
{
    /// <summary>[S-16672] A device item's words for its parts: its end is its "Percentage".</summary>
    public static string DevicePartName(ItemPart part) => part == ItemPart.End ? Str.Items_Part_Reading.Text() : ItemParts.Name(part);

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
    /// [S-16672] The parts an item shows, together in one section: the kind's parts as one checklist (ticked shown), only those
    /// its arrangement draws ([S-20370]). A part left out takes no room and is not drawn. [S-20371] In the kind's own order with
    /// nothing to drag: only a table's columns have an order (<see cref="Columns"/>). A kind's own pieces beside the slots are its details, on the Layout tab's cards ([S-19010]), or rows here where
    /// the kind gives them (<paramref name="details"/>, [S-20115]): each right under its part wherever that stands, no place of its own.
    /// </summary>
    public static SettingsLine Parts(WidgetMenuLines menu, IItemParts config, IReadOnlyList<ItemPart> offered, Func<ItemPart, string>? name = null, IReadOnlyList<ItemDetailRow>? details = null)
        => Checks(menu, config, ItemParts.Drawn(offered, config), name, Str.Items_Parts.Text(), details, ordered: false);

    /// <summary>The checklist of parts, <paramref name="ordered"/> as the user has them and dragged to order them, or in the kind's own order.</summary>
    private static SettingsLine Checks(WidgetMenuLines menu, IItemParts config, IReadOnlyList<ItemPart> offered, Func<ItemPart, string>? name, string title, IReadOnlyList<ItemDetailRow>? details, bool ordered)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(offered);
        name ??= ItemParts.Name;

        var parts = (ordered ? ItemOrder.Parts(offered, config.PartOrder) : offered).ToList();

        // [S-20115] The rows as they stand: each part, then its details. A place on the page is a row's, the order the parts' alone.
        var rows = parts.SelectMany(part => (details ?? []).Where(d => d.In == part).Select(d => (Part: part, Detail: (SettingsItem?)d.Line)).Prepend((part, null))).ToList();
        void Move(int from, int to)
        {
            (from, to) = ItemOrder.PartMove([.. rows.Select(r => r.Detail is null)], from, to);
            if (from == to)
            {
                return;
            }

            var part = parts[from];
            parts.RemoveAt(from);
            parts.Insert(to, part);
            config.PartOrder = [.. parts];
        }

        var lines = new List<SettingsLine>(rows.Count);
        for (var i = 0; i < rows.Count; i++)
        {
            var (part, detail) = rows[i];
            if (detail is not null)
            {
                lines.Add(detail);
                continue;
            }

            var shown = Themia.Sdk.Parts.PartRules.Shows(config, part);
            var moved = new Action<int, int>((from, to) => menu.Command(null, name(part), () => Move(from, to)).Run());
            lines.Add(Shown(menu, $"part:{part}", name(part), shown, () => Themia.Sdk.Parts.PartRules.Set<ItemPart, ItemParts>(config, part, !shown)) with
            {
                Order = ordered ? new SettingsOrder(i, rows.Count, moved) : null,
            });
        }

        return WidgetMenuLines.Submenu(Glyphs.Preview, title, lines);
    }

    /// <summary>
    /// [S-20115] A kind's own details as rows of the parts' checklist (owner, 2026-12-22, WR-139: "for the mail the Details preview
    /// should go into the each item shows section."), in place of the Details card: those the look offers now, named by
    /// the kind's table, set by the parts' one rule.
    /// </summary>
    /// <param name="slot">The part whose slot a detail's words stand in; its row stands right under that part's.</param>
    public static IReadOnlyList<ItemDetailRow> Details<TDetail, TTable>(WidgetMenuLines menu, Themia.Sdk.Parts.IHasDetails<TDetail> config, Func<TDetail, ItemPart> slot)
        where TDetail : struct, Enum
        where TTable : Themia.Sdk.Parts.IPartTable<TDetail>
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(slot);
        return [.. Themia.Sdk.Parts.PartRules.All<TDetail>().Where(config.Offers).Select(detail =>
        {
            var shown = Themia.Sdk.Parts.PartRules.Shows(config, detail);
            return new ItemDetailRow(slot(detail), Shown(menu, $"detail:{detail}", TTable.Name(detail), shown,
                () => Themia.Sdk.Parts.PartRules.Set<TDetail, TTable>(config, detail, !shown)));
        })];
    }

    /// <summary>A checklist's row: its name with its box at its end, ticked while shown.</summary>
    private static SettingsItem Shown(WidgetMenuLines menu, string key, string name, bool shown, Action flip)
        => new(key, name, null,
        [
            new SettingsTool("show", shown ? Glyphs.Checked : Glyphs.Unchecked, Str.Items_Show.Text(), SettingsToolKey.None) { Run = menu.Command(null, name, flip).Run },
        ]);

    /// <summary>
    /// [S-19902] A table's item style is its columns (owner, 2026-12-22, WR-117: "select the item style, like Icon only, etc...
    /// (or the columns that are shown for example)"): the parts' checklist under the table's own word, "Columns", dragged or
    /// Ctrl+Up/Down to order them ([S-16950]).
    /// </summary>
    public static SettingsLine Columns(WidgetMenuLines menu, IItemParts config, IReadOnlyList<ItemPart> offered, Func<ItemPart, string>? name = null, IReadOnlyList<ItemDetailRow>? details = null)
        => Checks(menu, config, offered, name, Str.Items_Columns.Text(), details, ordered: true);

    /// <summary>
    /// [S-19902] A grid's item style, the desktop's icon layouts (WR-117: "the item style, like Icon only"): the icon with its
    /// name below it, the name beside the icon, or the icon alone; [S-22482] those of them the kind has (<paramref name="offered"/>).
    /// </summary>
    public static SettingsLine IconLayout(WidgetMenuLines menu, IReadOnlyList<DesktopIconLayout> offered, DesktopIconLayout layout, Action<DesktopIconLayout> set)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(offered);
        ArgumentNullException.ThrowIfNull(set);
        (int, string)[] options =
        [
            .. offered.Select(l => ((int)l, (l switch
            {
                DesktopIconLayout.Beside => Str.Items_ItemStyle_Beside,
                DesktopIconLayout.IconOnly => Str.Items_ItemStyle_IconOnly,
                _ => Str.Items_ItemStyle_Below,
            }).Text())),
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

    /// <summary>[S-20372] [S-1327] Whether one click or two open an item: the one line of every widget that asks (the file lists, a desktop icon).</summary>
    public static SettingsLine OpenWith(WidgetMenuLines menu, ItemClickMode mode, Action<ItemClickMode> set)
    {
        ArgumentNullException.ThrowIfNull(menu);
        return menu.Choice(Glyphs.Open, Str.Items_OpenWith.Text(),
            [(ItemClickMode.Double, Str.Items_OpenWith_Double.Text()), (ItemClickMode.Single, Str.Items_OpenWith_Single.Text())],
            mode, set);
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
