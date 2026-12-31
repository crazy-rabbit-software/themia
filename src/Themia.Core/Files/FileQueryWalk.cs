using System.IO.Enumeration;
using System.Runtime.ExceptionServices;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.Core.Files;

/// <summary>One thing in a folder a search reads: a file that matches, or a folder it may go into.</summary>
/// <param name="IsLink">A folder that leads somewhere else (a junction, a symbolic link): never followed.</param>
public readonly record struct WalkEntry(FolderEntry Entry, bool IsLink = false);

/// <summary>
/// [S-20263] One search of a <see cref="FileQuery"/>: breadth first from its folders, so what is near is found before a bound
/// is hit; a folder that cannot be read is counted and passed by; one that leads somewhere else is not followed (a loop, or a
/// folder looked in twice). [S-24241] Folders are read a few at a time and taken in the order they stand, so the answer is the same
/// whatever is read first. [S-24242] After a change only what changed is looked at (<see cref="Again"/>). Background work. Logs numbers
/// alone: file and folder names are the user's.
/// </summary>
public static class FileQueryWalk
{
    private const string Scope = "file-query";

    /// <summary>[S-24241] How many folders are handed to the readers together: few enough that a slow one holds up little and a cancelled search ends soon.</summary>
    private const int Batch = 16;

