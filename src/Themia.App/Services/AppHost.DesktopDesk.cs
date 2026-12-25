using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.App.Services.Devices;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Windows.Foundation;
using Themia.Core.Storage;

namespace Themia.App.Services;

/// <summary>
/// [S-5540]..[S-5549] [S-5580]..[S-5587] [S-5591] [S-11877] The desktop's gestures outside edit mode: the
/// one selection over every display's widgets, desktop icons of both sources and cards alike
/// (<see cref="DesktopSelection"/>; a desktop item under its key, an own icon under its own, a card under
/// its card key, <see cref="DesktopPicks.KeyOf"/>), the keys, F2's box, the menus and file operations, the
/// drags in, out and inside, and where an arrival lands. The rules are Core's (<see cref="DesktopCommands"/> says
/// what a command does to a selection that may mix both sources); this carries them out with the
/// host's shell parts (<see cref="HostFileOps"/>, <see cref="HostFileClipboard"/>,
/// <see cref="DragDropInterop"/>), never a copy of them; the menus are in <c>AppHost.DesktopMenus.cs</c>. UI thread.
/// </summary>
internal sealed partial class AppHost : IDesktopDesk
{
    private readonly DesktopSelection _desk = new();
    private readonly DesktopLandings _landings = new();
    private bool _deskActive;

    /// <summary>[S-5543] [S-23201] The rename box open now: the item's key, and the one card that shows it (one view on two displays has two of one widget id).</summary>
    private (string Key, string Widget, DesktopWindow Surface)? _renaming;

    /// <summary>[S-5549] [S-23201] The icon a drag has as its target now, on the display it is over.</summary>
    private (string Widget, DesktopWindow? Surface)? _dropTarget;

    /// <summary>[S-5549] The drag running from the desktop, from <see cref="BeginDrag"/> to <see cref="EndDrag"/>.</summary>
    private DeskDragState? _deskDrag;

    /// <summary>[S-5549] One drag from the desktop: what it offers (its identity), its keys, their widgets, the surface it left, the icon held and the pointer (a physical screen point) where it began.</summary>
    private sealed record DeskDragState(ItemDragOffer Offer, HashSet<string> Keys, HashSet<string> Widgets, DesktopWindow? Source, string Held, Win32.Point? Pointer)
    {
        /// <summary>When it began and whether it was dropped on the desktop: said in the log when it is found never to have ended.</summary>
        public long Began { get; } = Environment.TickCount64;

        public bool Dropped { get; set; }
    }

    /// <summary>[S-5591] The last press on empty desktop: where a paste or New › lands.</summary>
    private (DesktopWindow Surface, double X, double Y)? _emptyPress;

    /// <summary>The live surfaces in the desktop's display order, as last laid out: a box's <see cref="DesktopBox.Display"/> is its index here.</summary>
    private List<DesktopWindow> _deskDisplays = [];

    /// <summary>
    /// [S-5540] The widget that shows <paramref name="key"/> for the desktop now (a desktop item's, an own icon's, a card's) and
    /// its surface: on the display of the last gesture when that display shows it, else the first
    /// (<see cref="DesktopSelection.PlaceOf"/>, the one rule). Null when no widget shows it.
    /// </summary>
    private (DesktopWindow Surface, WidgetInstance Widget)? DeskPlace(string? key)
        => _desk.PlaceOf(key) is { Widget: { } id } box && box.Display >= 0 && box.Display < _deskDisplays.Count
            && _deskDisplays[box.Display] is { IsAlive: true } surface && surface.Layout.Find(id) is { } widget
            ? (surface, widget)
            : null;

    /// <summary>
    /// [S-5540] The surface the desktop's last gesture was on (a press, the band, the keys, a menu): an item two displays show
    /// takes its place in the selection's order there, so a range and the arrows run where the user is.
    /// </summary>
    private DesktopWindow? _deskSurface;

    /// <summary>[S-5540] The surface that shows the widget <paramref name="widgetId"/>, or null: [S-23201] the last gesture's when it does, else the first.</summary>
    private DesktopWindow? SurfaceShowing(string? widgetId)
    {
        bool Shows(DesktopWindow? surface) => widgetId is not null && surface is { IsAlive: true } && surface.CardFor(widgetId) is not null;
        return Shows(_deskSurface) ? _deskSurface : _windows.FirstOrDefault(Shows);
    }

    /// <summary>[S-5540] The desktop's gesture is on <paramref name="surface"/> now (none known keeps the last).</summary>
    internal void GestureOn(DesktopWindow? surface)
    {
        if (surface is not null)
        {
            _deskSurface = surface;
        }
    }

    // ---- IDesktopDesk: what the item widgets read --------------------------------------------------

    public bool IsSelected(string key) => _desk.IsSelected(key);

    public bool ShowsFocus(string key) => _desk.ShowsFocus(key);

    public bool Active => _deskActive;

    public string? RenamingWidget => _renaming?.Widget;

    public string? DropTargetWidget => _dropTarget?.Widget;

    /// <summary>[S-23201] Whether the rename box is on <paramref name="surface"/>'s card.</summary>
    internal bool RenamesOn(DesktopWindow surface) => !surface.MenuOpen && ReferenceEquals(_renaming?.Surface, surface);

    /// <summary>[S-23209] A menu of <paramref name="surface"/> has closed: a rename it asked for opens its box now.</summary>
    internal void MenuClosed(DesktopWindow surface)
    {
        if (RenamesOn(surface))
        {
            RepaintDesk();
        }
    }

    /// <summary>[S-23201] Whether the drag's target is <paramref name="surface"/>'s card.</summary>
    internal bool DropsOn(DesktopWindow surface) => _dropTarget is { } target && (target.Surface is null || ReferenceEquals(target.Surface, surface));

    /// <summary>[S-5570] The focused item, while the desktop has the keyboard: what Narrator is told has the focus.</summary>
    public bool IsFocused(string key) => _deskActive && DesktopItemKeys.Comparer.Equals(_desk.Focus, key);

    /// <summary>[S-5570] The item's place in the desktop's order ("3 of 12").</summary>
    public (int Position, int Count)? PositionOf(string key) => DesktopNav.PositionOf(_desk.Ordered, key);

    /// <summary>[S-5540] The desk follows the host: the listing, the layout and the clipboard's cut redraw every item widget.</summary>
    private void StartDesk()
    {
        HostDesktopItems.Instance.Desk = this;
        HostDesktopItems.Instance.OwnIcon = OwnIconOf;
        DressFenced();
        HostDesktopItems.Instance.Changed += OnDeskListingChanged;
        HostFileClipboard.Instance.Changed += RepaintDesk;
        StateChanged += OnDeskStateChanged;
        _command.SettingsChanged += HostDesktopItems.Instance.Refresh;

        // [S-5548] New ›'s file types are read once, off the UI thread, before the first menu asks for them.
        _ = ShellNewTemplates.GetAsync();
    }

    private void StopDesk()
    {
        _command.SettingsChanged -= HostDesktopItems.Instance.Refresh;
        StateChanged -= OnDeskStateChanged;
        HostFileClipboard.Instance.Changed -= RepaintDesk;
        HostDesktopItems.Instance.Changed -= OnDeskListingChanged;
        HostDesktopItems.Instance.OwnIcon = null;
        HostDesktopItems.Instance.Desk = null;
    }

    private void OnDeskListingChanged() => LayoutDesk();

    private void OnDeskStateChanged(StateChange change)
    {
        // [S-5593]..[S-5595] A view setting changed with this state: the icons are settled for it.
        SettleDesktopViewSettings();

        // [S-13709] An icon a fence holds stands on the fence: its name and highlight follow the fence's ground, so an icon
        // that went into or out of a fence repaints, [S-20214] and one whose fence's item background or text changed.
        var moved = DressFenced();

        // [S-19951] A fence's item size or style changed: the icons it holds repaint in it.
        moved |= _iconsRedressed;
        _iconsRedressed = false;
        var before = _desk.Count;
        LayoutDesk();
        if (_desk.Count != before || moved)
        {
            RepaintDesk();
        }
    }

