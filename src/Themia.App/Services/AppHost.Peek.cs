using Microsoft.UI.Dispatching;
using Themia.App.Interop;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;

namespace Themia.App.Services;

/// <summary>
/// [S-25085]..[S-25090] The desktop over the open windows, called up by a key and put back by the same: the surfaces themselves are
/// raised (<see cref="DesktopZOrder.ShowOver"/>), so everything on them works as it does on the desktop. The rules are
/// <see cref="DesktopPeek"/>'s (Core, tested).
/// </summary>
internal sealed partial class AppHost
{
    private readonly DesktopPeek _peek = new();

    /// <summary>[S-25086] Runs only while the key that called the desktop up is down: Windows tells of a system-wide key's press, never of its release.</summary>
    private HeldTimer? _peekKeyTimer;

    private static readonly TimeSpan PeekKeyLook = TimeSpan.FromMilliseconds(25);

    /// <summary>The key held for it now.</summary>
    private PeekKey _peekKeyHeld = PeekKey.Off;

    /// <summary>[S-25085] The desktop is up over the open windows.</summary>
    public bool Peeking => _peek.Up;

    /// <summary>[S-25086] Another program holds the key chosen for it.</summary>
    public bool PeekKeyTaken { get; private set; }

    /// <summary>[S-25086] The key as the desktop's menu shows it; null while there is none to press.</summary>
    internal KeyChord? PeekChord => PeekKeyTaken ? null : PeekKeys.Chord(State.Preferences.PeekKey);

    private void StartPeek()
    {
        _command.PeekRequested += OnPeekKey;
        _command.DisplaysChanged += OnSystemEndsPeek;
        _command.ShellRestarted += OnSystemEndsPeek;
        _command.Resumed += OnSystemEndsPeek;
        _command.LockChanged += OnLockEndsPeek;
        _command.DisplaysLit += OnDisplaysEndPeek;
        StateChanged += OnPeekState;
        DesktopZOrder.CheckedOver += OnFrontWhilePeeking;
        ShellLauncher.Opened += OnOpenedWhilePeeking;
        SyncPeekKey();
    }

    private void StopPeek()
    {
        EndPeek(PeekEnd.System);
        _command.PeekRequested -= OnPeekKey;
        _command.DisplaysChanged -= OnSystemEndsPeek;
        _command.ShellRestarted -= OnSystemEndsPeek;
        _command.Resumed -= OnSystemEndsPeek;
        _command.LockChanged -= OnLockEndsPeek;
        _command.DisplaysLit -= OnDisplaysEndPeek;
        StateChanged -= OnPeekState;
        DesktopZOrder.CheckedOver -= OnFrontWhilePeeking;
        ShellLauncher.Opened -= OnOpenedWhilePeeking;
    }

    private void OnPeekState(StateChange change) => SyncPeekKey();

    /// <summary>[S-25086] The key chosen is the key held. <paramref name="again"/>: one another program had is asked for once more.</summary>
    private void SyncPeekKey(bool again = false)
    {
        var wanted = State.Preferences.PeekKey;
        if (_disposed || (wanted == _peekKeyHeld && !(again && PeekKeyTaken)))
        {
            return;
        }

        _peekKeyHeld = wanted;
        PeekKeyTaken = !_command.HoldPeekKey(PeekKeys.Binding(wanted));
    }

    private void OnPeekKey()
    {
        if (_peek.Up)
        {
            EndPeek(PeekEnd.Key);
        }
        else
        {
            BeginPeek(byKey: true);
        }
    }

    /// <summary>[S-25085] The desktop over the open windows, on every display that shows one.</summary>
    internal void BeginPeek(bool byKey)
    {
        var surfaces = _windows.Where(w => w is { IsAlive: true, IsSuspended: false }).ToList();

        // [S-25089] A game that has the screen to itself cannot be drawn over, only thrown out of it.
        if (_disposed || _peek.Up || _editMode || _away || surfaces.Count == 0 || UserNotification.Query() == UserNotificationState.RunningD3DFullScreen)
        {
            return;
        }

        var front = InFront();

        // From the menu the user was at the desktop already, and the keys stay there after.
        var ours = surfaces.Exists(w => w.Hwnd == front);
        _peek.Begin(!byKey || ours ? 0 : front, byKey, Environment.TickCount64);
        foreach (var surface in surfaces)
        {
            surface.ShowPeekGround(true);
        }

        if (_hidden.Any)
        {
            // [S-24969] What a double-click hid is what was called up; it is hidden again after.
            SyncHidden();
        }

        DesktopZOrder.ShowOver(surfaces.Select(w => w.Hwnd));
        if (byKey)
        {
            WatchPeekKey();
        }

        // [S-5550] The desktop's keys, as after a click on it: Escape, the arrows, typing. A widget that has them keeps them.
        if (!ours || (DesktopKeysSurface is null && KeyboardHolder is null))
        {
            DesktopTakeKeys(SurfaceUnderCursor() is { IsSuspended: false } under ? under : surfaces[0]);
        }

        // [S-23906] The widgets draw what is true now after the first frame, never before it.
        if (!_dispatcher.TryEnqueue(DispatcherQueuePriority.Low, LookAgain))
        {
            LookAgain();
        }

        Log.Info(Scope, "the desktop is shown over the windows");
    }

