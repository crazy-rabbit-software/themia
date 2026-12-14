using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.DriveFacts;

[assembly: ThemiaWidgetFamily]
[assembly: ThemiaWidget("driveUsed", typeof(DriveUsedModule))]
[assembly: ThemiaWidget("driveFree", typeof(DriveFreeModule))]
[assembly: ThemiaWidget("driveCapacity", typeof(DriveCapacityModule))]
[assembly: ThemiaWidget("driveFileSystem", typeof(DriveFileSystemModule))]
[assembly: ThemiaWidget("driveType", typeof(DriveTypeModule))]

namespace Themia.Widget.DriveFacts;

/// <summary>
/// [S-14670] [S-14604] The family's kinds: one drive's facts, one widget a fact (owner, 2026-11-20: "split all the other widgets
/// that are alike to the weather and air facts into individual metrics too"), in the removed card's order: each one's
/// id, the metric's key, its glyph, its history (its trends), its row's name, its name and description on the add page,
/// its search words and its config.
/// </summary>
internal static class DriveKinds
{
    /// <summary>[S-19403] The widest value of each kind wider than every metric's one, as the family writes it (WR-10, WR-15).</summary>
    private static Dictionary<string, Func<Locale, string>> Widest() => new()
    {
        ["used"] = static l => Formatting.Bytes(l, 1023d * (1UL << 40)),
        ["free"] = static l => Formatting.Bytes(l, 1023d * (1UL << 40)),
        ["capacity"] = static l => Formatting.Bytes(l, 1023d * (1UL << 40)),
        ["type"] = static l => new[] { VolumeKind.Fixed, VolumeKind.Removable, VolumeKind.Optical, VolumeKind.Network, VolumeKind.RamDisk }.Select(k => DriveRules.Description(l, new DriveEntry("Z:\\", k, DriveState.Ready, FileSystem: "exFAT"))).MaxBy(HeroFit.Ems)!,
    };

    /// <summary>[S-19403] What the family's kinds say without a reading (WR-10): their least width holds the longest.</summary>
    private static IEnumerable<string> Reasons(Locale locale) => [.. new[] { Str.Drives_NoMedia, Str.Drives_Pending, Str.Drives_Disconnected, Str.Details_Disk_NotConnected }.Select(s => Strings.Get(locale, s))];

    public static IReadOnlyList<MetricKind> All { get; } = MetricKind.Saying(MetricKind.Stating(MetricKind.Opening(
    [
        new("driveUsed", "used", Glyphs.Disk, MetricHistory.Readings, Str.Details_Drive_Used.Local(), DriveFactsStr.DriveFacts_DriveUsed_Label.Local(), DriveFactsStr.DriveFacts_DriveUsed_Desc.Local(),
            ["drive", "disk", "used", "storage"], () => new DriveUsedConfig()) { Gauge = MetricGauge.Drive(used: true) },
        new("driveFree", "free", Glyphs.Disk, MetricHistory.Readings, Str.Details_Drive_Free.Local(), DriveFactsStr.DriveFacts_DriveFree_Label.Local(), DriveFactsStr.DriveFacts_DriveFree_Desc.Local(),
            ["drive", "disk", "free space", "storage", "room"], () => new DriveFreeConfig()) { Gauge = MetricGauge.Drive(used: false) },
        new("driveCapacity", "capacity", Glyphs.Disk, MetricHistory.None, Str.Details_Drive_Capacity.Local(), DriveFactsStr.DriveFacts_DriveCapacity_Label.Local(), DriveFactsStr.DriveFacts_DriveCapacity_Desc.Local(),
            ["drive", "disk", "capacity", "size", "storage"], () => new DriveCapacityConfig()),
        new("driveFileSystem", "fileSystem", Glyphs.Disk, MetricHistory.None, Str.Details_Drive_FileSystem.Local(), DriveFactsStr.DriveFacts_DriveFileSystem_Label.Local(), DriveFactsStr.DriveFacts_DriveFileSystem_Desc.Local(),
            ["drive", "disk", "file system", "ntfs", "exfat", "fat32"], () => new DriveFileSystemConfig()),
        new("driveType", "type", Glyphs.Disk, MetricHistory.None, Str.Details_Drive_Type.Local(), DriveFactsStr.DriveFacts_DriveType_Label.Local(), DriveFactsStr.DriveFacts_DriveType_Desc.Local(),
            ["drive", "disk", "type", "usb", "network drive", "ssd"], () => new DriveTypeConfig()),
    ], MetricOpens.Drive), Widest(), "type"), Reasons);

    /// <summary>The kind showing the metric <paramref name="key"/>.</summary>
    public static MetricKind Of(string key) => All.Single(k => k.Key == key);

    /// <summary>Its place in the family's order: its add-page rank.</summary>
    public static int Rank(string key) => All.ToList().FindIndex(k => k.Key == key);
}

// [S-14604] Each kind is its module and its config (a config's type is how it knows its id, [S-6902]); everything
// else is the family's (DriveMetricModule, DriveMetricConfig, the view) over the single metric's base.

public sealed class DriveUsedModule() : DriveMetricModule("used");

public sealed class DriveFreeModule() : DriveMetricModule("free");

public sealed class DriveCapacityModule() : DriveMetricModule("capacity");

public sealed class DriveFileSystemModule() : DriveMetricModule("fileSystem");

public sealed class DriveTypeModule() : DriveMetricModule("type");

public sealed class DriveUsedConfig() : DriveMetricConfig("used");

public sealed class DriveFreeConfig() : DriveMetricConfig("free");

public sealed class DriveCapacityConfig() : DriveMetricConfig("capacity");

public sealed class DriveFileSystemConfig() : DriveMetricConfig("fileSystem");

public sealed class DriveTypeConfig() : DriveMetricConfig("type");