    /// <summary>
    /// [S-13709] [S-20214] What every icon a fence holds stands on, told to the icons (<see cref="HostDesktopItems.Fenced"/>): the
    /// fence's item background and text, with <paramref name="items"/> in place of those of <paramref name="previewed"/>'s fences.
    /// Returns whether any changed.
    /// </summary>
    private bool DressFenced(IReadOnlyList<string>? previewed = null, FillChoice? items = null)
    {
        var fenced = new Dictionary<string, FenceItemInk>(StringComparer.Ordinal);
        foreach (var fences in State.Views.Select(v => v.Arrangement).Select(FencesOf))
        {
            var inks = fences.Fences.ToDictionary(on => on.Widget.Id, on => ItemLook.OnFence(State.Design, on.Widget, previewed?.Contains(on.Widget.Id, StringComparer.Ordinal) == true ? items : null), StringComparer.Ordinal);
            foreach (var (id, member) in fences.Members)
            {
                fenced[id] = inks[member.Fence.Widget.Id];
            }
        }

        var was = HostDesktopItems.Instance.Fenced;
        if (was.Count == fenced.Count && fenced.All(f => was.TryGetValue(f.Key, out var ink) && ink == f.Value))
        {
            return false;
        }

        HostDesktopItems.Instance.Fenced = fenced;
        return true;
    }

    /// <summary>[S-3731] [S-20214] The fences among <paramref name="ids"/> show an item background not yet kept, on the icons they hold; null shows what they hold again.</summary>
    internal void PreviewFenceItems(IReadOnlyList<string> ids, FillChoice? items)
    {
        if (DressFenced(ids, items))
        {
            RepaintDesk();
        }
    }

    /// <summary>[S-11877] The selection changed: every icon redraws its look, and every card on the locked desktop its corners.</summary>
    private void RepaintDesk()
    {
        HostDesktopItems.Instance.Repaint();
        foreach (var surface in _windows.Where(w => w.IsAlive))
        {
            surface.RepaintDeskSelection();
        }
    }

    /// <summary>
    /// [S-5540] [S-11877] The key a widget is selected under outside edit mode (<see cref="DesktopPicks.KeyOf"/>): a desktop
    /// item the listing holds under its own key, an own icon under its own; null for a desktop item not listed, and [S-12953]
    /// for every widget that is no icon.
    /// </summary>
    private static string? DeskKey(WidgetInstance widget)
        => DesktopPicks.KeyOf(widget, key => HostDesktopItems.Instance.Find(key) is not null);

    /// <summary>The name type-to-find and a sort read of <paramref name="key"/>: the listing's, or an own icon's as drawn.</summary>
    private string? DeskName(string key)
        => HostDesktopItems.Instance.Find(key)?.Name
            ?? (DeskPlace(key) is { Widget.Config: IDesktopItemConfig { Item.Length: 0 } own } ? own.OwnName : null);

    /// <summary>[S-11877] Whether the desktop's one selection holds <paramref name="widget"/> (an icon; no other widget is ever in it).</summary>
    public bool DeskSelects(WidgetInstance widget) => DesktopPicks.Selects(_desk, widget, DeskKey);

    /// <summary>
    /// [S-11879] A move outside edit mode begins on the desktop icon <paramref name="heldId"/> in <paramref name="layout"/>:
    /// what it carries (<see cref="DesktopPicks.Moving"/>), and the press that began it no longer narrows
    /// the selection on its release.
    /// </summary>
    public List<string> DeskMoving(Arrangement layout, string heldId)
    {
        LayoutDesk();
        _desk.CancelPress();
        return DesktopPicks.Moving(layout, _desk, heldId, DeskKey);
    }

    /// <summary>[S-11878] Whether a move of <paramref name="widgets"/> gives another target anything: a desktop item's file, an own icon's path target, [S-23880] a shell item by itself.</summary>
    public bool DeskCarriesFiles(IEnumerable<WidgetInstance> widgets)
        => DesktopCommands.Drag([.. widgets.Select(w => w.Config).OfType<IDesktopItemConfig>().Select(c => DeskIcon.Of(c, PathExists))]).Allowed != DropEffect.None;

    /// <summary>
    /// [S-11878] Whether the physical screen point <paramref name="at"/> is on Themia's desktop: inside a
    /// live surface's work area, with no app's window on top there (the window under it is a surface of
    /// ours, or the shell's own desktop).
    /// </summary>
    public bool OverDesktop(Win32.Point at)
    {
        var inside = _windows.Any(w => w.IsAlive && w.Monitor.WorkArea is var area
            && at.X >= area.Left && at.X < area.Right && at.Y >= area.Top && at.Y < area.Bottom);
        if (!inside)
        {
            return false;
        }

        var under = Win32.WindowFromPoint(at);
        var root = under == 0 ? 0 : Win32.GetAncestor(under, Win32.GaRoot);
        return root == 0 || _windows.Any(w => w.IsAlive && w.Hwnd == root) || ShellSignals.IsDesktopLayer(root);
    }

    /// <summary>[S-5580] The icon with <paramref name="key"/> as the desktop's commands see it, or null when no widget shows it.</summary>
    private DeskIcon? DeskIconOf(string? key)
        => DeskPlace(key) is { } at
            ? at.Widget.Config switch
            {
                IDesktopItemConfig config => DeskIcon.Of(config, PathExists),
                _ => null,
            }
            : null;

    /// <summary>[S-5580] The icons of <paramref name="keys"/>, in their order.</summary>
    private List<DeskIcon> DeskIcons(IReadOnlyList<string> keys) => [.. keys.Select(DeskIconOf).OfType<DeskIcon>()];

