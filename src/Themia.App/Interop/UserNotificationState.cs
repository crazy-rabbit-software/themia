using Themia.Core.Diagnostics;
using Themia.Core.Shell;

namespace Themia.App.Interop;

/// <summary>
/// [S-925] What the shell says about the user's attention, asked fresh on every check for its presentation
/// settings; the full-screen apps are read from the windows themselves (<see cref="FullScreenApps"/>).
/// </summary>
internal static class UserNotification
{
    private const string Scope = "game-mode";

    /// <summary>
    /// <c>SHQueryUserNotificationState</c>. A failure reads as
    /// <see cref="UserNotificationState.Unknown"/>, which game mode treats as "not presenting" ([S-923]).
    /// </summary>
    public static UserNotificationState Query()
    {
        var hr = Win32.SHQueryUserNotificationState(out var raw);
        if (hr < 0)
        {
            Log.Debug(Scope, $"SHQueryUserNotificationState failed (0x{hr:X8})");
            return UserNotificationState.Unknown;
        }

        return GameMode.FromRaw(raw);
    }

    /// <summary>[S-20083] The foreground window for the log: its class and its process's file name, never its title (private text).</summary>
    public static string DescribeForeground()
    {
        var foreground = Win32.GetForegroundWindow();
        return foreground == 0 ? "no window in front" : ShellSignals.Describe(foreground);
    }
}
