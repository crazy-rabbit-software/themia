using Themia.App.Widgets.Details;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;

namespace Themia.Widget.CpuFacts;

/// <summary>Debug renders only (Preview/, [S-11850]): the states of a processor's fact, over one made-up processor.</summary>
internal sealed partial class CpuMetricPart
{
    private static readonly CpuFigures Sample = new()
    {
        Name = "AMD Ryzen 9 7950X", Load = 0.34, Mhz = 4870, BaseMhz = 4500, Cores = 16, Logical = 32, Processes = 312, Threads = 4870, Handles = 148_320,
        Uptime = new TimeSpan(3, 4, 12, 0), Temperature = new CpuTemperature(62, CpuTemperatureSource.CoreTemp),
    };

    private static FactCard At(string key, CpuFigures figures) => CpuCards.Of(key, new CpuRead(figures, DateTimeOffset.Now, null, []));

    /// <summary>"unavailable" is what Windows does not say ([S-1942]); the rest are the kind's own levels.</summary>
    public override IReadOnlyList<PreviewRead> PreviewReads =>
    [
        .. key switch
        {
            "temperature" => new PreviewRead[]
            {
                new("warm", () => At(key, Sample with { Load = 0.86, Temperature = new CpuTemperature(88, CpuTemperatureSource.CoreTemp) })),
                new("hot", () => At(key, Sample with { Load = 1, Temperature = new CpuTemperature(97, CpuTemperatureSource.CoreTemp) })),
            },
            "speed" => [new("belowBase", () => At(key, Sample with { Load = 0.02, Mhz = 1200 }))],
            "uptime" => [new("weeks", () => At(key, Sample with { Uptime = new TimeSpan(23, 4, 12, 0) })), new("justStarted", () => At(key, Sample with { Uptime = TimeSpan.FromMinutes(4) }))],
            _ => [],
        },
        new("unavailable", () => At(key, new CpuFigures())),
    ];
}
