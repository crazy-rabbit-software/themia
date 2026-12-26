using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-14910]..[S-14917] [S-16728] The widget gallery on this display, the add page (owner, 2026-11-23: "the widget gallery
/// will be the new add widget page"): opened from Add widget, a window flush under the bar hung from it by a beak ([S-16558]),
/// one of the bar's flyouts (one at a time); a drag off it is the one placement session, landing where the pointer lets go,
/// the gallery stepping aside while it is aimed and coming back after. The icon gallery is the same window ([S-23460], <c>.IconGallery.cs</c>).
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>[S-14911] The gallery's layer: over the cards, their marks and the ghost, under the bar and its flyouts.</summary>
    private readonly Canvas _galleryLayer = new();

    /// <summary>[S-14910] The gallery, while it is open on this display.</summary>
    private WidgetGalleryView? _widgetGallery;

    /// <summary>[S-14916] A placement the gallery began (a drag, [S-24140] a click or Enter): the gallery steps aside and stays for it.</summary>
    private bool _galleryDragging;

    /// <summary>[S-23581] The pointer's button holds what was dragged off either gallery: it lands where that lets go. Not so after a click or Enter ([S-24140]).</summary>
    private bool _galleryHeld;

    /// <summary>[S-16408] What the gallery's last placement holds: when it lands (on any display) the gallery closes for its settings.</summary>
    private PlacementPayload? _galleryPayload;

    private bool _galleryReleaseHooked;

    /// <summary>[S-16727] A placement of icons dragged off the icon gallery: the gallery steps aside for it and comes back after.</summary>
    private bool _galleryIcons;

    /// <summary>[S-13018] The lassoed area the gallery was opened for: Enter's widget goes into it; null for none.</summary>
    private FracRect? _galleryArea;

#if DEBUG
    /// <summary>Debug only: the gallery open here, for its render and its check.</summary>
    internal WidgetGalleryView? DebugGallery => _widgetGallery;

    /// <summary>Debug only: a flyout of the bar other than the gallery is open here (the selection's page over it would be).</summary>
    internal bool BarMenuOpenOtherThanGallery => _flyout is not null;

    /// <summary>Debug only: the selection's page is open here (after a drop off the gallery, [S-16408]).</summary>
    internal bool SelectionPageOpen => OpenPageForCheck == "selection";

    /// <summary>Debug only: the tag of the bar's entry whose page is open here; null for none ([S-23425]).</summary>
    internal string? OpenPageForCheck => _flyout is null ? null : _open.IsSelection ? "selection" : "page:" + _open.PageId;
#endif

    /// <summary>[S-14910] [S-16728] The bar's Add widget: the gallery opened, or closed again.</summary>
    private void ToggleWidgetGallery()
    {
        if (_open.IsGallery)
        {
            CloseWidgetGallery();
        }
        else
        {
            OpenWidgetGallery();
        }
    }

    /// <summary>
    /// [S-14910] [S-14912] The gallery's window on this display: every whole widget the add tree offers, by its subjects,
    /// as it was built when it opens again soon ([S-23865]).
    /// </summary>
    internal void OpenWidgetGallery()
    {
        if (!_open.IsGallery)
        {
            OpenGallery(OpenFlyout.Gallery, new WidgetGalleryCommands(BeginGalleryDrag, () => _ = _root.Focus(FocusState.Programmatic)) { PlaceHere = PlaceInArea },
                AddPage.Of([.. ModuleCatalog.Widgets.Select(d => d.Id)], ReadyMadeGroups.Offered()));

            // [S-23862] Laid here, where a layout that throws costs the gallery and not the frame.
            RescueLayout();
        }
    }

#if GALLERY_EDITOR
    /// <summary>[S-24000] The gallery open and being edited, as the start of a build with its editor asks.</summary>
    internal void EditGalleryFromStart()
        => Step(() =>
        {
            OpenWidgetGallery();
            _widgetGallery?.ToggleEditing();
        });
#endif

    /// <summary>[S-14910] [S-23460] A gallery's window under the bar, over <paramref name="page"/>. Only in edit mode and not while placing; any other flyout, the other gallery too, closes first.</summary>
    private void OpenGallery(OpenFlyout which, WidgetGalleryCommands commands, AddPage page)
    {
        if (_closed || !EditMode || _host.Placing is not null)
        {
            return;
        }

        CancelAddView();
        CloseFlyout(focusEntry: false);
        CloseWidgetGallery();
        _galleryArea = null;
        if (_restingGalleries.Remove(which.IsIcons, out var gallery))
        {
            gallery.Wake();
        }
        else
        {
            gallery = new WidgetGalleryView(commands, Backdrop, _host.State.Design, page) { Laid = RescueLayout };
            _galleryLayer.Children.Add(gallery);
        }

        _galleryRest?.Stop();
        _widgetGallery = gallery;
        Become(which);
        PlaceWidgetGallery();
        Log.Info(Scope, $"{(which.IsIcons ? "icon" : "widget")} gallery open on {_monitor.GdiName}: {gallery.Categories.Count} categories");
    }

    /// <summary>[S-14910] Close the gallery, its cards and samples with it; never while its own drag is aimed.</summary>
    private void CloseWidgetGallery()
    {
        if (_widgetGallery is not { } gallery || _galleryDragging || _galleryIcons)
        {
            return;
        }

        _galleryArea = null;

        _widgetGallery = null;

        // [S-23584] With edit mode it fades with the bar it hangs from.
        AfterLeaving(() =>
        {
            var icons = gallery.ForIcons;
            if (_closed || !EditMode || _restingGalleries.ContainsKey(icons) || _widgetGallery is { } open && open.ForIcons == icons)
            {
                LetGo(gallery);
                return;
            }

            gallery.Rest();
            _restingGalleries[icons] = gallery;
            _galleryRest ??= new(_root.DispatcherQueue, DropRestingGalleries);
            _galleryRest.Start(GalleryKept);
        });
        Become(OpenFlyout.None);
    }

    /// <summary>[S-23865] How long a closed gallery is kept for the next opening, while edit mode lasts.</summary>
    private static readonly TimeSpan GalleryKept = TimeSpan.FromMinutes(2);

    /// <summary>[S-23865] The galleries closed and kept: the icons' (true) and the widgets'.</summary>
    private readonly Dictionary<bool, WidgetGalleryView> _restingGalleries = [];

    private Services.HeldTimer? _galleryRest;

    /// <summary>[S-23865] No closed gallery is kept any longer: nobody came back, edit mode ended, the look or the language they were built in changed, or the surface goes.</summary>
    private void DropRestingGalleries()
    {
        _galleryRest?.Stop();
        if (_restingGalleries.Count == 0)
        {
            return;
        }

        foreach (var gallery in _restingGalleries.Values)
        {
            LetGo(gallery);
        }

        _restingGalleries.Clear();
        SweepReleased();
    }

    private void LetGo(WidgetGalleryView gallery)
    {
        _galleryLayer.Children.Remove(gallery);
        gallery.Dispose();
    }

    /// <summary>[S-16400] Flush under the bar, as the add page hangs, its cards on this display's grid.</summary>
    private void PlaceWidgetGallery()
    {
        var metrics = Metrics;
        if (_closed || _widgetGallery is not { } gallery || !metrics.IsUsable)
        {
            return;
        }

        // [S-19103] The gallery draws the layout in its own layer, which stands at the layout's corner: what it is told of
        // the surface (the work area, the bar's foot, the allowed area) is told from that corner.
        var corner = metrics.Origin;
        AtLayoutCorner(_galleryLayer, metrics);
        DipRect Local(DipRect r) => r with { X = r.X - corner.X, Y = r.Y - corner.Y };
        var area = WorkArea;
        var bar = EditBarRect(area);
        // [S-19302] The gallery's cards stand on the display's own grid, at no view's zoom (the view's metrics stay for the doors).
        gallery.Place(metrics.Local(), RasterScale, Local(area), bar.Y + bar.Height - corner.Y, Local(GridGeometry.AllowedDips(metrics)), SizesNow.Scale, _editBar.GalleryBox(_galleryLayer, _open.IsIcons), corner);
    }

    /// <summary>[S-13018] Enter's one widget into the lassoed area the gallery was opened for, at once; false: none, or it did not go.</summary>
    private bool PlaceInArea(Arrangement screen, IReadOnlyList<string> ids)
    {
        if (_galleryArea is not { } area || ids.Count != 1 || screen.Find(ids[0]) is not { } widget || !_host.PlaceWidgetIn(this, WidgetPick.Of(widget.Config), widget.Background, area))
        {
            return false;
        }

        CloseWidgetGallery();
        return true;
    }

    /// <summary>
    /// [S-14916] Widgets dragged off the gallery: the placement of new widgets laid as they stood starts at once, held where
    /// the pointer held them, and lands where it lets go; the gallery steps aside meanwhile, its picked cards following the ghost.
    /// <paramref name="held"/> false: taken by a click or Enter ([S-24140]), no button down, so the next click lands it and the hint says so.
    /// </summary>
    private void BeginGalleryDrag(Arrangement screen, IReadOnlyList<string> ids, Point at, bool held)
    {
        if (_closed || _widgetGallery is not { } gallery || _host.Placing is not null)
        {
            return;
        }

        // [S-19103] The gallery's point is its layer's: from the layout's corner.
        var corner = Metrics.Origin;
        var (x, y) = FractionOfDip(new Point(at.X + corner.X, at.Y + corner.Y));
        // [S-19341] Its cards stand on the display's own grid: carried onto the view's layout, which may be another screen's.
        if (PlacementPayload.ForGallery(screen, ids, x, y, new SizeDip(Metrics.Width, Metrics.Height)) is not { } payload)
        {
            return;
        }

        _galleryDragging = true;
        HoldGallery(held);
        _galleryPayload = payload;
        gallery.BeginFollow(payload.RootIds);
        _host.BeginPlacement(payload);
        if (_host.Placing is null)
        {
            // [S-1065] Refused before the ghost appears: the gallery stays as it was.
            _galleryDragging = _galleryHeld = false;
            _galleryPayload = null;
            gallery.EndFollow();
        }
    }

    /// <summary>[S-14916] [S-24140] A placement off a gallery begins: the button holds it and its release lands it, or it waits for a click, the keyboard the surface's.</summary>
    private void HoldGallery(bool held)
    {
        _galleryHeld = held;
        if (!held)
        {
            _ = _root.Focus(FocusState.Programmatic);
        }
        else if (!_galleryReleaseHooked)
        {
            _galleryReleaseHooked = true;
            _root.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler(OnGalleryDragReleased), handledEventsToo: true);
        }
    }

    /// <summary>
    /// [S-16408] A placement landed (owner, 2026-11-23: "when placing a widget from the bento preview it should open the
    /// combined widgets settings not the bento again"): one the gallery's drag began closes the gallery, and on the display it
    /// landed on the placed widgets, selected, have their page opened (for several, the page of several).
    /// </summary>
    private void OnPlaced(PlacementPayload payload, DesktopWindow surface)
    {
        if (_closed || !ReferenceEquals(payload, _galleryPayload))
        {
            return;
        }

        _galleryPayload = null;
        _galleryDragging = false;
        _galleryIcons = false;
        if (WidgetGallery.AfterPlacing(landed: true) != GalleryAfter.Settings)
        {
            return;
        }

        CloseWidgetGallery();
        if (ReferenceEquals(surface, this))
        {
            SyncProperties();
            OpenSelectionPage(focus: false);
        }
        else
        {
            surface.OpenSelectionPage(focus: false);
        }
    }

    /// <summary>[S-14916] [S-13705] The drag's release: the placement lands at that point.</summary>
    private void OnGalleryDragReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_galleryHeld)
        {
            return;
        }

        _galleryHeld = false;
        if (_host.Placing is not null && EditMode)
        {
            var (x, y) = FractionOfDip(e.GetCurrentPoint(_root).Position);
            _host.CompletePlacement(this, x, y);
            e.Handled = true;
        }
    }

    /// <summary>
    /// [S-14916] The ghost moved: the gallery's cards picked up stand on it, the real cards in place of its outlines (a card's
    /// fill is see-through: an outline under it would show). False when no gallery drag is under way: the outlines show.
    /// </summary>
    private bool FollowGalleryDrag(IReadOnlyList<GhostOutline> outlines)
    {
        if (!_galleryDragging || _widgetGallery is not { } gallery)
        {
            return false;
        }

        return gallery.Follow(outlines);
    }

    /// <summary>
    /// [S-14916] The placement the gallery's drag began is over: the gallery comes back as it stood (given up; [S-16408] a
    /// landing closes it right after, <see cref="OnPlaced"/>).
    /// </summary>
    private void GalleryAfterPlacing()
    {
        if (_host.Placing is not null)
        {
            return;
        }

        _galleryHeld = false;

        // [S-16727] Icons dragged off the icon gallery: placed or given up, the gallery is back on that tab.
        if (_galleryIcons)
        {
            _galleryIcons = false;
            _widgetGallery?.EndFollow();
            _widgetGallery?.SyncIcons();
        }

        if (!_galleryDragging)
        {
            return;
        }

        _galleryDragging = false;
        _widgetGallery?.EndFollow();
    }

    /// <summary>[S-14913] A key while the gallery is open: its own first (scrolling, Ctrl+A, Escape on a pick).</summary>
    private bool GalleryKey(KeyRoutedEventArgs args)
        => _widgetGallery is { } gallery && _host.Placing is null && gallery.HandleKey(args.Key, IsDown(Windows.System.VirtualKey.Control));

