using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Themia.App.Interop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-25035]..[S-25040] This display shows another view without the view bar: its keys outside edit mode, Alt + wheel, swipes, and the
/// move that goes on to another view with what it holds.
/// </summary>
internal sealed partial class DesktopWindow
{
    private readonly ViewSwipe _swipe = new();
    private readonly TouchSwipe _touch = new();

    /// <summary>[S-25036] The part of a notch Alt + wheel keeps, as the view bar's wheel does.</summary>
    private double _altWheelKept;

    /// <summary>The bar's own switch, its wave from <paramref name="from"/> (the root's DIPs), or from no place.</summary>
    internal void SwitchFrom(Point? from, string viewId)
    {
        _pressAt = from is { } at ? new DipPoint(at.X, at.Y) : null;
        SwitchTo(viewId);
        ForgetPress();
    }

    /// <summary>[S-25035] The keyboard stays on this surface: what had it may have gone with its view.</summary>
    internal void KeepFocus()
    {
        if (!_closed && !FocusIsIn(_root))
        {
            _ = _root.Focus(FocusState.Programmatic); // ignore: a surface that is not in front gets it with the keys
        }
    }

    /// <summary>
    /// [S-25035] A key outside edit mode that nothing on the surface used: a view key shows another view. Not from a text box, not over a
    /// widget that is full screen, and a key held down counts once.
    /// </summary>
    private void RouteViewKey(KeyRoutedEventArgs args)
    {
        if (args.Handled || !HasKeys || TextHasFocus() || _cards.Exists(c => c.IsFullScreen)
            || ViewKeys.Decide((int)args.Key, IsDown(Windows.System.VirtualKey.Shift), IsDown(Windows.System.VirtualKey.Control), IsDown(Windows.System.VirtualKey.Menu)) is not { } key)
        {
            return;
        }

        args.Handled = true;
        if (!args.KeyStatus.WasKeyDown)
        {
            _ = _host.SwitchByKey(this, key); // ignore: there is no such view
        }
    }

    /// <summary>Whether the desktop has the keyboard here: its empty part, an icon or a widget ([S-5550], [S-800]).</summary>
    private bool HasKeys => ReferenceEquals(_host.DesktopKeysSurface, this) || ReferenceEquals(_host.KeyboardSurface, this);

    /// <summary>
    /// [S-25036] [S-25037] Alt + wheel over empty desktop or a desktop icon, and the sideways wheel, in edit mode too. True when the wheel
    /// was one of them. The plain wheel is only told to the swipe: fingers that scroll do not swipe.
    /// </summary>
    private bool ViewWheel(PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(_root);
        var (delta, sideways) = (point.Properties.MouseWheelDelta, point.Properties.IsHorizontalMouseWheel);
        var alt = e.KeyModifiers == Windows.System.VirtualKeyModifiers.Menu;
        if (e.Handled || (!alt && e.KeyModifiers != Windows.System.VirtualKeyModifiers.None) || !OnDesktop(e.OriginalSource, fenced: false))
        {
            return false;
        }

        if (sideways || !alt)
        {
            // Every event is told, a switch or not: the run-out of a swipe is part of it.
            _host.SwitchBySteps(this, _swipe.Wheel(delta, sideways, point.Timestamp / 1000.0), point.Position);
            return sideways;
        }

        var (steps, kept) = ViewSwitchRules.Wheel(_altWheelKept, delta);
        _altWheelKept = kept;
        _host.SwitchBySteps(this, steps, point.Position);
        return true;
    }

    /// <summary>Whether <paramref name="source"/> is the desktop itself or one of its icons, no widget and no fence; <paramref name="fenced"/>: an icon in a fence counts.</summary>
    private bool OnDesktop(object source, bool fenced)
    {
        if (ReferenceEquals(source, _root))
        {
            return true;
        }

        for (var at = source as DependencyObject; at is not null; at = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(at))
        {
            if (at is WidgetCard card)
            {
                return card.Model.Config is IDesktopItemConfig && (fenced || _host.FencesOf(Layout).FenceAt(card.Model.Id) is null);
            }
        }

        return false;
    }

    // ---- two fingers ([S-25038]) -----------------------------------------------------------------

    /// <summary>A press on the empty desktop: a second finger ends what the first began and is no press of its own. True then.</summary>
    private bool TouchPressed(PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerDeviceType != PointerDeviceType.Touch || !ReferenceEquals(e.OriginalSource, _root))
        {
            return false;
        }

