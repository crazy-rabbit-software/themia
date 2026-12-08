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

/// <summary>[S-1190] [S-1191] Throughput across the active adapters (or the chosen one): download and upload, two items of one list ([S-17190]).</summary>
internal sealed class NetworkMeter : MeterPart
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <summary>[S-11912] A point is the download per second, as the reading writes it.</summary>
    public override string? ValueAt(SeriesPoint point) => double.IsFinite(point.First) ? Formatting.Rate(point.First) : null;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => NetworkModule.Opens;

    public override WidgetId Kind => new WidgetId("network");

    /// <summary>[S-1124] [S-17603] A rate: its graphs stand against the span's peak, never under 1 KB/s, as the hub's series says.</summary>
    public override ChartScale Scale => ChartScale.Peak(Sources.NetworkChartFloor);

    /// <summary>"1023 KB/s": the widest a rate is written.</summary>
    public override ReadoutText Reading => Worst;

    /// <summary>"1023 KB/s", the sizing's widest rate too.</summary>
    internal static ReadoutText Worst => ReadoutRules.Split(Formatting.Rate(1023 * 1024));

    /// <summary>[S-17190] Download and upload as two items, each led by its arrow; [S-17603] with their histories behind or under them.</summary>
    public override MeterLook Look(WidgetConfig config) => Look((config as NetworkConfig)?.Style ?? NetworkStyle.Number);

    /// <summary>[S-17603] The drawing a style is.</summary>
    internal static MeterLook Look(NetworkStyle style) => style switch
    {
        NetworkStyle.GraphBehind => MeterLook.GraphBehind,
        NetworkStyle.GraphBelow => MeterLook.GraphUnder,
        _ => MeterLook.Item,
    };

    private IFeedWatch<ThroughputSample?>? _samples;
    private string? _adapter;

    /// <summary>
    /// [S-17190] Download over upload, two items of one list (no face of their own): each its arrow, its name, what it has
    /// moved since Themia started ("1.2 GB received", "340 MB sent", of the chosen adapter where there is one) and its rate at
    /// the end; no bar, a rate is no share.
    /// </summary>
    public override IReadOnlyList<Item> Items(MeterReading reading, ColourRole role)
    {
        var sample = _samples is { HasValue: true, Value: { } all } ? NetworkAdapterRules.Narrow(all, _adapter) : null;
        var why = reading.Available ? null : reading.Reason;
        var down = reading.Available ? reading.Primary : "--";
        var up = reading.Available && reading.Second is { } second && double.IsFinite(second) ? Formatting.Rate(second) : "--";
        return
        [
            ReadingItem("down", Str.Details_Network_Download.Text(), Glyphs.Download, down, why ?? (sample is { } s ? NetworkStr.Styles_Network_Received.Format(("size", Formatting.Bytes((ulong)Math.Max(0, s.SessionDown)))) : string.Empty), null, role),
            ReadingItem("up", Str.Details_Network_Upload.Text(), Glyphs.Upload, up, why ?? (sample is { } t ? NetworkStr.Styles_Network_Sent.Format(("size", Formatting.Bytes((ulong)Math.Max(0, t.SessionUp)))) : string.Empty), null, role),
        ];
    }

    public override void ApplyConfig(WidgetConfig config, IMeterHost host) => _adapter = (config as NetworkConfig)?.Adapter;

    public override void Watch(ISystemFeeds hub, IMeterHost host)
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
