using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.HabitHistory;

[assembly: ThemiaWidget("habitHistory", typeof(HabitHistoryModule))]

namespace Themia.Widget.HabitHistory;

/// <summary>
/// [S-19220] How regular a habit list has been, its days as a graph, beside the habit tracker that ticks them (WR-85: what was the tracker's
/// heatmap style showed something else, so it is a widget of its own). SPEC.md beside this file.
/// </summary>
public sealed class HabitHistoryModule : IWidgetModule
{
    /// <summary>Its glyph, the grid of weeks the tracker's heatmap style wore.</summary>
    internal static readonly string Glyph = Glyphs.HabitHistory;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("habitHistory"),
        ConfigType = typeof(HabitHistoryConfig),
        CreateDefault = () => new HabitHistoryConfig(),
        Json = HabitHistoryJsonContext.Default,
        Keywords = ["habits", "heatmap", "streaks", "calendar", "history", "grid"],
        Label = HabitHistoryStr.HabitHistory_Label.Local(),
        Description = HabitHistoryStr.HabitHistory_Desc.Local(),
        Glyph = Glyph,
        Sizing = static c => Themia.Sdk.Bases.Head.HeadLayout.Over(Themia.Sdk.Readings.MeterLayout.Natural, ((HabitHistoryConfig)c).Head),
        Traits = WidgetTraits.None,
        Colours = static _ => [CommonSlots.Done],
        Links = LinkUse.Of([LinkTopicId.HoveredDate], [LinkTopicId.HoveredDate]),

        // [S-6907] Beside the habit tracker in Notes & tools.
        Add = new(AddFolderId.Notes, 1, 1),
    };

    /// <summary>[S-19226] Every option is on the selection's page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => HabitHistoryMenu.Lines(menu, (HabitHistoryConfig)config, SettingsHost.Habits);

    public FrameworkElement CreateView(IWidgetHost host) => new HabitHistoryView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(HabitHistoryConfig))]
internal sealed partial class HabitHistoryJsonContext : JsonSerializerContext;
