using System.Runtime.InteropServices;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Shell;

namespace Themia.App.Interop;

/// <summary>
/// [S-927] Tells game mode when to look again. Event-driven: no timer, nothing wakes while nothing
/// changes, and it exists only while the game-mode switch is on. Every way a full-screen app can arrive or
/// leave has its own event, and each one only says "look again": the decision is always taken from
/// a fresh read ([S-920]).
/// <list type="bullet">
/// <item>the foreground changes (a game launched, alt-tabbed) — <c>EVENT_SYSTEM_FOREGROUND</c>;</item>
/// <item>a window is minimised or restored, comes over or goes under another (Show Desktop raising the desktop), is
/// cloaked or uncloaked (another virtual desktop) — the WinEvents of the same names;</item>
/// <item>a window appears over a display without the foreground — <c>EVENT_OBJECT_SHOW</c>;</item>
/// <item>a full-screen app closes, hides or its program ends while another window has the foreground —
/// <c>EVENT_OBJECT_DESTROY</c> and <c>HIDE</c>, heard of its thread alone. The shell hook tells of both too, but not
/// on every desktop (<c>--check full-screen</c> hears nothing of it), so nothing rests on it alone;</item>
/// <item>[S-23642] a window becomes or stops being full-screen where it stands (F11, a video's button, a borderless game
/// changing its mode) — <c>EVENT_OBJECT_LOCATIONCHANGE</c>, heard only of the windows it could be
/// (<see cref="Follow"/>), and the shell hook's <c>HSHELL_RUDEAPPACTIVATED</c>, which is how the taskbar learns to get
/// out of the way;</item>
/// <item>a display changes — the host's display pass, which looks again when it is done.</item>
/// </list>
/// <para>
/// Its own hidden top-level window, not the command window's: the shell hook needs
/// a real top-level window, and keeping it separate means switching game mode off removes every hook
/// it ever added, rather than leaving a registration on a window that lives for the whole session.
/// </para>
/// </summary>
internal sealed unsafe class FullscreenWatch : IDisposable
{
    private const string Scope = "game-mode";
    private const string ClassName = "ThemiaFullscreenWatch";

    private const uint EventObjectDestroy = 0x8001;

    private const nint HshellWindowCreated = 1;
    private const nint HshellWindowDestroyed = 2;
    private const nint HshellWindowActivated = 4;
    private const nint HshellMonitorChanged = 16;
    private const nint HshellRudeAppActivated = 0x8004;

    private static FullscreenWatch? _instance;
    private static ushort _atom;
    private static uint _shellHookMessage;

    private nint _hwnd;

    /// <summary>The WinEvent hooks for the whole desktop.</summary>
    private readonly List<nint> _hooks = [];

    /// <summary>[S-23642] The hooks for the followed windows' moves and ends, by the thread they hear.</summary>
    private readonly Dictionary<(uint Process, uint Thread), nint[]> _threads = [];

    /// <summary>The windows whose moves count: the one in front, the topmost on each display, the full-screen apps.</summary>
    private readonly HashSet<nint> _followed = [];

    /// <summary>The full-screen apps of the last read.</summary>
    private readonly HashSet<nint> _covering = [];

    private IReadOnlyList<DeviceRect> _displays = [];
    private bool _shellHooked;
    private bool _disposed;

    /// <summary>Something happened that may have changed whether a full-screen app has the screen. Raised on the UI thread.</summary>
    public event Action? Changed;

