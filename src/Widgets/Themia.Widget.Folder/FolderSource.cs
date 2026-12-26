using Microsoft.UI.Dispatching;
using Themia.App.Services;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20250] One folder as a file list's source: the folder set or, in navigate mode, the one gone to ([S-1326]); its
/// listing, read off the UI thread and followed by the host's watch ([S-1333]); the repository it is in ([S-1325]).
/// </summary>
internal sealed class FolderSource(IWidgetHost host) : FileListSource(host)
{
    private const string Scope = "folder";

    private static readonly string ProfileFolder =
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private readonly FolderHistory _history = new(string.Empty);
    /// <summary>The UI thread it is run on, which a watcher's change comes back to.</summary>
    private DispatcherQueue? _queue;

    private Ticker? _ticker;

    /// <summary>The ticker subscription at the cadence the source needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();
    private FolderConfig _config = new();

    /// <summary>The mode last acted on: the selection's page edits the live config in place, so the previous one is only known from a copy.</summary>
    private FolderNavigation _navigation;

    /// <summary>The config taken last lists something else: the next <see cref="Run"/> reads it.</summary>
    private bool _fresh;

    private FolderPathResult _resolved;
    private FolderSnapshot _snapshot = FolderSnapshot.Of(FolderListingStatus.Loading);
    private string _snapshotPath = string.Empty;
    private string _watchedPath = string.Empty;
    private IFolderWatch? _watch;
    private CancellationTokenSource? _inFlight;
    private int _generation;
    private bool _loading;
    private bool _dirty;
    private bool _everLoaded;
    private bool _detached;
    private GitRepoStatus? _git;

    /// <summary>Another folder is on screen; the list goes to this offset once it has drawn (null: its top).</summary>
    public event Action<double?>? Arrived;

    public override FolderSnapshot Snapshot => _snapshot;

    /// <summary>[S-12481] [S-18820] The folder on screen (in navigate mode, where the widget has gone).</summary>
    public override string Title
    {
        get
        {
            var title = Navigates && _history.Current.Length > 0
                ? FolderPath.DisplayName(_history.Current)
                : FolderPath.DisplayName(_config.Path);

            return string.IsNullOrWhiteSpace(title) ? string.Empty : title;
        }
    }

    public override CardOpen? Opens => FolderModule.Opens(CurrentPath);

    /// <summary>[S-1325] The repository the folder on screen is in, once read.</summary>
    public GitRepoStatus? Git => _git;

    public FolderHistory History => _history;

    /// <summary>Whether the setting names a folder at all.</summary>
    public bool IsValid => _resolved.IsValid;

    protected override string Reason(FolderListingStatus status)
        => status == FolderListingStatus.NotFound && Title is { Length: > 0 } name
            ? FolderStr.Folder_NotFound.Format(("folder", name))
            : FolderFormatting.StatusMessage(status, _resolved.Problem);

    /// <summary>[S-1321] The Folder's own search: keywords split at commas, any of them.</summary>
    public override IReadOnlyList<FolderEntry> Found(string search) => FolderFilter.Apply(_snapshot.Entries, search);

    /// <summary>[S-22204] How many of its items were changed today; the git badge stands in its place where there is one.</summary>
    public override string Phrase(IReadOnlyList<FolderEntry> listed) => FilePhrases.Changed(FilePhrases.Today(listed, Now));

    /// <summary>[S-22488] "7" beside a folder's name would read as how many files it holds, not how many changed today.</summary>
    public override ItemFact? PhraseFigure(ItemFact? phrase) => HeadPhrase.NoFigure;

    /// <summary>The sample's files are of the sample day, and so is its clock.</summary>
    public override DateTimeOffset Now => Preview ? SampleDay.Now.ToLocalTime() : base.Now;

    public override (string Text, string Tip, Action? Open)? More(int more)
        => more > 0 ? (FolderStr.WidgetsB_Folder_MoreInExplorer.Plural(more), string.Empty, () => Host.FileOps.Open(CurrentPath)) : null;

    public override bool Apply(FileListConfig config)
    {
        _config = config as FolderConfig ?? new FolderConfig();
        // [S-20480] A preview names the sample day's user folder, never this PC's.
        var resolved = Preview
            ? FolderPath.Resolve(_config.Path, SampleFiles.UserFolder, FolderRules.SampleExpand)
            : FolderPath.Resolve(_config.Path, ProfileFolder, Environment.ExpandEnvironmentVariables);
        _fresh = !_everLoaded || resolved.Path != _resolved.Path || resolved.Problem != _resolved.Problem || _navigation != _config.Navigation;
        _resolved = resolved;
        _navigation = _config.Navigation;

        if (_fresh)
        {
            // A new folder, or a change of mode: start over there, history gone.
            _history.Reset(resolved.IsValid ? resolved.Path : string.Empty);
        }

        return _fresh;
    }

