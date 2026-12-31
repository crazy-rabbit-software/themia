using System.Text.Json.Serialization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Readings;
using Themia.Widget.Memory;

namespace Themia.Core.Model;

/// <summary>[S-1130] Physical memory: what is still free, how full it is, and what holds it.</summary>
public sealed class MemoryConfig : MeterConfig, IReadsSystem
{
    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Offered { get; } = MeterMetric.Of(MemoryKinds.All);

    /// <summary>[S-2513] Memory in use with its history; [S-24835] Windows' own counts (committed, cached) where one is picked.</summary>
    public SystemInterests SystemWants(string systemRoot)
    {
        var used = SystemInterests.Chart(SystemSource.Memory);
        return Shown.Count == 0 ? used : used with { Feeds = [.. used.Feeds, FeedKey.Create(SystemSource.Performance)] };
    }

    public override WidgetConfig Clone() => With(new MemoryConfig());
}