    /// <summary>Create the window and install the hooks. Returns false (logged) rather than throwing.</summary>
    public bool Start()
    {
        if (_instance is not null && !ReferenceEquals(_instance, this))
        {
            Log.Error(Scope, "a full-screen watch already exists; refusing to start a second");
            return false;
        }

        _instance = this;
        var hInstance = Win32.GetModuleHandle(null);

        if (_atom == 0)
        {
            fixed (char* className = ClassName)
            {
                var wc = new Win32.WndClassEx
                {
                    Size = (uint)sizeof(Win32.WndClassEx),
                    WndProc = (nint)(delegate* unmanaged<nint, uint, nint, nint, nint>)&StaticWndProc,
                    Instance = hInstance,
                    ClassName = (nint)className,
                };

                _atom = Win32.RegisterClassEx(ref wc);
            }

            if (_atom == 0)
            {
                Log.Error(Scope, $"RegisterClassEx failed (win32 {Marshal.GetLastWin32Error()}); game mode cannot watch for full-screen apps");
                return false;
            }
        }

        _hwnd = Win32.CreateWindowEx(0, ClassName, "Themia full-screen watch", Win32.WsPopup, 0, 0, 0, 0, 0, 0, hInstance, 0);
        if (_hwnd == 0)
        {
            Log.Error(Scope, $"CreateWindowEx failed (win32 {Marshal.GetLastWin32Error()}); game mode cannot watch for full-screen apps");
            return false;
        }

        if (_shellHookMessage == 0)
        {
            _shellHookMessage = Win32.RegisterWindowMessage("SHELLHOOK");
        }

        _shellHooked = _shellHookMessage != 0 && Win32.RegisterShellHookWindow(_hwnd);
        if (!_shellHooked)
        {
            // The WinEvents still arrive: only a window closed or shown without any other change waits for the next one.
            Log.Warn(Scope, $"could not register for shell notifications (win32 {Marshal.GetLastWin32Error()}); " +
                "a new or closed window may be noticed late");
        }

        HookAll(Win32.EventSystemForeground, Win32.EventSystemForeground, "foreground changes");
        HookAll(Win32.EventSystemMinimizeStart, Win32.EventSystemMinimizeEnd, "windows being minimised");
        HookAll(Win32.EventObjectReorder, Win32.EventObjectReorder, "z-order changes");
        HookAll(Win32.EventObjectShow, Win32.EventObjectShow, "windows being shown");
        HookAll(Win32.EventObjectCloaked, Win32.EventObjectUncloaked, "windows of other virtual desktops");
        return true;
    }

    /// <summary>
    /// [S-23642] Hear the moves of exactly the windows that could become, or stop being, a full-screen app where they stand:
    /// the one in front, the topmost on each display and the full-screen apps themselves. A move of every window would
    /// wake for each caret and pointer too.
    /// </summary>
    public void Follow(IReadOnlyList<DeviceRect> displays, IReadOnlyList<FullScreenApps.OnDisplay> seen)
    {
        if (_disposed)
        {
            return;
        }

        _displays = displays;
        _covering.Clear();
        _followed.Clear();
        _followed.Add(Win32.GetForegroundWindow());
        foreach (var display in seen)
        {
            _covering.Add(display.App);
            _followed.Add(display.App);
            _followed.Add(display.Front);
        }

        _covering.Remove(0);
        _followed.Remove(0);

        var threads = new HashSet<(uint Process, uint Thread)>();
        foreach (var hwnd in _followed)
        {
            if (Win32.GetWindowThreadProcessId(hwnd, out var process) is var thread and not 0 && process != (uint)Environment.ProcessId)
            {
                threads.Add((process, thread));
            }
        }

        foreach (var gone in _threads.Keys.Where(t => !threads.Contains(t)).ToList())
        {
            Array.ForEach(_threads[gone], Unhook);
            _threads.Remove(gone);
        }

        foreach (var heard in threads)
        {
            if (!_threads.ContainsKey(heard))
            {
                _threads[heard] =
                [
                    Hook(Win32.EventObjectLocationChange, Win32.EventObjectLocationChange, heard.Process, heard.Thread, "a window going full screen"),
                    Hook(EventObjectDestroy, EventObjectDestroy, heard.Process, heard.Thread, "a full-screen app closing"),
                    Hook(Win32.EventObjectHide, Win32.EventObjectHide, heard.Process, heard.Thread, "a full-screen app hiding"),
                ];
            }
        }
    }

    private void HookAll(uint eventMin, uint eventMax, string what)
    {
        if (Hook(eventMin, eventMax, 0, 0, what) is var hook and not 0)
        {
            _hooks.Add(hook);
        }
    }

