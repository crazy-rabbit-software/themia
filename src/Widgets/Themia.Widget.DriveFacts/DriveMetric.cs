using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.App.Widgets.Details;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DriveFacts;

/// <summary>
/// [S-14670] One kind of the drive facts family: one of a drive's facts as a single metric (<see cref="MetricModule"/>),
/// at home in its family (<see cref="AddFolderId.DriveFacts"/>); the card is its drive on the view's links ([S-11950]).
/// SPEC.md beside this file.
/// </summary>
public abstract class DriveMetricModule(string key)
    : MetricModule(DriveKinds.Of(key), DriveFactsJsonContext.Default, AddFolderId.DriveFacts, DriveKinds.Rank(key), LinkUse.Of([LinkTopicId.HoveredDrive], [LinkTopicId.HoveredDrive]))
{
    /// <summary>[S-4674] Which drive (the drive atoms' shared line).</summary>
    protected override void SourceLines(WidgetMenuLines menu, WidgetConfig config) => Lines(menu, (DriveMetricConfig)config, DriveList.Now());

    internal static void Lines(WidgetMenuLines menu, DriveMetricConfig config, IReadOnlyList<DriveEntry> drives)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        menu.Lines.Add(DriveMenuLines.Drive(menu, config.Drive, value => config.Drive = value, drives));
    }

    public override FrameworkElement CreateView(IWidgetHost host) => new DriveMetricView(host, Kind);
}

/// <summary>[S-14670] What one drive fact card remembers: its drive (empty: the system drive).</summary>
public abstract class DriveMetricConfig(string key) : MetricConfig, IDriveChoice
{
    /// <summary>The fact its kind shows.</summary>
    [JsonIgnore]
    public string Key { get; } = key;

    /// <inheritdoc />
    protected override MetricKind Metric => DriveKinds.Of(Key);

    /// <summary>The drive's root (<c>C:\</c>); empty for the system drive.</summary>
    public string Drive { get; set; } = string.Empty;


    public override WidgetConfig Clone()
    {
        var copy = (DriveMetricConfig)DriveKinds.Of(Key).Create();
        copy.Drive = Drive;
        return copy;
    }

    /// <summary>Anything that is not a drive letter is the system drive again, loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>(base.Repair());
        Drive ??= string.Empty;
        if (Drive.Length > 0)
        {
            if (DiskRules.Root(Drive) is { } root)
            {
                Drive = root;
            }
            else
            {
                notes.Add($"{Kind} named '{Drive}', which is not a drive; showing the system drive");
                Drive = string.Empty;
            }
        }

        return notes;
    }
}

/// <summary>[S-21970] A drive's used or free space: a share of a fixed whole, so it has the gauge beside the card.</summary>
public abstract class DriveShareConfig(string key) : DriveMetricConfig(key), IMetricStyle
{
    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public MetricStyle Style { get; set; }

    public override WidgetConfig Clone()
    {
        var copy = (DriveShareConfig)base.Clone();
        copy.Style = Style;
        return copy;
    }
}

/// <summary>
/// [S-14670] A drive's one fact on the one card (a Header widget over a group names the drive, [S-12481]); a
/// drive without figures keeps its row, "--" dimmed. The drives come from the host's one walk (<see cref="IDrives"/>), as
/// the Drive reading's.
/// </summary>
internal sealed partial class DriveMetricView : MetricView, IWidgetSurfaceAware
{
    private readonly IWidgetHost _host;

    /// <summary>
    /// [S-11950] The card is its drive on the view's links: the pointer on it publishes the drive
    /// (<see cref="LinkTopics.HoveredDrive"/>), and the whole card takes the item layer's hover fill while the drive is
    /// pointed at elsewhere ([S-11903]).
    /// </summary>
    private readonly WidgetLinks _links = new();
    private LinkCard<DriveLink>? _card;
    private IWidgetSurface? _surface;
    private IDisposable? _watch;
    private DriveMetricConfig _config;

    /// <summary>[S-11850] A sample's or a render's own drive, in place of the walk.</summary>
    private DriveEntry? _previewDrive;

    public DriveMetricView(IWidgetHost host, MetricKind kind)
        : base(host, kind)
    {
        _host = host;
        _config = (DriveMetricConfig)kind.Create();
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    private LinkCard<DriveLink> Card => _card ??= new LinkCard<DriveLink>(_links, LinkTopics.HoveredDrive, Item);

    protected override void OnAttach(Ticker ticker, WidgetConfig config)
    {
        _config = config as DriveMetricConfig ?? _config;
        _watch?.Dispose();
        _watch = _host.Drives.Watch(ticker, Show);
        _links.Join(_surface?.Links);
        Card.Publishes(this);
        Show();
    }

    protected override void OnApply(WidgetConfig config)
    {
        _config = config as DriveMetricConfig ?? _config;
        Show();
    }

    protected override void OnDetach()
    {
        _watch?.Dispose();
        _watch = null;
        Card.Release();
        _links.Leave();
    }

    private void Show()
    {
        if (_previewDrive is null && !_host.Drives.HasValue)
        {
            return;
        }

        var locale = Strings.Current;
        var drive = _previewDrive ?? DriveRules.Pick(_host.Drives.Drives, _config.Drive, SystemDrive.Root);
        Card.Key = LinkKeys.DriveLink(drive.Root);
        var card = MetricRules.Plain(Kind, DriveRules.Sheet(locale, drive));

        // The used or the free share of the drive's size: its rail, and its gauge's arc.
        var share = drive.UsedFraction is { } used ? Kind.Key == "free" ? 1 - used : used : (double?)null;
        Present(Kind.Gauge && card.Off is null && share is { } to ? card with { SmallPicture = new FactRail(to), Picture = new FactRail(to) } : card);
    }
}

/// <summary>[S-6903] The family's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DriveUsedConfig))]
[JsonSerializable(typeof(DriveFreeConfig))]
[JsonSerializable(typeof(DriveCapacityConfig))]
[JsonSerializable(typeof(DriveFileSystemConfig))]
[JsonSerializable(typeof(DriveTypeConfig))]
internal sealed partial class DriveFactsJsonContext : JsonSerializerContext;
