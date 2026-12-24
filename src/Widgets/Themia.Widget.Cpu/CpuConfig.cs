using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.Core.Model;

/// <summary>[S-1140] Processor load: what it is now, how busy the span was, and what uses it.</summary>
public sealed class CpuConfig : MeterConfig, IReadsSystem
{
    /// <summary>[S-2513] The load with its history, and the processor's own figures (speed, temperature, up time).</summary>
    public SystemInterests SystemWants(string systemRoot)
    {
        var load = SystemInterests.Chart(SystemSource.Cpu);
        return load with { Feeds = [.. load.Feeds, FeedKey.Create(SystemSource.Processor)] };
    }

    public override WidgetConfig Clone() => With(new CpuConfig());
}
