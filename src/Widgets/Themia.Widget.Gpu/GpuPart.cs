using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Widgets.Meters;


/// <summary>
/// [S-430] [S-11000] What every GPU atom's meter shares (the reading and its history): one
/// adapter's load from the hub's series for it ([S-2504]), its pressure ([S-432]), its name as the
/// header's label and whether it is there at all, from the GPU feed's snapshots, watched with the
/// series. One path, so the three agree on the adapter, its name and its absence.
/// </summary>
internal abstract partial class GpuPart : MeterSource
{
    private int _index;
    private IFeedWatch<GpuSnapshot>? _snapshots;

    /// <summary>[S-2014] A click on the card opens Task Manager.</summary>
    public override CardOpen? Opens(WidgetConfig config) => CardOpen.TaskManager;

    /// <summary>[S-432] The load's pressure: a load's, Caution from 70 %, Critical from 90 % (the processor's one rule, [S-18662]).</summary>
    public override MeterPressure PressureOf(MeterReading reading)
        => MeterPressures.For(PressureScale.Usage, reading.Available ? reading.Fraction : null);

    /// <summary>[S-18662] The load's gauge: neutral to 70 %, Caution to 90 %, Critical to the end, as its pressure.</summary>
    public override IReadOnlyList<Themia.Sdk.Bases.Gauge.GaugeSegment> Sections => MeterPressures.Sections(PressureScale.Usage);

    public override void ApplyConfig(WidgetConfig config, IMeterFeed host)
        => _index = Math.Max(0, (config as IGpuAdapter)?.Adapter ?? 0);

    /// <summary>[S-430] [S-433] The adapters: the chosen one names the card; none at its place draws the meter absent.</summary>
    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        ArgumentNullException.ThrowIfNull(host);
        _snapshots?.Dispose();
        _snapshots = hub.Watch(Sources.Gpu, snapshot => Name(snapshot, host));
        if (_snapshots.HasValue)
        {
            Name(_snapshots.Value, host);
        }
    }

    public override void Unwatch()
    {
        _snapshots?.Dispose();
        _snapshots = null;
    }

    /// <summary>[S-18903] The chosen adapter in the item's title where the PC has more than one, by its short name (WR-77).</summary>
    public override string? Thing { get => _thing; }

    private string? _thing;

    /// <summary>[S-18903] The chosen adapter's memory and sensors as the newest snapshot has them; null before the first or without them.</summary>
    protected GpuDetail? AdapterDetail
        => _snapshots is { HasValue: true } watch && _index < watch.Value.Details.Count ? watch.Value.Details[_index] : null;

    private void Name(GpuSnapshot snapshot, IMeterFeed host)
    {
        _thing = GpuTexts.Thing(snapshot.Adapters, _index);

        // [S-433] [S-1940] No adapter at all, or not the chosen one (an eGPU unplugged): the same tile
        // in the disabled look, the reason on hover — never an empty state in its place.
        if (snapshot.Adapters.Count == 0 || _index >= snapshot.Readings.Count)
        {
            host.SetAbsent(snapshot.Adapters.Count == 0 ? Str.Details_Gpu_NoAdapter.Text() : Str.Details_Gpu_AdapterMissing.Text());
            return;
        }

        host.SetAbsent(null);
    }
}
