using System.Security.Cryptography;
using Themia.Core.Diagnostics;

namespace Themia.Core.Storage;

/// <summary>
/// [S-24698] Where this major version keeps its files, and the one move there from the folders 1.0.1 and 2.0.0 used.
/// <para>
/// Those were named <c>Themia</c>, and <c>%LOCALAPPDATA%\Themia</c> is also where the installer of the 0.x app puts its
/// program for one user: the two shared a folder, and deleting this app's data would have deleted that program. Each
/// major version is a product of its own, so its folders carry its name.
/// </para>
/// <para>
/// The move never risks the user's files: they are copied beside the new folder, compared with the originals, put in
/// place by one rename, and only then taken out of the old one, file by file, so nothing of another program is touched. A
/// move that fails leaves the old folder whole; it is used for that run (<see cref="Folder"/>), and the next start tries again.
/// </para>
/// </summary>
public static class DataFolders
{
    /// <summary>The folder's name under both <c>%APPDATA%</c> and <c>%LOCALAPPDATA%</c>.</summary>
    public const string Name = "Themia 2";

    /// <summary>The name 1.0.1 and 2.0.0 used.</summary>
    public const string Before = "Themia";

    /// <summary>What those versions kept under <c>%LOCALAPPDATA%\Themia</c>; anything else there is not this app's.</summary>
    private static readonly string[] LocalFolders = ["sync", "logs"];

    private static readonly string[] LocalFiles = ["license.dat"];

    /// <summary>The app's folder under <paramref name="root"/>, or <paramref name="item"/> in it: the new one, or the old while its files are still there.</summary>
    public static string Folder(string root, string item = "")
    {
        var now = Path.Combine(root, Name, item);
        var before = Path.Combine(root, Before, item);
        return !Exists(now) && HasFiles(before) ? before : now;
    }

    /// <summary>
    /// Move what 1.0.1 or 2.0.0 left, once. Before anything opens a file in either folder, and only by the copy that runs:
    /// returns what happened, to log once the log's own files are open. Under the local folder each item moves by itself, so
    /// one that could not is tried again though the log has made the new folder since.
    /// </summary>
    public static IReadOnlyList<(string Text, Exception? Error)> MoveOnce(string roamingRoot, string localRoot)
    {
        var said = new List<(string, Exception?)>();
        Move(Path.Combine(roamingRoot, Before), Path.Combine(roamingRoot, Name), said);
        foreach (var item in LocalFolders.Concat(LocalFiles))
        {
            Move(Path.Combine(localRoot, Before, item), Path.Combine(localRoot, Name, item), said);
        }

        // The local folder itself goes only when nothing is left in it: an old Themia's program may be.
        var local = Path.Combine(localRoot, Before);
        if (said.Count > 0)
        {
            Clear([], [local], said);
        }

        return said;
    }

    /// <summary>
    /// The old folders that may still hold the user's data, for the uninstall's "delete my data": the whole roaming one, and
    /// only this app's own under the local one.
    /// </summary>
    public static IReadOnlyList<string> Leftovers(string? roamingRoot, string? localRoot)
    {
        var left = new List<string>();
        if (IsRoot(roamingRoot))
        {
            left.Add(Path.Combine(roamingRoot!, Before));
        }

        if (IsRoot(localRoot))
        {
            left.AddRange(LocalFolders.Select(name => Path.Combine(localRoot!, Before, name)));
        }

        return left;
    }

    private static bool IsRoot(string? root) => !string.IsNullOrWhiteSpace(root) && Path.IsPathFullyQualified(root);

    private static bool Exists(string path) => Directory.Exists(path) || File.Exists(path);

    private static bool HasFiles(string path) => File.Exists(path) || (Directory.Exists(path) && Directory.EnumerateFileSystemEntries(path).Any());

    private static void Move(string from, string to, List<(string, Exception?)> said)
    {
        var staging = to + ".moving";
        List<string> files;
        try
        {
            if (Exists(to) || !HasFiles(from))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, recursive: true);
            }

            File.Delete(staging);
            files = File.Exists(from)
                ? [from]
                : [.. Directory.EnumerateFiles(from, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false })];
            foreach (var file in files)
            {
                var copy = file == from ? staging : Path.Combine(staging, Path.GetRelativePath(from, file));
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(file, copy);
                if (!Same(file, copy))
                {
                    throw new IOException($"the copy of {Path.GetFileName(file)} differs from it");
                }
            }

            if (File.Exists(staging))
            {
                File.Move(staging, to);
            }
            else
            {
                Directory.CreateDirectory(staging);
                Directory.Move(staging, to);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            said.Add(($"the files in {from} could not be moved to {to}; they stay there", ex));
            return;
        }

        said.Add(($"moved {files.Count} files from {from} to {to}", null));
        Clear(files, files.Where(file => file != from).Select(file => Path.GetDirectoryName(file)!).Append(from), said);
    }

    private static bool Same(string a, string b)
    {
        using var first = File.OpenRead(a);
        using var second = File.OpenRead(b);
        return first.Length == second.Length && SHA256.HashData(first).AsSpan().SequenceEqual(SHA256.HashData(second));
    }

    /// <summary>Take the moved files out of the old place, then the folders that are empty without them.</summary>
    private static void Clear(IEnumerable<string> files, IEnumerable<string> folders, List<(string, Exception?)> said)
    {
        try
        {
            foreach (var file in files)
            {
                File.Delete(file);
            }

            foreach (var folder in folders.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(folder => folder.Length))
            {
                if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
                {
                    Directory.Delete(folder);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            said.Add(("the moved files could not all be taken out of the old folder", ex));
        }
    }

    /// <summary>Write what <see cref="MoveOnce"/> did into the log.</summary>
    public static void Report(IReadOnlyList<(string Text, Exception? Error)> said)
    {
        foreach (var (text, error) in said)
        {
            if (error is null)
            {
                Log.Info("storage", text);
            }
            else
            {
                Log.Error("storage", text, error);
            }
        }
    }
}
