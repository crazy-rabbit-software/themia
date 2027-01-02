using Microsoft.UI.Xaml.Input;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Shell;

/// <summary>
/// [S-25019] The widgets of this display fade while nobody uses them (<see cref="IdleFade"/> has the rule). Driven by what happens: the pointer's moves,
/// a layout pass, the keys, a drag, a widget that asks for attention; and by one timer that ticks once, when the next one is due. With all of them
/// faded, or the setting off, none runs.
/// </summary>
internal sealed partial class DesktopWindow
{
    private readonly IdleFade _fade = new();
    private HeldTimer? _fadeDue;

    /// <summary>The setting was on at the last look: what is faded then has to come back once it is not.</summary>
    private bool _fades;

    private static TimeSpan FadeNow => TimeSpan.FromMilliseconds(Environment.TickCount64);

    /// <summary>[S-25023] Nothing fades in a contrast theme, which is there so that everything is seen.</summary>
    private bool MayFade => !_closed && !_suspended && Design.FadeUnused && !SystemContrast.On;

    /// <summary>[S-25020] The cards, what they are joined with and who uses them may be others now.</summary>
    private void StandFade()
    {
        StandTitles();
        if (!MayFade && !_fades)
        {
            return;
        }

        var members = _host.FencesOf(Layout).Members;
        var keys = ReferenceEquals(_host.DesktopKeysSurface, this);
        _fade.Stand([.. _cards.Select(card => new FadeCard(
            card.Model.Id,
            card.Body,
            members.TryGetValue(card.Model.Id, out var held) ? held.Fence.Widget.Id : null,
            !card.Model.NeverFades && QuickSet.HasFade(card.Model),
            card.AsksAttention || ReferenceEquals(_host.KeyboardHolder, card) || (keys && _host.DeskSelects(card.Model))))]);
        PassFade();
    }

    /// <summary>[S-25019] Every card as it is to be seen now, and the timer for the next one due.</summary>
    private void PassFade()
    {
        var may = MayFade;
        if (!may && !_fades)
        {
            return;
        }

        _fades = may;

        // [S-25021] All of it is used: edit mode, the desktop up over the windows, something dragged over the display (also from another one of ours, [S-78]), a view on its way in.
        var all = EditMode || _host.Peeking || _drag is not null || Aimed || _show is not null || CardBuild.Busy;
        var next = _fade.Pass(FadeNow, may ? TimeSpan.FromSeconds(Design.FadeAfterSeconds) : null, all);
        foreach (var card in _cards)
        {
            card.SetSeen(_fade.IsFaded(card.Model.Id) ? Design.FadeStrength : 1);
        }

        if (next is { } due)
        {
            (_fadeDue ??= new HeldTimer(_root.DispatcherQueue, OnFadeDue)).Start(due);
        }
        else
        {
            _fadeDue?.Stop();
        }
    }

#if DEBUG
    /// <summary>[S-25024] For the fade check: whether its timer runs.</summary>
    internal bool FadeDueForCheck => _fadeDue is { IsRunning: true };

    /// <summary>[S-25024] For the fade check: the pointer at a point of the surface, or gone from it.</summary>
    internal void FadePointerForCheck(DipPoint? at)
    {
        if (_fade.PointAt(at))
        {
            PassFade();
        }
    }
#endif

    private void OnFadeDue()
    {
        LookForPointer();
        PassFade();
    }

    /// <summary>[S-25021] The pointer moved on the surface (or a finger is on it): what it comes near is whole at once.</summary>
    private void OnFadePointer(PointerRoutedEventArgs e)
    {
        TitlePointer(e);
        if (!_fades || _fade.Units.Count == 0)
        {
            return;
        }

        var at = e.GetCurrentPoint(_root).Position;
        if (_fade.PointAt(new DipPoint(at.X, at.Y)))
        {
            PassFade();
        }
    }

    /// <summary>[S-25021] The pointer left the surface. A menu of the widget is a window of its own: the widget it is about stays as it is.</summary>
    private void OnFadePointerGone()
    {
        TitlePointerGone();
        if (_fades && !MenuOpen && _fade.PointAt(null))
        {
            PassFade();
        }
    }

    /// <summary>[S-25021] Where the pointer really is, for the moments no event tells: before something fades, and after a menu closed.</summary>
    private void LookForPointer()
    {
        if (!_fades || MenuOpen)
        {
            return;
        }

        // ignore: whether it changed; every caller makes a pass
        _ = _fade.PointAt(PointerNow());
    }

    /// <summary>Where the pointer is on this surface; null while it is elsewhere, or over another window.</summary>
    private DipPoint? PointerNow()
    {
        if (Win32.GetCursorPos(out var cursor) && _monitor.Contains(cursor.X, cursor.Y)
            && Win32.WindowFromPoint(cursor) is var under && (under == _hwnd || (under != 0 && Win32.GetAncestor(under, Win32.GaRoot) == _hwnd)))
        {
            var on = ToContent(cursor.X, cursor.Y);
            return new DipPoint(on.X, on.Y);
        }

        return null;
    }

    /// <summary>[S-25021] A menu of this surface closed.</summary>
    private void FadeAfterMenu()
    {
        TitlesAfterMenu();
        LookForPointer();
        PassFade();
    }

    /// <inheritdoc />
    public void AttentionChanged(WidgetCard card) => StandFade();

    /// <summary>[S-25021] An intro is about to play on the cards that stand here (the session was unlocked): it shows them whole.</summary>
    private void WakeFaded()
    {
        if (_fades)
        {
            _fade.Touch(FadeNow);
            PassFade();
        }
    }
}
