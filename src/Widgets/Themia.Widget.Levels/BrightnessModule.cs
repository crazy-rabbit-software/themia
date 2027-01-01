using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Widget.Levels;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

[assembly: ThemiaWidget("brightness", typeof(BrightnessModule))]

namespace Themia.Widget.Levels;

/// <summary>[S-4440] [S-21010] The display brightness: one bar at every size, the level in the title bar. SPEC.md beside this file.</summary>
public sealed class BrightnessModule : IWidgetModule
{
    /// <summary>[S-2027] What a click on the card opens ([S-2000]).</summary>
    internal static CardOpen? Opens => CardOpen.Settings("display");

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("brightness"),
        ConfigType = typeof(BrightnessConfig),
        CreateDefault = () => new BrightnessConfig(),
        Json = BrightnessJsonContext.Default,
        Keywords = ["display", "screen", "dim", "monitor", "backlight", "ddc"],
        Label = LevelsStr.Panels_Brightness_Label.Local(),
        Description = LevelsStr.Panels_Brightness_Desc.Local(),
        Glyph = Glyphs.Brightness,
        Sizing = static config => LevelLayout.Natural(((BrightnessConfig)config).Head),
        Traits = WidgetTraits.HasItems,
        Colours = static _ => [CommonSlots.Level],
        Add = new(AddFolderId.Devices, 1, 0),
    };

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => BrightnessMenu.Lines(menu, (BrightnessConfig)config, BrightnessDisplays.Now());

    public FrameworkElement CreateView(IWidgetHost host) => new BrightnessView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(BrightnessConfig))]
internal sealed partial class BrightnessJsonContext : JsonSerializerContext;
