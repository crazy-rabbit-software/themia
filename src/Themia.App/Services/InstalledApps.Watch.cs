using Microsoft.UI.Dispatching;
using Themia.App.Services.Files;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Windows.ApplicationModel;

namespace Themia.App.Services;

/// <summary>[S-24893] The one list every apps widget shows, read on the thread pool and single-flight: a change during a read reads once more after it.</summary>
internal static partial class InstalledApps
{
    private static readonly List<Action> Listeners = [];
    private static readonly List<IDisposable> Watches = [];
    private static bool _reading;
    private static bool _again;

    /// <summary>The list by name; null before the first read.</summary>
    public static IReadOnlyList<InstalledApp>? Current { get; private set; }

    /// <summary>Listen; <paramref name="changed"/> runs on the UI thread after each read, and at once where there is a list already.</summary>
    public static IDisposable Subscribe(Action changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        Listeners.Add(changed);
        if (Listeners.Count == 1)
        {
            foreach (var root in Roots().Where(Directory.Exists))
            {
                Watches.Add(FolderWatch.Start(root, Refresh, subfolders: true, namesOnly: true));
            }

            if (PackageWatch.Start(Refresh) is { } packages)
            {
                Watches.Add(packages);
            }

            // Nobody watched since the last read.
            Refresh();
        }

        if (Current is not null)
        {
            changed();
        }

        return new Subscription(changed);
    }

    /// <summary>Read again (single-flight). Never throws.</summary>
    public static void Refresh()
    {
        // [S-23824] Once in the Refresh of every widget.
        if (!Themia.Core.Sync.RefreshRound.Asks(typeof(InstalledApps)))
        {
            return;
        }

        if (_reading)
        {
            _again = true;
            return;
        }

        _ = ReadAsync();
    }

    private static async Task ReadAsync()
    {
        _reading = true;
        try
        {
            do
            {
                _again = false;
                try
                {
                    Current = await Task.Run(static () => Read(InstalledAppRules.MaxEntries, CancellationToken.None)).ConfigureAwait(true);
                }
                catch (Exception ex)
                {
                    // The last list stays.
                    Log.Warn(Scope, "reading the installed apps threw", ex);
                    Current ??= [];
                }

                foreach (var listener in Listeners.ToArray())
                {
                    try
                    {
                        listener();
                    }
                    catch (Exception ex)
                    {
                        Log.Error(Scope, "a listener of the installed apps threw", ex);
                    }
                }
            }
            while (_again && Listeners.Count > 0);
        }
        finally
        {
            _reading = false;
        }
    }

    private sealed class Subscription(Action changed) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Listeners.Remove(changed);
            if (Listeners.Count == 0)
            {
                foreach (var watch in Watches)
                {
                    watch.Dispose();
                }

                Watches.Clear();
            }
        }
    }

    /// <summary>[S-24893] Windows' word that a package was installed, updated or removed: an app from the Store leaves no trace in the Start menu's folders.</summary>
    private sealed class PackageWatch : IDisposable
    {
        private readonly PackageCatalog _catalog;
        private readonly DispatcherQueue _queue;
        private readonly Action _changed;
        private volatile bool _disposed;

        private PackageWatch(PackageCatalog catalog, DispatcherQueue queue, Action changed)
        {
            (_catalog, _queue, _changed) = (catalog, queue, changed);
            _catalog.PackageInstalling += OnInstalling;
            _catalog.PackageUninstalling += OnUninstalling;
        }

        /// <summary>Null, logged, where Windows gives no catalog: the list is then read with the Start menu's changes and on Refresh.</summary>
        public static PackageWatch? Start(Action changed)
        {
            try
            {
                return new PackageWatch(PackageCatalog.OpenForCurrentUser(), DispatcherQueue.GetForCurrentThread(), changed);
            }
            catch (Exception ex)
            {
                Log.Warn(Scope, "cannot watch the installed packages", ex);
                return null;
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _catalog.PackageInstalling -= OnInstalling;
            _catalog.PackageUninstalling -= OnUninstalling;
        }

        private void OnInstalling(PackageCatalog sender, PackageInstallingEventArgs e) => Done(e.IsComplete);

        private void OnUninstalling(PackageCatalog sender, PackageUninstallingEventArgs e) => Done(e.IsComplete);

        private void Done(bool complete)
        {
            if (complete)
            {
                _queue.TryEnqueue(() =>
                {
                    if (!_disposed)
                    {
                        _changed();
                    }
                });
            }
        }
    }
}
