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
using Themia.Sdk.Kit;

[assembly: ThemiaWidget("screenTime", typeof(ScreenTimeModule))]

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-11500] [S-3330] [S-17410] Screen time: the period's total, its styles its faces, each the item base or the one chart
/// (WR-75): the total as a row item (Total), the window's days on the chart (Bars). Its apps are a widget of their own,
/// <c>screenTimeApps</c> (WR-85). SPEC.md beside this file.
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
            "chart", "bars"],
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

    /// <summary>[S-17410] Each face's sizing: the total's row item, the chart's.</summary>
    internal static WidgetSizing Sizing(ScreenTimeConfig config) => config.Style switch
    {
        ScreenTimeStyle.Bars => ScreenTimeBars.Sizing(),
        _ => ScreenTimeReading.Sizing(config.Period),
    };

    /// <summary>[S-11502] [S-17410] The page: the period, then the shared hidden apps ([S-3323]).</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ScreenTimeMenu.Lines(menu, (ScreenTimeConfig)config, SettingsHost.ScreenTime);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new ScreenTimeFaces(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ScreenTimeConfig))]
internal sealed partial class ScreenTimeJsonContext : JsonSerializerContext;