        var at = e.GetCurrentPoint(_root).Position;
        if (!_touch.Press(e.Pointer.PointerId, at.X, at.Y))
        {
            return false;
        }

        _emptyTwice = false;
        _ = EndBand(null); // ignore: whether there was one
        _ = _root.CapturePointer(e.Pointer); // ignore: without it the finger is heard over the desktop only
        e.Handled = true;
        return true;
    }

    private void TouchMoved(PointerRoutedEventArgs e, Point at)
    {
        if (e.Pointer.PointerDeviceType == PointerDeviceType.Touch)
        {
            _host.SwitchBySteps(this, _touch.Move(e.Pointer.PointerId, at.X, at.Y), at);
        }
    }

    private void TouchReleased(PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerDeviceType == PointerDeviceType.Touch)
        {
            _touch.Release(e.Pointer.PointerId);
        }
    }

    // ---- what is held, on another view ([S-25039] [S-25040]) -------------------------------------

    /// <summary>
    /// [S-25040] The cards a move holds whose widgets are on the view it began on, while this display shows another: on the surface,
    /// since the held one has the pointer, but not drawn and no card of the view shown.
    /// </summary>
    private readonly List<WidgetCard> _aloft = [];

    /// <summary>[S-25040] Whether the move held here began on another view than the one shown now.</summary>
    internal bool HoldsFromAway => _move is { Moved: true } move && move.ViewId != CurrentViewId;

    /// <summary>Whether a move is held here, past its first step.</summary>
    internal bool Moves => !_closed && _move is { Moved: true };

    /// <summary>Where the pointer of the move held here is, in physical screen pixels.</summary>
    internal Win32.Point HeldAt => _move is { } move ? ToScreen(move.At) : default;

    /// <summary>
    /// [S-25040] The cards a layout pass would let go (<paramref name="release"/>) that the move keeps: those it holds, as long as their
    /// widgets are on the view it began on and the one under the pointer is among them.
    /// </summary>
    private HashSet<WidgetCard> KeepAloft(IReadOnlyList<WidgetCard> release)
    {
        if (!HoldsFromAway || _move is not { Payload: not null } move || _host.State.FindView(move.ViewId) is not { } from)
        {
            return [];
        }

        var held = move.Cards.Select(c => c.Card).Where(c => release.Contains(c) && from.Find(c.Model.Id) is not null).ToHashSet();
        if (!held.Contains(move.Anchor))
        {
            return [];
        }

        if (_aloft.Count == 0)
        {
            // It leaves the view it stood on: the fences there, the grid and the reasons go back to rest.
            HoldOver(null);
            EndRefusal(move);
            _ = PreviewFences([.. held], null, null); // ignore: null takes it back
            ShowLocalGrid(null);
            foreach (var card in held)
            {
                card.SetTucked(true);
            }
        }

        return held;
    }

    /// <summary>[S-25040] The cards kept over a layout pass; one whose view is shown again is drawn as the move has it.</summary>
    private void SetAloft(HashSet<WidgetCard> kept)
    {
        var back = _aloft.Where(c => !kept.Contains(c) && _cards.Contains(c)).ToList();
        _aloft.Clear();
        _aloft.AddRange(kept);
        foreach (var card in back)
        {
            card.SetTucked(false);
        }
    }

    /// <summary>[S-25040] The move is over: what it held from another view has no card here.</summary>
    private void DropAloft()
    {
        foreach (var card in _aloft)
        {
            card.SetTucked(false);
            ReleaseCard(card);
        }

        _aloft.Clear();
    }

    /// <summary>[S-25040] The move as its last step left it, once more: the view under it, or under the pointer on another display, is another.</summary>
    internal void HoldAgain()
    {
        if (!_closed && _move is { Moved: true } move)
        {
            StepMove(move, move.Dx, move.Dy);
        }
    }

    /// <summary>
    /// [S-25040] A step of a move held over a view it did not begin on: what it holds is shown where it would land, as on another display,
    /// and refused as there.
    /// </summary>
    private void StepAway(MoveSession move)
    {
        move.Leaving = true;
        _ = _host.PreviewHandOff(this, move.Payload!); // ignore: from away it always lands somewhere
        if (move.Refused != _host.HandOffRefused)
        {
            move.Refused = !move.Refused;
            move.Anchor.ShowRefused(move.Refused);
        }
    }
}
