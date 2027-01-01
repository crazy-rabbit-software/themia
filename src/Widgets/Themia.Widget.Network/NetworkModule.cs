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
using Themia.Widget.Network;

[assembly: ThemiaWidgetFamily]
[assembly: ThemiaWidget("network", typeof(NetworkModule))]
[assembly: ThemiaWidget("networkDownload", typeof(NetworkDownloadModule))]
[assembly: ThemiaWidget("networkUpload", typeof(NetworkUploadModule))]

namespace Themia.Widget.Network;

/// <summary>
/// [S-1193] [S-1194] The network readings, whole widgets under System (owner, 2026-12-08: "there should be separate widgets as
/// well for upload, download, read and write, and the combined ones"): Network (download and upload together), Download and
/// Upload, one source in three roles on the meters' card ([S-20950]), the same settings and Adapter. SPEC.md beside this file.
/// </summary>
public abstract class NetworkReadingModule : IWidgetModule
{
    /// <summary>[S-2018] A click on the card opens Windows' network status page.</summary>
    internal static CardOpen? Opens => CardOpen.Settings("network-status");

    private protected NetworkReadingModule(string id, Func<NetworkReadingConfig> create, LocalText label, LocalText description, string glyph, IReadOnlyList<string> keywords, int rank, NetworkRole role)
    {
        _role = role;
        Descriptor = new()
        {
            Id = new(id),
            ConfigType = create().GetType(),
            CreateDefault = create,
            Json = NetworkJsonContext.Default,
            Traits = WidgetTraits.None,
            Colours = c => c is IMeterStyle { Style: MeterStyle.Values } ? [] : role == NetworkRole.Both ? [CommonSlots.Main(Str.Details_Network_Download), new(ColourRole.AccentSecond, Str.Details_Network_Upload.Local())] : [CommonSlots.Graph],
            Keywords = keywords,
            Label = label,
            Description = description,
            Glyph = glyph,
            // [S-20959] The meters' one design at every size, under its title bar.
            Sizing = c => HeadLayout.Over(MeterLayout.NaturalIn((NetworkReadingConfig)c, two: role == NetworkRole.Both), ((NetworkReadingConfig)c).Head),
            Links = LinkUse.Of([], [LinkTopicId.HoveredInstant]),
            Add = new(AddFolderId.System, 0, rank),
        };
    }

    private readonly NetworkRole _role;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; }

    /// <summary>[S-14962] Its adapter, the network kinds' shared line; then the span ([S-20965]).</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        menu.Lines.Add(AdapterMenuLines.Adapter(menu, (NetworkReadingConfig)config, AdapterList.Now()));
        MeterMenuLines.Add(menu, (NetworkReadingConfig)config);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new MeterCard(host, new NetworkMeter(_role));
}

/// <summary>[S-1193] Network throughput: download and upload, each for itself.</summary>
public sealed class NetworkModule() : NetworkReadingModule(
    "network",
    () => new NetworkConfig(),
    NetworkStr.WidgetsA_Catalog_Network_Label.Local(),
    NetworkStr.WidgetsA_Catalog_Network_Description.Local(),
    Glyphs.Network,
    ["internet", "bandwidth", "wifi", "ethernet", "speed", "traffic", "up down"],
    4,
    NetworkRole.Both);

/// <summary>[S-1194] The download alone.</summary>
public sealed class NetworkDownloadModule() : NetworkReadingModule(
    "networkDownload",
    () => new NetworkDownloadConfig(),
    NetworkStr.WidgetsA_Catalog_NetworkDownload_Label.Local(),
    NetworkStr.WidgetsA_Catalog_NetworkDownload_Description.Local(),
    Glyphs.Download,
    ["download", "download speed", "bandwidth", "throughput", "network"],
    6,
    NetworkRole.Download);

/// <summary>[S-1194] The upload alone.</summary>
public sealed class NetworkUploadModule() : NetworkReadingModule(
    "networkUpload",
    () => new NetworkUploadConfig(),
    NetworkStr.WidgetsA_Catalog_NetworkUpload_Label.Local(),
    NetworkStr.WidgetsA_Catalog_NetworkUpload_Description.Local(),
    Glyphs.Upload,
    ["upload", "upload speed", "bandwidth", "throughput", "network"],
    7,
    NetworkRole.Upload);

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(NetworkConfig))]
[JsonSerializable(typeof(NetworkDownloadConfig))]
[JsonSerializable(typeof(NetworkUploadConfig))]
internal sealed partial class NetworkJsonContext : JsonSerializerContext;
