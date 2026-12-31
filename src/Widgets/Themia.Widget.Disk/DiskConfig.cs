using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Readings;
using Themia.Widget.Disk;

namespace Themia.Core.Model;

/// <summary>
/// [S-1822] [S-1165] What the disk's three widgets share (the reads and writes together, the reads, the writes): the drive they
/// are about, one drive or every drive together, its series of the hub; the title bar and the span are every system meter's (<see cref="MeterConfig"/>).
/// </summary>
public abstract class DiskRateConfig : MeterConfig, IReadsSystem, IDiskScope
{
    /// <summary>[S-1822] One drive (<see cref="Drive"/>) or every drive together.</summary>
    public DiskScope Scope { get; set; } = DiskScope.OneDrive;

    /// <summary>[S-1160] The drive to report on, as a root (<c>C:\</c>). Empty means the system drive.</summary>
    public string Drive { get; set; } = string.Empty;

    /// <summary>[S-24890] The two directions as metrics.</summary>
    protected static MeterMetric Reads { get; } = new("read", Str.Details_Disk_Read.Local());

    /// <inheritdoc cref="Reads"/>
    protected static MeterMetric Writes { get; } = new("write", Str.Details_Disk_Write.Local());

    /// <summary>[S-24833] Its operations per second (IOPS): both, the reads, the writes.</summary>
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Offered { get; } =
    [
        new(DiskOperations.Both, DiskStr.Disk_Iops.Local()), new(DiskOperations.Reads, DiskStr.Disk_Iops_Read.Local()), new(DiskOperations.Writes, DiskStr.Disk_Iops_Write.Local()),
    ];

    /// <summary>[S-2513] The disk activity of its series (<see cref="DiskScopes.Instance"/>).</summary>
    public SystemInterests SystemWants(string systemRoot) => DiskScopes.Wants(this, systemRoot);

    /// <summary>[S-1160] [S-1822] Keep the drive as a root; one that is not a drive letter, or an unknown scope, is repaired loudly.</summary>
    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. DiskScopes.Repair(this, Kind.ToString())];

    /// <summary>The shared settings onto <paramref name="copy"/>, for a kind's <c>Clone</c>.</summary>
    protected T CopyInto<T>(T copy)
        where T : DiskRateConfig
    {
        ArgumentNullException.ThrowIfNull(copy);
        (copy.Scope, copy.Drive) = (Scope, Drive);
        return With(copy);
    }
}

/// <summary>[S-1820] A drive's reads and writes, each with a figure of its own. One design, no styles ([S-21412]).</summary>
public sealed class DiskConfig : DiskRateConfig
{
    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Readings { get; } = [Reads, Writes];

    public override WidgetConfig Clone() => CopyInto(new DiskConfig());
}

/// <summary>[S-1165] The drive's reads per second alone (the <c>diskRead</c> widget).</summary>
public sealed class DiskReadConfig : DiskRateConfig
{
    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Readings { get; } = [Reads];

    public override WidgetConfig Clone() => CopyInto(new DiskReadConfig());
}

/// <summary>[S-1165] The drive's writes per second alone (the <c>diskWrite</c> widget).</summary>
public sealed class DiskWriteConfig : DiskRateConfig
{
    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Readings { get; } = [Writes];

    public override WidgetConfig Clone() => CopyInto(new DiskWriteConfig());
}
