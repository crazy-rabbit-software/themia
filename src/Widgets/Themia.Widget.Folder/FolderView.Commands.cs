using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml;
using Themia.App.Services.Files;
using Themia.App.Shell.Motion;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>[S-1329]..[S-1331] Opening, the menus, the clipboard, delete, rename, new, search.</summary>
internal partial class FolderView
{
    /// <summary>Opening more than this many at once asks nothing, it just stops: a stray Ctrl+A, Enter is not forty windows.</summary>
    private const int OpenAtMost = 15;

    private RenameSession? _renaming;

    /// <summary>[S-23821] The files changed under a name being typed: they are drawn once its box is gone.</summary>
    private bool _renderOwed;

    /// <summary>A new folder or file to rename as soon as the reload shows it ([S-1331]).</summary>
    private string? _renameAfterLoad;


    private sealed record RenameSession(ItemVisual Visual, InlineBox Box);

    /// <summary>Where the last menu opened, in screen pixels: "Show more options" opens the shell's menu there.</summary>
    private (int X, int Y) _menuPoint;

    private void RememberMenuPoint(UIElement element, Windows.Foundation.Point local)
    {
        var root = element.TransformToVisual(null).TransformPoint(local);
        var scale = XamlRoot?.RasterizationScale ?? 1.0;
        _menuPoint = _widgetHost.ExplorerMenus.ToScreen(Window(), (int)(root.X * scale), (int)(root.Y * scale));
    }

    /// <summary>[S-1330] Windows' own menu for the selection, or for the folder's background.</summary>
    private void ShowShellMenu(IReadOnlyList<string>? items)
    {
        var (x, y) = _menuPoint;

        if (items is { Count: > 0 })
        {
            _widgetHost.ExplorerMenus.ShowForItems(items, x, y, Window());
        }
        else if (CurrentPath.Length > 0)
        {
            _widgetHost.ExplorerMenus.ShowForBackground(CurrentPath, x, y, Window());
        }
    }

    // ---- opening --------------------------------------------------------------------------------

    /// <summary>
    /// [S-1327] Open an item: a folder inside the widget (navigate mode) or in Explorer; a shortcut to a
    /// folder likewise, resolved first; anything else as Explorer would.
    /// </summary>
    private void OpenEntry(FolderEntry entry)
    {
        if (entry.IsDirectory)
        {
            if (Navigates)
            {
                NavigateTo(entry.FullPath);
            }
            else
            {
                _widgetHost.FileOps.Open(entry.FullPath);
            }

            return;
        }

        if (Navigates && entry.Name.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)
            && _widgetHost.FileOps.ResolveShortcut(entry.FullPath) is { } target && Directory.Exists(target))
        {
            NavigateTo(target);
            return;
        }