    public override bool Run(Ticker? ticker)
    {
        _ticker = ticker;
        _queue ??= DispatcherQueue.GetForCurrentThread();
        if (Resubscribe())
        {
            return true;
        }

        if (_fresh)
        {
            Reload(force: true);
            return true;
        }

        return false;
    }

    public override void Refresh() => Reload(force: false);

    /// <summary>Rebuild the backstop timer only when its cadence changed; says whether it did (a new subscription ticks at once).</summary>
    private bool Resubscribe()
    {
        // [S-1333] The watcher is the refresh. Without one (a share that sends no notifications) the
        // original's 5 s fallback poll; with one, the slow backstop.
        return _tick.Set(_ticker, _watch is { Watching: false } ? TimeSpan.FromSeconds(5) : _config.TickInterval, Tick);
    }

    private void Tick()
    {
        Reload(force: false);
        RaiseAged();
    }

    public override void Detach()
    {
        _detached = true;
        _tick.Dispose();
        _watch?.Dispose();
        _watch = null;
        _watchedPath = string.Empty;

        // Cancel, not dispose: the in-flight load owns its source and frees it on the way out.
        _inFlight?.Cancel();
        _inFlight = null;
        _ticker = null;
    }

    /// <summary>[S-1325] The git badge: the branch and its counts.</summary>
    public override (string Text, string Tip)? Note
    {
        get
        {
            if (_git is not { } git)
            {
                return null;
            }

            var counts = git.Summary.Counts();
            return (counts.Length == 0 ? git.Summary.Branch : $"{git.Summary.Branch} {counts}", GitTip(git.Summary));
        }
    }

    private static string GitTip(GitSummary s) => s.Clean
        ? FolderStr.WidgetsB_Folder_GitClean.Format(("branch", s.Branch))
        : FolderStr.WidgetsB_Folder_GitCounts.Format(("branch", s.Branch), ("staged", s.Staged), ("modified", s.Modified), ("deleted", s.Deleted), ("untracked", s.Untracked), ("conflicted", s.Conflicted));

    // ---- where the widget is ---------------------------------------------------------------------

    /// <summary>The folder on screen: the history's place in navigate mode, the setting otherwise.</summary>
    public string CurrentPath => _config.Navigation == FolderNavigation.Navigate && _history.Current.Length > 0
        ? _history.Current
        : _resolved.Path;

    public bool Navigates => _config.Navigation == FolderNavigation.Navigate;

    /// <summary>[S-1326] Go to <paramref name="path"/> inside the widget (navigate mode).</summary>
    public void NavigateTo(string path, double scroll)
    {
        if (!_history.Go(path, scroll))
        {
            return;
        }

        Arrive(null);
    }

    public void GoBack(double scroll)
    {
        if (Navigates && _history.Back(scroll) is { } place)
        {
            Arrive(place.Scroll);
        }
    }

    public void GoForward(double scroll)
    {
        if (Navigates && _history.Forward(scroll) is { } place)
        {
            Arrive(place.Scroll);
        }
    }

    public void GoUp(double scroll)
    {
        if (Navigates && _history.UpTarget() is { } parent)
        {
            NavigateTo(parent, scroll);
        }
    }

    public void GoHome(double scroll)
    {
        if (Navigates && !_history.AtHome)
        {
            NavigateTo(_history.Home, scroll);
        }
    }

    /// <summary>A new place: drop the old listing, and read the new one.</summary>
    private void Arrive(double? scroll)
    {
        _snapshot = FolderSnapshot.Of(FolderListingStatus.Loading);
        _git = null;
        Arrived?.Invoke(scroll);
        Reload(force: true);
    }

    // ---- loading ---------------------------------------------------------------------------------

