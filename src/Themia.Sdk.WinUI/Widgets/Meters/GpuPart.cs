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
public abstract class GpuPart : MeterPart
{
    private int _index;
    private IFeedWatch<GpuSnapshot>? _snapshots;

    /// <summary>[S-2014] A click on the card opens Task Manager.</summary>
    public override CardOpen? Opens(WidgetConfig config) => CardOpen.TaskManager;

    /// <summary>[S-432] The load's pressure: high from 70 %, critical from 90 %.</summary>
    public override MeterPressure PressureOf(MeterReading reading)
        => reading is { Available: true, Value: { } percent } ? Pressure(percent) : MeterPressure.Normal;

    private static MeterPressure Pressure(double percent) => GpuRules.LoadPressure(percent) switch
    {
        GpuPressure.Critical => MeterPressure.Critical,
        GpuPressure.High => MeterPressure.Elevated,
        _ => MeterPressure.Normal,
    };

    public override void ApplyConfig(WidgetConfig config, IMeterHost host)
        => _index = Math.Max(0, (config as IGpuAdapter)?.Adapter ?? 0);

    /// <summary>[S-430] [S-433] The adapters: the chosen one names the card; none at its place draws the meter absent.</summary>
    public override void Watch(ISystemFeeds hub, IMeterHost host)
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

    /// <summary>[S-17190] The chosen adapter's name as the newest snapshot has it; null before the first or without it.</summary>
    protected string? AdapterName { get; private set; }

    private void Name(GpuSnapshot snapshot, IMeterHost host)
    {
        AdapterName = _index < snapshot.Adapters.Count ? snapshot.Adapters[_index].Name : null;

        // [S-433] [S-1940] No adapter at all, or not the chosen one (an eGPU unplugged): the same tile
        // in the disabled look, the reason on hover — never an empty state in its place.
        if (snapshot.Adapters.Count == 0 || _index >= snapshot.Readings.Count)
        {
            host.SetAbsent(snapshot.Adapters.Count == 0 ? Str.Details_Gpu_NoAdapter.Text() : Str.Details_Gpu_AdapterMissing.Text());
            return;
        }

        host.SetAbsent(null);
    }

#if DEBUG
    /// <summary>[S-1940] A PC with no adapter to read.</summary>
    public override MeterReading? AbsentReading => MeterReading.Missing(Str.Details_Gpu_NoAdapter.Text());
#endif
}
