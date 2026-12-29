using System.Runtime.InteropServices;
using Microsoft.Win32;
using Themia.Core.Diagnostics;
using Themia.Core.Licensing;

namespace Themia.App.Interop;

/// <summary>
/// [S-24775] Whether the Microsoft Store app is here for this user, asked of Windows each time: it shows the purchase, and without it
/// the Store's own interface only answers "not purchased".
/// </summary>
internal static partial class StoreAppState
{
    private const string Scope = "license";
    private const string Family = "Microsoft.WindowsStore_8wekyb3d8bbwe";
    private const string Policy = @"SOFTWARE\Policies\Microsoft\WindowsStore";
    private const int ErrorInsufficientBuffer = 122;

    public static StoreApp Read()
    {
        if (TurnedOff(Registry.LocalMachine) || TurnedOff(Registry.CurrentUser))
        {
            return StoreApp.Blocked;
        }

        uint count = 0;
        uint length = 0;
        var error = GetPackagesByPackageFamily(Family, ref count, 0, ref length, 0);
        if (error is not (0 or ErrorInsufficientBuffer))
        {
            Log.Warn(Scope, $"Windows did not say whether the Microsoft Store is installed (win32 {error})");
            return StoreApp.Unknown;
        }

        return count > 0 ? StoreApp.Installed : StoreApp.Missing;
    }

    /// <summary>The policy "Turn off the Store application".</summary>
    private static bool TurnedOff(RegistryKey root)
    {
        try
        {
            using var key = root.OpenSubKey(Policy, writable: false);
            return key?.GetValue("RemoveWindowsStore") is 1;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            Log.Warn(Scope, "the Microsoft Store's policy could not be read", ex);
            return false;
        }
    }

    /// <summary>The user's packages of a family; asked with no room, it only counts them.</summary>
    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int GetPackagesByPackageFamily(string family, ref uint count, nint fullNames, ref uint length, nint buffer);
}