    /// <summary>
    /// Read the folder on the thread pool. A read already running for the same folder is not
    /// restarted: a burst of change notices marks it dirty and one more read follows it ([S-1333]).
    /// <paramref name="force"/> (a new folder) abandons the running read instead.
    /// </summary>
    private void Reload(bool force)
    {
        if (_detached)
        {
            return;
        }

        _everLoaded = true;
        var path = CurrentPath;

        if (!_resolved.IsValid || path.Length == 0)
        {
            _snapshot = FolderSnapshot.Of(FolderListingStatus.InvalidPath);
            RaiseChanged();
            return;
        }

        // [S-20480] A preview lists the sample's folders alone; any other is drawn empty and never read, watched or asked for git.
        if (Preview && !SampleFiles.Holds(path))
        {
            _snapshot = FolderSnapshot.Of(FolderListingStatus.Ok);
            RaiseChanged();
            return;
        }

        if (_loading && !force && string.Equals(path, _snapshotPath, StringComparison.OrdinalIgnoreCase))
        {
            _dirty = true;
            return;
        }

        if (!string.Equals(path, _watchedPath, StringComparison.OrdinalIgnoreCase))
        {
            Watch(path);
        }

        _inFlight?.Cancel();
        var cts = new CancellationTokenSource();
        _inFlight = cts;
        var generation = ++_generation;
        _loading = true;
        _dirty = false;

        if (!string.Equals(path, _snapshotPath, StringComparison.OrdinalIgnoreCase))
        {
            _snapshot = FolderSnapshot.Of(FolderListingStatus.Loading);
            _snapshotPath = path;
            RaiseChanged();
        }

        _ = LoadAsync(path, generation, cts);
    }

    private async Task LoadAsync(string path, int generation, CancellationTokenSource cts)
    {
        try
        {
            RaiseBusy(true);
            var snapshot = await Task.Run(() => Host.Folders.Read(path, cts.Token), cts.Token).ConfigureAwait(true);

            if (_detached || generation != _generation)
            {
                return;
            }

            var unchanged = snapshot.Status == _snapshot.Status && FolderRules.SameContent(snapshot.Entries, _snapshot.Entries, _config.ListsHidden);
            _snapshot = snapshot;

            if (!unchanged)
            {
                RaiseChanged();
            }

            RefreshGit(path, generation);
        }
        catch (OperationCanceledException)
        {
            // ignore: superseded by a newer read, which draws in this one's place.
        }
        finally
        {
            if (ReferenceEquals(_inFlight, cts))
            {
                _inFlight = null;
                _loading = false;
                if (!_detached)
                {
                    RaiseBusy(false);
                }

                if (_dirty && !_detached)
                {
                    Reload(force: false);
                }
            }

            cts.Dispose();
        }
    }

    /// <summary>[S-1325] The git badge and column, when the folder is in a repository and either is shown.</summary>
    private async void RefreshGit(string path, int generation)
    {
        try
        {
            // Asked whether the head would show it if there were a repository, not whether it is
            // shown now: it is not shown until the status exists.
            var wanted = FolderLayout.Header(_config, Navigates, hasGit: true).Git
                || (_config.Style == FolderStyle.Details && _config.DetailColumns.Contains(FolderColumn.Git));

            var status = wanted ? await Host.Folders.GitStatusAsync(path).ConfigureAwait(true) : null;

            if (_detached || generation != _generation)
            {
                return;
            }

            var changed = !Equals(status?.Summary.Branch, _git?.Summary.Branch) || status?.Summary.Counts() != _git?.Summary.Counts()
                || (status is null) != (_git is null) || !ReferenceEquals(status?.Summary.Files, _git?.Summary.Files);
            _git = status;

            if (changed)
            {
                RaiseNoted();
            }
        }
        catch (Exception ex)
        {
            // async void: nothing may escape to the dispatcher.
            Log.Error(Scope, "the git badge could not be refreshed", ex);
        }
    }

    /// <summary>[S-1333] Watch the folder on screen; the old watcher goes exactly once.</summary>
    private void Watch(string path)
    {
        // Recorded first: a tick that fires while this runs must not start a second watcher.
        _watchedPath = path;
        var wasWatching = _watch?.Watching ?? true;
        _watch?.Dispose();
        _watch = null;

        try
        {
            _watch = Host.Folders.Watch(path, () => Reload(force: false));
        }
        catch (InvalidOperationException ex)
        {
            Log.Warn(Scope, "no dispatcher to watch the folder on; the timer refreshes it", ex);
        }

        // The timer's cadence follows whether notifications arrive. Posted, not called: a new
        // subscription ticks at once, and that tick must not run inside the load that is starting.
        if ((_watch?.Watching ?? false) != wasWatching)
        {
            _queue?.TryEnqueue(() =>
            {
                if (!_detached)
                {
                    Resubscribe();
                }
            });
        }
    }
}
