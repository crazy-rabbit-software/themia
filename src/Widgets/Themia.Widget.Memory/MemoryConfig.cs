using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.Core.Model;

/// <summary>[S-1130] Physical memory: what is still free, how full it is, and what holds it.</summary>
public sealed class MemoryConfig : MeterConfig, IReadsSystem
{
    /// <summary>[S-2513] Memory in use with its history, and Windows' own counts (committed, cached).</summary>
    public SystemInterests SystemWants(string systemRoot)
    {
        var used = SystemInterests.Chart(SystemSource.Memory);
        return used with { Feeds = [.. used.Feeds, FeedKey.Create(SystemSource.Performance)] };
    }

    public override WidgetConfig Clone() => With(new MemoryConfig());
}
