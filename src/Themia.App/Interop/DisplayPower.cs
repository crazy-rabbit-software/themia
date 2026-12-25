using System.Runtime.InteropServices;
using Themia.App.Services.Toggles;
using Themia.Core.Diagnostics;

namespace Themia.App.Interop;

/// <summary>
/// [S-23908] Whether this session's displays are on: <c>GUID_SESSION_DISPLAY_STATUS</c>, which Windows sends a window that asked for it,
/// once at once and at every change. The registration ends with this.
/// </summary>
internal sealed partial class DisplayPower : SafeHandle
{
    private const uint WmPowerBroadcast = 0x0218;

    /// <summary>GUID_SESSION_DISPLAY_STATUS (winnt.h).</summary>
    private static readonly Guid SessionDisplayStatus = new("2B84C20E-AD23-4DDF-93DB-05FFBD7EFCA5");

    public DisplayPower()
        : base(0, ownsHandle: true)
    {
    }

    public override bool IsInvalid => handle == 0;

    /// <summary>Ask for it on <paramref name="hwnd"/>; null (logged) when Windows refuses: the widgets then go on with the displays off.</summary>
    public static DisplayPower? Register(nint hwnd)
    {
        var registration = RegisterPowerSettingNotification(hwnd, in SessionDisplayStatus, 0);
        if (!registration.IsInvalid)
        {
            return registration;
        }

        Log.Warn("sight", $"Windows does not say when the displays go off (win32 {Marshal.GetLastPInvokeError()}); the widgets go on then");
        registration.Dispose();
        return null;
    }

    /// <summary>What a message says of the displays: on or dimmed, off, or null for one that is not about them.</summary>
    public static unsafe bool? Lit(uint msg, nint wParam, nint lParam)
    {
        if (msg != WmPowerBroadcast || wParam != (nint)ToggleNative.PbtPowerSettingChange || lParam == 0)
        {
            return null;
        }

        var setting = (ToggleNative.PowerBroadcastSetting*)lParam;
        return setting->Setting == SessionDisplayStatus && setting->Length >= sizeof(uint) ? *(uint*)&setting->Data != 0 : null;
    }

    protected override bool ReleaseHandle() => UnregisterPowerSettingNotification(handle);

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial DisplayPower RegisterPowerSettingNotification(nint recipient, in Guid setting, uint flags);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterPowerSettingNotification(nint registration);
}