    /// <summary>[S-24241] The most folders read at once: half the processor's threads, never more than four.</summary>
    private static readonly int Readers = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);

    /// <param name="query">What is looked for.</param>
    /// <param name="list">What a folder holds: its folders, and those of its files that match. Throws when it cannot be read. Called on several threads.</param>
    /// <param name="limits">Where it ends at the latest.</param>
    /// <param name="token">Ends it.</param>
    /// <param name="going">[S-24243] Told as it goes, on this thread: the files found so far (its own list: copied if kept) and the folders read.</param>
    public static FileQueryResult Run(FileQuery query, Func<string, IEnumerable<WalkEntry>> list, FileQueryLimits limits, CancellationToken token, Action<IReadOnlyList<FolderEntry>, int>? going = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(list);

        var walk = new Walk(query, list, limits, token);
        foreach (var root in query.Roots)
        {
            walk.Enqueue(root, root: true);
        }

        walk.Go(going);
        Log.Debug(Scope, $"a query read {walk.Read} folder(s) and found {walk.Files.Count} file(s); {walk.Unreadable} unreadable, {walk.Missing.Count} missing{(walk.Capped ? ", stopped at its bound" : string.Empty)}");
        return new FileQueryResult(walk.Files, walk.Read, walk.Unreadable, walk.Missing, walk.Capped);
    }

    /// <summary>
    /// [S-24242] <paramref name="last"/> brought up to date for what <paramref name="touched"/> names and nothing else: a path that is gone
    /// takes its file, or all that was found below it, with it; a file there is looked at again; a folder there is searched. The same
    /// instance when nothing of the answer changed. Null where only a whole search can say: one of the query's own folders came or
    /// went, or a folder that came passes the bound.
    /// </summary>
    /// <param name="look">What stands at a path now; null for nothing.</param>
    public static FileQueryResult? Again(
        FileQuery query,
        FileQueryResult last,
        FileQueryTouched touched,
        Func<string, WalkEntry?> look,
        Func<string, IEnumerable<WalkEntry>> list,
        FileQueryLimits limits,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(last);
        ArgumentNullException.ThrowIfNull(touched);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(list);

        if (touched.Listed.Any(path => query.Roots.Any(root => FileDrops.IsWithin(root, path))))
        {
            return null;
        }

        // A folder is written whenever something in it is: that says nothing of what is below it.
        var there = new Dictionary<string, WalkEntry?>(StringComparer.OrdinalIgnoreCase);
        WalkEntry? At(string path) => there.TryGetValue(path, out var known) ? known : there[path] = look(path);
        var paths = new HashSet<string>(touched.Listed, StringComparer.OrdinalIgnoreCase);
        paths.UnionWith(touched.Written.Where(path => At(path) is not { Entry.IsDirectory: true }));

        var kept = last.Files.Where(file => !IsUnder(file.FullPath, paths)).ToList();
        var walk = new Walk(query, list, limits, token) { Read = last.FoldersRead };
        foreach (var path in paths)
        {
            token.ThrowIfCancellationRequested();

            // Within a folder that is searched anyway, or where the query does not go.
            if (FileDrops.Parent(path) is { Length: > 0 } parent && !IsUnder(parent, paths) && Reaches(query, path, At) && At(path) is { } found)
            {
                walk.Take(found);
            }
        }

        walk.Go(null);
        if (walk.Capped)
        {
            return null;
        }

        if (walk.Files.Count == 0 && kept.Count == last.Files.Count)
        {
            return last;
        }

        // Past the bound the newest stay: what has just come is what the user looks for.
        kept.AddRange(walk.Files);
        var over = kept.Count > limits.Files;
        IReadOnlyList<FolderEntry> files = over ? [.. kept.OrderByDescending(file => file.Modified).Take(limits.Files)] : kept;
        Log.Debug(Scope, $"{paths.Count} change(s) of a query looked at: {files.Count} file(s)");
        return last with { Files = files, FoldersRead = walk.Read, Unreadable = last.Unreadable + walk.Unreadable, Capped = last.Capped || over };
    }

    /// <summary>Whether <paramref name="path"/> or a folder over it is one of <paramref name="paths"/>.</summary>
    private static bool IsUnder(string path, HashSet<string> paths)
    {
        var among = paths.GetAlternateLookup<ReadOnlySpan<char>>();
        for (var part = path.AsSpan(); part.Length > 0; part = part[..Math.Max(0, part.LastIndexOf('\\'))])
        {
            if (among.Contains(part))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a search from the query's folders comes to <paramref name="path"/>: each folder between them is one it goes into.</summary>
    private static bool Reaches(FileQuery query, string path, Func<string, WalkEntry?> at)
    {
        if (query.Roots.FirstOrDefault(root => FileDrops.IsWithin(path, root)) is not { } root)
        {
            return false;
        }

        for (var over = FileDrops.Parent(path); !FileDrops.SamePath(over, root); over = FileDrops.Parent(over))
        {
            if (!query.Subfolders || at(over) is not { Entry.IsDirectory: true, IsLink: false } folder || (folder.Entry.Hidden && !query.Hidden))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>One walk under way: the folders still to read, and what the read ones held.</summary>
    private sealed class Walk(FileQuery query, Func<string, IEnumerable<WalkEntry>> list, FileQueryLimits limits, CancellationToken token)
    {
        private readonly Queue<(string Path, bool Root)> _folders = new();
        private readonly ParallelOptions _readers = new() { MaxDegreeOfParallelism = Readers, CancellationToken = token };

        public List<FolderEntry> Files { get; } = [];

        public List<string> Missing { get; } = [];

        public int Read { get; set; }

        public int Unreadable { get; private set; }

        public bool Capped { get; private set; }

        public void Enqueue(string path, bool root = false) => _folders.Enqueue((path, root));

        /// <summary>A file it looks for is found, a folder it goes into waits; anything else is passed by.</summary>
        public void Take(WalkEntry found)
        {
            if (!Wants(found))
            {
                return;
            }

            if (found.Entry.IsDirectory)
            {
                // More than are ever read are not held: the bound says so when it is reached.
                if (_folders.Count <= limits.Folders)
                {
                    Enqueue(found.Entry.FullPath);
                }
            }
            else if (Files.Count >= limits.Files)
            {
                Capped = true;
            }
            else
            {
                Files.Add(found.Entry);
            }
        }

        public void Go(Action<IReadOnlyList<FolderEntry>, int>? going)
        {
            while (!Capped && _folders.Count > 0)
            {
                token.ThrowIfCancellationRequested();
                var room = limits.Folders - Read - Unreadable;
                if (room <= 0)
                {
                    Capped = true;
                    break;
                }

                var folders = new (string Path, bool Root)[Math.Min(Math.Min(Batch, room), _folders.Count)];
                for (var i = 0; i < folders.Length; i++)
                {
                    folders[i] = _folders.Dequeue();
                }

                foreach (var (folder, held) in folders.Zip(ReadAll(folders)))
                {
                    Merge(folder, held);
                    if (Capped)
                    {
                        break;
                    }
                }

                going?.Invoke(Files, Read);
            }
        }

        private bool Wants(WalkEntry found)
            => (query.Hidden || !found.Entry.Hidden)
                && (found.Entry.IsDirectory ? query.Subfolders && !found.IsLink : query.Patterns.Matches(found.Entry.Name));

        private void Merge((string Path, bool Root) folder, Held held)
        {
            // What a folder held before it failed counts too.
            foreach (var found in held.Entries)
            {
                Take(found);
                if (Capped)
                {
                    break;
                }
            }

            switch (held.Failure)
            {
                case null:
                    Read++;
                    break;
                case DirectoryNotFoundException:
                    // Gone since it was listed, or a folder of the query's own that is not there, which the result says.
                    if (folder.Root)
                    {
                        Missing.Add(folder.Path);
                    }

                    break;
                default:
                    Unreadable++;
                    if (Unreadable == 1)
                    {
                        Log.Debug(Scope, $"a folder of a query could not be read: {held.Failure.GetType().Name}; the rest are counted");
                    }

                    break;
            }
        }

        private Held[] ReadAll((string Path, bool Root)[] folders)
        {
            var held = new Held[folders.Length];
            if (folders.Length == 1)
            {
                held[0] = ReadOne(folders[0].Path);
                return held;
            }

            try
            {
                Parallel.For(0, folders.Length, _readers, i => held[i] = ReadOne(folders[i].Path));
            }
            catch (AggregateException ex)
            {
                token.ThrowIfCancellationRequested();
                ExceptionDispatchInfo.Throw(ex.InnerExceptions[0]);
            }

            return held;
        }

        private Held ReadOne(string folder)
        {
            var entries = new List<WalkEntry>();
            var files = 0;
            try
            {
                foreach (var found in list(folder))
                {
                    // Between entries, the only place it can be: a read blocked on a dead share is abandoned, not stopped.
                    token.ThrowIfCancellationRequested();
                    if (!Wants(found))
                    {
                        continue;
                    }

                    entries.Add(found);
                    if (!found.Entry.IsDirectory && ++files > limits.Files)
                    {
                        break; // past the bound already
                    }
                }

                return new Held(entries, null);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                return new Held(entries, ex);
            }
        }
    }

    private readonly record struct Held(List<WalkEntry> Entries, Exception? Failure);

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
            // [S-24241] A name is compared where the disk's answer holds it: one that does not match costs no string.
            ShouldIncludePredicate = (ref FileSystemEntry entry) => entry.IsDirectory ? query.Subfolders : query.Patterns.Matches(entry.FileName),
        };
    }

    /// <summary>[S-24242] What the disk has at <paramref name="path"/> now; null for nothing, or nothing that can be asked.</summary>
    public static WalkEntry? Look(string path)
    {
        try
        {
            var file = new FileInfo(path);
            var attributes = file.Attributes;
            if ((int)attributes == -1)
            {
                return null;
            }

            var directory = attributes.HasFlag(FileAttributes.Directory);
            return new WalkEntry(
                new FolderEntry(
                    Path.GetFileName(path),
                    path,
                    directory,
                    directory ? 0 : file.Length,
                    new DateTimeOffset(file.LastWriteTimeUtc).ToLocalTime(),
                    (attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0,
                    (int)attributes,
                    new DateTimeOffset(file.CreationTimeUtc).ToLocalTime()),
                directory && attributes.HasFlag(FileAttributes.ReparsePoint) && Leads(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Log.Debug(Scope, $"a changed file could not be looked at: {ex.GetType().Name}");
            return null;
        }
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
                (int)attributes,
                entry.CreationTimeUtc.ToLocalTime()),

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
