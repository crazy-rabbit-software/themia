using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.WeatherForecast;

[assembly: ThemiaWidget("weatherForecast", typeof(WeatherForecastModule))]

namespace Themia.Widget.WeatherForecast;

/// <summary>[S-724] The next few days at a place, from open-meteo: rows, cells or the temperature curve. SPEC.md beside this file.</summary>
public sealed class WeatherForecastModule : IWidgetModule
{
    /// <summary>[S-2036] A click on the card opens MSN Weather's forecast for its place ([S-2006]); nothing with no place.</summary>
    internal static CardOpen? Opens(WeatherConfig config, TemperatureUnit unit, Locale locale) => WeatherPages.Forecast(config, unit, locale);

    /// <summary>Its glyph, the module's own (U+E9CA, the weather set's thermometer, checked against the font, [S-652]).</summary>
    internal static readonly string Glyph = Glyphs.Thermometer;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("weatherForecast"),
        ConfigType = typeof(WeatherForecastConfig),
        CreateDefault = () => new WeatherForecastConfig(),
        Json = WeatherForecastJsonContext.Default,
        Keywords = ["weather", "temperature", "rain", "week", "outlook", "climate", "degrees"],
        Label = WeatherForecastStr.WidgetsA_Catalog_Forecast_Label.Local(),
        Description = WeatherForecastStr.WidgetsA_Catalog_Forecast_Description.Local(),
        Glyph = Glyph,
        Sizing = c => Sizing((WeatherForecastConfig)c),
        TransparentSizing = c => Sizing((WeatherForecastConfig)c, WidgetGround.Transparent),
        Traits = WidgetTraits.HasItems,
        Colours = static c => c is WeatherForecastConfig { Style: ForecastStyle.Curve } ? [CommonSlots.Rain] : [],
        Links = LinkUse.Both(LinkTopicId.HoveredDate),
        Sources = _ => DataSources.Weather,
        Add = new(AddFolderId.Weather, 0, 2, Popular: 2),
    };

    /// <summary>[S-20054] The room between two cells on no card, where each stands on a card of its own: one block of the grid.</summary>
    internal static double Apart => ItemGrid.Default().Pitch;

    /// <summary>[S-21211] A new card in each style, its title bar on it.</summary>
    private static WidgetSizing Sizing(WeatherForecastConfig config, WidgetGround ground = WidgetGround.Card)
    {
        var (width, height) = ForecastPlan.Natural(config.Style, ground == WidgetGround.Transparent ? Apart : 0);
        return HeadLayout.Over(WidgetSizing.Of(width, height), config.Head);
    }

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => WeatherForecastMenu.Lines(menu, (WeatherForecastConfig)config);

    public FrameworkElement CreateView(IWidgetHost host) => new WeatherForecastView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(WeatherForecastConfig))]
internal sealed partial class WeatherForecastJsonContext : JsonSerializerContext;
