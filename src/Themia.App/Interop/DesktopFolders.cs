using Themia.Core.Diagnostics;

namespace Themia.App.Interop;

/// <summary>
/// [S-5510] The folders the desktop is made of: the user's own (wherever it is redirected), which every command that makes,
/// pastes or drops something writes to, and the Public one, whose items stand on it too.
/// </summary>
internal static class DesktopFolders
{
#if DEBUG
    /// <summary>
    /// [S-23200] Debug checks only: a folder that stands in for the desktop, so a check's renames, deletes and pastes run
    /// through the shell on files of its own and never reach the user's. Null: the real desktop.
    /// </summary>
    internal static string? StandIn { get; set; }
#endif

    /// <summary>The user's own desktop folder, or null (logged) when Windows names none.</summary>
    public static string? Own()
    {
#if DEBUG
        if (StandIn is { } folder)
        {
            return folder;
        }
#endif
        var path = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrEmpty(path))
        {
            Log.Warn("desktop", "Windows reports no Desktop folder; nothing is put onto the desktop");
            return null;
        }

        return path;
    }

    /// <summary>Every folder whose items the desktop shows: the user's and the Public one.</summary>
    public static string[] All()
    {
#if DEBUG
        if (StandIn is { } folder)
        {
            return [folder];
        }
#endif
        return
        [
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
        ];
    }
}
