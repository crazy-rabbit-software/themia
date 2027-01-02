using Themia.App.Interop;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Services;

/// <summary>
/// [S-800]..[S-805] The keyboard lease, app-wide: which widget the keyboard belongs to, and the
/// surface it is on.
/// <para>
/// One lease for every display, not one per surface, because a click on a widget on one display has
/// to end the lease a widget on another display holds — and a click on a <c>WS_EX_NOACTIVATE</c>
/// surface does not activate it, so the holder's surface never hears about that click by itself.
/// The rules are <see cref="KeyboardLease{T}"/>'s (Core, tested); this file carries out what it
/// decides: which surface is activatable, who is foreground, and which view hears Escape.
/// </para>
/// </summary>
internal sealed partial class AppHost
{
    private readonly KeyboardLease<WidgetCard> _keyboard = new();

    /// <summary>The surface the holder is drawn on; null while nothing holds the keyboard.</summary>
    private DesktopWindow? _keyboardSurface;

    /// <summary>
    /// The window that was foreground when the lease began, so Escape can hand the keyboard back to
    /// it. Never one of our own surfaces.
    /// </summary>
    private nint _keyboardReturn;

    /// <summary>The surface whose widget holds the keyboard, or null.</summary>
    public DesktopWindow? KeyboardSurface => _keyboardSurface;

    /// <summary>The widget holding the keyboard, or null.</summary>
    public WidgetCard? KeyboardHolder => _keyboard.Holder;

    /// <summary>[S-800] A press in a card outside edit mode.</summary>
    public void KeyboardPress(DesktopWindow surface, WidgetCard card)
    {
        if (_editMode)
        {
            return;
        }

        // [S-5550] A press on any card ends the empty desktop's hold on the keys; the card's lease follows.
        DesktopKeysEnd(giveBack: false, keepActive: true);
        ApplyLease(surface, _keyboard.Press(card, card.TakesKeys));
    }

    /// <summary>[S-5550] The surface whose empty desktop holds the keys for the desktop's items, or null.</summary>
    public DesktopWindow? DesktopKeysSurface { get; private set; }

    /// <summary>
    /// [S-5550] A press on empty desktop: the keys go to the desktop's items (the
    /// arrows, Ctrl+A, Ctrl+V, F5, the Menu key, typing), as Explorer's desktop takes them on a click.
    /// The card lease ends; the surface takes the foreground, which the click allows.
    /// </summary>
    public void DesktopTakeKeys(DesktopWindow surface)
    {
        if (_editMode)
        {
            return;
        }

        ApplyLease(null, _keyboard.Clear());
        if (ReferenceEquals(DesktopKeysSurface, surface))
        {
            return;
        }

        var foreground = Win32.GetForegroundWindow();
        _keyboardReturn = _windows.Exists(w => w.Hwnd == foreground) ? _keyboardReturn : foreground;
        var before = DesktopKeysSurface;
        DesktopKeysSurface = surface;
        before?.DesktopKeysChanged();
        if (!surface.DesktopKeysChanged())
        {
            Log.Warn(Scope, "the surface could not take the foreground; the desktop's keys stay with the window that has it");
            DesktopKeysSurface = null;
            surface.DesktopKeysChanged();
        }
    }

    /// <summary>[S-5550] The empty desktop's hold on the keys ends (Escape gives the keyboard back to the window before it).</summary>
    public void DesktopKeysEnd(bool giveBack, bool keepActive = false)
    {
        if (DesktopKeysSurface is not { } surface)
        {
            return;
        }

        DesktopKeysSurface = null;
        surface.DesktopKeysChanged();
        if (!keepActive)
        {
            Key(WidgetKey.Deactivate, shift: false, widgetId: null);
        }

        if (giveBack)
        {
            GiveKeyboardBack(surface);
        }

        _keyboardReturn = 0;
    }

    /// <summary>[S-801] A text box in a card gained or lost focus.</summary>
    public void KeyboardTyping(DesktopWindow surface, WidgetCard card, bool typing)
        => ApplyLease(surface, _keyboard.Type(card, typing, card.TakesKeys));