#if DEBUG
    /// <summary>Debug only: this display's work area (DIPs), for the gallery's check.</summary>
    internal DipRect WorkAreaForCheck => WorkArea;

    /// <summary>Debug only: the gallery's button on the bar (surface DIPs), for the gallery's check ([S-16558]).</summary>
    internal DipRect? GalleryButtonForCheck => _editBar.GalleryBox(_galleryLayer, _open.IsIcons);

    /// <summary>Debug only: the edit bar's foot on this display (DIPs), for the gallery's check ([S-16400]).</summary>
    internal double BarBottomForCheck => EditBarRect(WorkArea) is var bar ? bar.Y + bar.Height : 0;

    /// <summary>Debug only: the open gallery closed as Escape closes it.</summary>
    internal void CloseWidgetGalleryForCheck() => CloseWidgetGallery();

    /// <summary>Debug only: the closed galleries let go now, as they are some time after closing.</summary>
    internal void DropRestingGalleriesForCheck() => DropRestingGalleries();

    /// <summary>Debug only: how many closed galleries are kept.</summary>
    internal int RestingGalleriesForCheck => _restingGalleries.Count;

    /// <summary>Debug only: a drag off the gallery begun as its pointer begins one, for the gallery's check.</summary>
    internal void BeginGalleryDragForCheck(Arrangement screen, IReadOnlyList<string> ids, Point at) => BeginGalleryDrag(screen, ids, at, held: true);

    /// <summary>Debug only: the pointer moved while placing, as the surface's own move hands it on.</summary>
    internal IReadOnlyList<GhostOutline> MovePlacementForCheck(Point at)
    {
        if (_host.Placing is not { } payload)
        {
            return [];
        }

        var (x, y) = FractionOfDip(at);
        return Aim(payload, x, y);
    }

    /// <summary>Debug only: the pointer let go while placing, as the gallery's release lands it.</summary>
    internal bool ReleasePlacementForCheck(Point at)
    {
        if (!_galleryDragging || _host.Placing is null)
        {
            return false;
        }

        _galleryHeld = false;

        var (x, y) = FractionOfDip(at);
        return _host.CompletePlacement(this, x, y);
    }
#endif
}
