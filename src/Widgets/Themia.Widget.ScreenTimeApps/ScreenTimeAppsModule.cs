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
using Themia.Widget.ScreenTimeApps;

[assembly: ThemiaWidget("screenTimeApps", typeof(ScreenTimeAppsModule))]

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-7400] [S-3350] Screen time's apps, a widget of its own (owner, 2026-12-12, WR-85: the style says how screen time is
/// shown, never what; the app list "an own widget"): the period's apps busiest first as row items beside the Screen time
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

    /// <summary>[S-11510] [S-20414] The items under a day's line, all under the head.</summary>
    internal static WidgetSizing Sizing(ScreenTimeAppsConfig config)
        => HeadLayout.Over(ScreenTimeAppItems.Sizing(config, DayLine(config.Period)), config.Head);

    /// <summary>
    /// [S-454] [S-12481] [S-12803] [S-14500] The day line over the rows for a day (the card's inset, its line and the gap under
    /// it, whole cells from the card's top edge: <see cref="LineRules.BandOver"/>), none for a window.
    /// </summary>
    public static double DayLine(ScreenTimePeriod period) => ScreenTimeRules.DayLine(period) > 0 ? LineRules.BandOver : 0;

    /// <summary>[S-3356] The page: the period and the shared hidden apps ([S-3323]) on Content, what each app's item says on Layout.</summary>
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
