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
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.RainNextHour;

[assembly: ThemiaWidget("rainNextHour", typeof(RainNextHourModule))]

namespace Themia.Widget.RainNextHour;

/// <summary>[S-5120] Rain in the next two hours at a place: will I get wet if I go now. SPEC.md beside this file.</summary>
public sealed class RainNextHourModule : IWidgetModule
{
    /// <summary>[S-21200] A new card, its title bar in it.</summary>
    private const double NaturalWidth = 300, NaturalHeight = 160;

    /// <summary>[S-2037] A click on the card opens MSN Weather's forecast for its place; nothing with no place.</summary>
    internal static CardOpen? Opens(WeatherConfig config, TemperatureUnit unit, Locale locale) => WeatherPages.Forecast(config, unit, locale);

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("rainNextHour"),
        ConfigType = typeof(RainNextHourConfig),
        CreateDefault = () => new RainNextHourConfig(),
        Json = RainNextHourJsonContext.Default,
        Keywords = ["rain", "precipitation", "shower", "umbrella", "radar", "nowcast", "drizzle", "weather"],
        Label = RainNextHourStr.Online_Rain_Label.Local(),
        Description = RainNextHourStr.Online_Rain_Desc.Local(),
        DescriptionFacts = [("minutes", (long)RainRules.Step.TotalMinutes)],
        Glyph = Glyphs.Rain,
        Sizing = c => HeadLayout.Over(WidgetSizing.Of(NaturalWidth, NaturalHeight - HeadLayout.NaturalBand), ((RainNextHourConfig)c).Head),
        Traits = WidgetTraits.None,
        Links = LinkUse.Of([LinkTopicId.HoveredPlace], [LinkTopicId.HoveredPlace, LinkTopicId.HoveredDate]),
        Sources = _ => DataSources.Weather,
        Add = new(AddFolderId.Weather, 0, 3),

        // [S-16201] The parts it was split into 21-22 Nov (its sentence and its total, both gone) fold back into it where placed.
        Merges =
        [
            new MergeFrom("rainOutlook") { Fold = MergeFold.Touching },
            new MergeFrom("rainTotal") { Fold = MergeFold.Touching },
        ],
    };

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => RainNextHourMenu.Lines(menu, (RainNextHourConfig)config);

    public FrameworkElement CreateView(IWidgetHost host) => new RainNextHourView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(RainNextHourConfig))]
internal sealed partial class RainNextHourJsonContext : JsonSerializerContext;
