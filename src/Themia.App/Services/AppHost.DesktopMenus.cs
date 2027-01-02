using Themia.App.Interop;
using Themia.App.Services.Devices;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Services;

/// <summary>
/// [S-5548] [S-5551] [S-5582] The desktop's menus outside edit mode, as Windows 11's desktop has them:
/// a right-click on an icon or on empty desktop (and the Menu key) opens the Windows 11 menu, drawn by
/// the one <see cref="ItemMenu"/> every Themia menu is; its Show more options (and Shift+F10, and a
/// right-click with Shift held) opens the shell's classic menu. Which lines a menu holds is a pure rule
/// (<see cref="DesktopCommands.Menu"/>, <see cref="DesktopBackground.Menu"/>); a file's lines are worded
/// by the builder the folder widget's menu uses (<see cref="FileMenuEntries"/>); every command runs
/// what its key runs ([S-5545]), never a second implementation.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>Where the last desktop menu opened, in screen pixels, and over which surface: Show more options opens the classic menu there.</summary>
    private (int X, int Y, nint Owner) _deskMenuAt;

    public void Context(string key, int screenX, int screenY, nint owner, bool classic)
    {
        // [S-23881] The release that ended a right-button drag is heard as a right-click too: the drag had its own menu.
        if (_rightDragged)
        {
            _rightDragged = false;
            return;
        }

        _renaming?.Finish();
        GestureOn(_windows.FirstOrDefault(w => w.IsAlive && w.Hwnd == owner));
        LayoutDesk();
        _desk.Context(key);
        _deskActive = true;
        RepaintDesk();
        ShowDeskMenu(screenX, screenY, owner, classic);
    }

    /// <summary>[S-5582] What the menu of <paramref name="icons"/> depends on now.</summary>
    private DeskMenuFacts DeskFacts(IReadOnlyList<DeskIcon> icons)
    {
        var bin = HostRecycleBin.Instance;
        var thing = icons is [{ Thing: true } one] ? DeskThingAt(one.Key) : null;
        return new DeskMenuFacts(RecycleBinState.CanEmpty(bin.Current, bin.Emptying), HostAppLayouts.Instance.CanEdit, HostFileClipboard.Instance.HasFiles,
            Thing: thing?.Commands, Acts: thing?.Act is not null, OpensNothing: thing?.OpensNothing == true, OtherViews: ViewsFor(icons).Count > 0);
    }

    /// <summary>[S-24060] What the icon under <paramref name="key"/> can do with its live thing; null where no card shows it, or it is none.</summary>
    private IDeskThingActs? DeskThingAt(string key)
        => DeskPlace(key) is { } at && at.Surface.CardFor(at.Widget.Id)?.View is IDesktopIconView icon ? icon.Thing : null;

    /// <summary>[S-24958] The views <paramref name="icons"/> can move to: all but the one that has every one of them already.</summary>
    private List<ViewState> ViewsFor(IReadOnlyList<DeskIcon> icons)
        => [.. State.Views.Where(view => !icons.All(icon => view.Widgets.Any(w => w.Config is IDesktopItemConfig c && DesktopItemKeys.Comparer.Equals(DesktopItemKeys.Of(c), icon.Key))))];

    /// <summary>Whether the desktop item <paramref name="key"/> is a folder, as the listing has it.</summary>
    private static bool IsDeskFolder(string key) => HostDesktopItems.Instance.Find(key)?.Kind == DesktopItemKind.Folder;

    /// <summary>
    /// [S-5582] The menu for the selection, by the desktop's one rule (<see cref="DesktopCommands.Menu"/>),
    /// at a screen point over <paramref name="owner"/>: the Windows 11 menu, or with
    /// <paramref name="classic"/> (Shift+F10, Shift held) the shell's classic menu at once where the
    /// selection has one.
    /// </summary>
    private void ShowDeskMenu(int screenX, int screenY, nint owner, bool classic)
    {
        var icons = DeskIcons(_desk.Selected);
        var menu = DesktopCommands.Menu(icons, DeskFacts(icons), IsDeskFolder);
        if (menu.Lines.Count == 0)
        {
            return;
        }

        _deskMenuAt = (screenX, screenY, owner);
        if (classic && menu.Classic.Count > 0)
        {
            ShowClassicItemMenu(menu, icons);
            return;
        }

        try
        {
            var surface = _windows.FirstOrDefault(w => w.IsAlive && w.Hwnd == owner) ?? KeyboardSurface ?? DesktopKeysSurface;
            var single = icons.Count == 1 ? icons[0] : null;
            var entries = DeskMenuEntries(
                menu,
                opensFolder: single is { Kind: DeskIconKind.Item } && IsDeskFolder(single.Value),
                command => RunDeskCommand(command, icons, menu),
                () => single is { Kind: DeskIconKind.Item }
                    ? FileMenuEntries.OpenWith(HostExplorerMenus.Instance, HostFileOps.Instance, single.Value)
                    : [],
                single is { Thing: true } ? DeskThingAt(single.Key)?.Act : null,
                FileMenuEntries.Views(
                    ViewsFor(icons).Select(view => new ViewBarItem(view.Id, view.Name, string.IsNullOrEmpty(view.Icon) ? null : view.Icon, false, false, view.Color)),
                    id => MoveToView(id, [.. icons.Select(icon => icon.Key)])));
            if (surface is null || !surface.OpenMenuAtScreen(screenX, screenY, entries))
            {
                Log.Warn(Scope, "the desktop icon menu did not open");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the desktop icon menu failed", ex);
        }

        RepaintDesk();
    }

    /// <summary>
    /// [S-5582] A desktop icon menu's lines for <see cref="ItemMenu"/>: the rule's lines through the one
    /// file menu builder, on the desktop. Static: the menu render draws them too.
    /// </summary>
    internal static List<ItemMenuEntry> DeskMenuEntries(DeskMenu menu, bool opensFolder, Action<FileCommand> run, Func<IReadOnlyList<ItemMenuEntry>> openWith, (string Glyph, string Text)? act = null, IReadOnlyList<ItemMenuEntry>? views = null)
        => FileMenuEntries.Of(menu.Lines, new FileMenuTarget(
            FileMenuPlace.Desktop,
            run,
            command => command switch
            {
                FileCommand.OpenWith => openWith(),
                FileCommand.MoveToView => views ?? [],
                _ => [],
            },
            opensFolder,
            act));

    /// <summary>
    /// [S-5582] One line of the desktop icon menu, carried out on <paramref name="icons"/> (the selection
    /// the menu was opened for) by what its key runs: the selection's own cut, copy, delete, rename, open
    /// and properties ([S-5545], [S-5583]..[S-5585]).
    /// </summary>
    private void RunDeskCommand(FileCommand command, IReadOnlyList<DeskIcon> icons, DeskMenu menu)
    {
        if (icons.Count == 0)
        {
            return;
        }

        // [S-24060] What the thing of the one icon offered is its own to do.
        if (icons is [{ Thing: true } thing] && DeskThingAt(thing.Key) is { } acts && acts.Commands.Contains(command))
        {
            acts.Run(command);
            return;
        }

        var first = icons[0];
        var files = icons.Where(icon => icon.Kind == DeskIconKind.Item).Select(icon => icon.Value).ToList();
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
                _ = PasteAsync(into: first.Value);
                break;
            case FileCommand.Rename:
                Renaming.Begin(first.Key, null);
                break;
            case FileCommand.Properties when first.Rules?.ShellProperties == true:
                HostFileOps.Instance.Properties([first.Value]);
                break;
            case FileCommand.Delete or FileCommand.RemoveFromDesktop:
                DeleteSelection(permanent: false);
                break;
            case FileCommand.Open or FileCommand.OpenLayout or FileCommand.Act:
                OpenIcons(icons);
                break;
            case FileCommand.Share:
                RunShellVerb(files, "Windows.ModernShare");
                break;
            case FileCommand.PinToQuickAccess:
                RunShellVerb(files, "pintohome");
                break;
            case FileCommand.PinToStart:
                RunShellVerb(files, "pintostartscreen");
                break;
            case FileCommand.OpenFileLocation when first.Own:
                if (HostLauncher.Instance.OpenContainingFolder(first.Target) is var outcome and not LaunchOutcome.Opened)
                {
                    Log.Warn(Scope, $"a desktop icon's file location did not open ({outcome})");
                }

                break;
            case FileCommand.OpenFileLocation:
                FileMenuEntries.OpenFileLocation(HostFileOps.Instance, files);
                break;
            case FileCommand.CompressToZip:
                _ = CompressAsync(files, first.Value);
                break;
            case FileCommand.CopyAsPath:
                FileMenuEntries.CopyAsPath(files);
                break;
            case FileCommand.CopyPath or FileCommand.CopyUrl:
                if (!ClipboardWatcher.SetText(DesktopCommands.CopyText(icons)))
                {
                    Log.Warn(Scope, "could not copy a desktop icon's path to the clipboard");
                }

                break;
            case FileCommand.EditLayout:
                if (DeskPlace(first.Key) is { } held && held.Widget.Config is IDesktopItemConfig layout)
                {
                    HostAppLayouts.Instance.Edit(layout.ItemId);
                }

                break;
            case FileCommand.EmptyRecycleBin:
                _ = HostRecycleBin.Instance.EmptyAsync();
                break;
            case FileCommand.Properties:
                ShowSelectionProperties();
                break;
            case FileCommand.IconProperties:
                ShowIconProperties(first.Key);
                break;
            case FileCommand.EditMode:
                SetEditMode(true);
                break;
            case FileCommand.ShowAsWidget:
                ShowFolderAsWidget(first.Key);
                break;
            case FileCommand.CreateFence:
                // [S-13008] A fence round the selected desktop items, which move into it.
                CreateFenceFromSelection([.. icons.Select(icon => icon.Key)]);
                break;
            case FileCommand.ShowMoreOptions:
                // After the click's own menu has closed: the classic menu is tracked in a loop of its own.
                if (!_dispatcher.TryEnqueue(() => ShowClassicItemMenu(menu, icons)))
                {
                    Log.Warn(Scope, "could not queue the shell's menu for the desktop icons");
                }

                break;
            default:
                // The thing it was offered for changed while the menu was open (a stick was taken out).
                Log.Info(Scope, $"a desktop icon no longer offers '{command}'");
                break;
        }
    }

    /// <summary>[S-6416] One of the shell's own commands on desktop files (Share, the pins), logged when Windows has none here.</summary>
    private void RunShellVerb(IReadOnlyList<string> files, string verb)
    {
        try
        {
            if (files.Count > 0 && !ShellContextMenu.InvokeVerb(files, verb, DeskOwner))
            {
                Log.Info(Scope, $"the shell offers no '{verb}' for the selected desktop item(s)");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"the shell's '{verb}' failed for desktop items", ex);
        }
    }

    /// <summary>
    /// [S-5545] [S-5582] Alt+Enter and the menu's Properties: with an own icon focused, that icon's page; else the
    /// shell's Properties of the selected desktop items.
    /// </summary>
    private void ShowSelectionProperties()
    {
        if (DeskIconOf(_desk.Focus) is { Own: true } own)
        {
            ShowIconProperties(own.Key);
        }
        else if (DeskIcons(_desk.Selected).Where(icon => !icon.Own).Select(icon => icon.Value).ToList() is { Count: > 0 } items)
        {
            HostFileOps.Instance.Properties(items);
        }
    }

    /// <summary>
    /// [S-6419] Compress to ZIP file on the desktop: one new ZIP in the user's desktop folder, named
    /// after the icon the menu was opened on, landing in the next free cell with its rename box open
    /// ([S-5552]), as Explorer does.
    /// </summary>
    private async Task CompressAsync(IReadOnlyList<string> files, string named)
    {
        try
        {
            if (files.Count == 0 || DesktopFolders.Own() is not { } desktop)
            {
                return;
            }

            var name = FileMenu.ZipName(Path.GetFileName(named), IsDeskFolder(named), Directory.EnumerateFileSystemEntries(desktop).Select(Path.GetFileName).OfType<string>());
            var surface = _windows.FirstOrDefault(w => w.IsAlive && w.Hwnd == _deskMenuAt.Owner) ?? KeyboardSurface ?? DesktopKeysSurface;
            if (surface is not null)
            {
                ExpectLanding(new DesktopLandingHint(surface.CurrentViewId, null, null, [name], Renames: true) { Grid = surface.Surface.Grid });
            }

            if (await HostFolders.Instance.CompressAsync(files, Path.Combine(desktop, name)).ConfigureAwait(true) is null)
            {
                Log.Warn(Scope, "the desktop selection could not be compressed to a ZIP file");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Log.Error(Scope, "compressing desktop items failed", ex);
        }
    }

    /// <summary>
    /// [S-5548] The shell's classic menu for what <paramref name="menu"/> says it opens for
    /// (<see cref="DeskMenu.Classic"/>): the selected desktop items, every shell extension's lines with
    /// it (Send to, Open with, an archiver's), its Rename the desktop's own box (the shell has no view of
    /// the desktop's here to rename in); or an own icon's target path, as the shell has it.
    /// </summary>
    private void ShowClassicItemMenu(DeskMenu menu, IReadOnlyList<DeskIcon> icons)
    {
        if (menu.Classic.Count == 0)
        {
            return;
        }

        var (x, y, owner) = _deskMenuAt;
        var ownTarget = icons.Any(icon => icon.Own);
        try
        {
            ShellContextMenu.ShowForItems(menu.Classic, x, y, owner, ownTarget ? null : verb =>
            {
                if (!string.Equals(verb, "rename", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                Renaming.Begin(_desk.Focus, null);
                return true;
            });
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the shell's menu for desktop icons failed", ex);
        }

        RepaintDesk();
    }

    // ---- the background menu ----------------------------------------------------------------------

    /// <summary>
    /// [S-5548] A right-click on empty desktop: the Windows 11 background menu
    /// (<see cref="DesktopBackground.Menu"/>), or with <paramref name="classic"/> (Shift+F10, Shift held)
    /// the shell's classic one at once. What a command brings (a new folder, a paste) lands where the
    /// click was ([S-5591]).
    /// </summary>
    public void DesktopBackgroundMenu(DesktopWindow surface, Point dip, bool classic)
    {
        if (!DeskMenuAt(surface, dip))
        {
            return;
        }

        if (classic)
        {
            ShowClassicDesktopMenu(surface, LandingAt(surface, dip, []));
            return;
        }

        try
        {
            if (!surface.OpenMenuAt(dip, DesktopMenuLines(surface, dip)))
            {
                Log.Warn(Scope, "the desktop's background menu did not open");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the desktop's background menu failed", ex);
        }
    }

    /// <summary>[S-5548] A desktop menu opens at <paramref name="dip"/> on <paramref name="surface"/>: Show more options opens the classic menu there. False while the surface has no size.</summary>
    private bool DeskMenuAt(DesktopWindow surface, Point dip)
    {
        var metrics = surface.Metrics;
        if (!metrics.IsUsable)
        {
            return false;
        }

        var scale = surface.Monitor.Bounds.Width / metrics.Display.Width;
        var (x, y) = ShellContextMenu.ToScreen(surface.Hwnd, (int)Math.Round(dip.X * scale), (int)Math.Round(dip.Y * scale));
        _deskMenuAt = (x, y, surface.Hwnd);
        return true;
    }

    /// <summary>
    /// [S-5548] [S-14321] The background menu's lines (<see cref="DesktopBackground.Menu"/>, worded by
    /// <see cref="DesktopBackgroundEntries"/>) for a menu at <paramref name="dip"/> on <paramref name="surface"/>: empty
    /// desktop's own, or with <paramref name="onWidget"/> what a widget card's Desktop submenu holds of it
    /// (<see cref="DesktopBackground.OnWidget"/>, [S-23692]). What a command brings lands there ([S-5591]).
    /// </summary>
    internal List<ItemMenuEntry> DesktopMenuLines(DesktopWindow surface, Point dip, bool onWidget = false)
    {
        if (!DeskMenuAt(surface, dip))
        {
            return [];
        }

        // [S-23884] Known now: once the menu is open it covers the place.
        var landing = LandingAt(surface, dip, []);
        var facts = DesktopBackgroundFacts.Of(State, State.FindView(surface.CurrentViewId) ?? State.ActiveView(), surface.Monitor.Id, HostFileClipboard.Instance.HasFiles, ShellFileOps.TerminalPath() is not null, DeskUndo.Offered()) with { MoreOptions = ItemMenu.Explorer().MoreOptions, ManyViews = State.Views.Count > 1, EverythingHidden = HidesEverything(surface), Peeking = Peeking };
        var templates = ShellNewTemplates.GetAsync() is { IsCompletedSuccessfully: true } read ? read.Result : [];
        return DesktopBackgroundEntries(
            onWidget ? DesktopBackground.OnWidget(facts) : DesktopBackground.Menu(facts),
            templates,
            command => RunDesktopMenuCommand(surface, dip, landing, command),
            template => NewOnDesktop(landing, desktop => HostFileOps.Instance.NewFile(desktop, template)),
            facts.Undo,
            PeekChord);
    }

    /// <summary>
    /// [S-14321] A widget card's menu opens outside edit mode on <paramref name="surface"/>: the desktop takes the keys as a
    /// right-click on empty desktop does ([S-5550]), so the menu opens on the foreground surface, as the desktop's own menus
    /// do, and the keys reach it; before, a card whose view takes no keys left the surface in the background (its press ends
    /// the desktop's hold of the keys), and its menu opened on an inactive window, unlike the desktop's. The card is in no
    /// selection ([S-12953]): the icons' stays as it is.
    /// </summary>
    public void CardMenuOpening(DesktopWindow surface)
    {
        _renaming?.Finish();
        _landings.ClearOpen();
        _returns.Clear();
        GestureOn(surface);
        LayoutDesk();
        DesktopTakeKeys(surface);
        _deskActive = true;
        RepaintDesk();
    }

    /// <summary>
    /// [S-15832] A widget's settings from outside edit mode (the card menu's Widget settings): edit mode on, and the widget
    /// selected (its page opens as a new selection's does, [S-2343]).
    /// </summary>
    public void ShowWidgetSettings(DesktopWindow surface, WidgetInstance widget)
    {
        SetEditMode(true);
        SelectMany(surface.CurrentViewId, [widget.Id]);
    }

    /// <summary>
    /// [S-5548] The background menu's lines for <see cref="ItemMenu"/>, worded; New › is the file menus'
    /// own submenu (<see cref="FileMenuEntries.New"/>) with the shell's file types after Folder and
    /// Shortcut. Static: the menu render and <c>--check desktop-menu</c> read them too.
    /// </summary>
    private const string SizeGroup = "desktop-icon-size";
    private const string LayoutGroup = "desktop-icon-layout";
    private const string SortGroup = "desktop-sort";
    private const string SpacingGroup = "desktop-icon-spacing";

    internal static List<ItemMenuEntry> DesktopBackgroundEntries(
        IReadOnlyList<DesktopMenuEntry> lines, IReadOnlyList<ShellNewTemplate> templates, Action<DesktopMenuCommand> run, Action<ShellNewTemplate> newFile,
        DesktopUndoName? undo = null, KeyChord? peek = null)
    {
        ItemMenuEntry Entry(DesktopMenuEntry line)
        {
            if (line.IsSeparator)
            {
                return ItemMenuEntry.Separator;
            }

            if (line.Group is { } group)
            {
                return group switch
                {
                    DesktopMenuGroup.View => new(Glyphs.View, Str.Desktop_Menu_View.Text(), null, Children: [.. line.Children.Select(Entry)]),
                    DesktopMenuGroup.SortBy => new(Glyphs.Sort, Str.Desktop_Menu_SortBy.Text(), null, Children: [.. line.Children.Select(Entry)]),
                    _ => new(Glyphs.Add, Str.WidgetsB_Folder_New.Text(), null, Children: FileMenuEntries.New(
                        templates, () => run(DesktopMenuCommand.NewFolder), () => run(DesktopMenuCommand.NewShortcut), newFile)),
                };
            }

            var command = line.Command!.Value;
            void Run() => run(command);
            return command switch
            {
                // [S-5593] [S-5596] One of a set: Windows draws the dot on the one that holds.
                DesktopMenuCommand.LargeIcons => new(null, Str.Desktop_Icons_Large.Text(), Run, Checked: line.Chosen, Group: SizeGroup),
                DesktopMenuCommand.MediumIcons => new(null, Str.Desktop_Icons_Medium.Text(), Run, Checked: line.Chosen, Group: SizeGroup),
                DesktopMenuCommand.SmallIcons => new(null, Str.Desktop_Icons_Small.Text(), Run, Checked: line.Chosen, Group: SizeGroup),

                // [S-13970] The layouts, a set of their own.
                DesktopMenuCommand.TextBelowIcons => new(null, Str.Desktop_Icons_TextBelow.Text(), Run, Checked: line.Chosen, Group: LayoutGroup),
                DesktopMenuCommand.TextBesideIcons => new(null, Str.Desktop_Icons_TextBeside.Text(), Run, Checked: line.Chosen, Group: LayoutGroup),
                DesktopMenuCommand.IconsOnly => new(null, Str.Desktop_Icons_IconOnly.Text(), Run, Checked: line.Chosen, Group: LayoutGroup),

                // [S-5594] A one-shot: it arranges now, no check mark.
                DesktopMenuCommand.AutoArrangeIcons => new(null, Str.Desktop_Icons_AutoArrange.Text(), Run),
                // [S-25100] [S-25101] A switch, and while it is on the space it keeps.
                DesktopMenuCommand.AlignIconsToGrid => new(null, Str.Desktop_Icons_Align.Text(), Run, Checked: line.Checked),
                DesktopMenuCommand.CompactSpacing => new(null, Str.Desktop_Icons_SpacingCompact.Text(), Run, Checked: line.Chosen, Group: SpacingGroup),
                DesktopMenuCommand.NormalSpacing => new(null, Str.Desktop_Icons_SpacingNormal.Text(), Run, Checked: line.Chosen, Group: SpacingGroup),
                DesktopMenuCommand.WideSpacing => new(null, Str.Desktop_Icons_SpacingWide.Text(), Run, Checked: line.Chosen, Group: SpacingGroup),
                DesktopMenuCommand.ShowEverything => new(Glyphs.Show, Str.Desktop_Click_ShowEverything.Text(), Run),
                DesktopMenuCommand.ShowIcons => new(null, Str.Desktop_Icons_Show.Text(), Run, Checked: line.Checked),
                DesktopMenuCommand.SortByName => new(null, Str.Desktop_Menu_Sort_Name.Text(), Run, Checked: line.Chosen, Group: SortGroup),
                DesktopMenuCommand.SortBySize => new(null, Str.Desktop_Menu_Sort_Size.Text(), Run, Checked: line.Chosen, Group: SortGroup),
                DesktopMenuCommand.SortByItemType => new(null, Str.Desktop_Menu_Sort_Type.Text(), Run, Checked: line.Chosen, Group: SortGroup),
                DesktopMenuCommand.SortByDateModified => new(null, Str.Desktop_Menu_Sort_Date.Text(), Run, Checked: line.Chosen, Group: SortGroup),
                DesktopMenuCommand.Refresh => new(Glyphs.Refresh, Str.Desktop_Menu_Refresh.Text(), Run),
                DesktopMenuCommand.FindIcon => new(Glyphs.Search, Str.Desktop_Find.Text(), Run, Shortcut: KeyChord.Ctrl(ChordKey.F)),
                DesktopMenuCommand.Paste => new(Glyphs.Paste, Str.CtxMenu_Paste.Text(), Run, Shortcut: KeyChord.Ctrl(ChordKey.V)),
                DesktopMenuCommand.PasteShortcut => new(Glyphs.PasteShortcut, Str.Desktop_Menu_PasteShortcut.Text(), Run),
                DesktopMenuCommand.NewFolder => new(Glyphs.NewFolder, Str.CtxMenu_Folder.Text(), Run),
                DesktopMenuCommand.NewShortcut => new(Glyphs.Link, Str.Desktop_Menu_NewShortcut.Text(), Run),
                DesktopMenuCommand.DisplaySettings => new(Glyphs.Display, Str.Desktop_Menu_DisplaySettings.Text(), Run),
                DesktopMenuCommand.Personalise => new(Glyphs.Personalize, Str.Desktop_Menu_Personalise.Text(), Run),
                // Windows Terminal's own icon, as Explorer's line has it; the glyph until it is read, or for a Terminal the shell does not list.
                DesktopMenuCommand.OpenInTerminal => new(Glyphs.Terminal, Str.Desktop_Menu_OpenInTerminal.Text(), Run, IconFile: ShellFileOps.TerminalAppItem),
                // [S-65] [S-23970] Edit mode, a command under its pencil.
                DesktopMenuCommand.EditMode => new(Glyphs.Edit, Str.Shell_Menu_EditMode.Text(), Run),
                DesktopMenuCommand.Peek => new(Glyphs.Layers, Str.Peek_Show.Text(), Run, Shortcut: peek),
                DesktopMenuCommand.EndPeek => new(Glyphs.Layers, Str.Peek_Back.Text(), Run, Shortcut: peek),
                DesktopMenuCommand.AddWidget => new(Glyphs.Apps, Str.Shell_Toolbar_AddWidget.Text(), Run),
                DesktopMenuCommand.AddIcon => new(Glyphs.AddIcon, Str.IconGallery_Add.Text(), Run),
                DesktopMenuCommand.ShowMoreOptions => new(Glyphs.OpenExternal, Str.WidgetsB_Folder_MoreOptions.Text(), Run, Shortcut: KeyChord.Shift(ChordKey.F10)),

                // [S-13103] Explorer's own line: "Undo Delete", Ctrl+Z.
                DesktopMenuCommand.Undo => new(Glyphs.Undo, Str.Desktop_Undo_Line.Format(("action", UndoName(undo))), Run, Shortcut: KeyChord.Ctrl(ChordKey.Z)),
                _ => throw new ArgumentOutOfRangeException(nameof(lines), command, "a background menu command with no line"),
            };
        }

        return [.. lines.Select(Entry)];
    }

    /// <summary>[S-13103] The word the Undo line names its step by, as Explorer's ("Undo Rename").</summary>
    private static string UndoName(DesktopUndoName? name) => name switch
    {
        DesktopUndoName.Copy => Str.Desktop_Undo_Copy.Text(),
        DesktopUndoName.Move => Str.Desktop_Undo_Move.Text(),
        DesktopUndoName.NewFolder => Str.Desktop_Undo_NewFolder.Text(),
        DesktopUndoName.Shortcut => Str.Desktop_Undo_Shortcut.Text(),
        DesktopUndoName.Rename => Str.Desktop_Undo_Rename.Text(),
        DesktopUndoName.NewFile => Str.Desktop_Undo_New.Text(),
        _ => Str.Desktop_Undo_Delete.Text(),
    };

    /// <summary>
    /// [S-5548] [S-5551] [S-5554] [S-5557] One line of the background menu, opened on
    /// <paramref name="surface"/> at <paramref name="dip"/>: what it brings lands there ([S-5591]).
    /// </summary>
    private void RunDesktopMenuCommand(DesktopWindow surface, Point dip, DesktopLandingHint hint, DesktopMenuCommand command)
    {
        var metrics = surface.Metrics;
        if (!metrics.IsUsable)
        {
            return;
        }

        if (DesktopBackground.SortOf(command) is { } by)
        {
            // [S-5554] A Sort by line arranges this display's items.
            SortDesk(surface, by);
            return;
        }

        if (DesktopBackground.SizeOf(command) is { } size)
        {
            // [S-24430] A size line sets the icon size of the view in sight here.
            SetDesktopIconSize(surface.CurrentViewId, size);
            return;
        }

        if (DesktopBackground.LayoutOf(command) is { } layout)
        {
            // [S-24430] A layout line sets the icon layout of the view in sight here.
            SetDesktopIconLayout(surface.CurrentViewId, layout);
            return;
        }

        if (DesktopBackground.SpacingOf(command) is { } spacing)
        {
            // [S-25101] A spacing line sets the space between the icons of the view in sight here.
            SetIconSpacing(surface.CurrentViewId, spacing);
            return;
        }

        switch (command)
        {
            case DesktopMenuCommand.AlignIconsToGrid:
                // [S-25100] The view's in sight here, on or off.
                SetIconGrid(surface.CurrentViewId, State.FindView(surface.CurrentViewId)?.AlignIcons != true);
                break;
            case DesktopMenuCommand.AutoArrangeIcons:
                // [S-5594] Packs the icons once, now: one undo step, no setting.
                AutoArrangeDesktopIcons();
                break;
            case DesktopMenuCommand.ShowIcons:
                // [S-24803] This display's, all or none.
                ShowDesktopIcons(surface.Monitor.Id, !DesktopViews.IconsOn(State, surface.Monitor.Id));
                break;
            case DesktopMenuCommand.ShowEverything:
                // [S-24969] What a double-click hid here.
                ShowEverything(surface.Monitor.Id);
                break;
            case DesktopMenuCommand.Refresh:
                // [S-5554] Reads the desktop again, as F5.
                HostDesktopItems.Instance.Refresh();
                break;
            case DesktopMenuCommand.FindIcon:
                // [S-24959] Where the click was.
                FindIcon(surface, dip);
                break;
            case DesktopMenuCommand.Undo:
                // [S-13103] Ctrl+Z's own step.
                Undo();
                break;

            case DesktopMenuCommand.Paste:
                _ = hint.Fence is { } fence ? PasteAsync(fence: fence) : PasteAsync(at: (surface, hint.X!.Value, hint.Y!.Value));
                break;
            case DesktopMenuCommand.PasteShortcut:
                // [S-13102] The shortcuts it makes are one step: their undo recycles them.
                if (HostFileClipboard.Instance.Read() is { Paths.Count: > 0 } content)
                {
                    LinkOnDesktop(hint, content.Paths);
                }

                break;
            case DesktopMenuCommand.NewFolder:
                NewOnDesktop(hint, HostFileOps.Instance.NewFolder);
                break;
            case DesktopMenuCommand.NewShortcut:
                // Windows' own Create Shortcut wizard, which names what it makes.
                ExpectLanding(hint);
                RunDesktopVerb(surface, "NewLink");
                break;
            case DesktopMenuCommand.DisplaySettings:
                OpenSettingsPage("ms-settings:display");
                break;
            case DesktopMenuCommand.Personalise:
                OpenSettingsPage("ms-settings:personalization");
                break;
            case DesktopMenuCommand.OpenInTerminal:
                if (DesktopFolders.Own() is { } desktop)
                {
                    ShellFileOps.OpenTerminal(desktop);
                }

                break;
            case DesktopMenuCommand.Peek:
                BeginPeek(byKey: false);
                break;
            case DesktopMenuCommand.EndPeek:
                EndPeek(PeekEnd.Menu);
                break;
            case DesktopMenuCommand.EditMode:
                SetEditMode(true);
                break;
            case DesktopMenuCommand.AddWidget:
                AddWidgetFrom(surface);
                break;
            case DesktopMenuCommand.AddIcon:
                AddFrom(surface, () => surface.OpenIconGallery());
                break;
            case DesktopMenuCommand.ShowMoreOptions:
                // After the click's own menu has closed: the classic menu is tracked in a loop of its own.
                if (!_dispatcher.TryEnqueue(() => ShowClassicDesktopMenu(surface, hint)))
                {
                    Log.Warn(Scope, "could not queue the shell's background menu");
                }

                break;
        }
    }

    /// <summary>[S-5551] Add widget from a menu outside edit mode: edit mode on, then the widget gallery on that display ([S-14910]).</summary>
    public void AddWidgetFrom(DesktopWindow surface) => AddFrom(surface, surface.OpenWidgetGallery);

    /// <summary>[S-5551] [S-24160] Edit mode on, then one of the two galleries, as its button on the bar opens it.</summary>
    private void AddFrom(DesktopWindow surface, Microsoft.UI.Dispatching.DispatcherQueueHandler open)
    {
        SetEditMode(true);
        if (!_dispatcher.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, open))
        {
            Log.Warn(Scope, "could not queue Add widget or Add icon from a menu; edit mode is on, the bar's own buttons open them");
        }
    }

    private static void OpenSettingsPage(string page)
    {
        if (HostLauncher.Instance.OpenWindowsSettings(new Uri(page)) is var outcome and not LaunchOutcome.Opened)
        {
            Log.Warn(Scope, $"a Windows Settings page did not open from the desktop's menu ({outcome})");
        }
    }

    /// <summary>One of the desktop background's own shell commands by its verb ("NewLink"), as its line in the classic menu.</summary>
    private static void RunDesktopVerb(DesktopWindow surface, string verb)
    {
        try
        {
            if (!ShellContextMenu.InvokeDesktopVerb(verb, surface.Hwnd))
            {
                Log.Warn(Scope, $"the shell did not run '{verb}' on the desktop");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"the desktop's '{verb}' failed", ex);
        }
    }

    /// <summary>
    /// [S-5552] New › made something in the user's desktop folder (<paramref name="make"/>: its path, or
    /// null): it lands at the click and opens its rename box, as Explorer's New › does.
    /// </summary>
    private void NewOnDesktop(DesktopLandingHint landing, Func<string, string?> make)
    {
        if (DesktopFolders.Own() is not { } desktop)
        {
            return;
        }

        if (make(desktop) is not { } created || Path.GetFileName(created) is not { Length: > 0 } name)
        {
            Log.Warn(Scope, "New › made nothing on the desktop");
            return;
        }

        // [S-13102] What New › made is one step of the undo log (its undo recycles it), as Explorer's Undo New.
        var undo = Directory.Exists(created) ? DesktopFileUndoKind.NewFolder : DesktopFileUndoKind.NewFile;
        ExpectLanding(landing with { Names = [name], Renames = true, Undo = undo });
    }

    /// <summary>
    /// [S-5548] The shell's classic background menu (Show more options, Shift+F10): the desktop root's own
    /// lines, every extension's with them and nothing of Themia's. What a command there brings lands at
    /// the click, and what its New › made opens its rename box ([S-5552]).
    /// </summary>
    private void ShowClassicDesktopMenu(DesktopWindow surface, DesktopLandingHint landing)
    {
        var metrics = surface.Metrics;
        if (!metrics.IsUsable)
        {
            return;
        }

        try
        {
            var (x, y, _) = _deskMenuAt;
            var choice = ShellContextMenu.ShowForDesktop(x, y, surface.Hwnd);
            if (choice.Ran)
            {
                ExpectLanding(landing with { Renames = choice.New });
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the shell's background menu failed", ex);
        }
    }

    /// <summary>
    /// [S-5545] The Menu key: the Windows 11 menu for the selection at the focused icon, else the
    /// background menu; Shift+F10 (<paramref name="classic"/>) the shell's classic one, as Explorer.
    /// </summary>
    private void MenuFromKeys(bool classic)
    {
        var surface = KeyboardSurface ?? DesktopKeysSurface;
        if (surface is null)
        {
            return;
        }

        // [S-5540] The menu stands at the focused icon where the user is: its box and its surface on the display of the last gesture.
        if (_desk.Selected.Count > 0 && _desk.PlaceOf(_desk.Focus) is { } box)
        {
            var on = DeskPlace(box.Key)?.Surface ?? surface;
            ShowDeskMenu((int)box.CenterX, (int)box.CenterY, on.Hwnd, classic);
            return;
        }

        var metrics = surface.Metrics;
        DesktopBackgroundMenu(surface, new Point(metrics.Width / 2, metrics.Height / 2), classic);
    }
}
