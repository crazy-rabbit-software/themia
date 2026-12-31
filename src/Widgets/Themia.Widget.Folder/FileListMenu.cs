using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Parts;
using Themia.Widget.Folder;

namespace Themia.App.Shell.Config;

/// <summary>[S-20250] The lines every file list's page has, the same for each: its Layout tab and its order.</summary>
internal static class FileListMenu
{
    /// <summary>[S-4121] Only what the style draws ([S-6074]); another style builds the menu again without the rest.</summary>
    public static void StyleLines(WidgetMenuLines menu, FileListConfig config)
    {
        var look = menu.StyleLines;

        // [S-19961] Under the page's "List type" the kind's lines, as every list's: a List's Density, a Grid's Item style and
        // Item size, a Table's Column titles.
        ListLayoutLines.Add(menu, config);

        // [S-11203] [S-19003] [S-19017] Its parts at the top: the path and the list's date in the Details card, the standing
        // search box in the Controls card.
        PartLines.Add<FolderPart, FolderParts>(menu, config);
        if (config.Offers(FolderSetting.Columns))
        {
            look.Add(WidgetMenuLines.Submenu(Glyphs.ColumnsLayout, FolderStr.WidgetsB_Settings_Folder_Columns_Label.Text(),
                [.. config.OfferedColumns.Select(column => menu.Toggle(null, FolderColumns.Title(column, config.DatesOpening), config.Columns.Contains(column),
                    _ => config.Columns = FolderColumns.Toggle(config.Columns, column, config.OfferedColumns)))]));
        }

        if (config.Offers(FolderSetting.Extensions))
        {
            look.Add(menu.Toggle(Glyphs.File, Str.Folder_ShowExtMenu.Text(), config.ShowExtensions, on => config.ShowExtensions = on));
        }
    }

    /// <summary>
    /// [S-20218] Sort by and Reverse, lines of the Content tab, where every list that sorts says it; none where the look sorts
    /// from its column headers (a sort line would say the same thing twice).
    /// </summary>
    public static IReadOnlyList<SettingsLine> Sort(WidgetMenuLines menu, FileListConfig config) => !config.Offers(FolderSetting.Sort)
        ? []
        :
        [
            menu.Choice(Glyphs.Sort, FolderStr.WidgetsB_Settings_Folder_SortBy_Label.Text(),
                [
                    (FolderSort.Name, Str.Folder_ColName.Text()),
                    (FolderSort.Modified, (config.DatesOpening ? FolderStr.FileList_DateOpened : FolderStr.WidgetsB_Settings_Folder_DateModified).Text()),

                    // [S-24870] Not where the dates are the openings': Windows' list of them knows no other.
                    .. config.DatesOpening ? Array.Empty<(FolderSort, string)>() : [(FolderSort.Created, FolderStr.WidgetsB_Settings_Folder_DateCreated.Text())],
                    (FolderSort.Size, FolderStr.Folder_ColSize.Text()),
                ],
                config.Sort, value => config.Sort = value),
            menu.Toggle(Glyphs.MoveDown, FolderStr.WidgetsB_Settings_Folder_Reverse_Label.Text(), config.Descending, on => config.Descending = on),
        ];
}
