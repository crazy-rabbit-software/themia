using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24891] The apps this PC has as a file list's source: the host's one list (<see cref="IWidgetHost.InstalledApps"/>), drawn again when an app is
/// installed or goes. An app is an entry whose path is what opens it: its Start menu shortcut, or its place in Windows' folder of apps.
/// </summary>
internal sealed partial class AppsSource(IWidgetHost host) : FileListSource(host)
{
    private IDisposable? _watch;
    private IReadOnlyList<InstalledApp>? _apps;
    private Dictionary<string, string> _folders = new(StringComparer.OrdinalIgnoreCase);
    private List<HiddenApp> _hidden = [];
    private FolderSnapshot _snapshot = FolderSnapshot.Of(FolderListingStatus.Loading);

    public override FolderSnapshot Snapshot => _snapshot;

    public override string Title => FolderStr.Apps_Label.Text();

    public override CardOpen? Opens => AppsModule.Opens;

    public override string Nothing => FolderStr.Apps_Empty.Text();

    public override (string Text, string Tip, Action? Open)? More(int more) => null;

    /// <summary>[S-24892] An app hidden or brought back; the list itself is the same.</summary>
    public override bool Apply(FileListConfig config)
    {
        if (config is AppsConfig apps && !_hidden.SequenceEqual(apps.Hidden))
        {
            _hidden = [.. apps.Hidden];
            Show(raise: false);
        }

        return false;
    }

    public override bool Run(Ticker? ticker)
    {
        // A debug render and the gallery never read the user's apps: their picture must not carry them.
        if (!Preview)
        {
            _watch ??= Host.InstalledApps.Subscribe(Read);
        }

        return false;
    }

    public override void Refresh()
    {
        if (_watch is not null)
        {
            Host.InstalledApps.Refresh();
        }
    }

    public override void Detach()
    {
        _watch?.Dispose();
        _watch = null;
    }

    /// <summary>The Start menu folder it is in; nothing for one that stands in none.</summary>
    public override string FolderOf(FolderEntry entry) => _folders.GetValueOrDefault(entry.FullPath, string.Empty);

    public override string PathOf(FolderEntry entry) => FolderOf(entry);

    public override void Open(FolderEntry entry)
    {
        if (!Preview && Host.Launcher.Open(entry.FullPath) == LaunchOutcome.Missing)
        {
            Host.InstalledApps.Refresh();
        }
    }

    /// <summary>[S-24892] Off this widget's list: the app stays, and the widget's page brings it back.</summary>
    public override void Remove(IReadOnlyList<string> paths)
    {
        if (Preview || Surface is not { Stored: AppsConfig stored } surface)
        {
            return;
        }

        foreach (var entry in _snapshot.Entries.Where(e => paths.Contains(e.FullPath, StringComparer.OrdinalIgnoreCase)))
        {
            stored.Hidden.Add(new HiddenApp(entry.FullPath, entry.Name));
        }

        _hidden = [.. stored.Hidden];
        surface.RequestSave();
        Show();
    }

    private void Read()
    {
        if (Host.InstalledApps.Current is { } apps)
        {
            _apps = apps;
            Show();
        }
    }

    private void Show(bool raise = true)
    {
        if (_apps is not { } apps)
        {
            return;
        }

        var hidden = _hidden.Select(static a => a.Target).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _folders = apps.Where(static a => a.Category.Length > 0).ToDictionary(static a => a.Target, static a => a.Category, StringComparer.OrdinalIgnoreCase);
        var entries = apps.Where(a => !hidden.Contains(a.Target)).Select(static a => new FolderEntry(a.Name, a.Target, false, 0, default, false)).ToList();
        var next = new FolderSnapshot(entries.Count == 0 ? FolderListingStatus.Empty : FolderListingStatus.Ok, entries);
        if (next.Status != _snapshot.Status || !FolderRules.SameContent(next.Entries, _snapshot.Entries))
        {
            _snapshot = next;
            if (raise)
            {
                RaiseChanged();
            }
        }
    }
}
