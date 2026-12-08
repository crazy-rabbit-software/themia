using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.App.Widgets.Meters;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.Disk;

[assembly: ThemiaWidgetFamily]
[assembly: ThemiaWidget("disk", typeof(DiskModule))]
[assembly: ThemiaWidget("diskRead", typeof(DiskReadModule))]
[assembly: ThemiaWidget("diskWrite", typeof(DiskWriteModule))]

namespace Themia.Widget.Disk;

/// <summary>
/// [S-1820] Disk activity: the drive's reads and writes together per second, the reading alone, or over reads and writes as two
/// bars; the header names the drive ([S-1161]). The family's other two are its reads and its writes alone ([S-1165],
/// <see cref="DiskSideModule"/>). SPEC.md beside this file.
/// </summary>
public sealed class DiskModule : IWidgetModule
{
    /// <summary>[S-2016] A click on the card opens Task Manager.</summary>
    internal static CardOpen? Opens => CardOpen.TaskManager;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("disk"),
        ConfigType = typeof(DiskConfig),
        CreateDefault = () => new DiskConfig(),
        Json = DiskJsonContext.Default,
        Keywords = ["storage", "ssd", "hdd", "drive", "space", "free space", "io"],
        Label = DiskStr.WidgetsA_Catalog_Disk_Label.Local(),
        Description = DiskStr.WidgetsA_Catalog_Disk_Description.Local(),
        Glyph = Glyphs.Disk,
        Sizing = c => MeterSizing.Reading(DiskMeter.Look(((DiskConfig)c).Style), ReadoutRules.Split(Formatting.Rate(1023 * 1024)), rows: 2),
        Traits = WidgetTraits.HasItems,
        Links = LinkUse.Of([LinkTopicId.HoveredDrive], [LinkTopicId.HoveredInstant, LinkTopicId.HoveredDrive]),
        Add = new(AddFolderId.System, 0, 3),
    };

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        DiskMenu.Lines(menu, (DiskConfig)config, DriveList.Now());
        MeterMenuLines.Graph(menu, (DiskConfig)config);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new MeterView(host, new DiskMeter(host));
}

/// <summary>
/// [S-1165] The drive's reads or its writes alone (owner, 2026-12-08: "there should be separate widgets as well for upload,
/// download, read and write, and the combined ones that are read/write and up/download."): a whole widget each, beside Disk
/// on the add page, with its drive, its links and what a click opens.
/// </summary>
public abstract class DiskSideModule : IWidgetModule
{
    private readonly DiskSide _side;

    private protected DiskSideModule(DiskSide side, string id, Func<DiskSideConfig> create, LocalText label, LocalText description, int rank)
    {
        _side = side;
        Descriptor = new()
        {
            Id = new(id),
            ConfigType = create().GetType(),
            CreateDefault = create,
            Json = DiskJsonContext.Default,
            Keywords = side == DiskSide.Read
                ? ["storage", "ssd", "hdd", "drive", "io", "read", "reads"]
                : ["storage", "ssd", "hdd", "drive", "io", "write", "writes"],
            Label = label,
            Description = description,
            Glyph = Glyphs.Disk,
            Sizing = c => MeterSizing.Reading(DiskSideMeter.Look(((DiskSideConfig)c).Style), ReadoutRules.Split(Formatting.Rate(1023 * 1024))),
            Traits = WidgetTraits.HasItems,
            Links = LinkUse.Of([LinkTopicId.HoveredDrive], [LinkTopicId.HoveredInstant, LinkTopicId.HoveredDrive]),
            Add = new(AddFolderId.System, 0, rank),
        };
    }

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; }

    /// <summary>[S-3719] The drive and the graph's type, as Disk's.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        DiskMenu.Lines(menu, (DiskSideConfig)config, DriveList.Now());
        MeterMenuLines.Graph(menu, (DiskSideConfig)config);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new MeterView(host, new DiskSideMeter(host, _side));
}

/// <summary>[S-1165] The drive's reads alone.</summary>
public sealed class DiskReadModule() : DiskSideModule(
    DiskSide.Read, "diskRead", () => new DiskReadConfig(), DiskStr.WidgetsA_Catalog_DiskRead_Label.Local(), DiskStr.WidgetsA_Catalog_DiskRead_Description.Local(), 8);

/// <summary>[S-1165] The drive's writes alone.</summary>
public sealed class DiskWriteModule() : DiskSideModule(
    DiskSide.Write, "diskWrite", () => new DiskWriteConfig(), DiskStr.WidgetsA_Catalog_DiskWrite_Label.Local(), DiskStr.WidgetsA_Catalog_DiskWrite_Description.Local(), 9);

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DiskConfig))]
[JsonSerializable(typeof(DiskReadConfig))]
[JsonSerializable(typeof(DiskWriteConfig))]
internal sealed partial class DiskJsonContext : JsonSerializerContext;
