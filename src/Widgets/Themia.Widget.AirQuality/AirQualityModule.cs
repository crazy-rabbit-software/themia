using Themia.Core.Links;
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
using Themia.Widget.AirQuality;
using Themia.Sdk.Kit;

[assembly: ThemiaWidget("airQuality", typeof(AirQualityModule))]

namespace Themia.Widget.AirQuality;

/// <summary>[S-21230] Whether the air at a place is fine and how long it stays so. SPEC.md beside this file.</summary>
public sealed class AirQualityModule : IWidgetModule
{
    /// <summary>Its glyph, the module's own (U+EC0A, a leaf: air quality and pollen; checked on a rendered sheet of SegoeIcons.ttf).</summary>
    internal static readonly string Glyph = Glyphs.EnergySaver;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("airQuality"),
        ConfigType = typeof(AirQualityConfig),
        CreateDefault = () => new AirQualityConfig(),
        Json = AirQualityJsonContext.Default,
        Keywords = ["aqi", "air quality index", "pollution", "smog", "eaqi"],
        Label = AirQualityStr.Online_Air_Label.Local(),
        Description = AirQualityStr.Online_Air_Desc.Local(),
        Glyph = Glyph,
        Sizing = c => AirLayout.Sizing((AirQualityConfig)c),
        Traits = WidgetTraits.None,
        Colours = static c => c is AirQualityConfig air ? CommonSlots.Air(AirQualityRules.Resolve(air.Scale, air.Latitude, air.Longitude) == AirQualityScale.Us) : [],
        Links = LinkUse.None,
        Sources = _ => DataSources.Air,
        Add = new(AddFolderId.Weather, 0, 4),
    };

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => AirQualityMenu.Lines(menu, (AirQualityConfig)config);

    public FrameworkElement CreateView(IWidgetHost host) => new AirQualityView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(AirQualityConfig))]
internal sealed partial class AirQualityJsonContext : JsonSerializerContext;
