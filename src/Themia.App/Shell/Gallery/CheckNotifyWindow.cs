#if DEBUG
using System.Runtime.InteropServices;
using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.Core.Diagnostics;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23200] The window of a check that follows a stand-in desktop: it hands the shell's change notifications to the listing
/// as the command window does. A class of its own, so nothing that looks for the running app's window finds it; never shown.
/// </summary>
internal sealed unsafe class CheckNotifyWindow : IDisposable
{
    private const string ClassName = "ThemiaCheckDesktopWindow";
    private static ushort _atom;

    public CheckNotifyWindow()
    {
        var instance = Win32.GetModuleHandle(null);
        if (_atom == 0)
        {
            fixed (char* name = ClassName)
            {
                var wc = new Win32.WndClassEx
                {
                    Size = (uint)sizeof(Win32.WndClassEx),
                    WndProc = (nint)(delegate* unmanaged<nint, uint, nint, nint, nint>)&WndProc,
                    Instance = instance,
                    ClassName = (nint)name,
                };
                _atom = Win32.RegisterClassEx(ref wc);
            }
        }

        Handle = Win32.CreateWindowEx(0, ClassName, "Themia check", 0x80000000, 0, 0, 0, 0, 0, 0, instance, 0);
        if (Handle == 0)
        {
            throw new System.ComponentModel.Win32Exception();
        }
    }

    public nint Handle { get; private set; }

    public void Dispose()
    {
        if (Handle != 0)
        {
            Win32.DestroyWindow(Handle);
            Handle = 0;
        }
    }

    [UnmanagedCallersOnly]
    private static nint WndProc(nint hwnd, uint message, nint wParam, nint lParam)
    {
        try
        {
            if (message == DesktopNotifications.Message)
            {
                HostDesktopItems.Instance.OnNotification(wParam, lParam);
                return 0;
            }
        }
        catch (Exception ex)
        {
            Log.Error("desk-files-check", "a stand-in desktop's notification threw", ex);
        }

        return Win32.DefWindowProc(hwnd, message, wParam, lParam);
    }
}
#endif
