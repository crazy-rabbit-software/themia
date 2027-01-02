using Themia.Core.Localization;
using Themia.Core.Model;
using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.Core.Links;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.DeviceBatteries;

[assembly: ThemiaWidget("deviceBatteries", typeof(DeviceBatteriesModule))]

namespace Themia.Widget.DeviceBatteries;

/// <summary>[S-10000] Device batteries: every connected peripheral Windows reports a battery for, lowest first. SPEC.md beside this file.</summary>
public sealed class DeviceBatteriesModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("deviceBatteries"),
        ConfigType = typeof(DeviceBatteriesConfig),
        CreateDefault = () => new DeviceBatteriesConfig(),
        Json = DeviceBatteriesJsonContext.Default,
        Keywords = ["battery", "batteries", "mouse", "keyboard", "headphones", "controller", "bluetooth", "peripherals", "charge"],
        Label = DeviceBatteriesStr.DeviceBatteries_Label.Local(),
        Description = DeviceBatteriesStr.DeviceBatteries_Desc.Local(),
        Glyph = Glyphs.Devices,
        Sizing = c => Sizing((DeviceBatteriesConfig)c),
        TransparentSizing = c => Sizing((DeviceBatteriesConfig)c, WidgetGround.Transparent),
        Traits = WidgetTraits.HasItems,
        // A row of icons, a grid and a compact list have no bar.
        Colours = static c => c is DeviceBatteriesConfig { Style: ItemStyle.RowList or ItemStyle.Grid } or DeviceBatteriesConfig { Style: ItemStyle.List, Density: ItemDensity.Compact } ? [new(ColourRole.Critical, Str.Facts_Level_Low.Local())] : [CommonSlots.Graph, new(ColourRole.Critical, Str.Facts_Level_Low.Local())],
        Links = LinkUse.Of([LinkTopicId.HoveredDevice], [LinkTopicId.HoveredDevice]),
        Add = new(AddFolderId.Devices, 1, 3),
    };

    /// <summary>[S-20410] The device items under the head.</summary>
    private static WidgetSizing Sizing(DeviceBatteriesConfig config, WidgetGround ground = WidgetGround.Card)
        => HeadForms.Listed(HeadLayout.Over(DeviceItems.Sizing(config, config.Cells(), ground), config.Head));

    /// <summary>[S-10006] Its two options are on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, Themia.Core.Model.WidgetConfig config)
        => DeviceBatteriesMenu.Lines(menu, (DeviceBatteriesConfig)config, DeviceBatteryList.Now, DeviceBatteryList.Watch);

    public FrameworkElement CreateView(IWidgetHost host) => new DeviceBatteriesView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DeviceBatteriesConfig))]
internal sealed partial class DeviceBatteriesJsonContext : JsonSerializerContext;
