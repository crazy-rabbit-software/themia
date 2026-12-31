using System.Runtime.InteropServices;
using Themia.App.Services;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Shell;

namespace Themia.App.Interop;

/// <summary>
/// [S-23640] The windows on screen, read afresh for game mode's rules (<see cref="GameMode"/>): which full-screen app covers
/// each display, and which app window stands on top there. UI thread only.
/// </summary>
internal static unsafe class FullScreenApps
{
    private const string Scope = "game-mode";

    /// <summary>What one display shows.</summary>
    /// <param name="App">The full-screen app that covers it, or 0.</param>
    /// <param name="Front">The topmost app window on it, or 0.</param>
    public readonly record struct OnDisplay(nint App, nint Front);

    /// <summary>The top-level windows of the read under way, the top one first.</summary>
    private static readonly List<nint> Handles = [];

    /// <summary>Read the window order once and judge every one of <paramref name="displays"/> by it.</summary>
    public static OnDisplay[] Read(IReadOnlyList<DeviceRect> displays)
    {
        Handles.Clear();
        if (!Win32.EnumWindows((nint)(delegate* unmanaged<nint, nint, int>)&OnWindow, 0))
        {
            // [S-923] Fails open: what was read before the failure is judged, and nothing read covers nothing.
            Log.Warn(Scope, $"could not read the windows on screen (win32 {Marshal.GetLastWin32Error()})");
        }

        var shell = ShellSignals.ShellProcess();
        var windows = new ScreenWindow[Handles.Count];
        for (var i = 0; i < windows.Length; i++)
        {
            windows[i] = Describe(Handles[i], shell);
        }

        var seen = new OnDisplay[displays.Count];
        for (var i = 0; i < seen.Length; i++)
        {
            seen[i] = new OnDisplay(At(GameMode.AppOver(displays[i], windows)), At(GameMode.FrontApp(displays[i], windows)));
        }

        return seen;

        static nint At(int index) => index < 0 ? 0 : Handles[index];
    }

    /// <summary>[S-20083] A full-screen app for the log: its size and band, never its title, class or program (private).</summary>
    public static string Describe(nint hwnd)
    {
        var size = Win32.GetWindowRect(hwnd, out var rect) ? $"{rect.Right - rect.Left} x {rect.Bottom - rect.Top} pixels" : "of a size not read";
        var topmost = ((uint)Win32.GetWindowLongPtr(hwnd, Win32.GwlExStyle) & Win32.WsExTopmost) != 0;
        return $"a full-screen window, {size}{(topmost ? ", always on top" : string.Empty)}, covers it";
    }

    /// <summary>Asked in the order that settles it soonest: most top-level windows are hidden.</summary>
    private static ScreenWindow Describe(nint hwnd, uint shell)
    {
        if (!Win32.IsWindowVisible(hwnd) || Win32.IsIconic(hwnd) || !Win32.GetWindowRect(hwnd, out var rect) || ShellSignals.IsCloaked(hwnd))
        {
            return new ScreenWindow(default) { Hidden = true };
        }

        // ignore: the thread is not wanted, and a window gone since has process 0, which is nobody's.
        _ = Win32.GetWindowThreadProcessId(hwnd, out var process);
        var style = (uint)Win32.GetWindowLongPtr(hwnd, Win32.GwlStyle);
        var ex = (uint)Win32.GetWindowLongPtr(hwnd, Win32.GwlExStyle);
        var window = new ScreenWindow(DeviceRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom))
        {
            Own = process == (uint)Environment.ProcessId,
            DesktopLayer = ShellSignals.IsDesktopLayerWindow(hwnd),
            Shell = ShellSignals.IsShellWindow(hwnd, process, shell),
            Overlay = (ex & (Win32.WsExTransparent | Win32.WsExToolWindow | Win32.WsExNoActivate)) != 0,
            MaximizedWithCaption = Win32.IsZoomed(hwnd) && (style & Win32.WsCaption) == Win32.WsCaption,
        };

        // Its program is asked for last, and only of a window that could count.
        return window.IsApp && !window.MaximizedWithCaption ? window with { Capture = GameMode.IsCaptureProgram(ProcessNames.ExePath(process)) } : window;
    }

    [UnmanagedCallersOnly]
    private static int OnWindow(nint hwnd, nint lParam)
    {
        // An enumeration callback runs on Windows' own call stack: nothing may unwind out of here.
        try
        {
            Handles.Add(hwnd);
            return 1;
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "reading the windows on screen threw", ex);
            return 0;
        }
    }
}