        _source.Open(entry);
    }

    private void OpenSelection()
    {
        var selected = SelectedEntries();

        if (selected.Count == 1)
        {
            OpenEntry(selected[0]);
            return;
        }

        foreach (var entry in selected.Take(OpenAtMost))
        {
            _source.Open(entry);
        }
    }

    private List<FolderEntry> SelectedEntries() => [.. _shown.Where(e => _selection.IsSelected(e.FullPath))];

    // ---- clipboard ------------------------------------------------------------------------------

    /// <summary>[S-1329] Ctrl+C / Ctrl+X: the selection onto the Windows clipboard, as Explorer puts it there.</summary>
    private void CopySelection(bool cut)
    {
        // [S-24891] An app from the Store is no file to hand out.
        List<string> paths = [.. _selection.Selected.Where(static p => !PackagedApps.InAppsFolder(p))];

        if (paths.Count > 0 && !_widgetHost.FileClipboard.SetFiles(paths, cut))
        {
            Log.Warn(Scope, "the selection could not be put on the clipboard");
        }
    }

    /// <summary>
    /// [S-1329] Ctrl+V: files copied or cut anywhere (Explorer, another folder widget) into
    /// <paramref name="destination"/>; a cut moves and then empties the clipboard; virtual files (an
    /// Outlook attachment) are saved.
    /// </summary>
    private async Task PasteAsync(string destination)
    {
        try
        {
            if (destination.Length == 0 || _widgetHost.FileClipboard.Read() is not { } content)
            {
                return;
            }

            if (content.Paths.Count > 0)
            {
                if (content.Effect == DropEffect.Move)
                {
                    if (await _widgetHost.FileOps.MoveAsync(content.Paths, destination).ConfigureAwait(true) == FileOpOutcome.Done)
                    {
                        _widgetHost.FileClipboard.CompleteCut(content);
                    }
                }
                else
                {
                    await _widgetHost.FileOps.CopyAsync(content.Paths, destination).ConfigureAwait(true);
                }
            }
            else if (content.VirtualFiles > 0)
            {
                _widgetHost.FileClipboard.SaveVirtualFiles(destination);
                _source.Refresh();
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "paste failed", ex);
        }
    }

    // ---- delete ---------------------------------------------------------------------------------

    /// <summary>[S-20253] The Delete key: the Recycle Bin (it asks), or off the list where that is what the list offers.</summary>
    private void DeleteOrRemove()
    {
        if (_config.Use.HasFlag(FileListUse.Edit))
        {
            _ = DeleteSelectionAsync();
        }
        else if (_config.Use.HasFlag(FileListUse.Remove) && !_selection.IsEmpty)
        {
            _source.Remove(_selection.Selected);
        }
    }

    /// <summary>[S-1330] Delete: asks first, then the Recycle Bin through the shell. Never permanent.</summary>
    private async Task DeleteSelectionAsync()
    {
        try
        {
            var paths = _selection.Selected;

            if (paths.Count == 0)
            {
                return;
            }

            var question = paths.Count == 1
                ? FolderStr.WidgetsB_Folder_RecycleOne.Format(("name", Path.GetFileName(paths[0])))
                : FolderStr.WidgetsB_Folder_RecycleMany.Plural(paths.Count);

            if (!await ConfirmDialog.AskAsync(this, question, Str.Common_Delete.Text()).ConfigureAwait(true))
            {
                return;
            }

            var outcome = await _widgetHost.FileOps.RecycleAsync(paths).ConfigureAwait(true);

            if (outcome == FileOpOutcome.Failed)
            {
                Log.Warn(Scope, $"{paths.Count} item(s) could not be moved to the Recycle Bin");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "delete failed", ex);
        }
    }

    // ---- rename ---------------------------------------------------------------------------------

    private void RenameSelection()
    {
        if (!_config.Use.HasFlag(FileListUse.Edit) || _selection.Count != 1 || _visuals.FirstOrDefault(v => _selection.IsSelected(v.Entry.FullPath)) is not { } visual)
        {
            return;
        }

        BeginRename(visual);
    }

    /// <summary>
    /// [S-1331] Rename in place: the name becomes a text box holding the name as shown (without the
    /// extension when extensions are hidden, as Explorer does); Enter or a click elsewhere commits,
    /// Escape cancels. [S-13950] The box stands in the name's own box (its line, its type, its text edge):
    /// the row or the cell keeps its size and nothing round it moves.
    /// </summary>
    /// <param name="takeKeys">Whether the box takes the keys as it opens (a render of several cards opens each without them: one box holds the focus at a time).</param>
    private void BeginRename(ItemVisual visual, bool takeKeys = true)
    {
        CancelRename();

        var shown = FileNames.Display(visual.Entry.Name, visual.Entry.IsDirectory, _config.Extensions);
        if (_plan?.Grid is { Named: false })
        {
            if (takeKeys)
            {
                RenameBeside(visual, shown);
            }

            return;
        }

        var box = new InlineBox(visual.Name, shown) { IsSpellCheckEnabled = false };

        _renaming = new RenameSession(visual, box);
        box.StandIn();

        box.GotFocus += (_, _) => _surface?.RequestTextInput(true);
        box.LostFocus += (_, _) =>
        {
            _surface?.RequestTextInput(false);
            CommitRename();
        };
        box.KeyDown += (_, args) =>
        {
            if (args.Key == Windows.System.VirtualKey.Enter)
            {
                args.Handled = true;
                CommitRename();
            }
            else if (args.Key == Windows.System.VirtualKey.Escape)
            {
                args.Handled = true;
                CancelRename();
            }
        };

        box.Loaded += (_, _) =>
        {
            if (!takeKeys)
            {
                return;
            }

            box.Focus(FocusState.Programmatic);
            box.Select(0, Stem(visual.Entry, shown));
        };
    }

    private void CommitRename()
    {
        if (_renaming is not { } session)
        {
            return;
        }

        _renaming = null;
        var typed = session.Box.Text;
        EndRename(session);
        Rename(session.Visual, typed);
    }

    /// <summary>[S-22212] Where the files are icons without names there is no name to stand a box in: it opens beside the icon, with the same keys.</summary>
    private void RenameBeside(ItemVisual visual, string shown)
    {
        var words = Family.Text(FamilyType.Body, text: shown);
        var box = new InlineBox(words, shown) { IsSpellCheckEnabled = false };
        var flyout = StillParts.Flyout(new Flyout { Content = new Grid { MinWidth = FolderColumns.NameMinWidth, Children = { words } }, ShouldConstrainToRootBounds = false });
        box.StandIn();
        var kept = true;
        flyout.Opened += (_, _) =>
        {
            _surface?.RequestTextInput(true);
            box.TakeKeys();
            box.Select(0, Stem(visual.Entry, shown));
        };
        flyout.Closed += (_, _) =>
        {
            _surface?.RequestTextInput(false);
            if (kept && !_detached)
            {
                Rename(visual, box.Text);
            }
        };
        box.KeyDown += (_, args) =>
        {
            if (args.Key is Windows.System.VirtualKey.Enter or Windows.System.VirtualKey.Escape)
            {
                args.Handled = true;
                kept = args.Key == Windows.System.VirtualKey.Enter;
                flyout.Hide();
            }
        };
        FlyoutShow.At(flyout, visual.Root);
    }

    /// <summary>What a rename selects: the stem, the extension left alone, as Explorer does.</summary>
    private static int Stem(FolderEntry entry, string shown)
        => !entry.IsDirectory && shown.LastIndexOf('.') is var dot and > 0 ? dot : shown.Length;

    private void Rename(ItemVisual visual, string typed)
    {
        var entry = visual.Entry;
        var name = FileNames.FromEdited(entry.Name, typed, entry.IsDirectory, _config.Extensions);

        if (string.Equals(name, entry.Name, StringComparison.Ordinal))
        {
            return;
        }

        var problem = FileNames.Validate(name);

        if (problem != FileNameProblem.None)
        {
            ShowNote(visual.Root, FileNames.Message(problem));
            return;
        }

        _ = RenameAsync(entry.FullPath, name);
    }

    private async Task RenameAsync(string path, string name)
    {
        try
        {
            if (await _widgetHost.FileOps.RenameAsync(path, name).ConfigureAwait(true) == FileOpOutcome.Done)
            {
                // Keep the renamed item selected once the reload draws it under its new name, unless the user has gone elsewhere ([S-24250]).
                if (!_active)
                {
                    return;
                }

                var renamed = Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, name);
                _selection.SetOrder([.. _shown.Select(e => e.FullPath), renamed]);
                _selection.SelectOnly(renamed);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "rename failed", ex);
        }
    }

    private void CancelRename()
    {
        if (_renaming is { } session)
        {
            _renaming = null;
            EndRename(session);
        }
    }

    private void EndRename(RenameSession session)
    {
        session.Box.StandOut();
        if (_renderOwed)
        {
            // After this event: a press that ended the rename still finds the item it landed on.
            DispatcherQueue.TryEnqueue(() =>
            {
                if (_renderOwed)
                {
                    Render();
                }
            });
        }
    }

    private static void ShowNote(FrameworkElement at, string message)
    {
        var text = Family.Text(FamilyType.Body, ColourRole.TextPrimary, message);
        text.TextWrapping = TextWrapping.Wrap;

        try
        {
            // [S-1500] Its own popup, kept in the display's work area by the framework wherever the card sits.
            FlyoutShow.At(StillParts.Flyout(new Flyout { Content = text, ShouldConstrainToRootBounds = false }), at);
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"could not show: {message}", ex);
        }
    }

    // ---- new ------------------------------------------------------------------------------------

    /// <summary>[S-1331] New folder: created, then renamed in place as soon as the reload shows it.</summary>
    private void NewFolder()
    {
        if (CurrentPath.Length > 0 && _widgetHost.FileOps.NewFolder(CurrentPath) is { } created)
        {
            _renameAfterLoad = created;
            _source.Refresh();
        }
    }

    private void NewFile(ShellNewTemplate template)
    {
        if (CurrentPath.Length > 0 && _widgetHost.FileOps.NewFile(CurrentPath, template) is { } created)
        {
            _renameAfterLoad = created;
            _source.Refresh();
        }
    }

    // ---- menus ----------------------------------------------------------------------------------

    private void OnBackgroundRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        try
        {
            CommitRename();

            RememberMenuPoint(_scrollContent, e.GetPosition(_scrollContent));

            if (VisualAt(e.OriginalSource) is { } visual)
            {
                _selection.Context(visual.Index);
                RefreshSelectionVisuals();
                ItemMenu.Show(visual.Root, e, ItemEntries());
            }
            else
            {
                ItemMenu.Show(_scrollContent, e, BackgroundEntries());
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the menu could not be opened", ex);
        }
    }

    /// <summary>[S-6417] Shift+F10: the shell's full menu for the selection (or the folder), at the focused item.</summary>
    private void ShowShellMenuFromKeyboard()
    {
        // [S-24891] An app of the Store has no file for the shell to show a menu of: its own.
        if (_selection.Selected.Any(PackagedApps.InAppsFolder))
        {
            ShowMenuFromKeyboard();
            return;
        }

        var focus = _selection.FocusIndex;
        FrameworkElement anchor = focus >= 0 && focus < _visuals.Count ? _visuals[focus].Root : this;
        RememberMenuPoint(anchor, new Windows.Foundation.Point(anchor.ActualWidth / 2, anchor.ActualHeight / 2));
        ShowShellMenu(_selection.IsEmpty ? null : _selection.Selected);
    }

    private void ShowMenuFromKeyboard()
    {
        var focus = _selection.FocusIndex;
        var entries = focus >= 0 && focus < _visuals.Count && !_selection.IsEmpty ? ItemEntries() : BackgroundEntries();

        FrameworkElement anchor = focus >= 0 && focus < _visuals.Count ? _visuals[focus].Root : this;
        RememberMenuPoint(anchor, new Windows.Foundation.Point(anchor.ActualWidth / 2, anchor.ActualHeight / 2));
        ItemMenu.Open(anchor, entries);
    }

    /// <summary>
    /// [S-6416] The item menu, as Windows 11's File Explorer draws it: which commands, in which
    /// order, is <see cref="FolderMenu.Item"/>'s (the SDK's one file menu rule, tested); each line's
    /// icon, words and key are <see cref="FileMenuEntries"/>' (the desktop icons' too), and
    /// <see cref="ItemMenu"/> puts the row commands into the icon row. This says what each does here.
    /// </summary>
    private List<ItemMenuEntry> ItemEntries()
    {
        var selected = SelectedEntries();
        var paths = selected.Select(e => e.FullPath).ToList();
        var single = selected.Count == 1 ? selected[0] : (FolderEntry?)null;
        var target = new FileMenuTarget(
            FileMenuPlace.Folder,
            command => RunItemCommand(command, selected, paths, single),
            command => command == FileCommand.OpenWith && single is { } file ? OpenWithEntries(file.FullPath) : [],
            OpensFolder: single is { IsDirectory: true });

        return [.. FileMenu.Follow(FolderMenu.Item(selected, Navigates, _widgetHost.FileClipboard.HasFiles, _config.Use), ItemMenu.Explorer()).Select(line => line.Command == FileCommand.RemoveFromList
            ? new ItemMenuEntry(_config.Launches ? Glyphs.Hide : Glyphs.Clear, (_config.Launches ? FolderStr.Apps_Hide : FolderStr.RecentFiles_Remove).Text(), () => _source.Remove(paths), Shortcut: FileMenu.Accelerator(FileCommand.Delete))
            : FileMenuEntries.Entry(line, target))];
    }

    /// <summary>[S-6416] "Open with" for one file: the shared submenu.</summary>
    private List<ItemMenuEntry> OpenWithEntries(string path) => FileMenuEntries.OpenWith(_widgetHost.ExplorerMenus, _widgetHost.FileOps, path);

    private void RunItemCommand(FileCommand command, List<FolderEntry> selected, List<string> paths, FolderEntry? single)
    {
        switch (command)
        {
            case FileCommand.Cut:
                CopySelection(cut: true);
                break;
            case FileCommand.Copy:
                CopySelection(cut: false);
                break;
            case FileCommand.Paste:
                // Into the folder that was right-clicked, as Explorer's Paste on a folder does.
                _ = PasteAsync(single?.FullPath ?? CurrentPath);
                break;
            case FileCommand.Rename:
                RenameSelection();
                break;
            case FileCommand.Share:
                RunShellVerb(paths, "Windows.ModernShare");
                break;
            case FileCommand.Delete:
                _ = DeleteSelectionAsync();
                break;
            case FileCommand.Open:
                OpenSelection();
                break;
            case FileCommand.OpenInNewWindow when single is { } folder:
                _widgetHost.FileOps.Open(folder.FullPath);
                break;
            case FileCommand.OpenFileLocation:
                FileMenuEntries.OpenFileLocation(_widgetHost.FileOps, paths);
                break;
            case FileCommand.PinToQuickAccess:
                RunShellVerb(paths, "pintohome");
                break;
            case FileCommand.PinToStart:
                RunShellVerb(paths, "pintostartscreen");
                break;
            case FileCommand.CompressToZip:
                _ = CompressAsync(selected);
                break;
            case FileCommand.CopyAsPath:
                FileMenuEntries.CopyAsPath(paths);
                break;
            case FileCommand.KeepOnDevice:
                _widgetHost.FileOps.SetCloudPin(paths, CloudPin.Pin);
                break;
            case FileCommand.FreeUpSpace:
                _widgetHost.FileOps.SetCloudPin(paths, CloudPin.Unpin);
                break;
            case FileCommand.Properties:
                _widgetHost.FileOps.Properties(paths);
                break;
            case FileCommand.ShowMoreOptions:
                ShowShellMenu(paths);
                break;
        }
    }

    /// <summary>[S-6418] The background menu: <see cref="FolderMenu.Background"/>'s commands, drawn as the item menu's.</summary>
    private List<ItemMenuEntry> BackgroundEntries()
    {
        var here = CurrentPath;
        var facts = new FolderBackgroundFacts(
            HasPath: here.Length > 0,
            Listed: here.Length > 0 && _source.Snapshot.Status is FolderListingStatus.Ok or FolderListingStatus.Empty,
            HasItems: _shown.Count > 0,
            ClipboardHasFiles: _widgetHost.FileClipboard.HasFiles,
            CanGoUp: Navigates && _place?.History.CanGoUp == true,
            Place: _config.Use.HasFlag(FileListUse.Place));
        var target = new FileMenuTarget(
            FileMenuPlace.Folder,
            command => RunBackgroundCommand(command, here),
            command => command == FileCommand.New ? NewEntries() : []);

        return [.. FolderMenu.Background(facts).Select(line => BackgroundEntry(line, here, target))];
    }

    /// <summary>The widget's own three lines (Select all, Up, Open in Explorer); every other is the shared file menu's.</summary>
    private ItemMenuEntry BackgroundEntry(FileMenuLine line, string here, FileMenuTarget target)
    {
        var disabled = !line.Enabled;

        return line.Command switch
        {
            FileCommand.SelectAll => new(Glyphs.SelectAll, FolderStr.WidgetsB_Folder_SelectAll.Text(), () =>
            {
                _selection.SelectAll();
                RefreshSelectionVisuals();
            }, Disabled: disabled, Shortcut: FileMenu.Accelerator(line.Command)),
            FileCommand.Up => new(Glyphs.MoveUp, FolderStr.WidgetsB_Folder_Up.Text(), GoUp),
            FileCommand.OpenInExplorer => new(Glyphs.FolderOpen, Str.Folder_OpenInExplorer.Text(), () => _widgetHost.FileOps.Open(here), Disabled: disabled),

            // Ctrl+Shift+C copies the selection's paths ([S-6417]); with nothing selected it copies nothing, so this line shows no key.
            FileCommand.CopyAsPath => FileMenuEntries.Entry(line, target) with { Shortcut = null },
            _ => FileMenuEntries.Entry(line, target),
        };
    }

    private void RunBackgroundCommand(FileCommand command, string here)
    {
        switch (command)
        {
            case FileCommand.Paste:
                _ = PasteAsync(here);
                break;
            case FileCommand.Refresh:
                _surface?.RequestRefresh();
                break;
            case FileCommand.CopyAsPath:
                FileMenuEntries.CopyAsPath([here]);
                break;
            case FileCommand.Properties:
                _widgetHost.FileOps.Properties([here]);
                break;
            case FileCommand.ShowMoreOptions:
                ShowShellMenu(null);
                break;
        }
    }

    /// <summary>[S-1331] New: Folder, then the ShellNew templates.</summary>
    private List<ItemMenuEntry> NewEntries()
    {
        var templates = _widgetHost.Folders.NewFileTemplatesAsync() is { IsCompletedSuccessfully: true } done ? done.Result : [];
        return FileMenuEntries.New(templates, NewFolder, newShortcut: null, NewFile);
    }

    /// <summary>[S-6417] Alt+Enter: the selection's properties, or the shown folder's when nothing is selected.</summary>
    private void ShowProperties()
    {
        var paths = _selection.Selected;
        if (paths.Count > 0)
        {
            _widgetHost.FileOps.Properties(paths);
        }
        else if (CurrentPath.Length > 0)
        {
            _widgetHost.FileOps.Properties([CurrentPath]);
        }
    }

    /// <summary>[S-6416] One of the shell's own commands (Share, the pins); said at the widget when Windows has none here.</summary>
    private void RunShellVerb(IReadOnlyList<string> paths, string verb)
    {
        if (!_widgetHost.ExplorerMenus.InvokeVerb(paths, verb, Window()))
        {
            ShowNote(this, FolderStr.FolderMenu_ShellFailed.Text());
        }
    }

    /// <summary>
    /// [S-6419] Compress to ZIP file: one new ZIP beside the items, named after the one the menu was
    /// opened on, then renamed in place as Explorer does.
    /// </summary>
    private async Task CompressAsync(List<FolderEntry> selected)
    {
        try
        {
            var here = CurrentPath;

            if (selected.Count == 0 || here.Length == 0)
            {
                return;
            }

            var named = _selection.Focus is { } focus && selected.FirstOrDefault(e => string.Equals(e.FullPath, focus, StringComparison.OrdinalIgnoreCase)) is { Name.Length: > 0 } focused
                ? focused
                : selected[0];
            var name = FileMenu.ZipName(named.Name, named.IsDirectory, _source.Snapshot.Entries.Select(e => e.Name));
            var zip = await _widgetHost.Folders.CompressAsync([.. selected.Select(e => e.FullPath)], Path.Combine(here, name)).ConfigureAwait(true);

            if (zip is null)
            {
                ShowNote(this, FolderStr.FolderMenu_ZipFailed.Text());
                return;
            }

            if (!_detached && string.Equals(here, CurrentPath, StringComparison.OrdinalIgnoreCase))
            {
                _renameAfterLoad = zip;
                _source.Refresh();
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "compressing failed", ex);
        }
    }

    /// <summary>
    /// [S-1330] The card's own menu (right-click on the header): open the folder in Explorer, refresh.
    /// [S-1746] The view, the size, the columns, hidden items and extensions are how the widget looks:
    /// they are in its settings only.
    /// </summary>
    public IReadOnlyList<WidgetAction> ContextActions
    {
        get
        {
            // [S-1326] What the head has no room for ([S-6710]: two buttons at most): Forward and Home where they can act.
            List<WidgetAction> actions = [];
            if (_place is { } place)
            {
                if (Navigates && place.History.CanGoForward)
                {
                    actions.Add(new(Glyphs.Forward, FolderStr.Folder_Forward.Text(), GoForward));
                }

                if (Navigates && !place.History.AtHome)
                {
                    actions.Add(new(Glyphs.Home, FolderStr.WidgetsB_Folder_HomeTip.Text(), GoHome));
                }

                actions.Add(new(Glyphs.FolderOpen, Str.Folder_OpenInExplorer.Text(), () => _widgetHost.FileOps.Open(CurrentPath), MenuSection.Open));
            }

            actions.AddRange(_frame.Actions);
            actions.Add(new(Glyphs.Refresh, Str.Common_Refresh.Text(), () => _source.Refresh()));
            return actions;
        }
    }

    // ---- search ---------------------------------------------------------------------------------

    /// <summary>[S-1326] The items filter as the words change.</summary>
    private void OnSearchTyped(string text)
    {
        if (_search == text)
        {
            return;
        }

        _search = text;
        Render();
    }

    private void CloseSearch()
    {
        if (!Head.Searching && _search.Length == 0)
        {
            return;
        }

        Head.CloseSearch();
        _search = string.Empty;
        Lay();
        Render();
    }
}
