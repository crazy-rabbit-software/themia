namespace Themia.Core.Shell;

/// <summary>
/// [S-24806] How the user has Windows draw File Explorer's right-click menu: the switches of Settings › Personalization › Context menu
/// (Windows 11 from October 2026) that have something in Themia's menus to act on.
/// </summary>
/// <param name="CommandsInList">Cut, Copy, Paste, Rename, Share and Delete are lines of the list, no row of icons.</param>
/// <param name="PropertiesLast">Properties is the menu's last line.</param>
/// <param name="MoreOptions">Show more options is offered.</param>
/// <param name="CopyAsPath">Copy as path is offered.</param>
public sealed record ExplorerMenu(bool CommandsInList, bool PropertiesLast, bool MoreOptions, bool CopyAsPath)
{
    /// <summary>The menu as Windows 11 ships it, and as it is on a Windows that has no such settings.</summary>
    public static ExplorerMenu Standard { get; } = new(false, false, true, true);

    /// <summary>
    /// The user's menu. <paramref name="chosen"/> reads what the user set for a name, <paramref name="shipped"/> what Windows ships for it, each
    /// null where there is nothing. <paramref name="touched"/>: the user has changed something on that page. Until then the menu is
    /// <see cref="Standard"/>: Windows writes its shipped values on every PC long before the page is there, and they already leave out Show
    /// more options, which Explorer still shows on those.
    /// </summary>
    public static ExplorerMenu Of(bool touched, Func<string, int?> chosen, Func<string, int?> shipped)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        ArgumentNullException.ThrowIfNull(shipped);
        return touched
            ? new(On("DemoteTopBar", Standard.CommandsInList), On("MoveProperties", Standard.PropertiesLast), On("ShowMore", Standard.MoreOptions), On(@"verbs\copyaspath", Standard.CopyAsPath))
            : Standard;

        bool On(string name, bool otherwise) => (chosen(name) ?? shipped(name)) is { } value ? value != 0 : otherwise;
    }
}
