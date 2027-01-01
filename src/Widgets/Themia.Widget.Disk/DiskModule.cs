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
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Disk;

[assembly: ThemiaWidgetFamily]
[assembly: ThemiaWidget("disk", typeof(DiskModule))]
[assembly: ThemiaWidget("diskRead", typeof(DiskReadModule))]
[assembly: ThemiaWidget("diskWrite", typeof(DiskWriteModule))]

namespace Themia.Widget.Disk;

/// <summary>
/// [S-1820] [S-1165] [S-21414] The disk's widgets: a drive's reads and writes per second (Disk), its reads and its writes alone (owner,
/// 2026-12-08: "there should be separate widgets as well for upload, download, read and write, and the combined ones that are read/write and
/// up/download."). One card (<see cref="MeterCard"/>), what of the drive it shows as data (<see cref="DiskRole"/>). SPEC.md beside this file.
/// </summary>
public abstract class DiskWidgetModule : IWidgetModule
{
    private readonly DiskRole _role;

    private protected DiskWidgetModule(DiskRole role, string id, Func<DiskRateConfig> create, LocalText label, LocalText description, string[] keywords, int rank)
    {
        _role = role;
        Descriptor = new()
        {
            Id = new(id),
            ConfigType = create().GetType(),
            CreateDefault = create,
            Json = DiskJsonContext.Default,
            Keywords = ["storage", "ssd", "hdd", "drive", "io", .. keywords],
            Label = label,
            Description = description,
            Glyph = Glyphs.Disk,
            Sizing = c => HeadLayout.Over(MeterLayout.NaturalIn((DiskRateConfig)c, two: role == DiskRole.Both), ((DiskRateConfig)c).Head),
            Traits = WidgetTraits.None,
            Colours = c => c is IMeterStyle { Style: MeterStyle.Values } ? [] : role == DiskRole.Both ? [CommonSlots.Main(Str.Details_Disk_Read), new(ColourRole.AccentSecond, Str.Details_Disk_Write.Local())] : [CommonSlots.Graph],
            Links = LinkUse.Of([LinkTopicId.HoveredDrive], [LinkTopicId.HoveredInstant]),
            Add = new(AddFolderId.System, 0, rank),
        };
    }

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; }

    /// <summary>[S-3719] Every option is on the selection's page: the drive, and the span the graph is of.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        DiskMenu.Lines(menu, (DiskRateConfig)config, DriveList.Now());
        MeterMenuLines.Add(menu, (DiskRateConfig)config);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new MeterCard(host, new DiskSource(host, _role));
}

/// <summary>[S-1820] The drive's reads and writes, side by side.</summary>
public sealed class DiskModule() : DiskWidgetModule(
    DiskRole.Both, "disk", () => new DiskConfig(), DiskStr.WidgetsA_Catalog_Disk_Label.Local(), DiskStr.WidgetsA_Catalog_Disk_Description.Local(), ["space", "free space"], 3);

/// <summary>[S-1165] The drive's reads alone.</summary>
public sealed class DiskReadModule() : DiskWidgetModule(
    DiskRole.Read, "diskRead", () => new DiskReadConfig(), DiskStr.WidgetsA_Catalog_DiskRead_Label.Local(), DiskStr.WidgetsA_Catalog_DiskRead_Description.Local(), ["read", "reads"], 8);

/// <summary>[S-1165] The drive's writes alone.</summary>
public sealed class DiskWriteModule() : DiskWidgetModule(
    DiskRole.Write, "diskWrite", () => new DiskWriteConfig(), DiskStr.WidgetsA_Catalog_DiskWrite_Label.Local(), DiskStr.WidgetsA_Catalog_DiskWrite_Description.Local(), ["write", "writes"], 9);

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DiskConfig))]
[JsonSerializable(typeof(DiskReadConfig))]
[JsonSerializable(typeof(DiskWriteConfig))]
internal sealed partial class DiskJsonContext : JsonSerializerContext;