    /// <summary>Whether a local path an own icon points at is there now. Asked for a command only, never on a network path (<see cref="DeskIcon.Of"/>).</summary>
    private static bool PathExists(string path)
    {
        try
        {
            return File.Exists(path) || Directory.Exists(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Log.Debug(Scope, $"could not tell whether a desktop icon's target exists: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// [S-5540] [S-11877] The desktop icons as they sit now on every display, in physical screen pixels, handed to the
    /// selection (whose order is the desktop's), and the first widget of each key remembered. An icon that draws nothing
    /// ([S-873]) is left out.
    /// </summary>
    private void LayoutDesk()
    {
        var boxes = new List<DesktopBox>();
        var displays = new List<DesktopWindow>();
        var display = 0;
        int? gesture = null;
        foreach (var surface in _windows.Where(w => w.IsAlive).OrderBy(w => w.Monitor.Bounds.Left).ThenBy(w => w.Monitor.Bounds.Top))
        {
            if (ReferenceEquals(surface, _deskSurface))
            {
                gesture = display;
            }

            displays.Add(surface);
            var bounds = surface.Monitor.Bounds;
            // [S-19100] The layout begins at the display's visible corner.
            var corner = surface.LayoutCorner;
            foreach (var widget in surface.Layout.Widgets)
            {
                if (DeskKey(widget) is not { } key || !surface.Draws(widget.Id))
                {
                    continue;
                }

                var r = widget.Rect;
                // [S-5540] Each box knows the widget that shows it.
                boxes.Add(new DesktopBox(key, display, corner.X + (r.X * bounds.Width), corner.Y + (r.Y * bounds.Height), r.W * bounds.Width, r.H * bounds.Height, widget.Id));
            }

            display++;
        }

        _deskDisplays = displays;
        _desk.SetLayout(boxes, DeskName, gesture);
    }

    // ---- presses ----------------------------------------------------------------------------------

    public void Press(string key, bool ctrl, bool shift, string? widgetId)
    {
        GestureOn(SurfaceShowing(widgetId));
        FinishRename(key);
        _landings.ClearOpen();
        LayoutDesk();
        _desk.Press(key, ctrl, shift, active: _deskActive);
        _deskActive = true;
        RepaintDesk();
    }

    public bool Release(string key)
    {
        var again = _desk.Release(key);
        RepaintDesk();
        return again;
    }

    /// <summary>
    /// [S-5502] [S-5544] A left or right press on empty desktop: the selection goes (a band may follow), the desktop takes the keys.
    /// [S-13020] <paramref name="inFence"/>: the press was on empty body of a fence (its band); it names no place on the free
    /// desktop for a paste.
    /// </summary>
    public void DesktopEmptyPressed(DesktopWindow surface, Point dip, bool ctrl, bool shift, bool inFence = false)
    {
        FinishRename();
        _landings.ClearOpen();
        GestureOn(surface);
        var metrics = surface.Metrics;
        if (!inFence)
        {
            _emptyPress = metrics.IsUsable && Fraction(dip, metrics) is var (pressX, pressY) ? (surface, pressX, pressY) : null;
        }

        LayoutDesk();
        if (!ctrl && !shift)
        {
            _desk.Clear();
        }

        DesktopTakeKeys(surface);
        _deskActive = true;
        RepaintDesk();
    }

    /// <summary>[S-11877] Escape outside edit mode: the one selection is cleared.</summary>
    public void ClearDeskSelection()
    {
        if (_desk.Clear())
        {
            RepaintDesk();
        }
    }

    /// <summary>[S-13018] How many icons the running band touches now (a fence's items too): none offers its area.</summary>
    public int BandCaught { get; private set; }

    /// <summary>[S-5544] The band starts.</summary>
    public void DesktopBandBegin(bool ctrl, bool shift)
    {
        BandCaught = 0;
        _desk.BeginBand(ctrl, shift);
        RepaintDesk();
    }

    /// <summary>
    /// [S-5544] The band runs from <paramref name="start"/> to <paramref name="now"/>, both in the DIPs
    /// of <paramref name="surface"/>, which holds the pointer: one rectangle in screen space
    /// (<see cref="Themia.Core.Desktop.DesktopBand"/>), kept inside the work areas of the displays
    /// Themia is on, drawn by every surface it reaches and selecting the icons it touches on any of
    /// them (their boxes are the selection's, in screen pixels: [S-5540]).
    /// </summary>
    public void DesktopBand(DesktopWindow surface, Point start, Point now)
    {
        GestureOn(surface);
        var surfaces = _windows.Where(w => w.IsAlive).ToList();
        var areas = surfaces.ConvertAll(w => w.Monitor.Info.WorkArea);
        var display = surface.Monitor.Info.Bounds;
        var scale = surface.BandScale;
        var band = Themia.Core.Desktop.DesktopBand.Of(
            areas,
            Themia.Core.Desktop.DesktopBand.ToScreen(display, scale, start.X, start.Y),
            Themia.Core.Desktop.DesktopBand.ToScreen(display, scale, now.X, now.Y));

        foreach (var window in surfaces)
        {
            var info = window.Monitor.Info;
            window.ShowDesktopBand(Themia.Core.Desktop.DesktopBand.On(band, info.Bounds, info.WorkArea, window.BandScale));
        }

        List<string> hits = [.. Themia.Core.Desktop.DesktopBand.Hits(band, _desk.Boxes)];
        BandCaught = hits.Count;
        _desk.Band(hits);
        RepaintDesk();
    }

    /// <summary>[S-5544] The band is over: what it selected stays, and no display draws it any more.</summary>
    public void DesktopBandEnd()
    {
        _desk.EndBand();
        foreach (var window in _windows)
        {
            window.ShowDesktopBand(null);
        }
    }

    /// <summary>[S-5582] Properties of an own icon: edit mode with its widget selected, so its page opens (Target, Name, Icon, Name lines, Open with).</summary>
    private void ShowIconProperties(string key)
    {
        if (DeskPlace(key) is not { } at)
        {
            return;
        }

        var id = at.Widget.Id;
        SetEditMode(true);
        if (!_dispatcher.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => Select(id)))
        {
            Log.Warn(Scope, "could not queue a desktop icon's properties; edit mode is on, selecting the icon opens its page");
        }
    }

    // ---- keys -------------------------------------------------------------------------------------

    public bool Key(WidgetKey key, bool shift, string? widgetId)
    {
        GestureOn(SurfaceShowing(widgetId) ?? DesktopKeysSurface);
        LayoutDesk();
        switch (key)
        {
            case WidgetKey.Deactivate:
                // The keys went to another item widget or to empty desktop: the desktop still has them.
                if (KeyboardHolder?.Model.Config is IDesktopItemConfig || DesktopKeysSurface is not null)
                {
                    return true;
                }

                _desk.Deactivate();
                _deskActive = false;
                RepaintDesk();
                return true;
            case WidgetKey.Enter:
                OpenIcons(DeskIcons(_desk.Selected));
                return true;
            case WidgetKey.Rename:
                return BeginRename(_desk.Focus, widgetId);
            case WidgetKey.Delete or WidgetKey.DeleteFile:
            case WidgetKey.PermanentDelete:
                DeleteSelection(permanent: key == WidgetKey.PermanentDelete);
                return true;
            case WidgetKey.Copy:
            case WidgetKey.Cut:
                CopySelection(cut: key == WidgetKey.Cut);
                return true;
            case WidgetKey.Paste:
                // [S-13005] With a fence's lease, what is pasted lands in that fence.
                _ = PasteAsync(fence: FenceIdOf(widgetId));
                return true;
            case WidgetKey.CopyAsPath:
                // [S-13104] Ctrl+Shift+C: the selected files' paths, quoted, a line each, as Explorer's Copy as path.
                if (DeskIcons(_desk.Selected).Where(icon => icon.Kind == DeskIconKind.Item).Select(icon => icon.Value).ToList() is { Count: > 0 } paths)
                {
                    FileMenuEntries.CopyAsPath(paths);
                }

                return true;
            case WidgetKey.NewFolder:
                // [S-13101] Ctrl+Shift+N: a new folder where the keys are, its rename box open.
                NewFolderFromKeys(FenceIdOf(widgetId));
                return true;
            case WidgetKey.Undo:
                // [S-5597] The desktop's Ctrl+Z and Ctrl+Y step the one history, a delete's items back from the bin among its steps.
                Undo();
                return true;
            case WidgetKey.Redo:
                Redo();
                return true;
            case WidgetKey.Properties:
                ShowSelectionProperties();
                return true;
            case WidgetKey.Refresh:
                HostDesktopItems.Instance.Refresh();
                return true;
            case WidgetKey.Menu:
                // [S-5545] The Menu key opens the Windows 11 menu; Shift+F10 the shell's classic one, as Explorer.
                MenuFromKeys(classic: shift);
                return true;
        }

        if (!_desk.Key(key, shift))
        {
            return false;
        }

        _deskActive = true;
        RepaintDesk();
        return true;
    }

    public bool Type(char character)
    {
        LayoutDesk();
        if (!_desk.Type(character, Environment.TickCount64))
        {
            return false;
        }

        _deskActive = true;
        RepaintDesk();
        return true;
    }

    // ---- commands ---------------------------------------------------------------------------------

    public void Open(string key)
    {
        LayoutDesk();
        OpenIcons(DeskIcons(_desk.IsSelected(key) ? _desk.Selected : [key]));
    }

    /// <summary>
    /// [S-5530] [S-5581] Open icons by the desktop's rule: a desktop item through the launcher (a shell
    /// item by its shell name), an own icon its target through the launcher (which classifies it again)
    /// or its app layout on the display its widget is on ([S-1407]); at most
    /// <see cref="DesktopCommands.OpenAtMost"/> at once.
    /// </summary>
    private void OpenIcons(IReadOnlyList<DeskIcon> icons)
    {
        // [S-23222] A Wi-Fi network alone, saved and not joined: opening it connects. Of several, each opens Windows' page.
        if (icons is [{ Kind: DeskIconKind.OwnWifi } wifi] && DeskThings.CanConnect(wifi.Value, NetworkLinkService.Shared.Last))
        {
            _ = NetworkLinkService.Shared.ConnectAsync(wifi.Value);
            return;
        }

        var (open, skipped) = DesktopCommands.Open(icons);
        foreach (var one in open)
        {
            if (one.Layout)
            {
                if (DeskPlace(one.Key) is { } at && at.Widget.Config is IDesktopItemConfig config)
                {
                    HostAppLayouts.Instance.Launch(config.Layout, at.Surface.Hwnd);
                }

                continue;
            }

            var outcome = HostLauncher.Instance.Open(one.Launch);
            if (outcome != LaunchOutcome.Opened)
            {
                Log.Warn(Scope, $"a desktop icon did not open ({outcome})");
                if (outcome == LaunchOutcome.Missing && DeskPlace(one.Key)?.Widget.Config is IDesktopItemConfig { Thing: { } thing } icon
                    && DeskThings.NotOpened(Strings.Current, thing, icon.OwnName) is { } said)
                {
                    Notices.Show(new Notice(NoticeKind.Info, said));
                }
            }
        }

        if (skipped > 0)
        {
            Log.Info(Scope, $"{skipped} more selected desktop icon(s) were not opened at once");
        }
    }

    private nint DeskOwner => (KeyboardSurface ?? DesktopKeysSurface ?? _windows.FirstOrDefault(w => w.IsAlive))?.Hwnd ?? 0;

    /// <summary>
    /// [S-14320] What Delete does to the desktop's one selection now (<see cref="DesktopDelete"/>, outside edit mode): each
    /// selected icon's widget where the user is.
    /// </summary>
    private DeskRemoval DeskRemovalNow()
    {
        List<DeskDeleting> picked = [];
        foreach (var key in _desk.Selected)
        {
            if (DeskPlace(key) is { } at)
            {
                picked.Add(new DeskDeleting(at.Widget.Id, DeskIconOf(key)));
            }
        }

        return DesktopDelete.Of(picked, editMode: false);
    }

    /// <summary>
    /// [S-5545] [S-5583] [S-14320] Delete and Shift+Delete on the desktop, and the menus' Delete line: the shell's own "delete"
    /// on the selected desktop items' files, with the shell's own prompt as the user set it up (the Recycle Bin, or for good
    /// with Shift), as Explorer's desktop; the selected own icons' widgets are removed (<see cref="RemoveWidgets"/>: one undoable step, no prompt, no file touched; Shift changes nothing for
    /// them). A mixed selection does both.
    /// </summary>
    internal void DeleteSelection(bool permanent)
    {
        LayoutDesk();
        var icons = DeskIcons(_desk.Selected);
        var removal = DeskRemovalNow();
        if (removal.Files.Count > 0)
        {
            // [S-5597] What goes to the Recycle Bin is undoable once it is seen gone; a delete for good is not.
            ExpectDesktopDelete(icons, permanent);
            try
            {
                if (!ShellContextMenu.InvokeVerb(removal.Files, "delete", DeskOwner, shift: permanent))
                {
                    Log.Warn(Scope, $"the shell did not delete {removal.Files.Count} desktop item(s)");
                }

                // [S-23208] Read now, not when Windows reports it.
                HostDesktopItems.Instance.Refresh();
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "deleting desktop items failed", ex);
            }
        }

        RemoveWidgets(removal.Widgets);
    }

    /// <summary>
    /// [S-5545] [S-5585] Ctrl+C and Ctrl+X: the selected desktop items' files on the Windows clipboard, as
    /// Explorer puts them there (a cut is drawn faded), and with a copy each own icon's path target that
    /// is there; never a cut of a target.
    /// </summary>
    private void CopySelection(bool cut)
    {
        var clip = DesktopCommands.Clipboard(DeskIcons(_desk.Selected), cut);
        if (clip.Paths.Count > 0 && !HostFileClipboard.Instance.SetFiles(clip.Paths, clip.Cut))
        {
            Log.Warn(Scope, "the desktop selection could not be put on the clipboard");
        }

        RepaintDesk();
    }

    /// <summary>
    /// [S-5545] [S-5591] Ctrl+V and the menus' Paste: what the clipboard holds into the user's desktop
    /// folder through the shell's copy or move (a cut empties the clipboard after), its arrivals landing
    /// at <paramref name="at"/> (the background menu's click), else in the view of the display that has
    /// the keys, at the last press on its empty desktop, else at the next free cell. With
    /// <paramref name="into"/> (a folder icon's Paste) the files go into that folder instead, as
    /// Explorer's Paste on a folder, and nothing lands on the desktop.
    /// </summary>
    private async Task PasteAsync(string? into = null, (DesktopWindow Surface, double X, double Y)? at = null, string? fence = null)
    {
        try
        {
            if ((into ?? DesktopFolders.Own()) is not { } destination || HostFileClipboard.Instance.Read() is not { } content)
            {
                return;
            }

            var surface = at?.Surface ?? KeyboardSurface ?? DesktopKeysSurface ?? _windows.FirstOrDefault(w => w.IsAlive && w.Monitor.IsPrimary);
            IReadOnlyList<string> names = content.Paths.Count > 0 ? [.. content.Paths.Select(Path.GetFileName).OfType<string>()] : [];

            // [S-13102] A paste of files onto the desktop is one step of the undo log once they arrive: a copy's undo
            // recycles the copies, a cut's moves them back.
            DesktopFileUndoKind? undo = content.Paths.Count == 0 ? null : content.Effect == DropEffect.Move ? DesktopFileUndoKind.Move : DesktopFileUndoKind.Copy;
            DesktopLandingHint? hint = null;
            FileOpOutcome outcome;
            if (into is null && fence is not null && DesktopFences.Find(State, fence) is { } fenced)
            {
                // [S-13005] Into a fence: what arrives lands in it.
                hint = new DesktopLandingHint(fenced.Layout.View.Id, null, null, names, Fence: fence) { Undo = undo, Sources = content.Paths };
            }
            else if (into is null && surface is not null)
            {
                var spot = at ?? (_emptyPress is { } press && ReferenceEquals(press.Surface, surface) ? press : null);
                hint = new DesktopLandingHint(surface.CurrentViewId, spot?.X, spot?.Y, names) { Grid = surface.Surface.Grid, Undo = undo, Sources = content.Paths };
            }

            if (hint is not null)
            {
                ExpectLanding(hint);
            }

            if (content.Paths.Count > 0)
            {
                if (content.Effect == DropEffect.Move)
                {
                    outcome = await HostFileOps.Instance.MoveAsync(content.Paths, destination).ConfigureAwait(true);
                    if (outcome == FileOpOutcome.Done)
                    {
                        HostFileClipboard.Instance.CompleteCut(content);
                    }
                }
                else
                {
                    outcome = await HostFileOps.Instance.CopyAsync(content.Paths, destination).ConfigureAwait(true);
                }

                if (outcome != FileOpOutcome.Done && hint is not null)
                {
                    ForgetLanding(hint);
                }
            }
            else if (content.VirtualFiles > 0)
            {
                HostFileClipboard.Instance.SaveVirtualFiles(destination);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "pasting onto the desktop failed", ex);
        }
    }

    // ---- rename -----------------------------------------------------------------------------------

    /// <summary>
    /// [S-5543] [S-5584] F2: the focused icon's name becomes a box on its widget (the one the keys came
    /// from, else the one holding the keyboard, else its widget on the display of the last gesture, [S-5540]). A desktop item is renamed
    /// through the shell, an own icon by its label; shell items are not renamed in place.
    /// </summary>
    private bool BeginRename(string? key, string? widgetId)
    {
        if (key is null || !CanRename(key))
        {
            return false;
        }

        var widget = widgetId is not null && WidgetShows(widgetId, key) ? widgetId
            : KeyboardHolder?.Model is { Config: IDesktopItemConfig held } holder && DesktopItemKeys.Comparer.Equals(DesktopItemKeys.Of(held), key) ? holder.Id
            : DeskPlace(key) is { } place ? place.Widget.Id
            : null;
        if (widget is null)
        {
            return false;
        }

        // [S-23201] On the display the user is on, when its view holds the icon: a new one's card may come with the next layout.
        bool Holds(DesktopWindow? on) => on is { IsAlive: true } && on.Layout.Find(widget) is not null;
        if ((Holds(_deskSurface) ? _deskSurface : _windows.FirstOrDefault(Holds)) is not { } surface)
        {
            return false;
        }

        _renaming = (key, widget, surface);
        _renamingAlso = _desk.Selected.Count > 1 && _desk.IsSelected(key)
            ? [.. DeskIcons(_desk.Selected).Where(i => i.Kind == DeskIconKind.Item && !DesktopItemKeys.Comparer.Equals(i.Key, key) && CanRename(i.Key)).Select(i => i.Key)]
            : [];
        RepaintDesk();
        return true;
    }

    private bool WidgetShows(string widgetId, string key)
        => State.Views.SelectMany(v => v.Widgets).Any(w => w.Id == widgetId && w.Config is IDesktopItemConfig c && DesktopItemKeys.Comparer.Equals(DesktopItemKeys.Of(c), key));

    /// <summary>[S-13005] The fence a widget id names (a fence holding the keyboard, or one of its icons), or null.</summary>
    private string? FenceIdOf(string? widgetId)
    {
        if (widgetId is null)
        {
            return null;
        }

        if (DesktopFences.Find(State, widgetId) is not null)
        {
            return widgetId;
        }

        foreach (var layout in State.Views.Select(v => v.Arrangement))
        {
            if (layout.Find(widgetId)?.Config is IDesktopItemConfig icon && DesktopFences.Holding(layout, DesktopItemKeys.Of(icon)) is { } fence)
            {
                return fence.Widget.Id;
            }
        }

        return null;
    }

    /// <summary>
    /// [S-13101] Ctrl+Shift+N on the desktop: a new folder in the user's desktop folder, landing in the fence that has the
    /// keys, else at the last press on the empty desktop of the display with the keys, else at its first free spot; its
    /// rename box opens ([S-5552]) and it is one step of the undo log ([S-13102]).
    /// </summary>
    private void NewFolderFromKeys(string? fence)
    {
        if (fence is not null)
        {
            NewFolder(fence);
            return;
        }

        var surface = KeyboardSurface ?? DesktopKeysSurface ?? _windows.FirstOrDefault(w => w.IsAlive && w.Monitor.IsPrimary);
        if (surface is null || DesktopFolders.Own() is not { } desktop)
        {
            return;
        }

        if (HostFileOps.Instance.NewFolder(desktop) is not { } created || Path.GetFileName(created) is not { Length: > 0 } name)
        {
            Log.Warn(Scope, "Ctrl+Shift+N made no folder on the desktop");
            return;
        }

        double? x = null;
        double? y = null;
        if (_emptyPress is { } press && ReferenceEquals(press.Surface, surface))
        {
            (x, y) = (press.X, press.Y);
        }

        ExpectLanding(new DesktopLandingHint(surface.CurrentViewId, x, y, [name], Renames: true) { Grid = surface.Surface.Grid, Undo = DesktopFileUndoKind.NewFolder });
    }

    public string? CommitRename(string key, string text, RenameEnd end)
    {
        var also = _renamingAlso;
        if (_renaming is not { } box || !DesktopItemKeys.Comparer.Equals(box.Key, key))
        {
            CancelRename();
            return null;
        }

        // [S-23206] Tab goes on to a neighbour in the order as it is now, before the new name changes a key.
        var next = end is RenameEnd.Next or RenameEnd.Previous
            ? DesktopRename.Neighbour([.. _desk.Ordered.Select(b => b.Key)], key, end == RenameEnd.Previous, CanRename)
            : null;
        string? why = null;
        if (DesktopItemKeys.IsOwn(key))
        {
            CancelRename();
            RenameOwnIcon(key, text);
        }
        else if (HostDesktopItems.Instance.Find(key) is { } item)
        {
            why = also.Count > 0 ? RenameSeveral(item, also, text) : Rename(item, text, closeBox: true);
        }
        else
        {
            CancelRename();
        }

        if (why is not null)
        {
            if (end != RenameEnd.Leave)
            {
                return why;
            }

            // [S-23202] Left with a name Windows refuses: the item keeps its own, and the user is told; an emptied box is no name to speak of.
            CancelRename();
            if (!string.IsNullOrWhiteSpace(text))
            {
                Notices.Show(new Notice(NoticeKind.Warning, why) { Key = "desktop-rename" });
            }

            return null;
        }

        if (next is not null)
        {
            GestureOn(box.Surface);
            _desk.SelectWhenShown(next);
            _ = BeginRename(next, null); // ignore: one that went meanwhile opens no box
        }

        return null;
    }

    /// <summary>[S-5543] [S-5584] Whether the icon under <paramref name="key"/> can be renamed in place: an own icon, or a desktop item the shell renames.</summary>
    private bool CanRename(string key) => DesktopCommands.Rename(DeskIconOf(key)) switch
    {
        DeskRename.None => false,
        DeskRename.Shell => HostDesktopItems.Instance.Find(key) is { } item && DesktopRename.CanRename(item),
        _ => true,
    };

    /// <summary>
    /// [S-5570] A screen reader's value pattern sets the name: F2's rules without the box ([S-5543],
    /// [S-5584]); shell items are not renamed.
    /// </summary>
    public string? RenameTo(string key, string name)
    {
        LayoutDesk();
        if (DesktopItemKeys.IsOwn(key))
        {
            RenameOwnIcon(key, name);
            return null;
        }

        return HostDesktopItems.Instance.Find(key) is { } item && DesktopRename.CanRename(item)
            ? Rename(item, name, closeBox: false)
            : null;
    }

    /// <summary>
    /// [S-5584] An own icon's label is set to <paramref name="typed"/> (the target's own name, or
    /// nothing, clears it): one undo step, and none when the name is the one it has.
    /// </summary>
    private void RenameOwnIcon(string key, string typed)
    {
        if (DeskPlace(key) is not { } at || at.Widget.Config is not IDesktopItemConfig config
            || at.Widget.Config.Clone() is not IDesktopItemConfig probe || !probe.RenameOwn(typed))
        {
            return;
        }

        // A widget's content is no part of the layout an undo restores: the step carries the two names itself.
        Mutate(_ => config.RenameOwn(typed), undo: UndoAction.Change, effect: new OwnIconNameStep(at.Widget.Id, config.OwnName, probe.OwnName));
    }

    /// <summary>[S-5543] One rename by F2's rules: the sentence why not, or null once handed to the shell (or unchanged).</summary>
    private string? Rename(DesktopItem item, string text, bool closeBox)
    {
        var result = DesktopRename.Commit(item, text, DesktopRename.Siblings(item.Key, HostDesktopItems.Instance.Items));
        switch (result.Verdict)
        {
            case DesktopRenameVerdict.Invalid:
                return FileNames.Message(result.Problem);
            case DesktopRenameVerdict.Clash:
                return Str.Desktop_Rename_Clash.Text();
            case DesktopRenameVerdict.Rename when result.FullName is { } full:
                if (closeBox)
                {
                    CancelRename();
                }

                _ = RenameAsync(item.Key, full);
                return null;
            default:
                if (closeBox)
                {
                    CancelRename();
                }

                return null;
        }
    }

    /// <summary>[S-23744] The other icons selected when the open rename box was asked for, which its name is for too; empty for one.</summary>
    private IReadOnlyList<string> _renamingAlso = [];

    /// <summary>
    /// [S-23744] F2 with several selected, as Explorer: the name typed for one is every one's, numbered, each keeping its
    /// extension. One operation of the shell's and one step of the undo log. Returns why not, as <see cref="Rename"/>.
    /// </summary>
    private string? RenameSeveral(DesktopItem item, IReadOnlyList<string> also, string text)
    {
        var typed = DesktopRename.Commit(item, text, []);
        if (typed.Verdict == DesktopRenameVerdict.Invalid)
        {
            return FileNames.Message(typed.Problem);
        }

        CancelRename();
        if (typed is not { Verdict: DesktopRenameVerdict.Rename, FullName: { } full })
        {
            return null;
        }

        var items = HostDesktopItems.Instance.Items;
        _ = RenameAllAsync(DesktopRename.Several(item, [.. also.Select(HostDesktopItems.Instance.Find).OfType<DesktopItem>()], full, items));
        return null;
    }

    private async Task RenameAllAsync(IReadOnlyList<(string Key, string FullName)> renames)
    {
        try
        {
            List<(string Old, string New)> pairs = [.. renames.Select(r => (r.Key, Path.Combine(Path.GetDirectoryName(r.Key) ?? string.Empty, r.FullName)))];
            _desk.SelectWhenShown(pairs[0].New);
            _pendingRenames.AddRange(pairs.Select(p => (p.Old, p.New, DesktopUndoReads)));
            if (await HostDesktopItems.Instance.RenamingAsync(pairs, () => ShellFileOps.RenameAllAsync(renames)).ConfigureAwait(true) != FileOpOutcome.Done)
            {
                _desk.Expect(null);
                Log.Info(Scope, "not every one of several desktop items was renamed (the shell said no, or the user cancelled)");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "renaming several desktop items failed", ex);
        }
    }

    /// <summary>[S-5543] Through the shell's own rename (its prompts, Explorer's undo); the notification then rewrites the key ([S-5520]).</summary>
    private async Task RenameAsync(string key, string fullName)
    {
        try
        {
            var folder = Path.GetDirectoryName(key) ?? string.Empty;
            _desk.SelectWhenShown(Path.Combine(folder, fullName));

            // [S-13102] Once a read of the desktop hears it, the rename is one step of the undo log.
            var renamed = Path.Combine(folder, fullName);
            _pendingRenames.Add((key, renamed, DesktopUndoReads));
            if (await HostFileOps.Instance.RenameAsync(key, fullName).ConfigureAwait(true) != FileOpOutcome.Done)
            {
                // Nothing comes under the new name: the item is still what it was.
                _pendingRenames.RemoveAll(r => DesktopItemKeys.Comparer.Equals(r.New, renamed));
                _desk.Expect(null);
                Log.Info(Scope, "a desktop item was not renamed (the shell said no, or the user cancelled)");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "renaming a desktop item failed", ex);
        }
    }

    public void CancelRename()
    {
        if (_renaming is null)
        {
            return;
        }

        _renaming = null;
        RepaintDesk();
    }

    /// <summary>
    /// [S-5543] [S-23202] A press anywhere but on the item being renamed (<paramref name="pressed"/>) takes the name typed, as
    /// Explorer's desktop does; the view hands over its box's text (<see cref="IDesktopIconView.FinishRename"/>).
    /// </summary>
    private void FinishRename(string? pressed = null)
    {
        if (_renaming is not { } box || (pressed is not null && DesktopItemKeys.Comparer.Equals(pressed, box.Key)))
        {
            return;
        }

        if (box.Surface.IsAlive)
        {
            (box.Surface.CardFor(box.Widget)?.View as IDesktopIconView)?.FinishRename();
        }

        // The card may be gone, or its box not made yet: nothing was typed then.
        if (_renaming == box)
        {
            CancelRename();
        }
    }

    // ---- drags ------------------------------------------------------------------------------------

    /// <summary>
    /// [S-5549] [S-5586] The drag of the selection (the held icon alone when it is not selected) begins:
    /// the keys and widgets in it, the surface it leaves and the pointer's place are kept until
    /// <see cref="EndDrag"/>, and what it offers another target is the desktop's one rule
    /// (<see cref="DesktopCommands.Drag"/>: the desktop items' files and each own icon's path target;
    /// with no file at all only the drag's marker, so everything but the desktop refuses it). The view
    /// starts it as XAML's drag in the same pointer handler (<see cref="Themia.Sdk.WinUI.ItemDrag"/>).
    /// Onto Explorer, an app, the Recycle Bin or a folder icon the target does what it does; onto empty
    /// desktop of any display the widgets move ([S-5546]). A drag that never ended is replaced.
    /// </summary>
    public ItemDragOffer? BeginDrag(string key, nint window)
    {
        LayoutDesk();
        _desk.CancelPress();
        if (!_desk.IsSelected(key))
        {
            _desk.Press(key, ctrl: false, shift: false);
        }

        var keys = _desk.Selected;
        if (keys.Count == 0)
        {
            return null;
        }

        if (_deskDrag is { } leaked)
        {
            // A real leak now: the view ends its drag on XAML's completion, on DropCompleted and when it
            // leaves the tree (ItemDrag.StartAsync). What is known of the one that did not is said.
            Log.Warn(Scope, "a drag of desktop icons begins while an earlier one never ended; the earlier one is dropped "
                + $"(begun {Environment.TickCount64 - leaked.Began} ms ago, {leaked.Keys.Count} icon(s), "
                + $"{(leaked.Dropped ? "dropped on the desktop" : "no drop on the desktop seen")}, its surface {(leaked.Source is { IsAlive: true } ? "alive" : "gone")})");
        }

        var source = _windows.FirstOrDefault(w => w.IsAlive && w.Hwnd == window) ?? DeskPlace(key)?.Surface;
        var widgets = new HashSet<string>(
            keys.Select(k => DeskPlace(k)?.Widget.Id).OfType<string>(),
            StringComparer.Ordinal);
        var drag = DesktopCommands.Drag(DeskIcons(keys));
        var offer = new ItemDragOffer(drag.Paths, DesktopCommands.DragEffects(drag))
        {
            ShellItems = drag.ShellItems,
            ShellIdList = drag.ShellItems.Count > 0 ? DragDropInterop.ShellIdList(drag.ShellItems) : [],
        };

        // [S-13047] Where the move it came from was pressed (its cards are back where they started): the icon held where it was grabbed.
        var pressed = source?.HandedMove is { } handed ? handed.Press : Win32.GetCursorPos(out var pointer) ? pointer : (Win32.Point?)null;
        _deskDrag = new DeskDragState(offer, new HashSet<string>(keys, DesktopItemKeys.Comparer), widgets, source, key, pressed);
        _dropTarget = null;
        RepaintDesk();
        Log.Debug(Scope, $"{keys.Count} desktop icon(s) dragged ({offer.Paths.Count} file(s), {offer.Effects})");
        return offer;
    }

    /// <summary>
    /// [S-5549] [S-13047] [S-13048] The picture of the dragged icons: the one the move it came from showed under the pointer, the
    /// held icon alone (<see cref="DesktopWindow.HandedMove"/>, composed by <see cref="DesktopWindow.DeskDragPicture"/> as the
    /// move began), the same bitmap held at the same grab, so the picture does not change as the move becomes the shell's drag.
    /// Null for none.
    /// </summary>
    public DragPicture? DragPicture(ItemDragOffer drag)
        => _deskDrag is { } running && ReferenceEquals(running.Offer, drag) ? running.Source?.HandedMove?.Picture : null;

    /// <summary>[S-5549] The drag is over, however it ended: its state goes and the icons are drawn at rest. A drag that was replaced meanwhile clears nothing.</summary>
    public void EndDrag(ItemDragOffer drag)
    {
        if (_deskDrag is not { } running || !ReferenceEquals(running.Offer, drag))
        {
            return;
        }

        _deskDrag = null;
        _dropTarget = null;
        RepaintDesk();
    }

    /// <summary>
    /// [S-13025] A drag of ours is about to start from the window <paramref name="window"/>: the surface it is becomes the
    /// foreground window now (<see cref="DesktopWindow.TakeForegroundForDrag"/>). True when it is; a window that is no
    /// surface of ours (the layout editor) is left as it is.
    /// </summary>
    public bool TakeForegroundForDrag(nint window)
        => _windows.FirstOrDefault(w => w.IsAlive && w.Hwnd == window) is not { } surface || surface.TakeForegroundForDrag();

    public bool Dragging(string key) => _deskDrag is { } drag && drag.Keys.Contains(key);

    /// <summary>[S-5549] Whether a drag from the desktop is running (a drop on empty desktop then moves widgets).</summary>
    public bool DeskDragRunning => _deskDrag is not null;

    /// <summary>[S-5546] Whether the widget <paramref name="widgetId"/> is one of the icons in the drag running from the desktop.</summary>
    public bool DeskDragHolds(string widgetId) => _deskDrag is { } drag && drag.Widgets.Contains(widgetId);

    public void SetDropTarget(string? widgetId) => SetDropTarget(widgetId, null);

    /// <summary>[S-5549] [S-23201] The icon <paramref name="widgetId"/> on <paramref name="surface"/> is a drag's target now (null: none is).</summary>
    internal void SetDropTarget(string? widgetId, DesktopWindow? surface)
    {
        (string Widget, DesktopWindow? Surface)? target = widgetId is null ? null : (widgetId, surface);
        if (_dropTarget != target)
        {
            _dropTarget = target;
            RepaintDesk();
        }
    }

    /// <summary>
    /// [S-5546] [S-11878] The shell's drag of desktop icons (a move that left the desktop, [S-11878]) let go
    /// back on empty desktop of <paramref name="target"/> at <paramref name="dip"/>: the dragged widgets of
    /// the display it started on (icons of both sources, and any card selected with them) move there as one
    /// block, the held icon where its picture is, snapped to the widget grid as a move is
    /// (<see cref="DesktopGrid.Drop"/>), to another display's view too (one widget per desktop item in a view:
    /// one already there gives way). [S-13041] The held icon lands by the one drop computation: over a fence's body on
    /// its cell, and the icons land in a fence or out of one by where they stand (<see cref="DesktopFences.Land"/>), as a
    /// move on the desktop does. One undo step, never a file operation.
    /// </summary>
    public void MoveDeskDrag(DesktopWindow target, Point dip)
    {
        if (_deskDrag is { } drag)
        {
            drag.Dropped = true;
        }

        if (DeskDragSpots(target, dip) is not { } at)
        {
            return;
        }

        var (sourceView, targetView, moving, held, spots) = at;
        var to = target.Metrics;
        var ids = new HashSet<string>(moving.Select(w => w.Id), StringComparer.Ordinal);
        var pointer = GridGeometry.FractionAt(new DipPoint(dip.X, dip.Y), to);

        Mutate(state =>
        {
            // [S-20895] On what the target display shows.
            if (EditArrangement(targetView, target.Surface) is not { } layout)
            {
                return;
            }

            for (var i = 0; i < moving.Count; i++)
            {
                var widget = moving[i];
                if (ReferenceEquals(sourceView, targetView))
                {
                    if (layout.Find(widget.Id) is { } placed)
                    {
                        placed.Rect = spots[i];
                    }

                    continue;
                }

                var itemKey = widget.Config is IDesktopItemConfig item ? item.Item : string.Empty;
                sourceView.Remove(widget.Id);
                if (itemKey.Length > 0)
                {
                    targetView.RemoveAll(w => w.Config is IDesktopItemConfig c && DesktopItemKeys.Comparer.Equals(c.Item, itemKey));
                }

                targetView.Add(new WidgetInstance(widget.Widget) { Rect = spots[i] });
            }

            // [S-13041] [S-16461] Into a fence or out of one, all of them by where the held icon lands; one that left its view
            // leaves its fence there.
            DesktopFences.Land(layout, ids, moving[held].Id, to, DeskIconSize(to), searched: SearchedFences, pointer: pointer);
        }, undo: UndoAction.Move);
    }

    /// <summary>
    /// [S-20220] What letting the desktop's drag go at <paramref name="dip"/> of <paramref name="target"/> would give: the icons it
    /// moves there by id, and the held one; null when it is another view's (its icons are not drawn there) or moves nothing.
    /// </summary>
    internal (IReadOnlyDictionary<string, FracRect> Landed, string Held)? DeskDragLanding(DesktopWindow target, Point dip)
        => DeskDragSpots(target, dip) is { } at && ReferenceEquals(at.From, at.To)
            ? (Enumerable.Range(0, at.Moving.Count).ToDictionary(i => at.Moving[i].Id, i => at.Spots[i], StringComparer.Ordinal), at.Moving[at.Held].Id)
            : null;

    /// <summary>[S-5546] [S-13041] Where the running drag's icons land at <paramref name="dip"/> of <paramref name="target"/>: one computation for the drop and what is shown before it.</summary>
    private (ViewState From, ViewState To, List<WidgetInstance> Moving, int Held, IReadOnlyList<FracRect> Spots)? DeskDragSpots(DesktopWindow target, Point dip)
    {
        if (_deskDrag is not { } drag || ItemKind is null)
        {
            return null;
        }

        var to = target.Metrics;
        var sourceSurface = drag.Source ?? target;
        var from = sourceSurface.Metrics;
        if (!to.IsUsable || !from.IsUsable)
        {
            return null;
        }

        var sourceView = State.ViewForMonitor(sourceSurface.Monitor.Id);
        var targetView = State.ViewForMonitor(target.Monitor.Id);
        var moving = ShownArrangement(sourceView, sourceSurface.Surface).Widgets.Where(w => DeskKey(w) is { } key && drag.Keys.Contains(key)).ToList();
        var held = moving.FindIndex(w => DesktopItemKeys.Comparer.Equals(DeskKey(w), drag.Held));
        if (moving.Count == 0 || held < 0)
        {
            return null;
        }

        // The moved rects in the target display's fractions, through DIPs.
        FracRect Into(FracRect r) => new(r.X * from.Width / to.Width, r.Y * from.Height / to.Height, r.W * from.Width / to.Width, r.H * from.Height / to.Height);
        // Where the held icon's corner is now: the pointer less where the icon was grabbed, so it lands
        // where its picture is. Without the press's place (a drag begun by the keys of a screen reader), its middle.
        var heldRect = moving[held].Rect;
        var (heldW, heldH) = (heldRect.W * from.Width, heldRect.H * from.Height);
        var grabX = heldW / 2;
        var grabY = heldH / 2;
        if (drag.Pointer is { } pressed && sourceSurface.Monitor.Bounds.Width > 0)
        {
            var scale = sourceSurface.Monitor.Bounds.Width / from.Width;
            var corner = sourceSurface.LayoutCorner;
            grabX = Math.Clamp(((pressed.X - corner.X) / scale) - (heldRect.X * from.Width), 0, heldW);
            grabY = Math.Clamp(((pressed.Y - corner.Y) / scale) - (heldRect.Y * from.Height), 0, heldH);
        }

        // [S-20224] Rows of a List are carried by the part the pointer holds the held one by, as in a move.
        var carried = moving.ConvertAll(w => w.Rect);
        if (moving[held].Config is IDesktopItemConfig { HeldLook.IsRow: true })
        {
            var grip = DesktopFences.Grip(heldRect, heldRect.X + (grabX / from.Width), DeskIconSize(from).W, from);
            var by = grip.X - heldRect.X;
            carried = moving.ConvertAll(w => w.Config is IDesktopItemConfig { HeldLook.IsRow: true } && Lattice.Same(w.Rect.W, heldRect.W) ? w.Rect with { X = w.Rect.X + by, W = grip.W } : w.Rect);
            grabX -= by * from.Width;
        }

        FracRect[] dragged = [.. carried.Select(Into)];
        var (x, y) = Fraction(new Point(dip.X - grabX, dip.Y - grabY), to);

        // [S-11878] The block lands as a move does: snapped to the grid, kept in reach; nothing is pushed aside.
        var spots = DesktopGrid.Drop(dragged, held, x, y, to);

        // [S-13041] The held icon on the cell of what it lands on (a fence's body), the block with it.
        var ids = new HashSet<string>(moving.Select(w => w.Id), StringComparer.Ordinal);
        if (moving.TrueForAll(w => w.Config is IDesktopItemConfig))
        {
            var cell = DesktopFences.DropCell(FenceIndex.Of(ShownArrangement(targetView, target.Surface)), spots[held], to, ids, SearchedFences);
            var (dx, dy) = (cell.X - spots[held].X, cell.Y - spots[held].Y);
            spots = [.. spots.Select(r => r with { X = r.X + dx, Y = r.Y + dy })];
        }

        return (sourceView, targetView, moving, held, spots);
    }

    /// <summary>
    /// [S-5554] [S-5556] Sort by: the desktop icons of the view <paramref name="surface"/> shows, of both
    /// sources (an own icon with the files, by its name as drawn), go back
    /// into the grid from the work area's top-left corner in the order of <paramref name="by"/>, around
    /// the view's other widgets, which stay. One undo step of the arrangement, never a file operation;
    /// an item with no free cell left stays where it was.
    /// </summary>
    private void SortDesk(DesktopWindow surface, DesktopSortBy by)
    {
        var metrics = surface.Metrics;
        if (!metrics.IsUsable || ItemKind is null)
        {
            return;
        }

        var layout = ShownArrangement(State.ViewForMonitor(surface.Monitor.Id), surface.Surface);
        var widgets = new Dictionary<string, WidgetInstance>(DesktopItemKeys.Comparer);

        // [S-13042] A fence's icons are its own to order (its Sort by): the free ones are sorted.
        foreach (var widget in DesktopFences.FreeIcons(layout))
        {
            if (widget.Config is IDesktopItemConfig config)
            {
                widgets.TryAdd(DesktopItemKeys.Of(config), widget);
            }
        }

        if (widgets.Count == 0)
        {
            // [S-5596] The sort is remembered even with nothing to arrange: the dot follows the choice.
            Mutate(state => state.Desktop.Sort = by, undo: null);
            return;
        }

        // An own icon sorts with the files, by its name as drawn.
        var ordered = DesktopSort.Order(widgets.Keys.Select(ItemOf), by, SortFacts);
        var others = layout.Widgets.Where(w => w.Config is not IDesktopItemConfig).Select(w => w.Rect).ToList();
        var cells = DesktopSort.Arrange(ordered.Count, others, DeskIconSize(metrics), metrics);

        Mutate(state =>
        {
            // [S-5596] The sort is remembered: its line carries the dot.
            state.Desktop.Sort = by;

            // [S-20895] On what the display shows.
            if (EditArrangement(layout.View, surface.Surface) is not { } edit)
            {
                return;
            }

            for (var i = 0; i < ordered.Count; i++)
            {
                if (cells[i] is { } spot && widgets.TryGetValue(ordered[i].Key, out var widget) && edit.Find(widget.Id) is { } placed)
                {
                    placed.Rect = spot;
                }
            }
        }, undo: UndoAction.Move);
    }

    /// <summary>[S-5540] The own icon <paramref name="key"/> names, on whichever view it is, or null.</summary>
    private IDesktopItemConfig? OwnIconOf(string key)
        => !DesktopItemKeys.IsOwn(key) ? null
            : State.Views.SelectMany(v => v.Widgets).Select(w => w.Config).OfType<IDesktopItemConfig>()
                .FirstOrDefault(c => c.Item.Length == 0 && DesktopItemKeys.Comparer.Equals(DesktopItemKeys.Of(c), key));

    /// <inheritdoc cref="HostDesktopItems.ItemOf"/>
    public DesktopItem ItemOf(string key) => HostDesktopItems.Instance.ItemOf(key);

    /// <summary>
    /// [S-5555] What a sort reads of one item: a file's size, extension and last write, a folder's last
    /// write. An own icon has its target's while that is a local file or folder that is there, else none.
    /// An item that cannot be read (gone a moment ago, no access) has none, logged without its name.
    /// </summary>
    private DesktopSortFacts SortFacts(DesktopItem item)
    {
        try
        {
            var path = item.Key;
            if (DesktopItemKeys.IsOwn(path))
            {
                if (OwnIconOf(path) is not { } own || DeskIcon.Of(own, PathExists).FilePath is not { } target)
                {
                    return DesktopSortFacts.None;
                }

                path = target;
            }

            var folder = new DirectoryInfo(path);
            if (item.Kind == DesktopItemKind.Folder || folder.Exists)
            {
                return folder.Exists ? new DesktopSortFacts(0, string.Empty, folder.LastWriteTimeUtc) : DesktopSortFacts.None;
            }

            var file = new FileInfo(path);
            return file.Exists ? new DesktopSortFacts(file.Length, file.Extension.ToLowerInvariant(), file.LastWriteTimeUtc) : DesktopSortFacts.None;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            Log.Warn(Scope, "could not read a desktop item's size and date for the sort", ex);
            return DesktopSortFacts.None;
        }
    }

    /// <summary>
    /// [S-5591] Files are about to be dropped on empty desktop of <paramref name="surface"/> at
    /// <paramref name="dip"/> (the shell's own drop into the desktop folder runs next): what arrives
    /// under their names lands there, in the view that display shows.
    /// </summary>
    /// <summary>[S-19102] A point of a surface (its own DIPs) as a fraction of the layout it shows.</summary>
    internal static (double X, double Y) Fraction(Point dip, ScreenMetrics metrics)
        => GridGeometry.FractionAt(new DipPoint(dip.X, dip.Y), metrics);

    /// <summary>[S-19102] The box two points of a surface span, as a fraction of the layout it shows.</summary>
    internal static FracRect Fraction(Point start, Point end, ScreenMetrics metrics)
        => GridGeometry.FractionOf(new DipRect(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y), Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y)), metrics);

