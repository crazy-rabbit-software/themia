using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;
using Themia.Core.Files;

namespace Themia.App.Services.Files;

/// <summary>
/// [S-1333] "This folder changed", event-driven: a <see cref="FileSystemWatcher"/> on the folder, and
/// the in-process notice every file operation this app performs raises (<see cref="ShellFileOps.Completed"/>),
/// so a paste in one folder widget redraws every other widget showing that folder at once.
/// <para>
/// Coalesced without a timer: the watcher's thread-pool events only set a pending flag, and the first
/// one of a burst posts one callback to the UI thread; the flag clears when that callback runs. A copy
/// of a thousand files is a handful of reloads, not a thousand. Disposed exactly once (the original's
/// [S-63]); a watcher that will not start (some network shares) is logged and <see cref="Watching"/>
/// says so, and the view falls back to its timer.
/// </para>
/// </summary>
internal sealed class FolderWatch : Themia.Sdk.WinUI.IFolderWatch
{
    private const string Scope = "folder-watch";

    private readonly string _path;
    private readonly Action _changed;
    private readonly DispatcherQueue _queue;
    private readonly FileSystemWatcher? _watcher;

    /// <summary>[S-20264] What a file being written calls, where that is not what one arriving or going does.</summary>
    private readonly Action? _written;

    /// <summary>[S-23745] What a rename calls with the old and the new path, before the change it is; null: nobody asks.</summary>
    private readonly Action<string, string>? _renamed;

    /// <summary>[S-24242] Told each change with its path before it is posted, on the watcher's own thread; null for changes that were lost.</summary>
    private readonly Action<string?, bool>? _touched;
    private int _pending;
    private int _pendingWritten;
    private int _disposed;
    private readonly bool _subfolders;

    /// <summary>[S-20264] The log names no folder: a query's are nobody's but the user's.</summary>
    private readonly bool _unnamed;

    private volatile bool _watching;

    private FolderWatch(string path, Action changed, DispatcherQueue queue, bool subfolders, NotifyFilters notify, IReadOnlyList<string>? names = null, bool unnamed = false, Action? written = null, Action<string, string>? renamed = null, Action<string?, bool>? touched = null)
    {
        _subfolders = subfolders;
        _unnamed = unnamed;
        _written = written;
        _renamed = renamed;
        _touched = touched;
        _path = path;
        _changed = changed;
        _queue = queue;

        ShellFileOps.Completed += OnOperation;

        try
        {
            _watcher = new FileSystemWatcher(path)
            {
                IncludeSubdirectories = subfolders,
                NotifyFilter = notify,
                InternalBufferSize = 64 * 1024,
            };

            foreach (var name in names ?? [])
            {
                _watcher.Filters.Add(name);
            }

            _watcher.Changed += OnEvent;
            _watcher.Created += OnEvent;
            _watcher.Deleted += OnEvent;
            _watcher.Renamed += OnEvent;
            _watcher.Error += OnError;
            _watching = true;
            _watcher.EnableRaisingEvents = true;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            _watching = false;
            if (_unnamed)
            {
                Log.Warn(Scope, $"cannot watch a query's folder: {ex.GetType().Name}; it is read on the timer");
            }
            else
            {
                Log.Warn(Scope, $"cannot watch '{path}'; falling back to the timer", ex);
            }

            _watcher?.Dispose();
            _watcher = null;
        }
    }

    /// <summary>Whether change notifications are arriving; false means the caller should poll.</summary>
    public bool Watching => _watching;

    /// <summary>Watch <paramref name="path"/>; <paramref name="changed"/> runs on the calling (UI) thread.</summary>
    /// <param name="subfolders">The folders below it too.</param>
    /// <param name="namesOnly">Only files and folders arriving, going or renamed; not one being written.</param>
    public static FolderWatch Start(string path, Action changed, bool subfolders = false, bool namesOnly = false)
    {
        ArgumentNullException.ThrowIfNull(changed);
        var queue = DispatcherQueue.GetForCurrentThread()
            ?? throw new InvalidOperationException("FolderWatch must start on a thread with a dispatcher queue");

        // [S-3410] A reader that only lists names (the gallery) is not woken by a file
        // being written, only by one arriving, going or being renamed.
        var notify = namesOnly
            ? NotifyFilters.FileName | NotifyFilters.DirectoryName
            : NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size
                | NotifyFilters.LastWrite | NotifyFilters.Attributes;
        return new FolderWatch(path, changed, queue, subfolders, notify);
    }

