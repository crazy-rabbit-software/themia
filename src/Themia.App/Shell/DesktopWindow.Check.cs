#if DEBUG
using Microsoft.UI.Xaml;
using Themia.Core.Geometry;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-20898] Debug only: the user's gestures that arrive with a pointer or a key event (a grip's resize, the selection's
/// frame, the arrow keys) entered at the step the event hands on, for the checks (<c>--check displays</c>).
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>[S-13026] [S-13046] Whether the drag's picture shows on this surface now.</summary>
    internal bool ShowsDragPicture => _dragPicture.Shows;

    /// <summary>[S-13708] How many placed icons this display draws as the desktop does now.</summary>
    internal int IconGhostsShown => _icons?.Shown ?? 0;

    /// <summary>[S-23644] How many widgets stand on this surface.</summary>
    internal int CardCountForCheck => _cards.Count;

    /// <summary>[S-20221] Whether a move is held now.</summary>
    internal bool DebugMoving => _move is not null;

    /// <summary>[S-20461] The rolled-up fence lit as a drop target now, by its id.</summary>
    internal string? DebugLit => _lit?.Fence;

    /// <summary>[S-23581] A grip's drag of <paramref name="dxDip"/>, <paramref name="dyDip"/> on <paramref name="card"/> held there; <see cref="OnGeometryCommitted"/> lands it.</summary>
    internal void HoldGripForCheck(WidgetCard card, ResizeHandle handle, double dxDip, double dyDip)
    {
        var metrics = Metrics;
        card.PreviewResize(card.GripTo(card.LiveRect, handle, dxDip / metrics.Width, dyDip / metrics.Height, metrics));
        OnGeometryPreview(card);
    }

    /// <summary>
    /// [S-23590] A click on <paramref name="card"/> in edit mode, on its middle or on <paramref name="handle"/>: its own press, move
    /// and release and what the surface hears of them, in the order the pointer's events come, without the pointer.
    /// <paramref name="dx"/>, <paramref name="dy"/>: how far the pointer goes while it is down (DIPs).
    /// </summary>
    internal void ClickForCheck(WidgetCard card, double dx = 0, double dy = 0, ResizeHandle? handle = null)
    {
        var at = CentreOf(card);
        var to = new Point(at.X + dx, at.Y + dy);
        card.CheckEditPress(at, handle);
        PressForBarMenu(card);
        if (dx != 0 || dy != 0)
        {
            _ = card.CheckMove(to); // ignore: whether it moves is read off the desktop
            FlushMove();
        }

        card.CheckRelease();
    }

    /// <summary>
    /// [S-24580] <paramref name="card"/> pressed on its middle and dragged by <paramref name="dx"/>, <paramref name="dy"/> (DIPs), held there, in edit
    /// mode or (a desktop icon) on the locked desktop; <see cref="LetGoForCheck"/> lands it.
    /// </summary>
    internal void HoldForCheck(WidgetCard card, double dx, double dy)
    {
        var at = CentreOf(card);
        HoldForCheck(card, new Point(at.X + dx, at.Y + dy));
    }

    /// <summary>[S-25052] The same to the point <paramref name="to"/> (DIPs), pressed at <paramref name="from"/>; none: on its middle.</summary>
    internal void HoldForCheck(WidgetCard card, Point to, Point? from = null)
    {
        var at = from ?? CentreOf(card);
        if (EditMode)
        {
            card.CheckEditPress(at, handle: null);
        }
        else
        {
            card.CheckPress(card, at, handled: false);
        }

        PressForBarMenu(card);
        _ = card.CheckMove(to); // ignore: whether it moves is read off the desktop
        FlushMove();
    }

    /// <summary>[S-24580] The card held by <see cref="HoldForCheck"/> let go where it is.</summary>
    internal void LetGoForCheck(WidgetCard card)
    {
        card.CheckRelease();
    }

    /// <summary>
    /// [S-24182] A right-click on <paramref name="card"/> in edit mode, in the order the pointer's events come: the press as the bar's
    /// flyout and the surface hear it, then the right-click where the part pressed is still there to hear it. False where it is gone.
    /// </summary>
    internal bool RightClickForCheck(WidgetCard card)
    {
        UIElement pressed = card.MarkerLift.Visibility == Visibility.Visible ? card.MarkerLift : card;
        PressForBarMenu(pressed);
        RightPressed(pressed);
        if (pressed.Visibility != Visibility.Visible)
        {
            return false;
        }

        card.RightClick(new Point(card.ActualWidth / 2, card.ActualHeight / 2));
        return true;
    }

    /// <summary>
    /// [S-25155] The left button pressed on empty surface at <paramref name="at"/> (DIPs), without the pointer: the desktop's band, or in
    /// edit mode the lasso, armed there. <see cref="BandToForCheck"/> is each move, <see cref="EndBandForCheck"/> the end.
    /// </summary>
    internal void PressBandForCheck(Point at)
    {
        if (EditMode)
        {
            _host.Select(null);
        }
        else
        {
            _host.DesktopEmptyPressed(this, at, ctrl: false, shift: false);
        }

        _band = new RubberBand(EditMode ? BandKind.Lasso : BandKind.Desktop, new BandGesture(at.X, at.Y));
    }

    /// <summary>[S-25155] The pointer at <paramref name="at"/> (DIPs) with the band held.</summary>
    internal void BandToForCheck(Point at) => UpdateBand(at);

    /// <summary>[S-25155] The band ends with no release over the desktop: no area is offered.</summary>
    internal void EndBandForCheck() => EndBand(null);

    /// <summary>[S-24183] The open flyout's page (null while none is open).</summary>
    internal PageView? OpenPageViewForCheck => _flyout?.Page;

    /// <summary>[S-23751] A press on empty desktop in edit mode as the bar's flyout hears it, let go <paramref name="dx"/> DIPs along.</summary>
    internal void PressEmptyForCheck() => PressForBarMenu(_root);

    /// <summary>[S-23751] A press on the open gallery's own window, as the bar's flyout hears it.</summary>
    internal void PressGalleryForCheck()
    {
        if (_widgetGallery is { } gallery)
        {
            PressForBarMenu(gallery);
        }
    }

    /// <summary>[S-2460] The frame's drag held at <paramref name="to"/>; <see cref="LetBlockGoForCheck"/> lands it.</summary>
    internal bool HoldBlockForCheck(ResizeHandle handle, Point from, Point to)
    {
        var cards = FrameMembers();
        if (!EditMode || _blockResize is not null || _move is not null || cards.Count < 2 || !Metrics.IsUsable)
        {
            return false;
        }

        _blockResize = new BlockResizeSession(handle, from, cards.ConvertAll(c => (c, c.LiveRect)), [.. cards.Select(c => c.Limits)]);
        FrameStep(to);
        return true;
    }

    /// <summary>[S-2460] The frame held by <see cref="HoldBlockForCheck"/> let go.</summary>
    internal void LetBlockGoForCheck() => EndBlockResize();

    /// <summary>[S-1970] One edit-mode key as the key map decided it (<see cref="EditKeys.Decide"/>), pressed on this display.</summary>
    internal bool EditKeyForCheck(EditKeyAction action) => RunEditKey(action);

    /// <summary>[S-24995] What this display's bar shows now.</summary>
    internal EditBarState BarStateForCheck => BarState();

    /// <summary>[S-24997] The selection's entry on the bar, pressed.</summary>
    internal void PressSelectionEntryForCheck() => PressSelectionEntry();

    /// <summary>[S-25109] The cells of the icon grid outlined now.</summary>
    internal IReadOnlyList<Themia.Core.Geometry.FracRect> IconCellsForCheck => _iconCells.ShownForCheck;

    /// <summary>[S-1972] The arrow keys let go: the run of nudges lands as one step.</summary>
    internal void KeysUpForCheck() => FlushNudge();
}
#endif
