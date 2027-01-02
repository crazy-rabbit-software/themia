using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.Core.Geometry;

namespace Themia.App.Shell;

/// <summary>
/// [S-25027] The title bars of this display that show their buttons only while their widget is used: told as the pointer, the keys, a layout or an
/// alarm changes who is used. By where the widgets stand and not by their own pointer events, as a fence's icons lie over it.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>How long the buttons stay after the finger left: it has to leave to press one.</summary>
    private static readonly TimeSpan TouchStays = TimeSpan.FromSeconds(5);

    private DipPoint? _titleAt;
    private bool _titleTouched;
    private HeldTimer? _touchLeft;

    /// <summary>Some title bar waits for the pointer; with none a move of it costs nothing.</summary>
    private bool _titlesWait;

    private void StandTitles()
    {
        _titlesWait = _cards.Exists(c => c.Model.TitleButtonsOnHover);
        UseTitles();
    }

    private void UseTitles()
    {
        if (!_titlesWait)
        {
            return;
        }

        var keys = ReferenceEquals(_host.DesktopKeysSurface, this);
        var picked = new HashSet<string>(StringComparer.Ordinal);
        if (keys)
        {
            // An icon selected with the desktop's keys stands in its fence.
            var members = _host.FencesOf(Layout).Members;
            foreach (var card in _cards)
            {
                if (_host.DeskSelects(card.Model))
                {
                    picked.Add(members.TryGetValue(card.Model.Id, out var held) ? held.Fence.Widget.Id : card.Model.Id);
                }
            }
        }

        foreach (var card in _cards)
        {
            card.TitleUsed = card.Model.TitleButtonsOnHover
                && (card.AsksAttention || ReferenceEquals(_host.KeyboardHolder, card) || picked.Contains(card.Model.Id)
                    || (_titleAt is { } at && Holds(card.Body, at)));
        }

        static bool Holds(DipRect box, DipPoint at) => at.X >= box.X && at.X < box.Right && at.Y >= box.Y && at.Y < box.Bottom;
    }

    private void TitlePointer(PointerRoutedEventArgs e)
    {
        if (!_titlesWait)
        {
            return;
        }

        var at = e.GetCurrentPoint(_root).Position;
        _touchLeft?.Stop();
        (_titleAt, _titleTouched) = (new DipPoint(at.X, at.Y), e.Pointer.PointerDeviceType == PointerDeviceType.Touch);
        UseTitles();
    }

    private void TitlePointerGone()
    {
        // A menu of the widget is a window of its own: its buttons stay under it.
        if (!_titlesWait || MenuOpen)
        {
            return;
        }

        if (_titleTouched)
        {
            (_touchLeft ??= new HeldTimer(_root.DispatcherQueue, TitleLeft)).Start(TouchStays);
        }
        else
        {
            TitleLeft();
        }
    }

    private void TitleLeft()
    {
        _titleAt = null;
        UseTitles();
    }

    /// <summary>A menu of this surface closed: the pointer may be anywhere by now.</summary>
    private void TitlesAfterMenu()
    {
        if (_titlesWait)
        {
            _titleAt = PointerNow();
            UseTitles();
        }
    }

#if DEBUG
    /// <summary>[S-25029] For the titles check: the pointer at a point of the surface, or gone from it.</summary>
    internal void TitlePointerForCheck(DipPoint? at)
    {
        _titleAt = at;
        UseTitles();
    }
#endif
}
