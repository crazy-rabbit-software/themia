using Themia.Core.Model;

namespace Themia.Core.Widgets;

/// <summary>What the background menu depends on.</summary>
/// <param name="HasPath">The widget shows a folder at all.</param>
/// <param name="Listed">That folder was read (it can take new items and a paste).</param>
/// <param name="HasItems">Something is shown (Select all).</param>
/// <param name="ClipboardHasFiles">Files are on the clipboard (Paste).</param>
/// <param name="CanGoUp">Navigate mode with a parent to go to.</param>
/// <param name="Place">[S-20250] The list is one folder; one that is not has no folder to act on, only its files.</param>
public readonly record struct FolderBackgroundFacts(bool HasPath, bool Listed, bool HasItems, bool ClipboardHasFiles, bool CanGoUp, bool Place = true);

/// <summary>
/// [S-6416]..[S-6418] Which commands the folder widget's menus offer for a selection (files, folders,
/// both) and for the background, in Windows 11 File Explorer's order and groups. The item menu is the
/// SDK's one rule (<see cref="FileMenu.Item"/>, the desktop icons' too); the background menu is the
/// widget's own. Pure; <c>FileMenuEntries</c> words and draws each command.
/// </summary>
public static class FolderMenu
{
    /// <summary>
    /// [S-6416] The item menu for <paramref name="selected"/>: <see cref="FileMenu.Item"/> in the folder widget. [S-20250] In a
    /// list whose source cannot do all of it (<paramref name="use"/>) the lines it cannot do are not there, those of the bar
    /// greyed in their places ([S-23695]); [S-20253] Remove
    /// from list stands after Open file location where the source offers it.
    /// </summary>
    public static IReadOnlyList<FileMenuLine> Item(IReadOnlyList<FolderEntry> selected, bool navigates, bool clipboardHasFiles, FileListUse use = FileListUse.Place | FileListUse.Edit)
    {
        ArgumentNullException.ThrowIfNull(selected);
        var lines = FileMenu.Item(
            [.. selected.Select(e => new FileMenuItem(e.Name, e.IsDirectory, CloudBadges.State(e.Attributes) != CloudState.None))],
            new FileMenuFacts(FileMenuPlace.Folder, navigates, clipboardHasFiles))
            .Where(line => Offers(line.Command, use) || (Stays(line.Command) && !use.HasFlag(FileListUse.Launch)))
            .Where(line => !selected.Any(e => PackagedApps.InAppsFolder(e.FullPath)) || line.Command is not (FileCommand.OpenFileLocation or FileCommand.Properties or FileCommand.ShowMoreOptions))
            .Select(line => Offers(line.Command, use) ? line : line with { Enabled = false })
            .ToList();

        if (use.HasFlag(FileListUse.Remove) && lines.Count > 0)
        {
            // An app from the Store has no file to show: after Open, then.
            var after = lines.FindIndex(l => l.Command == FileCommand.OpenFileLocation);
            lines.Insert((after < 0 ? lines.FindIndex(l => l.Command == FileCommand.Open) : after) + 1, new(FileCommand.RemoveFromList));
        }

        return lines;
    }

    /// <summary>[S-23695] The bar's own that every file's menu shows, whether they can be clicked or not.</summary>
    private static bool Stays(FileCommand command) => command is FileCommand.Cut or FileCommand.Rename or FileCommand.Delete;

    /// <summary>[S-20250] Whether a list of <paramref name="use"/> offers <paramref name="command"/> on its files.</summary>
    public static bool Offers(FileCommand command, FileListUse use) => command switch
    {
        // [S-24891] An app is opened, found, pinned and hidden; what is done to a file would be done to its shortcut.
        _ when use.HasFlag(FileListUse.Launch) => command is FileCommand.Open or FileCommand.OpenFileLocation or FileCommand.PinToStart or FileCommand.Properties or FileCommand.ShowMoreOptions or FileCommand.RemoveFromList or FileCommand.Separator,
        FileCommand.Cut or FileCommand.Rename or FileCommand.Delete => use.HasFlag(FileListUse.Edit),
        FileCommand.Paste or FileCommand.CompressToZip => use.HasFlag(FileListUse.Place),
        FileCommand.RemoveFromList => use.HasFlag(FileListUse.Remove),
        _ => true,
    };

    /// <summary>
    /// [S-6418] The background menu: Paste and Refresh in the bar; Select all, Up (navigate mode); New; Open in
    /// Explorer, Copy as path, Properties; Show more options. No View or Sort: how the widget looks is
    /// its settings' ([S-1746]). [S-20250] A list that is no folder: Select all and Refresh.
    /// </summary>
    public static IReadOnlyList<FileMenuLine> Background(FolderBackgroundFacts facts)
    {
        if (!facts.Place)
        {
            return [new(FileCommand.Refresh), new(FileCommand.SelectAll, facts.HasItems)];
        }

        List<FileMenuLine> lines =
        [
            new(FileCommand.Paste, facts.Listed && facts.ClipboardHasFiles),
            new(FileCommand.Refresh),
            new(FileCommand.SelectAll, facts.HasItems),
        ];

        if (facts.CanGoUp)
        {
            lines.Add(new(FileCommand.Up));
        }

        lines.Add(FileMenuLine.Separator);
        lines.Add(new(FileCommand.New, facts.Listed));
        lines.Add(FileMenuLine.Separator);
        lines.Add(new(FileCommand.OpenInExplorer, facts.HasPath));
        lines.Add(new(FileCommand.CopyAsPath, facts.HasPath));
        lines.Add(new(FileCommand.Properties, facts.HasPath));
        lines.Add(FileMenuLine.Separator);
        lines.Add(new(FileCommand.ShowMoreOptions, facts.HasPath));
        return lines;
    }
}
