using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Network;

namespace Themia.App.Widgets.Meters;

/// <summary>
/// [S-1193] [S-1194] What the three network readings share: the throughput's series (download first, upload second, of the
/// chosen adapter or every counted one), its rate scale, its styles and what a click opens. Each says what of a point it reads.
/// </summary>
internal abstract class NetworkPart : MeterSource
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <summary>[S-11912] [S-1195] A point as the reading writes it: the rate the kind reads of it.</summary>
    public override string? ValueAt(SeriesPoint point) => GraphValue(point) is var value && double.IsFinite(value) ? Formatting.Rate(value) : null;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => NetworkModule.Opens;

    /// <summary>[S-1124] [S-17603] A rate: its graphs stand against the span's peak, never under 1 KB/s, as the hub's series says.</summary>
    public override ChartScale Scale => ChartScale.Peak(Sources.NetworkChartFloor);

    /// <summary>"1023 KB/s": the widest a rate is written.</summary>
    public override ReadoutText Reading => Worst;

    /// <summary>"1023 KB/s", the sizing's widest rate too.</summary>
    internal static ReadoutText Worst => ReadoutRules.Split(Formatting.Rate(1023 * 1024));

    /// <summary>[S-1193] One item; [S-17603] with its history behind or under it.</summary>
    public override MeterLook Look(WidgetConfig config) => Look((config as NetworkReadingConfig)?.Style ?? NetworkStyle.Number);

    /// <summary>[S-17603] The drawing a style is.</summary>
    internal static MeterLook Look(NetworkStyle style) => style switch
    {
        NetworkStyle.GraphBehind => MeterLook.GraphBehind,
        NetworkStyle.GraphBelow => MeterLook.GraphUnder,
        _ => MeterLook.Item,
    };

    /// <summary>[S-1193] Download and upload together; an upload not read is the download alone. A download not read is a gap.</summary>
    internal static double Total(double down, double up) => double.IsFinite(up) ? down + up : down;
}

/// <summary>
/// [S-1193] Network throughput across the active adapters (or the chosen one) as one item, as the disk's reads and writes
/// (owner, 2026-12-08: "the up and download should be combined like the read and write of the disk is"): the kind's glyph, its
/// name, download and upload apart in its detail ("↓ 4.2 MB/s · ↑ 310 KB/s"), both together at its end; no bar, a rate is no share.
/// </summary>
internal sealed class NetworkMeter : NetworkPart
{
    public override WidgetId Kind => new WidgetId("network");

    /// <summary>[S-1195] Its graph draws download and upload together.</summary>
    public override double GraphValue(SeriesPoint point) => Total(point.First, point.Second);

    /// <summary>[S-1193] Download and upload apart, from the reading itself (the chosen adapter's, as the series is).</summary>
    public override string Detail(MeterReading reading)
        => reading.Value is { } down && double.IsFinite(down)
            ? NetworkStr.Styles_Network_DownUp.Format(("down", Formatting.Rate(down)), ("up", reading.Second is { } up && double.IsFinite(up) ? Formatting.Rate(up) : "--"))
            : string.Empty;

    /// <summary>[S-1193] One item: its value the total ("--" without a reading, why in the detail's place, WR-10).</summary>
    public override IReadOnlyList<Item> Items(MeterReading reading, ColourRole role)
    {
        var total = reading is { Available: true, Value: { } down } && double.IsFinite(down) ? Formatting.Rate(Total(down, reading.Second ?? double.NaN)) : "--";
        var detail = reading.Available ? Detail(reading) : reading.Reason ?? string.Empty;
        return [ReadingItem(Kind.Value, ReadingName, Badge(reading) ?? string.Empty, total, detail, null, role)];
    }
}

/// <summary>
/// [S-1194] The download or the upload alone, a widget each (owner, 2026-12-08: "there should be separate widgets as well for
/// upload, download"): its arrow, its name ("Download", "Upload") over what it has moved since Themia started ("6.9 GB received",
/// "638 MB sent"; the chosen adapter's where there is one), its rate at the end, no bar; its graph its own of the series' two.
/// </summary>
internal sealed class NetworkDirectionMeter(bool upload) : NetworkPart
{
    private IFeedWatch<ThroughputSample?>? _samples;
    private string? _adapter;

    public override WidgetId Kind => new(upload ? "networkUpload" : "networkDownload");

    /// <summary>[S-1195] The series' first value is the download, its second the upload.</summary>
    public override double GraphValue(SeriesPoint point) => upload ? point.Second : point.First;

    /// <summary>[S-1194] "Download", "Upload": what the item measures, not the add page's longer name.</summary>
    public override string ReadingName => (upload ? Str.Details_Network_Upload : Str.Details_Network_Download).Text();

    /// <summary>[S-1194] What it has moved since Themia started, of the chosen adapter where there is one; nothing before the first read.</summary>
    public override string Detail(MeterReading reading)
    {
        if (_samples is not { HasValue: true, Value: { } all } || NetworkAdapterRules.Narrow(all, _adapter) is not { } sample)
        {
            return string.Empty;
        }

        return upload
            ? NetworkStr.Styles_Network_Sent.Format(("size", Formatting.Bytes((ulong)Math.Max(0, sample.SessionUp))))
            : NetworkStr.Styles_Network_Received.Format(("size", Formatting.Bytes((ulong)Math.Max(0, sample.SessionDown))));
    }

    /// <summary>[S-1194] One item: its value its own rate ("--" without one, why in the detail's place, WR-10).</summary>
    public override IReadOnlyList<Item> Items(MeterReading reading, ColourRole role)
    {
        var rate = upload ? reading.Second : reading.Value;
        var value = reading.Available && rate is { } r && double.IsFinite(r) ? Formatting.Rate(r) : "--";
        var detail = reading.Available ? Detail(reading) : reading.Reason ?? Detail(reading);
        return [ReadingItem(Kind.Value, ReadingName, Badge(reading) ?? string.Empty, value, detail, null, role)];
    }

    public override void ApplyConfig(WidgetConfig config, IMeterFeed host) => _adapter = (config as NetworkReadingConfig)?.Adapter;

    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        _samples?.Dispose();
        _samples = hub.Watch(Sources.Network, _ => { });
    }

    public override void Unwatch()
    {
        _samples?.Dispose();
        _samples = null;
    }
}
