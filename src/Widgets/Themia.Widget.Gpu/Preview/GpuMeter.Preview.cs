using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.App.Widgets.Meters;

/// <summary>Debug renders only ([S-1917]): the states no sample machine is in.</summary>
internal sealed partial class GpuMeter
{
    /// <summary>[S-1940] A PC with no adapter to read.</summary>
    public override MeterReading? AbsentReading => MeterReading.Missing(Str.Details_Gpu_NoAdapter.Text());

    /// <summary>[S-21392] The first three seconds after a start.</summary>
    public override IReadOnlyDictionary<string, (MeterReading Reading, IReadOnlyList<SeriesPoint> Points)> Made { get; }
        = new Dictionary<string, (MeterReading, IReadOnlyList<SeriesPoint>)>
        {
            ["first"] = (new MeterReading(0.14, Formatting.Percent(0.14), true), [new(0.11), new(0.19), new(0.14)]),
        };
}