    public void ExpectDeskDrop(DesktopWindow surface, Point dip, IReadOnlyList<string> names)
    {
        if (surface.Metrics.IsUsable)
        {
            ExpectLanding(LandingAt(surface, dip, names));
        }
    }

    /// <summary>
    /// [S-5591] [S-23884] Where what a gesture at <paramref name="dip"/> of <paramref name="surface"/> brings lands: in the
    /// fence there, else on the free desktop at that point.
    /// </summary>
    private static DesktopLandingHint LandingAt(DesktopWindow surface, Point dip, IReadOnlyList<string> names)
    {
        if (surface.FenceUnder(dip) is { } fence)
        {
            return new DesktopLandingHint(surface.CurrentViewId, null, null, names, Fence: fence);
        }

        var (x, y) = Fraction(dip, surface.Metrics);
        return new DesktopLandingHint(surface.CurrentViewId, x, y, names) { Grid = surface.Surface.Grid };
    }

    /// <summary>[S-5591] The names a drop brings: its files' and its virtual files'.</summary>
    internal static List<string> DropNames(Themia.App.Widgets.IWidgetDrag drag)
        => [.. drag.Paths.Select(Path.GetFileName)
            .Concat(drag.VirtualFileNames.Select(n => Path.GetFileName(n.Replace('/', Path.DirectorySeparatorChar))))
            .OfType<string>()
            .Where(n => n.Length > 0)];

