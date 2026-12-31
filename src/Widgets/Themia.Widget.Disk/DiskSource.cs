using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Disk;

namespace Themia.App.Widgets.Meters;

/// <summary>
/// [S-1820]..[S-1822] [S-21414] What the three disk widgets read: a drive's reads and writes per second, of the drive the config names or of
/// every drive ([S-1160], [S-1822]), both or the one its <see cref="DiskRole"/> says. One path, so the three agree on the drive, its name and
/// its rates; what they say is <see cref="DiskCard"/>'s and where it stands the system meters' one card's (<see cref="MeterCard"/>).
/// <para>
/// [S-1820] Space used is not shown (user requirement): it barely moves, and the question a disk
/// meter answers is "is the disk busy", not "is it full" (that is the Drive widget's).
/// </para>
/// </summary>
/// <param name="widgetHost">[S-6913] Opens the drive in Explorer.</param>
/// <param name="role">What of the drive it shows.</param>
internal sealed partial class DiskSource(IWidgetHost widgetHost, DiskRole role) : MeterSource
{
    private DiskRateConfig _config = new DiskConfig();
    private string _root = SystemDrive.Root;
    private IFeedWatch<DiskSnapshot>? _snapshots;

    public override WidgetId Kind => new(role switch { DiskRole.Read => "diskRead", DiskRole.Write => "diskWrite", _ => "disk" });

    // ---- the links ----------------------------------------------------------------------------------

    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <summary>[S-11953] The card is its drive on the view's links: it publishes it and lights for it.</summary>
    public override LinkTopic<DriveLink>? Drive => LinkTopics.HoveredDrive;

    /// <summary>[S-11952] Its drive (the system drive when none is chosen); every drive together is none.</summary>
    public override DriveLink? DriveOf(WidgetConfig config)
        => config is IDiskScope disk ? DiskScopes.DriveLink(disk, SystemDrive.Root) : null;

    /// <summary>[S-2016] A click on the card opens Task Manager.</summary>
    public override CardOpen? Opens(WidgetConfig config) => CardOpen.TaskManager;

    /// <summary>[S-1166] Open the drive the reading is about in Explorer. Every drive at once has no one folder to open.</summary>
    public override IReadOnlyList<WidgetAction> ContextActions(IMeterFeed host)
    {
        if (Letter is not { } letter)
        {
            return [];
        }

        var root = _root;
        return [new WidgetAction(Glyphs.Folder, Str.WidgetsB_Disk_OpenInExplorer.Format(("drive", letter)), () => widgetHost.Launcher.Open(root), MenuSection.Open)];
    }

    // ---- what is read -------------------------------------------------------------------------------

    /// <summary>[S-1161] The volumes and the other drives' rates come with the disk feed's snapshot, the one the series itself is read from: no second walk.</summary>
    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        _snapshots?.Dispose();
        _snapshots = hub.Watch(Sources.DiskActivity, static _ => { });
    }

    public override void Unwatch()
    {
        _snapshots?.Dispose();
        _snapshots = null;
    }

    public override void ApplyConfig(WidgetConfig config, IMeterFeed host)
    {
        _config = config as DiskRateConfig ?? new DiskConfig();
        _root = DiskRules.Root(_config.Drive) ?? SystemDrive.Root;
    }

    /// <summary>"C:"; null for every drive together.</summary>
    private string? Letter => _config.Scope == DiskScope.AllDrives ? null : DiskRules.Instance(_root);

    /// <summary>[S-1821] Against the span's own highest, never under 1 MB/s.</summary>
    public override ChartScale Scale => ChartScale.Peak(DiskCard.Floor);

    public override bool CountsBytes => true;

    /// <summary>[S-21414] A span of each direction it shows.</summary>
    public override int SpanCount => role == DiskRole.Both ? 2 : 1;

    /// <summary>[S-15166] The direction's own rate in a point of the drive's series.</summary>
    public override double SpanValue(SeriesPoint point, int index)
        => DiskCard.RateIn(role != DiskRole.Both ? role : index == 0 ? DiskRole.Read : DiskRole.Write, point);

    /// <summary>[S-15166] A moment pointed at reads the direction's own rate then; both directions their first, the card says each.</summary>
    public override string? ValueAt(SeriesPoint point) => SpanValue(point, 0) is var rate && double.IsFinite(rate) ? MeterWords.Rate(rate) : null;

    // ---- what is said -------------------------------------------------------------------------------

    public override string ReadingName => DiskCard.Title(Strings.Current, role, null);

    public override IReadOnlyList<string> Titles => [DiskCard.Title(Strings.Current, role, Letter), .. DiskCard.ShortTitles(Strings.Current, role, Letter)];

    public override MeterFacts Say(MeterTold told) => Facts(told, told.Reading.Value is { } sum && told.Reading.Second is { } write ? new DiskRates(Math.Max(0, sum - write), write) : null);

    public override MeterFacts SayMissing(MeterTold told) => Facts(told, null);

    /// <summary>[S-24833] The operations per second, of the snapshot the rates are of.</summary>
    public override FactCard? Metric(MeterTold told, string key)
    {
        ArgumentNullException.ThrowIfNull(told);
        return DiskOperations.Of(told.Locale, key, _snapshots is { HasValue: true, Value: { } read } ? read.Activity : null, _config.Scope, _root);
    }

    private MeterFacts Facts(MeterTold told, DiskRates? now)
    {
        ArgumentNullException.ThrowIfNull(told);
        var snapshot = _snapshots is { HasValue: true } watch ? watch.Value : null;
        return DiskCard.Of(told.Locale, role, new DiskShown(Letter, DiskCard.Label(told.Locale, Letter, snapshot), now, told.Spans[0], told.Spans[^1])
        {
            Reason = told.Reading.Reason,
        });
    }
}
