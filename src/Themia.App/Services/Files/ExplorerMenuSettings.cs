using System.IO;
using Microsoft.Win32;
using Themia.Core.Diagnostics;
using Themia.Core.Shell;

namespace Themia.App.Services.Files;

/// <summary>
/// [S-24806] Windows' own settings of the right-click menu, read as a menu opens: a handful of registry values, so nothing is watched or kept.
/// Read only: they are changed in Windows Settings. A value is a DWORD in a key of its own, the user's <c>Enabled</c>, Windows' <c>DefaultEnabled</c>.
/// </summary>
internal static class ExplorerMenuSettings
{
    private const string Root = @"Software\Microsoft\Windows\CurrentVersion\Explorer\ContextMenu";

    public static ExplorerMenu Read()
    {
        try
        {
            using var shipped = Registry.LocalMachine.OpenSubKey(Root + @"\Preferences", writable: false);

            // Windows moved the user's choices to Preferences2; on a build before that they are beside its own.
            using var chosen = Registry.CurrentUser.OpenSubKey(Root + @"\Preferences2", writable: false)
                ?? Registry.CurrentUser.OpenSubKey(Root + @"\Preferences", writable: false);
            return ExplorerMenu.Of(chosen is not null, name => Value(chosen, name, "Enabled"), name => Value(shipped, name, "DefaultEnabled"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Log.Warn("explorer-menu", "Windows' right-click menu settings could not be read", ex);
            return ExplorerMenu.Standard;
        }
    }

    private static int? Value(RegistryKey? under, string name, string value)
    {
        using var key = under?.OpenSubKey(name, writable: false);
        return key?.GetValue(value) is int set ? set : null;
    }
}
