using System.Runtime.InteropServices;
using Themia.Core.Diagnostics;
using Themia.Core.Shell;

namespace Themia.App.Interop;

/// <summary>
/// [S-24851] The window Windows asks when it wants Themia gone, to replace or remove its files (<see cref="ClosingAsked"/>). It asks every
/// top-level window there is at that moment, once; where it finds none it asks nobody, waits, reports a hang and ends the process. Themia's
/// own windows, and WinUI's, come a second or more into the start, so this one stands first and for the process's life. Never shown.
/// </summary>
internal static unsafe class ClosingWatch
{
    private const string Scope = "closing";
    private const string ClassName = "ThemiaClosingWatch";
    private const uint WsPopup = 0x80000000;

    private static nint _hwnd;

    public static ClosingAsked Question { get; } = new();

    /// <summary>Listen from now on. On the UI thread, before anything else of the start.</summary>
    public static void Start()
    {
        var module = Win32.GetModuleHandle(null);
        fixed (char* name = ClassName)
        {
            var window = new Win32.WndClassEx
            {
                Size = (uint)sizeof(Win32.WndClassEx),
                WndProc = (nint)(delegate* unmanaged<nint, uint, nint, nint, nint>)&OnMessage,
                Instance = module,
                ClassName = (nint)name,
            };

            if (Win32.RegisterClassEx(ref window) != 0)
            {
                _hwnd = Win32.CreateWindowEx(0, ClassName, "Themia", WsPopup, 0, 0, 0, 0, 0, 0, module, 0);
            }
        }

        if (_hwnd == 0)
        {
            Log.Error(Scope, $"no window for Windows to ask (win32 {Marshal.GetLastWin32Error()}); an update may have to end Themia");
        }
    }

    [UnmanagedCallersOnly]
    private static nint OnMessage(nint hwnd, uint message, nint wParam, nint lParam)
    {
        // Windows calls this: nothing may be thrown out of it.
        try
        {
            if (ClosingAsked.IsAsked(message, wParam, lParam))
            {
                Question.Ask();
                return 0;
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "answering Windows closing Themia failed", ex);
        }

        return Win32.DefWindowProc(hwnd, message, wParam, lParam);
    }
}
