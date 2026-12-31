using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Readings;
using Themia.Widget.Gpu;

namespace Themia.Core.Model;

/// <summary>
/// [S-430] The graphics card: one adapter's load, its last hour and its facts, in the one design it has ([S-21400]). Two
/// adapters are two widgets ([S-433]).
/// </summary>
public sealed class GpuConfig : MeterConfig, IReadsSystem, IGpuAdapter
{
    /// <summary>
    /// [S-433] The adapter, as its position in DXGI's list (software adapters left out). DXGI lists
    /// the adapter driving the primary display first, so the default 0 is that one, else the first.
    /// </summary>
    public int Adapter { get; set; }

    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Readings { get; } = [new("load", Str.Readings_Utilization.Local())];

    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Offered { get; } = MeterMetric.Of(GpuKinds.All);

    /// <summary>[S-2513] Every adapter's sample, and its adapter's series (the history's and the engines' too).</summary>
    public SystemInterests SystemWants(string systemRoot) => GpuInterests.Of(Adapter);

    public override WidgetConfig Clone() => With(new GpuConfig { Adapter = Adapter });

    /// <summary>[S-433] A position that is none (negative, hand-edited) is the first adapter, loudly.</summary>
    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. GpuInterests.Repair(Kind, Adapter, a => Adapter = a)];
}
