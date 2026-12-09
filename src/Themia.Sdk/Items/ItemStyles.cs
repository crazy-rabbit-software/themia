using Themia.Core.Localization;
using Themia.Core.Widgets;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-16940] The item base's styles as the style picker offers them ([S-6001]): List, Column list, Grid and Table, each with its
/// words and glyph. A kind offers the ones that fit its data, the default first. The Row list is no base's arrangement (the
/// owner's "remove the column design", WR-40): only a kind with its own columns offers it, with its own option (the forecast).
/// </summary>
public static class ItemStyles
{
    /// <summary>Every arrangement of the bases, List first.</summary>
    public static IReadOnlyList<StyleOption> All { get; } = Of(ItemStyle.List, ItemStyle.ColumnList, ItemStyle.Grid, ItemStyle.Table);

    /// <summary>
    /// [S-17470] A list's arrangements where its style picker holds its density (mail, notifications, contacts): the Dense list
    /// first (their default), then the base's own (the List Regular, the Column list Compact).
    /// </summary>
    public static IReadOnlyList<StyleOption> Lists { get; } = Of(ItemStyle.DenseList, ItemStyle.List, ItemStyle.ColumnList, ItemStyle.Grid, ItemStyle.Table);

    /// <summary>The options for <paramref name="styles"/>, in that order.</summary>
    public static IReadOnlyList<StyleOption> Of(params ItemStyle[] styles) => [.. styles.Select(Option)];

    /// <summary>One arrangement's option.</summary>
    public static StyleOption Option(ItemStyle style) => style switch
    {
        ItemStyle.ColumnList => StyleOption.Of(style, Str.Items_Style_ColumnList.Local(), 0xE8FD),
        ItemStyle.DenseList => StyleOption.Of(style, Str.Items_Style_DenseList.Local(), 0xE8E4),
        ItemStyle.Grid => StyleOption.Of(style, Str.Items_Style_Grid.Local(), 0xF0E2),
        ItemStyle.Table => StyleOption.Of(style, Str.Items_Style_Table.Local(), 0xE80A),
        _ => StyleOption.Of(style, Str.Items_Style_List.Local(), 0xEA37),
    };
}
