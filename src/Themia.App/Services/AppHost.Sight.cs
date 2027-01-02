using Themia.App.Interop;
using Themia.App.Shell;
using Themia.Core.Diagnostics;

namespace Themia.App.Services;

/// <summary>
/// [S-23906] [S-23908] What nobody can see costs next to nothing. Under a window that covers a display's work area (maximised, full
/// screen) its widgets stay as they are and only stop being drawn: their histories grow on, and in sight again each is drawn once with what
/// is true then. With the session locked or every display off there is nobody at all, and the shared ticker rests.
/// <para>
/// Game mode (AppHost.Suspend) is the user's own choice and does more: it takes the widgets down, so a game has their memory too.
/// </para>
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>
    /// How long a surface found in sight counts as seen before the windows over it are read again. Most ways of covering it say so
    /// themselves (<see cref="DesktopZOrder.Checked"/>); a window maximised where it stands does not.
    /// </summary>
    private const long LookAgainMs = 5000;

    /// <summary>One answer serves the draws of one tick.</summary>
    private const long SameTickMs = 100;

    /// <summary>[S-23908] The session is locked, or no display is on.</summary>
    private bool _away;

    private bool _locked;
    private bool _displaysOff;

    private void StartSight()
    {
        _command.LockChanged += OnLockChanged;
        _command.DisplaysLit += OnDisplaysLit;
        _command.SessionUnlocked += OnUnlocked;
        DesktopZOrder.Checked += LookAgain;
    }

    private void StopSight()
    {
        _command.LockChanged -= OnLockChanged;
        _command.DisplaysLit -= OnDisplaysLit;
        _command.SessionUnlocked -= OnUnlocked;
        DesktopZOrder.Checked -= LookAgain;
    }

    /// <summary>Whether <paramref name="window"/>'s widgets can be seen now (<see cref="Themia.Core.Shell.Sight"/>).</summary>
    internal bool InSight(DesktopWindow window)
    {
        if (_away)
        {
            return false;
        }

#if DEBUG
        if (CoveredForCheck is { } covered)
        {
            return !covered;
        }
#endif

        // [S-25085] Called up over the windows, nothing covers it.
        if (_editMode || (_peek.Up && !window.IsSuspended))
        {
            window.Cover = default;
            return true;
        }

        var now = Environment.TickCount64;
        var cover = window.Cover;
        if (cover.By == 0)
        {
            if (cover.ReadAt != 0 && now - cover.ReadAt < LookAgainMs)
            {
                return true;
            }
        }
        else if (now - cover.ReadAt < SameTickMs)
        {
            return false;
        }
        else if (DesktopZOrder.StillHides(cover.By, window.Monitor.WorkArea))
        {
            window.Cover = cover with { ReadAt = now };
            return false;
        }

        var by = DesktopZOrder.HiddenBy(window.Hwnd, window.Monitor.WorkArea);
        if (by == 0 != (cover.By == 0))
        {
            Log.Debug(Scope, by == 0 ? $"{window.Monitor.GdiName} is in sight again" : $"a window covers {window.Monitor.GdiName}: its widgets are not drawn until it is gone");
        }

        window.Cover = new SurfaceCover(by, now);
        return by == 0;
    }

    /// <summary>The windows on screen changed: every surface is looked at afresh, and what came into sight is drawn at once.</summary>
    private void LookAgain()
    {
        var back = false;
        foreach (var window in _windows)
        {
            var seen = window.Sight.Seen;
            window.Cover = window.Cover with { ReadAt = 0 };
            back |= window.Sight.Look() && !seen;
        }

        if (back)
        {
            AppServices.System?.SeenAgain();
        }
    }

    private void OnLockChanged(bool locked)
    {
        _locked = locked;
        SyncAway();
    }

    private void OnDisplaysLit(bool lit)
    {
        _displaysOff = !lit;
        SyncAway();
    }

    /// <summary>[S-24686] Who unlocks sees a display: should Windows' word that one is on again be lost over a sleep, the widgets do not rest on.</summary>
    private void OnUnlocked() => OnDisplaysLit(lit: true);

    private void SyncAway()
    {
        var away = _locked || _displaysOff;
        if (away == _away)
        {
            return;
        }

        _away = away;
        Log.Debug(Scope, away ? "nobody at the PC (locked, or the displays are off): the widgets rest" : "somebody is at the PC again: the widgets go on");
        SyncTicker();
        LookAgain();
    }

    /// <summary>
    /// The one place the shared ticker rests: with every surface paused by game mode, or nobody at the PC; never while a widget counts a time
    /// the user started ([S-23641]). Going on again, every subscriber is called at once.
    /// </summary>
    private void SyncTicker()
    {
        var unseen = _away || (_windows.Count > 0 && _windows.TrueForAll(static w => w.IsSuspended));
        Ticker.SetPaused(unseen && !_windows.Exists(static w => w.KeepsTime));
    }

#if DEBUG
    /// <summary>Checks: the session locked or the displays off, without either.</summary>
    internal void AwayForCheck(bool away) => OnLockChanged(away);

    /// <summary>Checks: a window over every display (true), without one; false: none, whatever the user has open over the stand-in displays; null: what is on screen.</summary>
    internal bool? CoveredForCheck { get; set; }
#endif
}

/// <summary>[S-23906] The window found over a surface's work area (0: none), and when it was looked at.</summary>
internal readonly record struct SurfaceCover(nint By, long ReadAt);
