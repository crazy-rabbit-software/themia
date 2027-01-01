using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Parts;
using Themia.Widget.AudioVisualizer;

[assembly: ThemiaWidget("audioVisualizer", typeof(AudioVisualizerModule))]

namespace Themia.Widget.AudioVisualizer;

/// <summary>[S-3200] What the speakers play and what it is called: its spectrum as a wave, bars or a ring. SPEC.md beside this file.</summary>
public sealed class AudioVisualizerModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("audioVisualizer"),
        ConfigType = typeof(AudioVisualizerConfig),
        CreateDefault = () => new AudioVisualizerConfig(),
        Json = AudioVisualizerJsonContext.Default,
        Keywords =
        [
            "spectrum", "equalizer", "equaliser", "visualiser", "bars", "audio", "sound", "music", "wave", "waveform",
            "curve", "oscilloscope", "led", "vu meter", "circle", "radial", "ring", "track", "now playing",
        ],
        Label = AudioVisualizerStr.Styles_AudioVisualizer_Label.Local(),
        Description = AudioVisualizerStr.Styles_AudioVisualizer_Desc.Local(),
        Glyph = Glyphs.Visualizer,
        Sizing = c => VisualizerArrangement.Sizing((AudioVisualizerConfig)c),
        Traits = WidgetTraits.None,
        Colours = static _ => [CommonSlots.Main(Str.Widget_Colours_Sound)],
        Add = new(AddFolderId.Media, 0, 1),
    };

    /// <summary>[S-21336] Its one line beside the style: whether it says what is playing.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        PartLines.Add<VisualizerPart, VisualizerParts>(menu, (AudioVisualizerConfig)config);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new AudioVisualizerView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(AudioVisualizerConfig))]
internal sealed partial class AudioVisualizerJsonContext : JsonSerializerContext;
