using Themia.Core.Localization;
using Themia.Core.Widgets;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-16940] The item base's arrangements as options ([S-6001]), each with its words and glyph. A list widget offers the kinds of list
/// (<see cref="Kinds"/>, [S-19926]), the Row list among them as the Horizontal list of icon cells; the column of parts it was
/// stays the forecast's alone (the owner's "remove the column design", WR-40), under its own option.
/// </summary>
public static class ItemStyles
{
    /// <summary>
    /// [S-19926] The kinds of list a list widget is set to (owner, 2026-12-22, WR-117: "first you should select what kind of
    /// list: e.g. List, Grid, Table, Vertical List", "i meant horizontal list"): List, Horizontal list, Grid, Table.
    /// </summary>
    public static IReadOnlyList<StyleOption> Kinds { get; } = Of(ItemStyle.List, ItemStyle.RowList, ItemStyle.Grid, ItemStyle.Table);

    /// <summary>The options for <paramref name="styles"/>, in that order.</summary>
    public static IReadOnlyList<StyleOption> Of(params ItemStyle[] styles) => [.. styles.Select(Option)];

    /// <summary>One arrangement's option.</summary>
    public static StyleOption Option(ItemStyle style) => style switch
    {
        ItemStyle.RowList => StyleOption.Of(style, Str.Items_Style_HorizontalList.Local(), 0xE907),
        ItemStyle.ColumnList => StyleOption.Of(style, Str.Items_Style_ColumnList.Local(), 0xE8FD),
        ItemStyle.DenseList => StyleOption.Of(style, Str.Items_Style_DenseList.Local(), 0xE8E4),
        ItemStyle.Grid => StyleOption.Of(style, Str.Items_Style_Grid.Local(), 0xF0E2),
        ItemStyle.Table => StyleOption.Of(style, Str.Items_Style_Table.Local(), 0xE80A),
        ItemStyle.Cells => StyleOption.Of(style, Str.Items_Style_Cells.Local(), 0xECA5),
        ItemStyle.Lines => StyleOption.Of(style, Str.Items_Style_Lines.Local(), 0xE8FD),
        ItemStyle.Standing => StyleOption.Of(style, Str.Items_Style_Standing.Local(), 0xE8E4),
        ItemStyle.Columns => StyleOption.Of(style, Str.Items_Style_Columns.Local(), 0xE9D9),
        ItemStyle.ChartRows => StyleOption.Of(style, Str.Items_Style_ChartRows.Local(), 0xE9D9),
        ItemStyle.ChartColumns => StyleOption.Of(style, Str.Items_Style_ChartColumns.Local(), 0xE9D2),
        _ => StyleOption.Of(style, Str.Items_Style_List.Local(), 0xEA37),
    };
}
