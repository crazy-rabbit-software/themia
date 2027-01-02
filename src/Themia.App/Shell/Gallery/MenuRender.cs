#if DEBUG
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// Debug only: draw the context menus ([S-1740]..[S-1744]) to PNGs, off-screen.
/// <c>Themia.exe --render menu &lt;outDir&gt; [--theme light|dark]</c>. Menus draw in the app's theme (a popup does not
/// follow an element's <c>RequestedTheme</c>), on their own ground ([S-24260]).
/// <para>
/// Each menu is opened for real — the same <see cref="ItemMenu"/> a right-click opens — on a window
/// that never shows on the desktop, kept inside that window's bounds so it can be captured, and the
/// open popup's content is drawn. The card menus come from a real <see cref="WidgetCard"/> over a
/// stand-in host; the surface menu from the same builder the desktop uses.
/// </para>
/// </summary>
internal static class MenuRender
{
    private const string Scope = "menu-render";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "menu",
        "<outDir> [--theme light|dark] [--in-list]",
        """
        the context menus [S-1740]..[S-1744], each opened for real inside an off-screen window and its popup drawn: a card's in
        and out of edit mode [S-14321] [S-12951] [S-1758], the surface's, an item's [S-1741], the folder widget's [S-6416]..[S-6418],
        the desktop's icons' and background's with their submenus [S-5548] [S-5582] [S-5593] [S-5596] [S-13103] [S-13007] [S-13018];
        --in-list draws them as Windows' "commands in the list" setting has them [S-24806];
        says the process's private memory after every menu [S-1757]
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outDir = run.PathArg(0);
        System.IO.Directory.CreateDirectory(outDir);

        // [S-24806] The same pictures on every PC, whatever its own settings say.
        var look = run.Has("--in-list") ? new ExplorerMenu(CommandsInList: true, PropertiesLast: true, MoreOptions: false, CopyAsPath: true) : ExplorerMenu.Standard;
        ItemMenu.Explorer = () => look;

        using var harness = RenderHarness.Open(run);
        harness.PutAppThemeInForce();
        var root = new Grid
        {
            Background = DesignApplier.Brush("SolidBackgroundFillColorBaseBrush", Colors.Black),
        };

        var window = harness.MakeWindow("Themia menu render", root);
        UiLanguage.Apply(root);
        window.Show(860, 820);
        await RenderHarness.SettleAsync(root, "the menu render's window").ConfigureAwait(true);

        // A view with a second widget, so the layering commands have something to act on.
        var view = ViewState.Create("Render");
        var clock = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.1, 0.1, 0.2, 0.2));
        var notes = WidgetInstance.Create(new WidgetId("notes"), new FracRect(0.5, 0.1, 0.3, 0.4));
        ScratchViews.Place(view, clock);
        ScratchViews.Place(view, notes);

        // [S-23692] The desktop's background menu as the card menu's Desktop submenu holds it: built by the desktop's own builder.
        var templates = await Themia.App.Services.Files.ShellNewTemplates.GetAsync().ConfigureAwait(true);
        var host = new MenuRenderHost(harness.Ticker, view, templates);
        var card = new WidgetCard(host, clock) { Width = 200, Height = 160 };
        root.Children.Add(new Canvas { Children = { card } });
        await RenderHarness.SettleAsync(root, "the clock card").ConfigureAwait(true);
        var menuAt = new Point(16, 16);

        host.Set(editMode: true, selection: 1, canPaste: true);
        await RenderAsync(root, card.CardMenu(menuAt), System.IO.Path.Combine(outDir, "card-edit.png")).ConfigureAwait(true);

        // [S-23692] Outside edit mode, a widget with no Refresh and no Rename: both greyed in their places, no Delete ([S-12950]).
        host.Set(editMode: false, selection: 1, canPaste: false);
        await RenderAsync(root, card.CardMenu(menuAt), System.IO.Path.Combine(outDir, "card-desktop-one.png")).ConfigureAwait(true);

        // [S-1758] [S-14321] Outside edit mode: the view's own commands, then the shared lines; the desktop's
        // own menu is the Desktop submenu ([S-23692]).
        host.Set(editMode: false, selection: 1, canPaste: true);

        var drive = WidgetInstance.Create(new WidgetId("drive"), new FracRect(0.3, 0.6, 0.2, 0.2));
        ScratchViews.Place(view, drive);
        var withActions = new WidgetCard(host, drive) { Width = 200, Height = 120 };
        root.Children.Add(new Canvas { Children = { withActions } });
        await RenderHarness.SettleAsync(root, "the drive card").ConfigureAwait(true);
        await RenderAsync(root, withActions.CardMenu(menuAt), System.IO.Path.Combine(outDir, "card-desktop-actions.png")).ConfigureAwait(true);

        // [S-15830] [S-25160] Edit mode, one widget with a Refresh: Cut, Copy, Rename (greyed), Delete, Settings; Paste and Refresh under them.
        host.Set(editMode: true, selection: 1, canPaste: true);
        await RenderAsync(root, withActions.CardMenu(menuAt), System.IO.Path.Combine(outDir, "card-edit-actions.png")).ConfigureAwait(true);
        host.Set(editMode: false, selection: 1, canPaste: true);

        // [S-23420] A widget with a title bar: its Rename an icon of the row, beside its Refresh.
        var drives = WidgetInstance.Create(new WidgetId("drives"), new FracRect(0.3, 0.6, 0.2, 0.2));
        ScratchViews.Place(view, drives);
        var renames = new WidgetCard(host, drives) { Width = 260, Height = 200 };
        root.Children.Add(new Canvas { Children = { renames } });
        await RenderHarness.SettleAsync(root, "the drives card").ConfigureAwait(true);
        await RenderAsync(root, renames.CardMenu(menuAt), System.IO.Path.Combine(outDir, "card-desktop-rename.png")).ConfigureAwait(true);
        host.Set(editMode: true, selection: 1, canPaste: true);
        await RenderAsync(root, renames.CardMenu(menuAt), System.IO.Path.Combine(outDir, "card-edit-rename.png")).ConfigureAwait(true);
        host.Set(editMode: false, selection: 1, canPaste: true);

        // [S-14321] The same widget's menu from a card in another design (Liquid glass): the menu never takes a card's
        // look, it is the desktop's (no element of the card is its anchor any more).
        var glassHost = new MenuRenderHost(harness.Ticker, view, templates);
        DesignPresets.Apply(glassHost.Design, DesignPresetId.LiquidGlass);
        glassHost.Set(editMode: false, selection: 1, canPaste: true);
        var glassCard = new WidgetCard(glassHost, drive) { Width = 200, Height = 120 };
        root.Children.Add(new Canvas { Children = { glassCard } });
        await RenderHarness.SettleAsync(root, "the glass card").ConfigureAwait(true);
        await RenderAsync(root, glassCard.CardMenu(menuAt), System.IO.Path.Combine(outDir, "card-desktop-glass.png")).ConfigureAwait(true);

        var noop = static () => { };
        var surface = DesktopWindow.SurfaceEntries(
            new SurfaceMenuFacts(EditMode: true, Placing: false, CanPaste: true, HasWidgets: true),
            new SurfaceMenuActions(noop, noop, noop, noop, noop, noop, noop, noop));
        await RenderAsync(root, surface, System.IO.Path.Combine(outDir, "surface.png")).ConfigureAwait(true);

        // [S-24802] A desktop item's card in edit mode.
        var deskItem = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.6, 0.6, 0.1, 0.12));
        ScratchViews.Place(view, deskItem);
        var itemCard = new WidgetCard(host, deskItem) { Width = 90, Height = 110 };
        root.Children.Add(new Canvas { Children = { itemCard } });
        await RenderHarness.SettleAsync(root, "the desktop item's card").ConfigureAwait(true);
        host.Set(editMode: true, selection: 1, canPaste: true);
        await RenderAsync(root, itemCard.CardMenu(menuAt), System.IO.Path.Combine(outDir, "card-edit-desktopitem.png")).ConfigureAwait(true);

        // [S-25163] Three desktop icons selected there: Create fence from selection, and one word under each icon of the bar ([S-25162]).
        host.Set(editMode: true, selection: 3, canPaste: true, icons: 3);
        await RenderAsync(root, itemCard.CardMenu(menuAt), System.IO.Path.Combine(outDir, "card-edit-icons.png")).ConfigureAwait(true);

        // An item menu in File Explorer's shape: the row on top, a submenu and a danger entry below.
        List<ItemMenuEntry> item =
        [
            new(Glyphs.Open, "Open", noop, Shortcut: KeyChord.Plain(ChordKey.Enter)),
            new(Glyphs.Folder, "Show in Explorer", noop),
            ItemMenuEntry.Separator,
            new(Glyphs.Cut, "Cut", noop, Quick: QuickCommand.Cut, Shortcut: KeyChord.Ctrl(ChordKey.X)),
            new(Glyphs.Copy, "Copy", noop, Quick: QuickCommand.Copy, Shortcut: KeyChord.Ctrl(ChordKey.C)),
            new(Glyphs.Paste, "Paste", noop, Disabled: true, Quick: QuickCommand.Paste),
            new(Glyphs.Rename, "Rename", noop, Quick: QuickCommand.Rename),
            new(Glyphs.Delete, "Delete", noop, Danger: true, Quick: QuickCommand.Delete),
            ItemMenuEntry.Separator,
            new(Glyphs.Add, "New", null, Children: [new(Glyphs.NewFolder, "Folder", noop)]),
            new(Glyphs.Properties, "Properties", noop, Shortcut: KeyChord.Alt(ChordKey.Enter)),
        ];
        await RenderAsync(root, item, System.IO.Path.Combine(outDir, "item.png")).ConfigureAwait(true);

        // [S-23690] One bar command alone is a bar too.
        List<ItemMenuEntry> lone =
        [
            new(Glyphs.Open, "Open", noop),
            new(Glyphs.Folder, "Show in Explorer", noop, Disabled: true),
            ItemMenuEntry.Separator,
            new(Glyphs.Delete, "Delete", noop, Danger: true, Quick: QuickCommand.Delete),
        ];
        await RenderAsync(root, lone, System.IO.Path.Combine(outDir, "item-lone.png")).ConfigureAwait(true);

        // [S-6416]..[S-6418] The folder widget's own menus, from a real view over read-only
        // Windows folders (its module's preview): a file's, its Open with submenu, a folder's,
        // and the background's.
        var folderId = new WidgetId("folder");
        if (ModuleHost.CreateView(folderId, new CardWidgetHost(host)) is IWidgetView folderView and IWidgetPreviewMenus menus)
        {
            folderView.Attach(harness.Ticker, WidgetConfig.CreateDefault(folderId));
            root.Children.Add(new Border { Width = 1, Height = 1, Child = (FrameworkElement)folderView });
            foreach (var (name, entries) in await menus.PreviewMenusAsync().ConfigureAwait(true))
            {
                await RenderAsync(root, entries, System.IO.Path.Combine(outDir, $"folder-{name}.png")).ConfigureAwait(true);
            }

            folderView.Detach();
        }

        await RenderDesktopMenusAsync(root, outDir).ConfigureAwait(true);

        // [S-1757] The menus' pictures must cost kilobytes, not a screen-sized raster each.
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        Console.WriteLine($"menu: private {process.PrivateMemorySize64 / (1024.0 * 1024.0):0.0} MB after every menu");
        return RenderCommandLine.Passed;
    }

    /// <summary>
    /// [S-5548] [S-5582] The desktop's own menus, built by the rules and the builders a right-click runs
    /// (<see cref="DesktopCommands.Menu"/>, <see cref="DesktopBackground.Menu"/>,
    /// <see cref="AppHost.DeskMenuEntries"/>, <see cref="AppHost.DesktopBackgroundEntries"/>) over
    /// stand-in icons: a file, a link, a folder, several files, This PC, the Recycle Bin, an own icon on
    /// a path, on a web address and on an app layout, several own icons, a selection of both sources;
    /// the background menu and its View, Sort by and New submenus. A menu opening upward at a screen's
    /// lower edge (the icon row then below the list) is the framework's, over the display's work area:
    /// a popup kept inside this off-screen window does not show it, so it needs the live desktop.
    /// </summary>
    private static async Task RenderDesktopMenusAsync(Grid root, string outDir)
    {
        const string Desk = @"C:\Users\Sample\Desktop\";
        const string ThisPc = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";
        var noop = static (FileCommand _) => { };
        var facts = new DeskMenuFacts(CanEmptyBin: true, CanEditLayout: true, ClipboardHasFiles: true, OtherViews: true);
        var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Desk + "Projects" };

        static DeskIcon Item(string key) => new(key, DesktopItemKeys.IsShellItem(key) ? DeskIconKind.ShellItem : DeskIconKind.Item, key, string.Empty, Opens: true, PathExists: true, ItemClickMode.Default);
        static DeskIcon Own(string id, DeskIconKind kind, string value, bool there = false)
            => new(DesktopItemKeys.Own(id), kind, value, value, Opens: true, PathExists: there, ItemClickMode.Default);

        List<ItemMenuEntry> openWith =
        [
            new(Glyphs.Open, "Notepad", static () => { }),
            ItemMenuEntry.Separator,
            new(Glyphs.OpenWith, Str.FolderMenu_ChooseAnotherApp.Text(), static () => { }),
        ];

        // [S-24958] Move to view ›.
        var views = FileMenuEntries.Views([new("work", "Work", Glyphs.Calendar, false, false), new("play", "Play", null, false, false)], static _ => { });

        List<ItemMenuEntry> Entries(params DeskIcon[] icons)
        {
            var menu = DesktopCommands.Menu(icons, facts, folders.Contains);
            return AppHost.DeskMenuEntries(menu, icons.Length == 1 && folders.Contains(icons[0].Value), noop, () => openWith, views: views);
        }

        (string Name, List<ItemMenuEntry> Entries)[] menus =
        [
            ("file", Entries(Item(Desk + "Report.txt"))),
            ("link", Entries(Item(Desk + "Themia.lnk"))),
            ("folder", Entries(Item(Desk + "Projects"))),
            ("files", Entries(Item(Desk + "Report.txt"), Item(Desk + "Notes.txt"))),
            ("thispc", Entries(Item(ThisPc))),
            ("recyclebin", Entries(Item(DesktopCommands.RecycleBinItem))),
            ("own-path", Entries(Own("a", DeskIconKind.OwnPath, @"C:\Tools\app.exe", there: true))),
            ("own-web", Entries(Own("b", DeskIconKind.OwnWeb, "https://example.com/"))),
            ("own-layout", Entries(Own("c", DeskIconKind.OwnLayout, string.Empty))),
            ("own-several", Entries(Own("a", DeskIconKind.OwnPath, @"C:\Tools\app.exe", there: true), Own("b", DeskIconKind.OwnWeb, "https://example.com/"))),
            ("mixed", Entries(Item(Desk + "Report.txt"), Own("a", DeskIconKind.OwnPath, @"C:\Tools\app.exe", there: true))),
        ];

        foreach (var (name, entries) in menus)
        {
            await RenderAsync(root, entries, System.IO.Path.Combine(outDir, $"desk-{name}.png")).ConfigureAwait(true);
        }

        await RenderAsync(root, views, System.IO.Path.Combine(outDir, "desk-move-to-view.png")).ConfigureAwait(true);

        var templates = await Themia.App.Services.Files.ShellNewTemplates.GetAsync().ConfigureAwait(true);
        var background = AppHost.DesktopBackgroundEntries(
            DesktopBackground.Menu(new DesktopBackgroundFacts(ClipboardHasFiles: true, HasTerminal: true, ManyViews: true)),
            templates,
            static _ => { },
            static _ => { });
        await RenderAsync(root, background, System.IO.Path.Combine(outDir, "desk-background.png")).ConfigureAwait(true);

        // [S-24969] While a double-click hides everything: the way back first.
        var hidden = AppHost.DesktopBackgroundEntries(
            DesktopBackground.Menu(new DesktopBackgroundFacts(ClipboardHasFiles: true, HasTerminal: true, EverythingHidden: true)),
            templates,
            static _ => { },
            static _ => { });
        await RenderAsync(root, hidden, System.IO.Path.Combine(outDir, "desk-background-hidden.png")).ConfigureAwait(true);

        // [S-13103] With a desktop file step to take back: Explorer's Undo line after Paste shortcut.
        var undoable = AppHost.DesktopBackgroundEntries(
            DesktopBackground.Menu(new DesktopBackgroundFacts(ClipboardHasFiles: true, HasTerminal: true, Undo: DesktopUndoName.Rename)),
            templates,
            static _ => { },
            static _ => { },
            DesktopUndoName.Rename);
        await RenderAsync(root, undoable, System.IO.Path.Combine(outDir, "desk-background-undo.png")).ConfigureAwait(true);

        // [S-13007] [S-13018] Fences' small menu after a rectangle drawn with the right button, or a lasso let go over empty desktop.
        await RenderAsync(root, AppHost.FenceCreateEntries(static () => { }), System.IO.Path.Combine(outDir, "desk-fence-create.png")).ConfigureAwait(true);

        foreach (var (name, glyph) in new[] { ("view", Glyphs.View), ("sortby", Glyphs.Sort), ("new", Glyphs.Add) })
        {
            if (background.FirstOrDefault(e => e.Glyph == glyph && e.Children is not null).Children is { } children)
            {
                await RenderAsync(root, children, System.IO.Path.Combine(outDir, $"desk-background-{name}.png")).ConfigureAwait(true);
            }
        }

        // [S-5593] [S-5596] The menu as a right-click on the live desktop opens it (Windows'
        // own has no bar, so one MenuFlyout whose View, Sort by and New are sub items), each sub
        // item opened in its place: the dot of the icon size and of the sort, and New's own icons.
        var live = AppHost.DesktopBackgroundEntries(
            DesktopBackground.Menu(new DesktopBackgroundFacts(ClipboardHasFiles: false, HasTerminal: true, DesktopIconSize.Medium, DesktopSortBy.ItemType, Grid: new IconGrid(true))),
            templates,
            static _ => { },
            static _ => { });
        foreach (var (name, text) in new[] { ("view", Str.Desktop_Menu_View.Text()), ("sortby", Str.Desktop_Menu_SortBy.Text()), ("new", Str.WidgetsB_Folder_New.Text()) })
        {
            if (ItemMenu.Build(live) is MenuFlyout menu)
            {
                await ShowAndSaveAsync(root, menu, System.IO.Path.Combine(outDir, $"desk-live-{name}.png"), text).ConfigureAwait(true);
            }
        }
    }

    /// <summary>Open the menu inside the window, draw the popup's content, close it.</summary>
    internal static async Task RenderAsync(Grid root, IEnumerable<ItemMenuEntry> entries, string path)
    {
        if (ItemMenu.Build(entries) is not { } menu)
        {
            Console.WriteLine($"menu: nothing to show for {path}");
            return;
        }

        await ShowAndSaveAsync(root, menu, path).ConfigureAwait(true);
    }

    /// <summary>Open the menu inside the window, draw the popup's content, close it.</summary>
    private static async Task ShowAndSaveAsync(Grid root, FlyoutBase menu, string path, string? expand = null)
    {
        menu.ShouldConstrainToRootBounds = true;
        menu.ShowAt(root, new FlyoutShowOptions { Position = new Point(16, 16), ShowMode = FlyoutShowMode.Standard });
        var name = System.IO.Path.GetFileName(path);
        var open = (await RenderSettle.PopupsAsync(root.XamlRoot, 1, name).ConfigureAwait(true)).Count;

        // A sub item opened where it stands, as the pointer opens it: through its automation peer.
        if (expand is not null && menu is MenuFlyout list
            && list.Items.OfType<MenuFlyoutSubItem>().FirstOrDefault(s => s.Text == expand) is { } sub
            && Microsoft.UI.Xaml.Automation.Peers.FrameworkElementAutomationPeer.CreatePeerForElement(sub) is Microsoft.UI.Xaml.Automation.Provider.IExpandCollapseProvider opener)
        {
            opener.Expand();
            _ = await RenderSettle.PopupsAsync(root.XamlRoot, open + 1, name).ConfigureAwait(true);
        }

        // The command bar and its list (the "overflow") can be separate popups; each is written, the
        // first as <name>.png and the others as <name>-<n>.png.
        var popups = VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot);
        if (popups.Count == 0)
        {
            Log.Error(Scope, $"no popup opened for {path}");
            Console.WriteLine($"menu: no popup opened for {path}");
        }

        for (var i = 0; i < popups.Count; i++)
        {
            // A menu that is its bar alone has an empty list popup beside it: nothing to draw.
            if (popups[i].Child is not UIElement { ActualSize: { X: >= 1, Y: >= 1 } } content)
            {
                continue;
            }

            var target = i == 0 ? path : System.IO.Path.ChangeExtension(path, null) + $"-{i}.png";
            await RenderPng.SaveAsync(content, target).ConfigureAwait(true);
            Console.WriteLine($"menu: wrote {target}");
        }

        menu.Hide();
        _ = await RenderSettle.PopupsClosedAsync(root.XamlRoot, name).ConfigureAwait(true);
    }

    /// <summary>A card host whose mode, selection and clipboard the render sets.</summary>
    internal sealed class MenuRenderHost(Ticker ticker, ViewState view, IReadOnlyList<Themia.App.Services.Files.ShellNewTemplate> templates) : IWidgetCardHost
    {
        private bool _editMode;
        private int _selection = 1;
        private bool _canPaste;

        public void Set(bool editMode, int selection, bool canPaste, int icons = 0)
        {
            SelectedIcons = icons;
            _editMode = editMode;
            _selection = selection;
            _canPaste = canPaste;
        }

        /// <summary>[S-14321] The desktop's background menu, by the desktop's own builder: files on the clipboard, Windows Terminal there.</summary>
        public IReadOnlyList<ItemMenuEntry> DesktopLines(WidgetCard card, Point at)
            => _editMode ? [] : AppHost.DesktopBackgroundEntries(
                DesktopBackground.OnWidget(new DesktopBackgroundFacts(ClipboardHasFiles: true, HasTerminal: true)),
                templates,
                static _ => { },
                static _ => { });

        public ScreenMetrics Metrics { get; } = new(1920, 1080);

        public DesignState Design { get; } = new();

        public Ticker Ticker => ticker;

        public bool EditMode => _editMode;

        public Arrangement? LayoutForCards => view.Design;

        public bool CanPaste => _canPaste;

        public int SelectionCount => _selection;

        public int SelectedIcons { get; private set; }

        public bool IsPreview => true;

        public bool IsSelected(WidgetCard card) => true;

        public void OnGeometryPreview(WidgetCard card)
        {
            // ignore: a render does not move cards
        }

        public void OnGeometryCommitted(WidgetCard card)
        {
            // ignore: as above
        }

        public void RequestSetup(WidgetCard card)
        {
            // ignore: the menu is drawn, never clicked
        }

        public bool RequestAccounts() => false;

        public void RequestDelete(WidgetCard card)
        {
            // ignore: as above
        }

        public void RequestEditMode(bool enabled)
        {
            // ignore: as above
        }

        public void RequestSelect(WidgetCard card)
        {
            // ignore: as above
        }

        public void RequestCopy(WidgetCard card)
        {
            // ignore: as above
        }

        public void RequestCut(WidgetCard card)
        {
            // ignore: as above
        }

        public void RequestPaste()
        {
            // ignore: as above
        }

        public void RequestSaveConfig()
        {
            // ignore: nothing is persisted
        }

        public void RequestTextInput(WidgetCard card, bool wanted)
        {
            // ignore: no keyboard here
        }

        public void KeyboardPress(WidgetCard card)
        {
            // ignore: as above
        }
    }
}
#endif
