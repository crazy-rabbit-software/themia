using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.Core.Model;

/// <summary>[S-1140] Processor load: what it is now, how busy the span was, and what uses it.</summary>
public sealed class CpuConfig : MeterConfig, IReadsSystem
{
    /// <summary>[S-22610] The graph is a bar a logical processor in place of the whole's history. Only the bars show it; the gauge is of the whole.</summary>
    public bool Processors { get; set; }

    /// <summary>[S-22610] Whether the processors are what is drawn.</summary>
    internal bool ShowsProcessors => Processors && Style == MeterStyle.Bars;

    /// <summary>[S-22966] The processors side by side are no course over time.</summary>
    protected override bool DrawsCourse => base.DrawsCourse && !Processors;

    /// <summary>[S-2513] The load with its history, the processor's own figures (its temperature), and each processor's load where they are shown.</summary>
    public SystemInterests SystemWants(string systemRoot)
    {
        var load = SystemInterests.Chart(SystemSource.Cpu);
        return load with { Feeds = [.. load.Feeds, FeedKey.Create(SystemSource.Processor), .. ShowsProcessors ? new[] { FeedKey.Create(SystemSource.CpuCores) } : []] };
    }

    public override WidgetConfig Clone() => With(new CpuConfig { Processors = Processors });
}
