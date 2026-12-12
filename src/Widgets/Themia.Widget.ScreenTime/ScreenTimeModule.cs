using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Widget.ScreenTime;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

[assembly: ThemiaWidget("screenTime", typeof(ScreenTimeModule))]

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-11500] [S-19240] Screen time: the period's total, the reading alone, its styles how it is shown (WR-85, WR-87: Disk's
/// looks): the row item, with the window's days behind it or under it. Its apps are a widget of their own, <c>screenTimeApps</c>.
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
        Traits = WidgetTraits.HasItems,
        Links = LinkUse.Of(
            [],
            [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp, LinkTopicId.SelectedDate]),

        // [S-17410] A reading: the readings' run of System, after Ping; its app list (screenTimeApps) is in the lists' run.
        Add = new(AddFolderId.System, 0, 10),
    };

    /// <summary>
    /// [S-11500] [S-19242] The total's row item; with its days behind it, the same; under it, the item's graph's plot under the
    /// row (<see cref="ItemGraphs.Sizing"/>, as every reading's).
    /// </summary>
    internal static WidgetSizing Sizing(ScreenTimeConfig config)
    {
        var item = ScreenTimeReading.Sizing(config.Period);
        return config.GraphAt is { } at ? ItemGraphs.Sizing(item, at) : item;
    }

    /// <summary>[S-11502] [S-19240] The page: the period, then the shared hidden apps ([S-3323]); the graph's type under the Style picker while the style draws it.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ScreenTimeMenu.Lines(menu, (ScreenTimeConfig)config, SettingsHost.ScreenTime);
        MeterMenuLines.Graph(menu, (ScreenTimeConfig)config);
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
