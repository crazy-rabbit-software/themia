using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.NetworkAdapters;

[assembly: ThemiaWidget("networkAdapters", typeof(NetworkAdaptersModule))]

namespace Themia.Widget.NetworkAdapters;

/// <summary>
/// [S-11021] [S-17472] Every counted network adapter as an item of the shared list, as the drives are (owner, 2026-12-08: "network
/// adaptors should have the same design as the usb sticks for example."): its name, its download at the end, its address, link
/// and upload under it. SPEC.md beside this file.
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
        Sizing = c => Sizing((NetworkAdaptersConfig)c),
        TransparentSizing = c => Sizing((NetworkAdaptersConfig)c, WidgetGround.Transparent),
        Traits = WidgetTraits.HasItems,
        Colours = static c => ((NetworkAdaptersConfig)c).Charts ? [CommonSlots.Main(Str.Details_Network_Download), new(ColourRole.AccentSecond, Str.Details_Network_Upload.Local())] : [],
        Add = new(AddFolderId.System, 1, 3),
    };

    /// <summary>[S-20412] The adapters under the head.</summary>
    private static WidgetSizing Sizing(NetworkAdaptersConfig config, WidgetGround ground = WidgetGround.Card)
        => HeadLayout.Over(DeviceItems.AdapterSizing(config, config.Cells(), ground), config.Head);

    /// <summary>
    /// [S-17473] Its options, all on its page ([S-3719]): the adapters Windows has, shown and in order; on the
    /// Layout tab the kind of list and every list's lines under it ([S-19927]).
    /// </summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config) => Lines(menu, (NetworkAdaptersConfig)config, AdapterList.Now());

    /// <param name="adapters">The adapters Windows has (the host's walk, <c>AdapterList.Now()</c>), connected first.</param>
    internal static void Lines(WidgetMenuLines menu, NetworkAdaptersConfig list, IReadOnlyList<NetworkAdapterEntry> adapters)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(list);
        menu.Lines.Add(ItemMenuLines.Checklist(menu, list, [.. NetworkAdapterRules.Ordered(adapters).Select(a => new ItemChoice(a.Id, a.Name, DeviceItems.Glyph(a.Medium)))]));

        // [S-19927] The Layout tab: every list's.
        ListLayoutLines.Add(menu, list, AdapterRows.Parts, ItemMenuLines.DevicePartName);
        ChartMenuLines.Add(menu, list);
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
