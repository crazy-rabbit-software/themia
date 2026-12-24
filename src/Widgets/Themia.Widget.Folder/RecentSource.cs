using Themia.App.Services;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20252] [S-4840] Windows' Recent Items as a file list's source: the host's one list (<see cref="IWidgetHost.RecentFiles"/>),
/// drawn again when its folder changes. A file's date is when it was opened.
/// </summary>
internal sealed partial class RecentSource(IWidgetHost host) : FileListSource(host)
{
    private readonly Ticker.Slot _tick = new();
    private IDisposable? _watch;
    private IReadOnlyList<RecentFile> _files = [];
    private FolderSnapshot _snapshot = FolderSnapshot.Of(FolderListingStatus.Loading);

    /// <summary>[S-11850] The sample's clock while the sample's files stand in place of Recent Items, or null.</summary>
    private DateTimeOffset? _held;

    public override FolderSnapshot Snapshot => _snapshot;

    public override string Title => FolderStr.RecentFiles_Label.Text();

    public override CardOpen? Opens => RecentFilesModule.Opens;

    public override DateTimeOffset Now => _held ?? DateTimeOffset.Now;

    public override string Nothing => FolderStr.RecentFiles_Empty.Text();

    protected override string Reason(FolderListingStatus status)
        => status switch
        {
            FolderListingStatus.Failed => FolderStr.RecentFiles_Unreadable.Text(),
            FolderListingStatus.Loading => Str.Shell_Fetch_Loading.Text(),
            _ => base.Reason(status),
        };

    public override (string Text, string Tip, Action? Open)? More(int more) => null;

    /// <summary>The settings only say how the list is drawn: it always lists the same.</summary>
    public override bool Apply(FileListConfig config) => false;

    public override bool Run(Ticker? ticker)
    {
        // A debug render and the gallery never read the user's Recent Items: their picture must not carry the user's file names.
        if (!Preview)
        {
            _watch ??= Host.RecentFiles.Subscribe(Read);
        }

        _tick.Set(ticker, TimeSpan.FromMinutes(1), Tick);
        return false;
    }

    public override void Refresh()
    {
        if (_watch is not null)
        {
            Host.RecentFiles.Refresh();
        }
    }

    public override void Detach()
    {
        _watch?.Dispose();
        _watch = null;
        _tick.Dispose();
    }

    public override string FolderOf(FolderEntry entry) => FileOf(entry.FullPath)?.Folder ?? base.FolderOf(entry);

    /// <summary>The sample's files stand in one folder on the disk; what is said of them is the folder they are given.</summary>
    public override string PathOf(FolderEntry entry) => _held is not null ? FolderOf(entry) : base.PathOf(entry);

    /// <summary>Below the user's own folder, as Explorer names what is in it.</summary>
    protected override IEnumerable<string> Tops { get; } = [Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)];

    /// <summary>[S-20253] Open it; one gone since the last read has the list read again, and its row goes.</summary>
    public override void Open(FolderEntry entry)
    {
        if (!Preview && Host.Launcher.Open(entry.FullPath) == LaunchOutcome.Missing)
        {
            Host.RecentFiles.Refresh();
        }
    }

    public override void Remove(IReadOnlyList<string> paths)
    {
        if (Preview)
        {
            return;
        }

        foreach (var file in paths.Select(FileOf).OfType<RecentFile>().ToList())
        {
            Host.RecentFiles.Remove(file);
        }
    }

    private RecentFile? FileOf(string path) => _files.FirstOrDefault(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase));

    private void Read()
    {
        if (Host.RecentFiles.Current is { } files)
        {
            Hold(files);
        }
        else if (Host.RecentFiles.Unreadable && _snapshot.Status != FolderListingStatus.Failed)
        {
            _snapshot = FolderSnapshot.Of(FolderListingStatus.Failed);
            RaiseChanged();
        }
    }

    private void Hold(IReadOnlyList<RecentFile> files)
    {
        _files = files;
        var entries = files.Select(f => new FolderEntry(f.Name, f.Path, false, f.Size, f.Opened.ToLocalTime(), false, f.Attributes)).ToList();
        var next = new FolderSnapshot(entries.Count == 0 ? FolderListingStatus.Empty : FolderListingStatus.Ok, entries);
        if (next.Status != _snapshot.Status || !FolderRules.SameContent(next.Entries, _snapshot.Entries))
        {
            _snapshot = next;
            RaiseChanged();
        }
    }

    private void Tick()
    {
        if (IsNewDay())
        {
            RaiseChanged();
        }
        else
        {
            RaiseAged();
        }
    }
}
