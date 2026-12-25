using Microsoft.UI.Xaml;
using Themia.App.Widgets;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-2008] [S-800] [S-13060] A press on the card outside edit mode: the keyboard lease it asks for, the click that may open
/// the widget's subject, and the move a desktop icon's press may become; every other widget stays where it is ([S-12950]). The
/// pointer handlers hand over plain values, so a debug check can drive the same steps without a pointer of its own
/// (<c>CheckPress</c>, Debug only).
/// </summary>
internal sealed partial class WidgetCard
{
    /// <summary>
    /// [S-800] [S-2008] [S-13060] Every press in the card outside edit mode, handled ones too: it asks for the keyboard lease,
    /// and on a desktop icon it arms the move (<see cref="CardGestures.MovesLocked"/>).
    /// </summary>
    private void LeasePress(object? source, Point atSurface, bool left, bool handled)
    {
        if (_host.EditMode)
        {
            return;
        }

        _host.KeyboardPress(this);

        // [S-2000] A press a part took is that part's click, never the card's open.
        if (handled)
        {
            _openArmed = false;
        }

        _moveArmed = CardGestures.MovesLocked(
            editMode: false,
            preview: _host.IsPreview,
            leftButton: left,
            isIcon: _view is IDesktopIconView,
            typing: WidgetPress.InText(source as DependencyObject, this));
        _moveStart = atSurface;
    }

    /// <summary>
    /// [S-2000] A press no child took, outside edit mode: its click may open the widget's subject, or run its message's action ([S-22526]). The move it may become
    /// is armed where every press is heard (<see cref="LeasePress"/>).
    /// </summary>
    private void LockedPress(Point atSurface, bool left, bool modifier)
        => _openArmed = CardGestures.Opens(editMode: false, preview: _host.IsPreview, leftButton: left, modifier: modifier, showsSetup: false);

    /// <summary>
    /// [S-2008] A desktop icon pressed and dragged outside edit mode: past the dead zone the press becomes the move, from where
    /// it was pressed, so the icon (and the selection it is in, [S-11879]) follows the pointer at once, on the grid. Edit mode
    /// stays off: no bar, no page, no handles, no full grid; the local grid shows round where it lands ([S-11874]).
    /// <paramref name="take"/> takes the pointer for the card. False while the press is still a click, or is not one that may
    /// move.
    /// </summary>
    private bool LockedMove(Point atSurface, bool left, Func<bool> take)
    {
        if (!_moveArmed || _host.EditMode)
        {
            return false;
        }

        if (!left)
        {
            _moveArmed = false;
            return false;
        }

        if (!CardGestures.Travelled(atSurface.X - _moveStart.X, atSurface.Y - _moveStart.Y))
        {
            return false;
        }

        _moveArmed = false;
        _openArmed = false;

        _activeHandle = null;
        _narrowOnRelease = false;
        _dragStartRect = LiveRect;
        _dragStartPoint = _moveStart;
        _moved = false;

        _dragging = take();
        if (_dragging)
        {
            _host.BeginMove(this);
        }
        else
        {
            _host.PressEnded(this);
        }

        return _dragging;
    }

#if DEBUG
    // ---- debug checks ---------------------------------------------------------------------------

    /// <summary>
    /// A debug check's press (<c>--check first-drag</c>), routed as XAML routes a left press to this card: from
    /// <paramref name="source"/> at <paramref name="atSurface"/> (the surface's DIPs), heard by the card's own handler only
    /// when no part inside took it (<paramref name="handled"/>, the check's reading of what is there), then by the lease's.
    /// </summary>
    internal void CheckPress(object source, Point atSurface, bool handled)
    {
        if (!handled && !_host.EditMode)
        {
            LockedPress(atSurface, left: true, modifier: false);
        }

        LeasePress(source, atSurface, left: true, handled);
    }

    /// <summary>
    /// A debug check's move with the button held (the card hears moves a part inside handled too). The check holds the
    /// pointer, so taking it always succeeds. True while the card follows it.
    /// </summary>
    internal bool CheckMove(Point atSurface)
    {
        if (!_dragging && !LockedMove(atSurface, left: true, static () => true))
        {
            return false;
        }

        // ignore: a check never starts the shell's drag; its pointer is no real one
        _ = Follow(atSurface);
        return true;
    }

    /// <summary>A debug check's release: the held move lands, as the card's release handler lands it.</summary>
    internal void CheckRelease()
    {
        _moveArmed = false;
        if (_dragging)
        {
            EndDrag();
        }
    }
#endif
}
