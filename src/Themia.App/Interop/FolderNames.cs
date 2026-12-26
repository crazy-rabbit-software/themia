using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Widgets;

namespace Themia.App.Interop;

/// <summary>[S-24491] What a folder is, whatever it was called: a short name, a mapped drive, a link into it. For <see cref="DesktopDrop.Of"/>.</summary>
internal static unsafe partial class FolderNames
{
    private const string Scope = "folder-names";
    private const uint ShareAll = 0x7;
    private const uint OpenExisting = 3;
    private const uint BackupSemantics = 0x02000000;

    /// <summary>The files of a drop or a paste told apart by the desktop's folders as they are now.</summary>
    public static DesktopDrop OnDesktop(IReadOnlyList<string> paths)
    {
        var folders = DesktopFolders.All();

        // A folder on a server is asked only where the desktop itself is on one: a server asleep would hold the drag up.
        var servers = folders.Any(OnServer);
        return DesktopDrop.Of(paths, folders, folder => servers || !OnServer(folder) ? Real(folder) : null, LongName);
    }

    private static bool OnServer(string path) => path.Length > 0 && !LaunchTargets.MayProbe(LaunchTargets.Classify(path));

    /// <summary>The folder's one path as the disk has it; null (logged, its name kept out) where it cannot be opened.</summary>
    internal static string? Real(string folder)
    {
        using var handle = CreateFileW(folder, 0, ShareAll, 0, OpenExisting, BackupSemantics, 0);
        if (handle.IsInvalid)
        {
            Log.Debug(Scope, $"a dragged file's folder could not be looked at (win32 {Marshal.GetLastPInvokeError()}); it goes by its name");
            return null;
        }

        var text = new char[32_768];
        uint length;
        fixed (char* at = text)
        {
            length = GetFinalPathNameByHandleW(handle, at, (uint)text.Length, 0);
        }

        if (length == 0 || length >= text.Length)
        {
            return null;
        }

        var path = new string(text, 0, (int)length);
        return path.StartsWith(@"\\?\UNC\", StringComparison.Ordinal) ? @"\\" + path[8..]
            : path.StartsWith(@"\\?\", StringComparison.Ordinal) ? path[4..] : path;
    }

    /// <summary>The path with long names; as it was given where it has no short one or Windows does not say.</summary>
    internal static string LongName(string path)
    {
        if (!Path.GetFileName(path.TrimEnd('\\', '/')).Contains('~', StringComparison.Ordinal))
        {
            return path;
        }

        var text = new char[32_768];
        fixed (char* at = text)
        {
            var length = GetLongPathNameW(path, at, (uint)text.Length);
            return length == 0 || length >= text.Length ? path : new string(text, 0, (int)length);
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFileW(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial uint GetFinalPathNameByHandleW(SafeFileHandle file, char* path, uint length, uint flags);

    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint GetLongPathNameW(string shortPath, char* longPath, uint length);
}
