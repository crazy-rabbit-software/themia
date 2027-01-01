using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Widget.Battery;

[assembly: ThemiaWidget("battery", typeof(BatteryModule))]

namespace Themia.Widget.Battery;

/// <summary>[S-1180] [S-21446] This PC's battery on the meters' card: how long it lasts. SPEC.md beside this file.</summary>
public sealed class BatteryModule : IWidgetModule
{
    /// <summary>[S-2022] A click on the card opens Windows' Power & battery page.</summary>
    internal static CardOpen? Opens => CardOpen.Settings("batterysaver");

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("battery"),
        ConfigType = typeof(BatteryConfig),
        CreateDefault = () => new BatteryConfig(),
        Json = BatteryJsonContext.Default,
        Keywords = ["power", "charge", "laptop", "percent", "energy"],
        Label = BatteryStr.Widget_Battery_Label.Local(),
        Description = BatteryStr.Shell_Meters_BatteryDescription.Local(),
        Glyph = Glyphs.Battery,
        Sizing = config => HeadLayout.Over(MeterLayout.NaturalIn((BatteryConfig)config), ((BatteryConfig)config).Head),
        Traits = WidgetTraits.None,
        Colours = static c => CommonSlots.Meter(c, c is BatteryConfig { Style: MeterStyle.Bars } ? [new(ColourRole.Caution, Str.Widget_Colours_GettingLow.Local()), CommonSlots.Low] : [CommonSlots.Low]),
        Links = LinkUse.None,
        Add = new(AddFolderId.Devices, 0, 0),
    };

    /// <summary>[S-20965] The span of its graph and of what was used.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        menu.Lines.Add(SettingsLine.Separator);
        MeterMenuLines.Add(menu, (BatteryConfig)config);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new BatteryView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(BatteryConfig))]
internal sealed partial class BatteryJsonContext : JsonSerializerContext;
