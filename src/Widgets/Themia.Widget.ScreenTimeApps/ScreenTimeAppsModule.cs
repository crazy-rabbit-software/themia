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
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Widget.ScreenTimeApps;

[assembly: ThemiaWidget("screenTimeApps", typeof(ScreenTimeAppsModule))]

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-7400] [S-3350] Screen time's apps, a widget of its own (owner, 2026-12-12, WR-85: the style says how screen time is
/// shown, never what; the app list "an own widget"): the period's apps busiest first beside the Screen time
/// reading, as Top processes stands beside CPU. SPEC.md beside this file.
/// </summary>
public sealed class ScreenTimeAppsModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("screenTimeApps"),
        ConfigType = typeof(ScreenTimeAppsConfig),
        CreateDefault = () => new ScreenTimeAppsConfig(),
        Json = ScreenTimeAppsJsonContext.Default,
        Keywords = ["usage", "productivity", "time tracking", "screen time", "app usage", "apps", "list", "history", "week",
            "share", "most used"],
        Label = ScreenTimeAppsStr.ScreenTimeApps_Label.Local(),
        Description = ScreenTimeAppsStr.ScreenTimeApps_Desc.Local(),
        Glyph = Glyphs.Apps,
        Sizing = c => Sizing((ScreenTimeAppsConfig)c),
        Traits = WidgetTraits.HasItems,
        Links = LinkUse.Of(
            [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp],
            [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp, LinkTopicId.SelectedDate]),

        // [S-7402] The lists' run of System, where Screen time's list stood: beside its reading as Top processes is beside CPU.
        Add = new(AddFolderId.System, 1, 4),
    };

    /// <summary>[S-24633] A new one's size with its title bar: six apps where they stand under each other, a calm graph, a slim bar or a low arc.</summary>
    internal static WidgetSizing Sizing(ScreenTimeAppsConfig config)
        => HeadLayout.Over(
            config.Style switch
            {
                ScreenTimeAppsStyle.List => WidgetSizing.Of(300, 180),
                ScreenTimeAppsStyle.Columns or ScreenTimeAppsStyle.Areas => WidgetSizing.Of(300, 150),
                ScreenTimeAppsStyle.Split => MeterLayout.Slim,
                ScreenTimeAppsStyle.Gauge => MeterLayout.Low,
                _ => WidgetSizing.Of(300, 190),
            },
            config.Head);

    /// <summary>[S-3356] The page: the period and the shared hidden apps ([S-3323]) on Content.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ScreenTimeAppsMenu.Lines(menu, (ScreenTimeAppsConfig)config, SettingsHost.ScreenTime);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new ScreenTimeAppsView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ScreenTimeAppsConfig))]
internal sealed partial class ScreenTimeAppsJsonContext : JsonSerializerContext;