    /// <summary>
    /// [S-20264] Watch a query's folder for the files whose names match <paramref name="names"/>, arriving, going or renamed
    /// (<paramref name="changed"/>) and being written (<paramref name="written"/>); both run on <paramref name="queue"/>'s
    /// thread; before them <paramref name="touched"/> hears each path on the watcher's own ([S-24242]: whether it was only written; null: changes were lost). Any thread.
    /// </summary>
    public static FolderWatch OfFiles(string path, Action changed, Action written, Action<string?, bool> touched, DispatcherQueue queue, bool subfolders, IReadOnlyList<string> names)
        => new(path, changed, queue, subfolders, NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite, names, unnamed: true, written, touched: touched);

    /// <summary>[S-20264] Watch a query's folder for the folders below it alone. Any thread.</summary>
    public static FolderWatch OfFolders(string path, Action changed, Action<string?, bool> touched, DispatcherQueue queue)
        => new(path, changed, queue, subfolders: true, NotifyFilters.DirectoryName, unnamed: true, touched: touched);

    /// <summary>
    /// [S-23745] Watch one of the desktop's folders for its items arriving, going and renamed, each rename told first
    /// (<paramref name="renamed"/>: the old and the new path). UI thread.
    /// </summary>
    public static FolderWatch OfDesktop(string path, Action changed, Action<string, string> renamed, DispatcherQueue queue)
        => new(path, changed, queue, subfolders: false, NotifyFilters.FileName | NotifyFilters.DirectoryName, renamed: renamed);

    private void OnEvent(object sender, FileSystemEventArgs e)
    {
        if (_renamed is not null && e is RenamedEventArgs { OldName: not null, Name: not null } rename)
        {
            // Not posted when the UI thread is shutting down: nothing will draw it then.
            _ = _queue.TryEnqueue(DispatcherQueuePriority.Low, () => DeliverRenamed(rename.OldFullPath, rename.FullPath));
        }

        if (_touched is not null)
        {
            _touched(e.FullPath, e.ChangeType == WatcherChangeTypes.Changed);
            if (e is RenamedEventArgs { OldName: not null } from)
            {
                _touched(from.OldFullPath, false);
            }
        }

        if (_written is not null && e.ChangeType == WatcherChangeTypes.Changed)
        {
            Post(ref _pendingWritten, DeliverWritten);
        }
        else
        {
            Post();
        }
    }

    private void OnError(object sender, ErrorEventArgs e)
    {
        // An overflowed buffer lost events: one reload sees whatever they were. Any other error (the folder went, the
        // share dropped) ends the notifications.
        var error = e.GetException();
        if (error is not InternalBufferOverflowException)
        {
            _watching = false;
        }

        Log.Debug(Scope, _unnamed ? $"watcher error on a query's folder: {error.GetType().Name}" : $"watcher error on '{_path}': {error.Message}");
        _touched?.Invoke(null, false);
        Post();
    }

    private void OnOperation(IReadOnlyList<string> folders)
    {
        // [S-24242] Who is told each path hears it from the watcher, which names the file: a folder alone would be searched whole.
        if (_touched is not null && _watching)
        {
            return;
        }

        if (folders.Any(folder => _subfolders ? FileDrops.IsWithin(folder, _path) : FileDrops.SamePath(folder, _path)))
        {
            Post();
        }
    }

    private void Post() => Post(ref _pending, Deliver);

    private void Post(ref int pending, DispatcherQueueHandler deliver)
    {
        if (Volatile.Read(ref _disposed) != 0 || Interlocked.Exchange(ref pending, 1) != 0)
        {
            return;
        }

        if (!_queue.TryEnqueue(DispatcherQueuePriority.Low, deliver))
        {
            // The UI thread is shutting down; nothing will draw the change anyway.
            Interlocked.Exchange(ref pending, 0);
        }
    }

    private void DeliverRenamed(string old, string now)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        try
        {
            _renamed!(old, now);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a rename handler failed", ex);
        }
    }

    private void Deliver() => Deliver(ref _pending, _changed);

    private void DeliverWritten() => Deliver(ref _pendingWritten, _written!);

    private void Deliver(ref int pending, Action changed)
    {
        Interlocked.Exchange(ref pending, 0);

        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        try
        {
            changed();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a folder-change handler failed", ex);
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        ShellFileOps.Completed -= OnOperation;

        if (_watcher is not null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Changed -= OnEvent;
            _watcher.Created -= OnEvent;
            _watcher.Deleted -= OnEvent;
            _watcher.Renamed -= OnEvent;
            _watcher.Error -= OnError;
            _watcher.Dispose();
        }
    }
}
