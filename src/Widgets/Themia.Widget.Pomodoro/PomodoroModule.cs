using Microsoft.UI.Xaml;
using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI;
using Themia.Widget.Pomodoro;

[assembly: ThemiaWidget("pomodoro", typeof(PomodoroModule))]

namespace Themia.Widget.Pomodoro;

/// <summary>[S-150] [S-8112] The pomodoro: a focus and break timer running through its phases, its cue on each flip. SPEC.md beside this file.</summary>
public sealed class PomodoroModule : IWidgetModule
{
    /// <summary>Its glyph, the module's own (U+E945).</summary>
    internal static readonly string Glyph = Glyphs.ChargingBolt;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("pomodoro"),
        ConfigType = typeof(PomodoroConfig),
        CreateDefault = () => new PomodoroConfig(),
        Json = PomodoroJsonContext.Default,
        Keywords = ["timer", "focus", "productivity", "work break", "tomato", "session"],
        Label = PomodoroStr.Widget_Pomodoro_Label.Local(),
        Description = PomodoroStr.WidgetsA_Catalog_Pomodoro_Description.Local(),
        Glyph = Glyph,
        Traits = WidgetTraits.TitleButtons,
        Colours = static _ => [CommonSlots.Progress, new(ColourRole.Gain, PomodoroStr.Pomodoro_Break.Local())],
        Sizing = c => TimeFrameLayout.Natural(((PomodoroConfig)c).Head),
        Add = new(AddFolderId.Time, 1, 0),
    };

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => PomodoroMenu.Lines(menu, (PomodoroConfig)config);

    public FrameworkElement CreateView(IWidgetHost host) => new PomodoroView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PomodoroConfig))]
internal sealed partial class PomodoroJsonContext : JsonSerializerContext;
