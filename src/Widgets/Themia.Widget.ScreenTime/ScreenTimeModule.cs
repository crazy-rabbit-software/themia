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
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.ScreenTime;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Readings;

[assembly: ThemiaWidget("screenTime", typeof(ScreenTimeModule))]

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-11500] Screen time: how long the day was, and one graph of it in six styles ([S-22650]). Its apps as a list are a widget of their own, <c>screenTimeApps</c>.
/// SPEC.md beside this file.
/// </summary>
public sealed class ScreenTimeModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("screenTime"),
        ConfigType = typeof(ScreenTimeConfig),
        CreateDefault = () => new ScreenTimeConfig(),
        Json = ScreenTimeJsonContext.Default,
        Keywords = ["usage", "productivity", "time tracking", "screen time", "total", "statistics", "history", "week",
            "chart", "graph", "days"],
        Label = ScreenTimeStr.ScreenTime_Label.Local(),
        Description = ScreenTimeStr.ScreenTime_Desc.Local(),
        Glyph = Glyphs.Hours,
        Sizing = c => Sizing((ScreenTimeConfig)c),
        Traits = WidgetTraits.None,
        Colours = static c => ((ScreenTimeConfig)c).Style switch
        {
            ScreenTimeStyle.Apps => [],
            ScreenTimeStyle.Bar or ScreenTimeStyle.Gauge => [CommonSlots.Graph, new(ColourRole.Caution, Str.Widget_Colours_OverUsual.Local())],
            _ => [CommonSlots.Graph],
        },
        Links = LinkUse.Of(
            [LinkTopicId.HoveredDate],
            [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp, LinkTopicId.SelectedDate, LinkTopicId.HoveredDate]),

        // A reading: the readings' run of System, after Ping; its app list (screenTimeApps) is in the lists' run.
        Add = new(AddFolderId.System, 0, 10),
    };

    /// <summary>[S-22650] [S-24630] A new one's size, every system widget's in that look.</summary>
    internal static WidgetSizing Sizing(ScreenTimeConfig config)
        => HeadLayout.Over(MeterLayout.NaturalIn(config.Style switch
        {
            ScreenTimeStyle.Bar => MeterStyle.Bar,
            ScreenTimeStyle.Gauge => MeterStyle.Gauge,
            _ => MeterStyle.Bars,
        }), config.Head);

    /// <summary>[S-11502] The page: the shared hidden apps ([S-3323]).</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ScreenTimeMenu.Lines(menu, (ScreenTimeConfig)config, SettingsHost.ScreenTime);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new ScreenTimeView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ScreenTimeConfig))]
internal sealed partial class ScreenTimeJsonContext : JsonSerializerContext;
