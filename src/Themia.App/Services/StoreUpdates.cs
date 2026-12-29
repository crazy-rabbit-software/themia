using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;
using Themia.Core.Shell;
using Windows.Services.Store;

namespace Themia.App.Services;

/// <summary>
/// [S-24710] The Store copy's own updates (<see cref="StoreUpdateRules"/>): asked for, downloaded, and put in when <c>mayInstall</c> says so.
/// All of it is the Store's own work, and only where the user lets the Store update apps by itself
/// (<see cref="StoreContext.CanSilentlyDownloadStorePackageUpdates"/>). On the UI thread, for the host's lifetime.
/// </summary>
internal sealed partial class StoreUpdates : IDisposable
{
    private const string Scope = "update";

    // RegisterApplicationRestart: not after a crash, a hang or a restart of the PC (the start with Windows is there for that).
    private const uint OnlyAfterAnUpdate = 1 | 2 | 8;

    private readonly Func<bool> _mayInstall;
    private readonly DispatcherQueueTimer _timer;
    private IReadOnlyList<StorePackageUpdate>? _waiting;
    private bool _disposed;

    public StoreUpdates(DispatcherQueue dispatcher, Func<bool> mayInstall)
    {
        _mayInstall = mayInstall;
        _timer = dispatcher.CreateTimer();
        _timer.IsRepeating = false;
        _timer.Tick += OnTick;
    }

    /// <summary>Have Windows start Themia again after any update, the Store's own too, and begin to look for one.</summary>
    public void Start()
    {
        var result = RegisterApplicationRestart(StoreUpdateRules.Flag, OnlyAfterAnUpdate);
        if (result != 0)
        {
            Log.Warn(Scope, $"Windows will not start Themia again after an update (0x{result:X8})");
        }

        After(StoreUpdateRules.FirstLook);
    }

    public void Dispose()
    {
        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTick;
    }

    private void After(TimeSpan wait)
    {
        if (!_disposed)
        {
            _timer.Interval = wait;
            _timer.Start();
        }
    }

    private async void OnTick(DispatcherQueueTimer timer, object args)
    {
        var next = StoreUpdateRules.LookAgain;
        try
        {
            next = _waiting is { } updates ? await PutInAsync(updates).ConfigureAwait(true) : await LookAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            // An async void: nothing may escape it. The Store cannot be asked (offline, its service broken): later.
            Log.Warn(Scope, "could not update from the Store", ex);
            _waiting = null;
        }

        After(next);
    }

    private async Task<TimeSpan> LookAsync()
    {
        var store = StoreContext.GetDefault();
        if (!store.CanSilentlyDownloadStorePackageUpdates)
        {
            Log.Info(Scope, "the Store does not update apps by itself here (its setting, or a metered network)");
            return StoreUpdateRules.LookAgain;
        }

        // [S-24699] The list is Windows' own and goes back as it came: the native build cannot hand the Store a managed one.
        var updates = await store.GetAppAndOptionalStorePackageUpdatesAsync();
        if (updates.Count == 0)
        {
            return StoreUpdateRules.LookAgain;
        }

        var result = await store.TrySilentDownloadStorePackageUpdatesAsync(updates);
        Log.Info(Scope, $"an update is in the Store; its download ended {result.OverallState}");
        if (result.OverallState != StorePackageUpdateState.Completed)
        {
            return StoreUpdateRules.LookAgain;
        }

        _waiting = updates;
        return StoreUpdateRules.MomentAgain;
    }

    private async Task<TimeSpan> PutInAsync(IReadOnlyList<StorePackageUpdate> updates)
    {
        if (!_mayInstall())
        {
            return StoreUpdateRules.MomentAgain;
        }

        Log.Info(Scope, "nobody is at the desktop: the update goes in, and Windows starts Themia again");
        _waiting = null;
        var result = await StoreContext.GetDefault().TrySilentDownloadAndInstallStorePackageUpdatesAsync(updates);

        // Only reached where Themia was not closed for it.
        Log.Warn(Scope, $"the update ended {result.OverallState} with Themia still running");
        return StoreUpdateRules.LookAgain;
    }

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int RegisterApplicationRestart(string commandLine, uint flags);
}
