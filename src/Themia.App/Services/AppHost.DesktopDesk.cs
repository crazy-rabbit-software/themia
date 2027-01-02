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
    internal (DesktopWindow Surface, WidgetInstance Widget)? DeskPlace(string? key)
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
        _command.SettingsChanged += ReadWindowsClicks;

        // [S-5548] New ›'s file types are read once, off the UI thread, before the first menu asks for them.
        _ = ShellNewTemplates.GetAsync();
    }

    private void StopDesk()
    {
        _command.SettingsChanged -= ReadWindowsClicks;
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
        // [S-13709] An icon a fence holds stands on the fence: its name and highlight follow the fence's ground, so an icon
        // that went into or out of a fence repaints, [S-20214] and one whose fence's item background or text changed.
        var moved = DressFenced();

        // [S-19951] A fence's item size or style changed: the icons it holds repaint in it.
        // [S-24431] A free icon that came from a view of another look stands in this view's box.
        moved |= _iconsRedressed;
        if (_iconsRedressed)
        {
            _iconsRedressed = false;
            SettleDesktopDisplays();
        }

        var before = _desk.Count;
        LayoutDesk();
        if (_desk.Count != before || moved)
        {
            RepaintDesk();
        }

        // [S-25016] A fence's icons are drawn in its tone: one that came or went, or whose fence's changed.
        if (moved)
        {
            foreach (var surface in _windows.Where(w => w.IsAlive))
            {
                surface.RetintIcons();
            }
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
            var inks = fences.Fences.Where(on => on.Shown).ToDictionary(on => on.Widget.Id, on => ItemLook.OnFence(State.Design, on.Widget, Shell.DesignApplier.IsDark, previewed?.Contains(on.Widget.Id, StringComparer.Ordinal) == true ? items : null), StringComparer.Ordinal);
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
    internal void RepaintDesk()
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
    internal DeskIcon? DeskIconOf(string? key)
        => DeskPlace(key) is { } at
            ? at.Widget.Config switch
            {
                IDesktopItemConfig config => DeskIcon.Of(config, PathExists),
                _ => null,
            }
            : null;

    /// <summary>[S-5580] The icons of <paramref name="keys"/>, in their order.</summary>
    internal List<DeskIcon> DeskIcons(IReadOnlyList<string> keys) => [.. keys.Select(DeskIconOf).OfType<DeskIcon>()];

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
        _renaming?.Finish(key);
        _landings.ClearOpen();
        _returns.Clear();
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
        _renaming?.Finish();
        _landings.ClearOpen();
        _returns.Clear();
        GestureOn(surface);
        var metrics = surface.Metrics;
        if (!inFence)
        {
            _emptyPress = metrics.IsUsable && Fraction(dip, metrics) is var (pressX, pressY) ? (surface, pressX, pressY) : null;
        }

        LayoutDesk();
        var marked = _desk.Marked();
        if (!ctrl && !shift)
        {
            _desk.Clear();
        }

        DesktopTakeKeys(surface);
        _deskActive = true;

        // [S-25156] What was picked draws itself plain, or (kept by Ctrl or Shift) with the keyboard; no other icon looks otherwise.
        HostDesktopItems.Instance.RepaintPicked(marked);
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
        var marked = _desk.Marked();
        _desk.BeginBand(ctrl, shift);
        HostDesktopItems.Instance.RepaintPicked(marked);
    }

    /// <summary>[S-25156] The live surfaces' work areas and the keys the band covers, filled again at every move and never made anew.</summary>
    private readonly List<DeviceRect> _bandAreas = [];
    private readonly List<string> _bandHits = [];

    /// <summary>
    /// [S-5544] The band runs from <paramref name="start"/> to <paramref name="now"/>, both in the DIPs
    /// of <paramref name="surface"/>, which holds the pointer: one rectangle in screen space
    /// (<see cref="Themia.Core.Desktop.DesktopBand"/>), kept inside the work areas of the displays
    /// Themia is on, drawn by every surface it reaches and selecting the icons it touches on any of
    /// them (their boxes are the selection's, in screen pixels: [S-5540]). [S-25156] The boxes are those of the last layout: a move
    /// asks no card where it stands, and only the icons the band took or let go paint.
    /// </summary>
    public void DesktopBand(DesktopWindow surface, Point start, Point now)
    {
        GestureOn(surface);
        _bandAreas.Clear();
        foreach (var window in _windows)
        {
            if (window.IsAlive)
            {
                _bandAreas.Add(window.Monitor.Info.WorkArea);
            }
        }

        var display = surface.Monitor.Info.Bounds;
        var scale = surface.BandScale;
        var band = Themia.Core.Desktop.DesktopBand.Of(
            _bandAreas,
            Themia.Core.Desktop.DesktopBand.ToScreen(display, scale, start.X, start.Y),
            Themia.Core.Desktop.DesktopBand.ToScreen(display, scale, now.X, now.Y));

        foreach (var window in _windows)
        {
            if (window.IsAlive)
            {
                var info = window.Monitor.Info;
                window.ShowDesktopBand(Themia.Core.Desktop.DesktopBand.On(band, info.Bounds, info.WorkArea, window.BandScale));
            }
        }

        BandCaught = Themia.Core.Desktop.DesktopBand.Hits(band, _desk.Boxes, _bandHits).Count;
        HostDesktopItems.Instance.RepaintPicked(_desk.Band(_bandHits));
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
            case WidgetKey.NextTab or WidgetKey.PreviousTab:
                // [S-25060] The frame of the icon that has the keys.
                return StepTab(widgetId, back: key == WidgetKey.PreviousTab);
            case WidgetKey.Enter:
                OpenIcons(DeskIcons(_desk.Selected));
                return true;
            case WidgetKey.Rename:
                return Renaming.Begin(_desk.Focus, widgetId);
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
            case WidgetKey.Find:
                // [S-24959] Ctrl+F: the search over every view's icons.
                FindIconFromKeys();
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
            // [S-24959] None in sight: one of another view.
            return FindTypedElsewhere();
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
        // [S-23222] [S-24061] A live thing alone may carry it out itself (a saved network connects). Of several, each opens its place.
        if (DesktopCommands.OpenedAlone(icons) is { } alone && DeskThingAt(alone.Key)?.Open() == true)
        {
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

            _ = OpenIconAsync(one.Key, one.Launch);
        }

        if (skipped > 0)
        {
            Log.Info(Scope, $"{skipped} more selected desktop icon(s) were not opened at once");
        }
    }

    /// <summary>[S-24772] The icons being opened now: another double-click on one that takes long does not open it twice.</summary>
    private readonly HashSet<string> _opening = new(DesktopItemKeys.Comparer);

    /// <summary>
    /// [S-24772] Open one icon's target away from the UI thread: a sleeping disk, a network folder or a slow program held up the whole
    /// desktop until it answered. One that does not open says so and why.
    /// </summary>
    private async Task OpenIconAsync(string key, string? launch)
    {
        if (!_opening.Add(key))
        {
            Log.Info(Scope, "a desktop icon is being opened already");
            return;
        }

        try
        {
            var outcome = await Task.Run(() => HostLauncher.Instance.Open(launch)).ConfigureAwait(true);
            if (outcome is LaunchOutcome.Opened)
            {
                return;
            }

            Log.Warn(Scope, $"a desktop icon did not open ({outcome})");
            if (outcome is not LaunchOutcome.Cancelled && !_disposed && NotOpened(key, outcome) is { } said)
            {
                Notices.Show(new Notice(NoticeKind.Info, said));
            }
        }
        catch (Exception ex)
        {
            // Nobody awaits this: nothing may escape it.
            Log.Error(Scope, "opening a desktop icon failed", ex);
        }
        finally
        {
            _opening.Remove(key);
        }
    }

    /// <summary>What a notice says of an icon that did not open: a live thing by its own rule, any other by its name.</summary>
    private string? NotOpened(string key, LaunchOutcome outcome)
    {
        var config = DeskPlace(key)?.Widget.Config as IDesktopItemConfig;
        if (config?.Thing is { } thing)
        {
            return DeskThings.NotOpened(Strings.Current, thing, config.OwnName);
        }

        var name = config is { OwnName.Length: > 0 } ? config.OwnName : HostDesktopItems.Instance.Find(key)?.Name ?? DesktopItemKeys.FallbackName(key);
        return NotOpenedText(outcome).Format(("name", name));
    }

    private static Str NotOpenedText(LaunchOutcome outcome) => outcome switch
    {
        LaunchOutcome.Missing => Str.Desktop_NotOpened_Missing,
        LaunchOutcome.Refused => Str.Desktop_NotOpened_Refused,
        _ => Str.Desktop_NotOpened_Failed,
    };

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
        CarryOut(DeskRemovalNow(), icons, permanent);
    }

    /// <summary>[S-14320] Carry out <paramref name="removal"/> of a selection whose desktop icons are <paramref name="icons"/>.</summary>
    private void CarryOut(DeskRemoval removal, IReadOnlyList<DeskIcon> icons, bool permanent)
    {
        if (removal.WindowsIcons)
        {
            // [S-24802] This PC, the Recycle Bin: Windows itself says which of them the desktop has.
            ShellFileOps.OpenDesktopIconSettings();
            return;
        }

        if (removal.Files.Count > 0)
        {
            // [S-5597] What goes to the Recycle Bin is undoable once it is seen gone; a delete for good is not.
            DeskUndo.ExpectDelete(icons, permanent);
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

            // [S-24496] A cut of what lies on the desktop already moves no file: it is placed, the rest is moved.
            var drop = into is null && content.Effect == DropEffect.Move && content.Paths.Count > 0 ? FolderNames.OnDesktop(content.Paths) : null;
            var paths = drop?.Others ?? content.Paths;
            var surface = at?.Surface ?? KeyboardSurface ?? DesktopKeysSurface ?? _windows.FirstOrDefault(w => w.IsAlive && w.Monitor.IsPrimary);
            IReadOnlyList<string> names = paths.Count > 0 ? [.. paths.Select(Path.GetFileName).OfType<string>()] : [];

            // [S-13102] A paste of files onto the desktop is one step of the undo log once they arrive: a copy's undo
            // recycles the copies, a cut's moves them back.
            DesktopFileUndoKind? undo = content.Paths.Count == 0 ? null : content.Effect == DropEffect.Move ? DesktopFileUndoKind.Move : DesktopFileUndoKind.Copy;
            DesktopLandingHint? hint = null;
            FileOpOutcome outcome;
            if (into is null && fence is not null && DesktopFences.Find(State, fence) is { } fenced)
            {
                // [S-13005] Into a fence: what arrives lands in it.
                hint = new DesktopLandingHint(fenced.Layout.View.Id, null, null, names, Fence: fence) { Undo = undo, Sources = paths };
            }
            else if (into is null && surface is not null)
            {
                var spot = at ?? (_emptyPress is { } press && ReferenceEquals(press.Surface, surface) ? press : null);
                hint = new DesktopLandingHint(surface.CurrentViewId, spot?.X, spot?.Y, names) { Grid = surface.Surface.Grid, Undo = undo, Sources = paths };
            }

            if (drop is { Here.Count: > 0 })
            {
                PlacePasted(drop.Here, surface, at, hint);
                if (paths.Count == 0)
                {
                    HostFileClipboard.Instance.CompleteCut(content);
                    return;
                }
            }

            if (hint is not null)
            {
                ExpectLanding(hint);
            }

            if (content.Paths.Count > 0)
            {
                if (content.Effect == DropEffect.Move)
                {
                    outcome = await HostFileOps.Instance.MoveAsync(paths, destination).ConfigureAwait(true);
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

    /// <summary>[S-5543] The rename box and what a name typed in it does.</summary>
    private DesktopRenaming? _renaming;

    private DesktopRenaming Renaming => _renaming ??= new(this, _desk, DeskUndo);

    /// <summary>[S-13102] What the desktop's undo does with files.</summary>
    private DesktopUndo? _deskUndo;

    private DesktopUndo DeskUndo => _deskUndo ??= new(() => State, () => _history, () => DeskOwner);

    public string? CommitRename(string key, string text, RenameEnd end) => Renaming.Commit(key, text, end);

    public string? RenameTo(string key, string name)
    {
        LayoutDesk();
        return Renaming.To(key, name);
    }

    public void CancelRename() => _renaming?.Cancel();

    /// <summary>[S-23201] The display that shows <paramref name="widgetId"/>'s view: the one the user is on, when it does; its card may come with the next layout.</summary>
    internal DesktopWindow? SurfaceHolding(string widgetId)
    {
        bool Holds(DesktopWindow? on) => on is { IsAlive: true } && on.Layout.Find(widgetId) is not null;
        return Holds(_deskSurface) ? _deskSurface : _windows.FirstOrDefault(Holds);
    }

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
    /// (<see cref="DesktopGrid.Drop"/>), to another display's view too ([S-24951] which it is on from then). [S-13041] The held icon lands by the one drop computation: over a fence's body on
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
        var landed = moving.ConvertAll(w => w.Id);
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

                // [S-24951] It leaves its view, and its fence there.
                _ = DesktopFences.Carried(state, sourceView, widget.Widget); // ignore: a fence is not dragged here
                sourceView.Remove(widget.Id);
                targetView.Add(new WidgetInstance(widget.Widget) { Rect = spots[i] });
            }

            // [S-13041] [S-16461] Into a fence or out of one, all of them by where the held icon lands; one that left its view
            // leaves its fence there.
            DesktopFences.Land(layout, [.. landed], landed[held], to, DeskIconSize(targetView, to), searched: ClosedFences(FenceIndex.Of(layout), landed), pointer: pointer, tab: target.TabUnder(pointer));
        }, undo: UndoAction.Move);
    }

    /// <summary>
    /// [S-20220] What letting the desktop's drag go at <paramref name="dip"/> of <paramref name="target"/> would give: the icons it
    /// moves there by id, the held one, whether they are of the view shown there (another view's are not drawn there), and which of them are icons; null when it moves nothing.
    /// </summary>
    internal (IReadOnlyDictionary<string, FracRect> Landed, string Held, bool Here, IReadOnlyList<string> Icons)? DeskDragLanding(DesktopWindow target, Point dip)
        => DeskDragSpots(target, dip) is { } at
            ? (Enumerable.Range(0, at.Moving.Count).ToDictionary(i => at.Moving[i].Id, i => at.Spots[i], StringComparer.Ordinal), at.Moving[at.Held].Id, ReferenceEquals(at.From, at.To), [.. at.Moving.Where(w => w.Config is IDesktopItemConfig).Select(w => w.Id)])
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
            var grip = DesktopFences.Grip(heldRect, heldRect.X + (grabX / from.Width), DeskIconSize(sourceView, from).W, from);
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
            var fences = FenceIndex.Of(ShownArrangement(targetView, target.Surface));
            var closed = DesktopFences.Closed(fences, moving.Select(w => DesktopItemKeys.Of((IDesktopItemConfig)w.Config)), ItemOf, SearchedFences);
            var cell = DesktopFences.DropCell(fences, spots[held], to, ids, closed);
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
        var cells = DesktopSort.Arrange(ordered.Count, others, DeskIconSize(layout.View, metrics), metrics, IconCells.Of(layout, metrics));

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

    /// <summary>[S-19102] A point of a surface (its own DIPs) as a fraction of the layout it shows.</summary>
    internal static (double X, double Y) Fraction(Point dip, ScreenMetrics metrics)
        => GridGeometry.FractionAt(new DipPoint(dip.X, dip.Y), metrics);

    /// <summary>[S-19102] The box two points of a surface span, as a fraction of the layout it shows.</summary>
    internal static FracRect Fraction(Point start, Point end, ScreenMetrics metrics)
        => GridGeometry.FractionOf(new DipRect(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y), Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y)), metrics);

    /// <summary>
    /// [S-5591] [S-23884] Where what a gesture at <paramref name="dip"/> of <paramref name="surface"/> brings lands: in the
    /// fence there, else on the free desktop at that point.
    /// </summary>
    private static DesktopLandingHint LandingAt(DesktopWindow surface, Point dip, IReadOnlyList<string> names, string? onFence = null)
    {
        if ((onFence ?? surface.FenceUnder(dip)) is { } fence)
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
    private void NoteDropUndo(DropEffect effect, IReadOnlyList<string> sources)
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
    /// [S-5591] A gesture expects arrivals. [S-24969] They are seen where they land.
    /// </summary>
    private void ExpectLanding(DesktopLandingHint hint)
    {
        ShowHiddenView(hint.ViewId);
        _landings.Expect(hint);
    }

    /// <summary>[S-5591] Where one reconcile's arrivals land, and each spot's display.</summary>
    private IReadOnlyList<DesktopLandingSpot?> LandingSpots(IReadOnlyList<DesktopItem> arrivals) => _landings.Place(arrivals);

}
