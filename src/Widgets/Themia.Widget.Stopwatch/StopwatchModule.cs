using Microsoft.UI.Xaml;
using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Stopwatch;

[assembly: ThemiaWidget("stopwatch", typeof(StopwatchModule))]

namespace Themia.Widget.Stopwatch;

/// <summary>[S-4600] The stopwatch: the time, its controls, the laps it lists under them, running across restarts. SPEC.md beside this file.</summary>
public sealed class StopwatchModule : IWidgetModule
{
    /// <summary>Its glyph, the module's own (Segoe "Stopwatch", U+E916).</summary>
    internal static readonly string Glyph = Glyphs.Timer;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("stopwatch"),
        ConfigType = typeof(StopwatchConfig),
        CreateDefault = () => new StopwatchConfig(),
        Json = StopwatchJsonContext.Default,
        Keywords = ["timer", "lap", "laps", "split", "chronometer", "elapsed", "count up"],
        Label = StopwatchStr.Stopwatch_Label.Local(),
        Description = StopwatchStr.Stopwatch_Desc.Local(),
        Glyph = Glyph,
        Traits = WidgetTraits.TitleButtons,
        Colours = static _ => [CommonSlots.Progress],
        Sizing = c => TimeFrameLayout.Taller(((StopwatchConfig)c).Head),
        Add = new(AddFolderId.Time, 0, 3),
    };

    // No options of its own: which laps it lists, and how, is the card's size; its title bar's are the Layout tab's.

    public FrameworkElement CreateView(IWidgetHost host) => new StopwatchView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(StopwatchConfig))]
internal sealed partial class StopwatchJsonContext : JsonSerializerContext;
