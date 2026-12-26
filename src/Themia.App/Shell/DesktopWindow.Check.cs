#if DEBUG
using Microsoft.UI.Xaml;
using Themia.Core.Geometry;
using Themia.Core.Shell;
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
    internal string? DebugLit => _lit;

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
        PressForBarMenu(card, at);
        if (dx != 0 || dy != 0)
        {
            _ = card.CheckMove(to); // ignore: whether it moves is read off the desktop
            FlushMove();
        }

        card.CheckRelease();
        ReleaseForBarMenu(to);
    }

    /// <summary>
    /// [S-24580] <paramref name="card"/> pressed on its middle and dragged by <paramref name="dx"/>, <paramref name="dy"/> (DIPs), held there, in edit
    /// mode or (a desktop icon) on the locked desktop; <see cref="LetGoForCheck"/> lands it.
    /// </summary>
    internal void HoldForCheck(WidgetCard card, double dx, double dy)
    {
        var at = CentreOf(card);
        if (EditMode)
        {
            card.CheckEditPress(at, handle: null);
        }
        else
        {
            card.CheckPress(card, at, handled: false);
        }

        PressForBarMenu(card, at);
        _ = card.CheckMove(new Point(at.X + dx, at.Y + dy)); // ignore: whether it moves is read off the desktop
        FlushMove();
    }

    /// <summary>[S-24580] The card held by <see cref="HoldForCheck"/> let go where it is.</summary>
    internal void LetGoForCheck(WidgetCard card)
    {
        card.CheckRelease();
        ReleaseForBarMenu(CentreOf(card));
    }

    /// <summary>
    /// [S-24182] A right-click on <paramref name="card"/> in edit mode, in the order the pointer's events come: the press as the bar's
    /// flyout and the surface hear it, then the right-click where the part pressed is still there to hear it. False where it is gone.
    /// </summary>
    internal bool RightClickForCheck(WidgetCard card)
    {
        UIElement pressed = card.MarkerLift.Visibility == Visibility.Visible ? card.MarkerLift : card;
        PressForBarMenu(pressed, CentreOf(card));
        RightPressed(pressed);
        if (pressed.Visibility != Visibility.Visible)
        {
            return false;
        }

        card.RightClick(new Point(card.ActualWidth / 2, card.ActualHeight / 2));
        return true;
    }

    /// <summary>[S-24183] The open flyout's page (null while none is open).</summary>
    internal PageView? OpenPageViewForCheck => _flyout?.Page;

    /// <summary>[S-23751] A press on empty desktop in edit mode as the bar's flyout hears it, let go <paramref name="dx"/> DIPs along.</summary>
    internal void PressEmptyForCheck(Point at, double dx = 0)
    {
        PressForBarMenu(_root, at);
        ReleaseForBarMenu(new Point(at.X + dx, at.Y));
    }

    /// <summary>[S-23751] A press on the open gallery's own window, as the bar's flyout hears it.</summary>
    internal void PressGalleryForCheck()
    {
        if (_widgetGallery is { } gallery)
        {
            PressForBarMenu(gallery, new Point(0, 0));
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

    /// <summary>[S-20904] The gesture held now is drawn at the pointer still: where it will stand is being worked out.</summary>
    internal bool DebugSettling => _settling is not null;

    /// <summary>[S-1970] One edit-mode key as the key map decided it (<see cref="EditKeys.Decide"/>), pressed on this display.</summary>
    internal bool EditKeyForCheck(EditKeyAction action) => RunEditKey(action);

    /// <summary>[S-1972] The arrow keys let go: the run of nudges lands as one step.</summary>
    internal void KeysUpForCheck() => FlushNudge();
}
#endif
