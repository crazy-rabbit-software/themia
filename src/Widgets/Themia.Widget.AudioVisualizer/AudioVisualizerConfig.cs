using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Parts;
using Themia.Widget.AudioVisualizer;

namespace Themia.Core.Model;

/// <summary>
/// [S-21331] The audio visualizer's styles: the same bands, three drawings, the first the default. The three that went
/// load as the one that took their place (<see cref="RetiredVisualizerStyles"/>).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<AudioVisualizerStyle, RetiredVisualizerStyles>))]
public enum AudioVisualizerStyle
{
    /// <summary>One solid shape round the middle, as high as the bands are loud.</summary>
    Wave = 0,

    /// <summary>Solid bars from the foot.</summary>
    Bars = 1,

    /// <summary>Spokes about a circle, the bass at the top, the two halves alike.</summary>
    Ring = 2,
}

/// <summary>[S-21332] The visualizer's styles that are gone ([S-21330]), each with the one a widget saved in it is drawn in now.</summary>
public sealed class RetiredVisualizerStyles : IRetiredStyles<AudioVisualizerStyle>
{
    public static IReadOnlyDictionary<string, AudioVisualizerStyle> Retired { get; } = new Dictionary<string, AudioVisualizerStyle>(StringComparer.OrdinalIgnoreCase)
    {
        ["mirrored"] = AudioVisualizerStyle.Bars,
        ["led"] = AudioVisualizerStyle.Bars,
        ["radial"] = AudioVisualizerStyle.Ring,
        ["waveform"] = AudioVisualizerStyle.Wave,
    };
}

/// <summary>[S-19000] The part of the visualizer's face that can be left out.</summary>
public enum VisualizerPart
{
    /// <summary>[S-21336] The track and its artist in the title bar; without them it says the widget's name.</summary>
    Playing = 0,
}

/// <summary>[S-19001] The visualizer's part table.</summary>
public sealed class VisualizerParts : IPartTable<VisualizerPart>
{
    private VisualizerParts()
    {
    }

    public static PartGroup Group(VisualizerPart part) => part switch
    {
        VisualizerPart.Playing => PartGroup.Content,
    };

    public static string Name(VisualizerPart part) => part switch
    {
        VisualizerPart.Playing => AudioVisualizerStr.Styles_AudioVisualizer_ShowPlaying.Text(),
    };
}

/// <summary>[S-3200] The audio visualizer: the spectrum of whatever the PC plays, in one of three styles, and what is playing.</summary>
public sealed class AudioVisualizerConfig : WidgetConfig, IStyled, IHasParts<VisualizerPart>, IHeaded
{
    /// <summary>[S-21333] What its title bar remembers: shown, at the foot or hidden, as every widget's.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-21331] The drawing.</summary>
    public AudioVisualizerStyle Style { get; set; } = AudioVisualizerStyle.Wave;

    /// <summary>[S-21336] What is left out: what is playing.</summary>
    [JsonConverter(typeof(PartsJsonConverter<VisualizerPart>))]
    public List<VisualizerPart> HiddenParts { get; set; } = [];

    private static readonly StyleOption[] VisualizerStyles =
    [
        StyleOption.Of(AudioVisualizerStyle.Wave, AudioVisualizerStr.Styles_AudioVisualizer_Wave.Local(), 0xE9D9),
        StyleOption.Of(AudioVisualizerStyle.Bars, AudioVisualizerStr.Styles_AudioVisualizer_Bars.Local(), 0xE7F3),
        StyleOption.Of(AudioVisualizerStyle.Ring, AudioVisualizerStr.Styles_AudioVisualizer_Ring.Local(), 0xE706),
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => VisualizerStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (AudioVisualizerStyle)value;
    }

    /// <summary>[S-19006] Unknown parts dropped, the title bar repaired.</summary>
    public override IReadOnlyList<string> Repair() =>
    [
        .. PartRules.Repair<VisualizerPart, VisualizerParts>(this, "audio visualizer"),
        .. RollUps.Repair(this, "audio visualizer"),
    ];

    public override WidgetConfig Clone() => new AudioVisualizerConfig { Head = Head.Clone(), Style = Style, HiddenParts = [.. HiddenParts ?? []] };
}
