using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Readings;
using Themia.Widget.Cpu;

namespace Themia.Core.Model;

/// <summary>[S-1140] Processor load: what it is now, how busy the span was, and what uses it.</summary>
public sealed class CpuConfig : MeterConfig, IReadsSystem
{
    /// <summary>[S-22610] [S-24834] The graph is each logical processor's own history in place of the whole's. Only a graph shows it; the gauge is of the whole.</summary>
    public bool Processors { get; set; }

    /// <summary>[S-22610] Whether the processors are what is drawn.</summary>
    internal bool ShowsProcessors => Processors && Style == MeterStyle.Bars;

    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Readings { get; } = [new("load", Str.Readings_Utilization.Local())];

    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Offered { get; } =
        [.. MeterMetric.Of(CpuKinds.All).Select(static m => m.Key == "temperature" ? m with { Name = Str.Details_Gpu_Temperature.Local() } : m)]; // whichever source it has: the user looks for a temperature, not for "Thermal zone"

    /// <summary>[S-24835] The metrics Windows counts with the memory's figures.</summary>
    internal bool Counts => Said.Any(static m => m.Key is "processes" or "threads" or "handles");

    /// <summary>[S-2513] The load with its history, the processor's own figures (its temperature), each processor's load with its history where they are shown; [S-24835] the counts where one is picked, read before the processor ([S-2501]).</summary>
    public SystemInterests SystemWants(string systemRoot)
    {
        var load = SystemInterests.Chart(SystemSource.Cpu);
        var cores = FeedKey.Create(SystemSource.CpuCores);
        return new(
            [.. load.Feeds, .. Counts ? new[] { FeedKey.Create(SystemSource.Performance) } : [], FeedKey.Create(SystemSource.Processor), .. ShowsProcessors ? new[] { cores } : []],
            [.. load.Series, .. ShowsProcessors ? Enumerable.Range(0, Environment.ProcessorCount).Select(i => Core(cores, i)) : []]);
    }

    /// <summary>[S-24834] One processor's history, by its place.</summary>
    internal static SeriesInterest Core(FeedKey cores, int index) => new(cores, index.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public override WidgetConfig Clone() => With(new CpuConfig { Processors = Processors });
}
