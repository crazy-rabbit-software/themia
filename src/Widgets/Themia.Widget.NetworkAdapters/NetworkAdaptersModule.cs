using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.NetworkAdapters;

[assembly: ThemiaWidget("networkAdapters", typeof(NetworkAdaptersModule))]

namespace Themia.Widget.NetworkAdapters;

/// <summary>
/// [S-11021] [S-17472] Every counted network adapter as a device item, as the USB sticks' list draws its sticks (owner,
/// 2026-12-08: "network adaptors should have the same design as the usb sticks for example."): its kind's glyph, its name, its
/// address and link speed under it, its download at the end. SPEC.md beside this file.
/// </summary>
public sealed class NetworkAdaptersModule : IWidgetModule
{
    /// <summary>[S-11021] A click opens Windows' network status page, as the reading's does.</summary>
    internal static CardOpen? Opens => CardOpen.Settings("network-status");

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("networkAdapters"),
        ConfigType = typeof(NetworkAdaptersConfig),
        CreateDefault = () => new NetworkAdaptersConfig(),
        Json = NetworkAdaptersJsonContext.Default,
        Keywords = ["network", "adapters", "wifi", "ethernet", "ip address", "link speed"],
        Label = NetworkAdaptersStr.NetworkAdapters_Label.Local(),
        Description = NetworkAdaptersStr.NetworkAdapters_Desc.Local(),
        Glyph = Glyphs.Network,
        Sizing = c => DeviceItems.AdapterSizing((NetworkAdaptersConfig)c),
        Traits = WidgetTraits.HasItems,
        Add = new(AddFolderId.System, 1, 3),
    };

    /// <summary>
    /// [S-17473] Its options, all on its page ([S-3719]): the device list's (shown and order of the adapters Windows has, the
    /// parts, the gap or a table's column titles, rows).
    /// </summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config) => Lines(menu, (NetworkAdaptersConfig)config, AdapterList.Now());

    /// <param name="adapters">The adapters Windows has (the host's walk, <c>AdapterList.Now()</c>), connected first.</param>
    internal static void Lines(WidgetMenuLines menu, NetworkAdaptersConfig list, IReadOnlyList<NetworkAdapterEntry> adapters)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(list);
        ItemMenuLines.List(menu, list, DeviceItems.AdapterParts, [.. NetworkAdapterRules.Ordered(adapters).Select(a => new ItemChoice(a.Id, a.Name, DeviceItems.Glyph(a.Medium)))]);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new NetworkAdaptersView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(NetworkAdaptersConfig))]
internal sealed partial class NetworkAdaptersJsonContext : JsonSerializerContext;
