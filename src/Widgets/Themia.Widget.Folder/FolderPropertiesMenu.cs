using Themia.Sdk.WinUI.Items;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Folder;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-1337] The Folder widget's options, all on its page ([S-3719]): on the Layout tab what the
/// look draws ([S-4121]: row or tile size, the details columns, the extensions); on Content
/// the folder, hidden items and the order, and how items and folders open. It has no
/// settings page. (Its item and background menus are <see cref="FolderMenu"/>.)
/// </summary>
internal static class FolderPropertiesMenu
{
    public static void Lines(WidgetMenuLines menu, FolderConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        FileListMenu.StyleLines(menu, config);

        // [S-1337] The folder, what of it is listed and in which order ([S-20218], where every list that sorts says it); then,
        // behind a divider, how its items and its folders open. [S-22211] The folder is where "Choose a folder" leads.
        var lines = menu.Lines;
        lines.Add(WidgetMenuLines.SetsUp(FolderLine(menu, config)));
        lines.Add(menu.Toggle(Glyphs.Hidden, FolderStr.WidgetsB_Folder_ShowHiddenItems.Text(), config.ShowHidden, on => config.ShowHidden = on));
        lines.AddRange(FileListMenu.Sort(menu, config));
        lines.Add(SettingsLine.Separator);
        lines.Add(ItemMenuLines.OpenWith(menu, config.ClickMode, mode => config.ClickMode = mode));

        // "Open in File Explorer" is on the widget's own menu; this does not repeat it ([S-3795]).
        lines.Add(menu.Choice(Glyphs.Back, FolderStr.WidgetsB_Settings_Folder_OpenFolders_Label.Text(),
            [(FolderNavigation.Explorer, FolderStr.WidgetsB_Settings_Folder_InExplorer.Text()), (FolderNavigation.Navigate, FolderStr.WidgetsB_Settings_Folder_InsideWidget.Text())],
            config.Navigation, value => config.Navigation = value, glyphs: way => way == FolderNavigation.Explorer ? Glyphs.OpenExternal : Glyphs.FolderOpen));
    }

    /// <summary>
    /// [S-1337] [S-20374] The folder, typed or picked in its one row, refused with the reason, never corrected into a working
    /// one (a relative path is a request to type a full one). Empty is a deliberate "my user folder", which the box says.
    /// </summary>
    private static SettingsLine FolderLine(WidgetMenuLines menu, FolderConfig config)
        => FolderBrowse.Folder(menu, Glyphs.Folder, FolderStr.Folder_Label_Label.Text(), config.Path, path => config.Path = path, ProfileFolder());

    /// <summary>
    /// The folder an empty setting means. Shown rather than written into the config, so the setting
    /// keeps meaning "my user folder" if the profile ever moves.
    /// </summary>
    private static string ProfileFolder() => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
}
