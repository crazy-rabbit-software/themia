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
/// [S-11500] [S-3330] [S-3340] [S-3350] [S-17410] Screen time: one widget whose styles are its faces (owner, 2026-12-08: "By
/// subject, shape as style"): the period's total (Total), its apps busiest first (Apps), the days as bars or a calendar
/// (Bars, Calendar), each app's share as a ring (Donut). Each face is what was a kind of its own, drawn and set as it was;
/// a placed one of those kinds becomes this widget in that style ([S-17411]). SPEC.md beside this file.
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
        Keywords = ["usage", "productivity", "time tracking", "screen time", "total", "limit", "statistics", "app usage", "list", "limits",
            "history", "week", "chart", "calendar", "share", "pie", "ring", "donut"],
        Label = ScreenTimeStr.ScreenTime_Label.Local(),
        Description = ScreenTimeStr.ScreenTime_Desc.Local(),
        Glyph = Glyphs.Hours,
        Sizing = c => Sizing((ScreenTimeConfig)c),
        Traits = WidgetTraits.HasItems,
        Links = LinkUse.Of(
            [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp, LinkTopicId.HoveredDate],
            [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp, LinkTopicId.SelectedDate, LinkTopicId.HoveredDate]),
        Add = new(AddFolderId.System, 1, 0),
        Merges =
        [
            new MergeFrom("screenTimeApps") { Fold = MergeFold.Alone, Sets = ("style", "apps") },
            new MergeFrom("screenTimeChart") { Fold = MergeFold.Alone },
            new MergeFrom("screenTimeDonut") { Fold = MergeFold.Alone, Sets = ("style", "donut") },
        ],
    };

    /// <summary>[S-17410] Each face's sizing as it was its kind's: the reading's block, the list's rows, the chart's, the ring's.</summary>
    internal static WidgetSizing Sizing(ScreenTimeConfig config) => config.Style switch
    {
        ScreenTimeStyle.Apps => KitSizing.Sizing(config.RowsShown, addFooter: false, over: DayLine(config.Period)),
        ScreenTimeStyle.Bars or ScreenTimeStyle.Calendar => ScreenTimeChartLayout.Sizing(config.Chart, config.Period),
        ScreenTimeStyle.Donut => ScreenTimeDonutLayout.Sizing(config.Period),
        _ => ScreenTimeReading.Sizing(config.Period).ScalesDownTo(ScreenTimeReading.Face(), over: ScreenTimeReading.DayLine(config.Period)),
    };

    /// <summary>
    /// [S-454] [S-12481] [S-12803] [S-14500] The apps' day line over the rows for a day (the card's inset, its line and the gap
    /// under it, whole cells from the card's top edge: <see cref="LineRules.BandOver"/>), none for a window.
    /// </summary>
    public static double DayLine(ScreenTimePeriod period) => ScreenTimeRules.DayLine(period) > 0 ? LineRules.BandOver : 0;

    /// <summary>[S-11502] [S-3335] [S-3345] [S-3356] [S-17410] Each face's own page, as it was its kind's: the period, what the list draws, then the shared limits and hidden apps ([S-3323]).</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        var screen = (ScreenTimeConfig)config;
        switch (screen.Style)
        {
            case ScreenTimeStyle.Apps:
                ScreenTimeAppsMenu.Lines(menu, screen, SettingsHost.ScreenTime);
                break;
            case ScreenTimeStyle.Bars or ScreenTimeStyle.Calendar:
                ScreenTimeChartMenu.Lines(menu, screen, SettingsHost.ScreenTime);
                break;
            case ScreenTimeStyle.Donut:
                ScreenTimeDonutMenu.Lines(menu, screen, SettingsHost.ScreenTime);
                break;
            default:
                menu.Lines.Add(ScreenTimeMenuLines.Period(menu, screen.Period, value => screen.Period = value));
                ScreenTimeMenuLines.AddShared(menu, screen, SettingsHost.ScreenTime);
                break;
        }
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
