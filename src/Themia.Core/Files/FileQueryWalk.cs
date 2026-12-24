using System.IO.Enumeration;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.Core.Files;

/// <summary>One thing in a folder a search reads: a file that matches, or a folder it may go into.</summary>
/// <param name="IsLink">A folder that leads somewhere else (a junction, a symbolic link): never followed.</param>
public readonly record struct WalkEntry(FolderEntry Entry, bool IsLink = false);

/// <summary>
/// [S-20263] One search of a <see cref="FileQuery"/>: breadth first from its folders, so what is near is found before a bound
/// is hit; a folder that cannot be read is counted and passed by; one that leads somewhere else is not followed (a loop, or a
/// folder looked in twice). Background work. Logs numbers alone: file and folder names are the user's.
/// </summary>
public static class FileQueryWalk
{
    private const string Scope = "file-query";

    /// <param name="list">What a folder holds: its folders, and those of its files that match. Throws when it cannot be read.</param>
    public static FileQueryResult Run(FileQuery query, Func<string, IEnumerable<WalkEntry>> list, FileQueryLimits limits, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(list);

        var files = new List<FolderEntry>();
        var folders = new Queue<(string Path, bool Root)>(query.Roots.Select(root => (root, true)));
        var (read, unreadable) = (0, 0);
        var missing = new List<string>();
        var capped = false;

        while (!capped && folders.TryDequeue(out var folder))
        {
            token.ThrowIfCancellationRequested();
            if (read + unreadable >= limits.Folders)
            {
                capped = true;
                break;
            }

            try
            {
                foreach (var (entry, isLink) in list(folder.Path))
                {
                    // Between entries, the only place it can be: a read blocked on a dead share is abandoned, not stopped.
                    token.ThrowIfCancellationRequested();
                    if (entry.Hidden && !query.Hidden)
                    {
                        continue;
                    }

                    if (entry.IsDirectory)
                    {
                        if (query.Subfolders && !isLink)
                        {
                            folders.Enqueue((entry.FullPath, false));
                        }
                    }
                    else if (query.Patterns.Matches(entry.Name))
                    {
                        if (files.Count >= limits.Files)
                        {
                            capped = true;
                            break;
                        }

                        files.Add(entry);
                    }
                }

                read++;
            }
            catch (DirectoryNotFoundException)
            {
                // ignore: gone since it was listed, or a folder of the query's own that is not there, which the result says.
                if (folder.Root)
                {
                    missing.Add(folder.Path);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                unreadable++;
                if (unreadable == 1)
                {
                    Log.Debug(Scope, $"a folder of a query could not be read: {ex.GetType().Name}; the rest are counted");
                }
            }
        }

        Log.Debug(Scope, $"a query read {read} folder(s) and found {files.Count} file(s); {unreadable} unreadable, {missing.Count} missing{(capped ? ", stopped at its bound" : string.Empty)}");
        return new FileQueryResult(files, read, unreadable, missing, capped);
    }

    /// <summary>The disk's own listing of <paramref name="folder"/>, from the one read of its find data; only what <paramref name="query"/> needs is built.</summary>
    public static IEnumerable<WalkEntry> Disk(FileQuery query, string folder)
    {
        ArgumentNullException.ThrowIfNull(query);
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = false,
            ReturnSpecialDirectories = false,
            AttributesToSkip = 0, // hidden ones are the query's to leave out

            // One folder a read: what cannot be read must say so, not look empty.
            IgnoreInaccessible = false,
        };

        return new FileSystemEnumerable<WalkEntry>(folder, Describe, options)
        {
            ShouldIncludePredicate = (ref FileSystemEntry entry) => entry.IsDirectory ? query.Subfolders : query.Patterns.Matches(entry.FileName.ToString()),
        };
    }

    private static WalkEntry Describe(ref FileSystemEntry entry)
    {
        var attributes = entry.Attributes;
        var path = entry.ToFullPath();
        return new WalkEntry(
            new FolderEntry(
                entry.FileName.ToString(),
                path,
                entry.IsDirectory,
                entry.IsDirectory ? 0 : entry.Length,
                entry.LastWriteTimeUtc.ToLocalTime(),
                (attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0,
                (int)attributes),

            // A cloud folder (OneDrive's) is a reparse point that leads nowhere else: it has no target, and is gone into.
            entry.IsDirectory && (attributes & FileAttributes.ReparsePoint) != 0 && Leads(path));
    }

    private static bool Leads(string path)
    {
        try
        {
            return new DirectoryInfo(path).LinkTarget is not null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Debug(Scope, $"a link could not be read and is not followed: {ex.GetType().Name}");
            return true;
        }
    }
}
