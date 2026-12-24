using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Drives;

namespace Themia.App.Widgets;

/// <summary>
/// [S-22161] [S-22165] What the drives shown read and write: now, on their items, and over the last minute, in the graph under a List. The
/// hub reads the counters once for every widget; a drive's history starts when a list first shows it and goes with the last that does.
/// </summary>
internal sealed partial class DrivesView
{
    private readonly Dictionary<string, ISeriesWatch> _courses = new(StringComparer.OrdinalIgnoreCase);
    private readonly ItemGraphView _plot = new(ItemGraphAt.Under);
    private ListGraph? _graph;

    /// <summary>Watch the rates where the config wants them and the host has a hub (none before it has started).</summary>
    private void ReadRates()
    {
        if (_attached && _config.Shows != Themia.Core.Model.DrivesShows.NetworkDrives && _host.System is { } hub)
        {
            _rates.Hold(hub, Sources.DiskActivity, _ => Show());
        }
        else
        {
            _rates.Release();
        }
    }

    private DiskRates? RatesOf(DriveEntry drive)
        => _rates.HasValue && _rates.Value.Activity?.Rates is { } rates ? DiskRules.RatesFor(drive.Root, rates) : null;

    /// <summary>[S-22165] The graph of the drives shown, under a List whose drives Windows counts.</summary>
    private void ShowCourse(Locale locale, IReadOnlyList<DriveEntry> drives)
    {
        var counted = drives.Where(d => RatesOf(d) is not null).Select(d => d.Root).ToList();
        if (!_config.Charts || counted.Count == 0 || _host.System is not { } hub)
        {
            DropCourse();
            return;
        }

        foreach (var gone in _courses.Keys.Except(counted, StringComparer.OrdinalIgnoreCase).ToList())
        {
            _courses[gone].Dispose();
            _courses.Remove(gone);
        }

        foreach (var root in counted.Where(r => !_courses.ContainsKey(r)))
        {
            // The snapshot's own watch draws: every series has its point by then.
            _courses[root] = hub.WatchSeries(new SeriesInterest(FeedKey.Create(SystemSource.DiskActivity), root), static _ => { });
        }

        var slots = 60 / SystemCadence.PeriodSeconds(SystemSource.DiskActivity);
        var course = DriveRows.Course([.. _courses.Values.Select(w => w.History(slots))]);
        _graph ??= new ListGraph(_plot);
        _graph.Say(DrivesStr.Drives_Graph_Shows.Text(locale), course.Length == 0 ? string.Empty
            : MeterWords.Peak(locale, MeterWords.Rate(locale, course.Max(p => p.First)), MeterWords.RateHeld(locale)).Text,
            new ListGraphKey(Strings.Get(locale, Str.Details_Disk_Read), Strings.Get(locale, Str.Details_Disk_Write), DrivesStr.Drives_Graph_Span.Text(locale)));
        _plot.Show(new ItemGraph([.. course.Select(p => p.First)], [.. course.Select(p => p.Second)], High: DiskRules.ChartFloor, Scale: ItemGraphScale.Peak, Slots: slots, Added: _courses.Values.Max(w => w.Added)));
        _list.Graph = _graph;
    }

    private void DropCourse()
    {
        _list.Graph = null;
        foreach (var watch in _courses.Values)
        {
            watch.Dispose();
        }

        _courses.Clear();
    }
}
