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
/// [S-11500] [S-3330] [S-3350] [S-17410] Screen time: one widget whose styles are its faces (owner, 2026-12-08: "By subject,
/// shape as style"), each one item base or the one chart (WR-75): the period's total as a row item (Total), its apps busiest
/// first as row items (Apps), the window's days on the chart (Bars). SPEC.md beside this file.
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
        Keywords = ["usage", "productivity", "time tracking", "screen time", "total", "statistics", "app usage", "list",
            "history", "week", "chart", "bars", "share"],
        Label = ScreenTimeStr.ScreenTime_Label.Local(),
        Description = ScreenTimeStr.ScreenTime_Desc.Local(),
        Glyph = Glyphs.Hours,
        Sizing = c => Sizing((ScreenTimeConfig)c),
        Traits = WidgetTraits.HasItems,
        Links = LinkUse.Of(
            [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp],
            [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp, LinkTopicId.SelectedDate]),
        Add = new(AddFolderId.System, 1, 4),
    };

    /// <summary>[S-17410] Each face's sizing: the total's row item, the apps' row items under a day's line, the chart's.</summary>
    internal static WidgetSizing Sizing(ScreenTimeConfig config) => config.Style switch
    {
        ScreenTimeStyle.Apps => ScreenTimeApps.Sizing(config, DayLine(config.Period)),
        ScreenTimeStyle.Bars => ScreenTimeBars.Sizing(),
        _ => ScreenTimeReading.Sizing(config.Period),
    };

    /// <summary>
    /// [S-454] [S-12481] [S-12803] [S-14500] The apps' day line over the rows for a day (the card's inset, its line and the gap
    /// under it, whole cells from the card's top edge: <see cref="LineRules.BandOver"/>), none for a window.
    /// </summary>
    public static double DayLine(ScreenTimePeriod period) => ScreenTimeRules.DayLine(period) > 0 ? LineRules.BandOver : 0;

    /// <summary>[S-11502] [S-3335] [S-3356] [S-17410] The page: the period, what the apps' items say, then the shared hidden apps ([S-3323]).</summary>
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