    /// <summary>[S-802] Escape reached the holder's surface.</summary>
    public void KeyboardEscape()
    {
        // [S-11877] Escape clears the desktop's one selection too.
        ClearDeskSelection();
        if (_peek.Up)
        {
            // [S-25088] The one Escape ends the peek as well, which says itself where the keyboard goes.
            _keyboardReturn = 0;
        }

        ApplyLease(null, _keyboard.Escape(), escaped: true);
        FinishSession();
        EndPeek(Core.Shell.PeekEnd.Escape);
    }

    /// <summary>[S-802] A card left its surface (deleted, its view switched away, the surface rebuilt).</summary>
    public void KeyboardRemoved(WidgetCard card)
    {
        // [S-23211] A desktop icon that goes while it has the keys (deleted, its file gone) leaves them to the desktop, as Explorer's:
        // Ctrl+Z right after brings it back, the arrows go on.
        var left = ReferenceEquals(_keyboard.Holder, card) && card.Model.Config is IDesktopItemConfig ? _keyboardSurface : null;
        ApplyLease(null, _keyboard.Remove(card));
        RemoveFromSession(card);
        if (left is { IsAlive: true })
        {
            DesktopTakeKeys(left);
        }
    }

    /// <summary>[S-802] <paramref name="surface"/> entered edit mode or is closing: its lease and the session with it end.</summary>
    public void KeyboardEndOn(DesktopWindow surface)
    {
        KeyboardLostOn(surface);
        LeaveSessionOn(surface);
    }

    /// <summary>
    /// [S-802] The lease ends if <paramref name="surface"/> holds it: the surface lost activation. [S-24251] The session is not over by
    /// that alone: another app taking over ends it (<see cref="OnOutsidePress"/>), a window of Themia's own (a widget's menu, its
    /// Properties, a question it asks) does not, so what is selected stays for what that window is about.
    /// </summary>
    public void KeyboardLostOn(DesktopWindow surface)
    {
        if (ReferenceEquals(_keyboardSurface, surface))
        {
            ApplyLease(null, _keyboard.Clear());
        }

        if (ReferenceEquals(DesktopKeysSurface, surface))
        {
            DesktopKeysEnd(giveBack: false);
        }
    }

    private void ApplyLease(DesktopWindow? gainedOn, LeaseChange<WidgetCard> change, bool escaped = false)
    {
        if (change.IsNone)
        {
            return;
        }

        var lostOn = _keyboardSurface;

        if (change.Lost is { } lost)
        {
            _keyboardSurface = null;
            lostOn?.KeyboardLost(lost);

            // [S-813] The session drops the selection of the widget the user is working in, on every
            // way the lease ends for it too; a holder the session does not know (a text box focused
            // without a press) is told here instead, so no view keeps a cursor without the keyboard.
            if (!ReferenceEquals(lost, _session.Active))
            {
                LeaveWidget(lost, escaped);
            }
        }

        if (change.Gained is { } gained && gainedOn is not null)
        {
            // Remember where the user was only when the lease begins: a lease moving from one widget
            // to another must not remember our own surface as the place to go back to.
            if (lostOn is null)
            {
                var foreground = Win32.GetForegroundWindow();
                _keyboardReturn = _windows.Exists(w => w.Hwnd == foreground) ? 0 : foreground;
            }

            _keyboardSurface = gainedOn;

            if (!gainedOn.KeyboardGained(gained))
            {
                // Windows refused the foreground (its foreground lock): no key would reach the widget,
                // and a surface left activatable would take focus on the next click on any widget.
                Log.Warn(Scope, "the surface could not take the foreground; keyboard lease dropped");
                ApplyLease(null, _keyboard.Clear());
                return;
            }
        }

        if (change.GiveBack && lostOn is not null)
        {
            GiveKeyboardBack(lostOn);
        }

        if (_keyboard.Holder is null)
        {
            _keyboardReturn = 0;
        }
    }

    /// <summary>
    /// [S-802] Escape hands the keyboard back to the window the user was in before the click, when our
    /// surface is still the foreground one. A click elsewhere never does: that click already put the
    /// keyboard where the user wants it, and racing it (a launched app coming up) would steal it back.
    /// </summary>
    private void GiveKeyboardBack(DesktopWindow surface)
    {
        var target = _keyboardReturn;
        if (target == 0 || !Win32.IsWindow(target) || Win32.GetForegroundWindow() != surface.Hwnd)
        {
            return;
        }

        if (!Win32.SetForegroundWindow(target))
        {
            Log.Info(Scope, "could not hand the keyboard back to the previous window");
        }
    }
}