    /// <summary>[S-25088] The desktop back under the windows; false when it was not up.</summary>
    internal bool EndPeek(PeekEnd why)
    {
        if (!_peek.Up)
        {
            return false;
        }

        var before = _peek.Before;
        _peek.End();
        _peekKeyTimer?.Stop();

        // First of all, whatever fails after it: nothing stays on top.
        DesktopZOrder.ShowUnder();
        foreach (var surface in _windows)
        {
            // A menu is a window of its own, above its surface: it goes with the desktop.
            surface.CloseLightDismissPopups();
            surface.ShowPeekGround(false);
        }

        if (_hidden.Any)
        {
            SyncHidden();
        }

        // The keys were the desktop's for this alone, unless the user was at the desktop already.
        if (before != 0)
        {
            DesktopKeysEnd(giveBack: false);
            if (DesktopPeek.GivesBack(why) && Themia.Sdk.WinUI.ItemDrag.Running is null)
            {
                GiveFrontBack(before);
            }
        }

        LookAgain();
        Log.Info(Scope, $"the desktop is back under the windows ({why})");
        return true;
    }

    /// <summary>
    /// [S-25088] The keyboard to the window that had it. Only while a window of Themia's has it now, and never to one that is minimised
    /// or on another virtual desktop (cloaked), which would take the user there.
    /// </summary>
    private void GiveFrontBack(nint before)
    {
        if (ShellSignals.WhoseFront(InFront()) is PeekFront.Own
            && Win32.IsWindow(before) && Win32.IsWindowVisible(before) && !Win32.IsIconic(before) && !ShellSignals.IsCloaked(before)
            && !BringToFront(before))
        {
            Log.Info(Scope, "could not hand the keyboard back to the window before");
        }
    }

    /// <summary>
    /// [S-25086] Look at the key itself until it is up: a release cannot be missed that way, wherever it lands. Nothing runs after it.
    /// </summary>
    private void WatchPeekKey()
    {
        _peekKeyTimer ??= new HeldTimer(_dispatcher, LookAtPeekKey, repeats: true);
        _peekKeyTimer.Start(PeekKeyLook);
    }

    private void LookAtPeekKey()
    {
        if (_peek.KeyDown && PeekKeys.Binding(_peekKeyHeld) is { } key && PeekKeyIsDown(key.VirtualKey))
        {
            return;
        }

        _peekKeyTimer?.Stop();
        if (_peek.LetGo(Environment.TickCount64))
        {
            EndPeek(PeekEnd.Key);
        }
    }

#if DEBUG
    /// <summary>A check's own window in front: a desktop of its own, which has no input, never has one.</summary>
    internal nint? FrontForCheck { get; set; }

    private nint InFront() => FrontForCheck ?? Win32.GetForegroundWindow();

    private bool BringToFront(nint window)
    {
        if (FrontForCheck is null)
        {
            return Win32.SetForegroundWindow(window);
        }

        FrontForCheck = window;
        return true;
    }

    /// <summary>A check's own key, in place of the keyboard's.</summary>
    internal Func<bool>? PeekKeyForCheck { get; set; }

    private bool PeekKeyIsDown(uint key) => PeekKeyForCheck is { } down ? down() : Win32.GetAsyncKeyState((int)key) < 0;

    /// <summary>A check's press of the key; none is registered for a check.</summary>
    internal void PressPeekKeyForCheck() => OnPeekKey();

    /// <summary>The session is locked, as a check says it.</summary>
    internal void LockEndsPeekForCheck() => OnLockEndsPeek(locked: true);

    /// <summary>What a check's host needs of <see cref="StartPeek"/>: it has no command window.</summary>
    internal void StartPeekForCheck() => StartPeek();
#else
    private static nint InFront() => Win32.GetForegroundWindow();

    private static bool BringToFront(nint window) => Win32.SetForegroundWindow(window);

    private static bool PeekKeyIsDown(uint key) => Win32.GetAsyncKeyState((int)key) < 0;
#endif

    /// <summary>[S-25088] A window came to the front, or went: an app's ends it.</summary>
    private void OnFrontWhilePeeking()
    {
        var front = InFront();
        if (_peek.Front(front, ShellSignals.WhoseFront(front)))
        {
            EndPeek(PeekEnd.OtherWindow);
        }
    }

    private void OnSystemEndsPeek() => EndPeek(PeekEnd.System);

    private void OnLockEndsPeek(bool locked) => EndPeek(PeekEnd.System);

    private void OnDisplaysEndPeek(bool lit)
    {
        if (!lit)
        {
            EndPeek(PeekEnd.System);
        }
    }

    /// <summary>[S-25088] Something was opened, from whichever thread: its window is not to come up behind the desktop.</summary>
    private void OnOpenedWhilePeeking()
    {
        if (_peek.Up)
        {
            OnUi(() => EndPeek(PeekEnd.Opened));
        }
    }
}