    /// <summary>
    /// [S-13102] A drop into the desktop folder was carried out by the shell (<paramref name="effect"/>: what it did): the
    /// landing it expects becomes one step of the undo log once its files arrive (a copy's undo recycles them, a move's puts
    /// them back where they came from, <paramref name="sources"/>, a link's recycles the shortcuts). A drop that did nothing
    /// is no step.
    /// </summary>
    public void NoteDropUndo(DropEffect effect, IReadOnlyList<string> sources)
    {
        DesktopFileUndoKind? kind = effect switch
        {
            DropEffect.Move => DesktopFileUndoKind.Move,
            DropEffect.Copy => DesktopFileUndoKind.Copy,
            DropEffect.Link => DesktopFileUndoKind.Shortcut,
            _ => null,
        };
        if (kind is not null && _landings.Pending is { Undo: null } hint)
        {
            _landings.Expect(hint with { Undo = kind, Sources = sources });
        }
    }

    /// <summary>
    /// [S-5591] A gesture expects arrivals.
    /// </summary>
    private void ExpectLanding(DesktopLandingHint hint) => _landings.Expect(hint);

    /// <summary>[S-5591] Where one reconcile's arrivals land, and each spot's display.</summary>
    private IReadOnlyList<DesktopLandingSpot?> LandingSpots(IReadOnlyList<DesktopItem> arrivals) => _landings.Place(arrivals);

}