    private static nint Hook(uint eventMin, uint eventMax, uint process, uint thread, string what)
    {
        var callback = (nint)(delegate* unmanaged<nint, uint, nint, int, int, uint, uint, void>)&OnWinEvent;
        var hook = Win32.SetWinEventHook(eventMin, eventMax, 0, callback, process, thread, Win32.WinEventOutOfContext | Win32.WinEventSkipOwnProcess);
        if (hook == 0)
        {
            Log.Warn(Scope, $"could not watch {what}; a full-screen app may be noticed late");
        }

        return hook;
    }

    private static void Unhook(nint hook)
    {
        if (hook != 0 && !Win32.UnhookWinEvent(hook))
        {
            Log.Debug(Scope, "UnhookWinEvent failed; the hook is gone with this thread anyway");
        }
    }

    /// <summary>Whether an event can have changed what covers a display.</summary>
    private bool Matters(uint eventId, nint hwnd, int objectId, int childId) => eventId switch
    {
        Win32.EventSystemForeground => true,

        // A top-level window's z-order change is announced by the desktop window; a list's own says nothing.
        Win32.EventObjectReorder => hwnd == Win32.GetDesktopWindow(),
        Win32.EventObjectLocationChange => objectId == Win32.ObjIdWindow && childId == Win32.ChildIdSelf && _followed.Contains(hwnd)
            && (_covering.Contains(hwnd) || Covers(hwnd)),

        // What stood over a full-screen app gone (the raised desktop too): the app covers the display again, and Windows does not always name a new window in front.
        EventObjectDestroy or Win32.EventObjectHide => objectId == Win32.ObjIdWindow && childId == Win32.ChildIdSelf && _followed.Contains(hwnd),
        Win32.EventObjectShow => objectId == Win32.ObjIdWindow && childId == Win32.ChildIdSelf && Covers(hwnd),
        _ => objectId == Win32.ObjIdWindow && childId == Win32.ChildIdSelf,
    };

    /// <summary>Whether a window that moved covers a display now: dragging any other window asks for no look.</summary>
    private bool Covers(nint hwnd)
    {
        if (!Win32.GetWindowRect(hwnd, out var rect))
        {
            return false;
        }

        var window = DeviceRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom);
        foreach (var display in _displays)
        {
            if (ZOrderPolicy.Covers(window, display))
            {
                return true;
            }
        }

        return false;
    }

    private void Raise()
    {
        try
        {
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a full-screen watch subscriber threw", ex);
        }
    }

    [UnmanagedCallersOnly]
    private static nint StaticWndProc(nint hwnd, uint msg, nint wParam, nint lParam)
    {
        // Called by Windows itself: a managed exception unwinding out of here is undefined behaviour.
        try
        {
            var self = _instance;
            if (self is not null && self._hwnd == hwnd)
            {
                if (_shellHookMessage != 0 && msg == _shellHookMessage)
                {
                    if (wParam is HshellWindowCreated or HshellWindowActivated or HshellRudeAppActivated or HshellMonitorChanged or HshellWindowDestroyed)
                    {
                        self.Raise();
                    }

                    return 0;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"the full-screen watch window procedure threw handling message 0x{msg:X}", ex);
        }

        return Win32.DefWindowProc(hwnd, msg, wParam, lParam);
    }

    [UnmanagedCallersOnly]
    private static void OnWinEvent(nint hook, uint eventId, nint hwnd, int objectId, int childId, uint thread, uint time)
    {
        // A hook whose callback throws is silently removed for the rest of the session.
        try
        {
            if (_instance is { } self && self.Matters(eventId, hwnd, objectId, childId))
            {
                self.Raise();
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a window event hook threw", ex);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        foreach (var hook in _hooks.Concat(_threads.Values.SelectMany(static h => h)))
        {
            Unhook(hook);
        }

        _hooks.Clear();
        _threads.Clear();

        if (_shellHooked)
        {
            Win32.DeregisterShellHookWindow(_hwnd);
            _shellHooked = false;
        }

        if (_hwnd != 0)
        {
            Win32.DestroyWindow(_hwnd);
            _hwnd = 0;
        }

        if (ReferenceEquals(_instance, this))
        {
            _instance = null;
        }
    }
}
