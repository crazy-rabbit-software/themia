using Themia.Core.Files;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-25127]..[S-25129] Icons held where they can't be let go, since a fence would take them straight back: they stand where they
/// were, the pointer says no, and beside it the held icon's picture and the reason in words. The state is never written.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>[S-25127] Why what is held can't be let go where it is now; null where it can.</summary>
    private string? _refused;

    private DragHintView? _hint;

    /// <summary>[S-25127] What is held over this surface can't be let go where it is.</summary>
    internal bool RefusesDrag => _refused is not null;

    /// <summary>[S-25128] The words beside the pointer now; null for none (a check's question).</summary>
    internal string? RefusalShown => _hint?.Words;

    /// <summary>[S-25128] The reason beside the pointer at <paramref name="at"/> (the root's DIPs), or taken away.</summary>
    private void ShowReason(string? words, Point at)
    {
        if (words is not null || _hint is not null)
        {
            (_hint ??= new DragHintView(_pictureLayer)).Show(words, at, new Size(_root.ActualWidth, _root.ActualHeight));
        }
    }

    /// <summary>[S-25128] A step of a move on the desktop: with the reason the held icon's picture hangs on the pointer, since the icon itself stays at home.</summary>
    private void ShowRefusal(MoveSession move, double dxFrac, double dyFrac)
    {
        var words = move.Leaving ? null : _refused;
        var refused = words is not null || (move.Leaving && _host.HandOffRefused);
        if (!refused && !move.Refused)
        {
            return;
        }

        var at = new Point(move.Press.X + (dxFrac * Metrics.Width), move.Press.Y + (dyFrac * Metrics.Height));
        ShowReason(words, at);
        if (words is not null)
        {
            // ignore: an icon with no picture yet shows none; the words and the pointer say it
            _ = _dragPicture.Show(move.Picture, at);
        }
        else
        {
            _dragPicture.Hide();
        }

        if (move.Refused != refused)
        {
            move.Refused = refused;
            move.Anchor.ShowRefused(move.Refused);
        }
    }

    /// <summary>[S-25130] A move from another display is at <paramref name="cursor"/> here and can't be let go: why; null takes it away.</summary>
    internal void ShowHandOffRefused(string? words, Interop.Win32.Point cursor)
    {
        // The move's own surface says its own reason.
        if (_move is null || HoldsFromAway)
        {
            ShowReason(words, words is null ? default : ToContent(cursor.X, cursor.Y));
        }
    }

    /// <summary>[S-25128] Nothing is held any more.</summary>
    private void EndRefusal(MoveSession? move = null)
    {
        _refused = null;
        ShowReason(null, default);
        if (move is { Refused: true })
        {
            move.Refused = false;
            _dragPicture.Hide();
            move.Anchor.ShowRefused(false);
        }
    }
}
