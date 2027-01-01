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
using Themia.Widget.Clock;

[assembly: ThemiaWidget("clock", typeof(ClockModule))]

namespace Themia.Widget.Clock;

/// <summary>[S-6011] The clock: the time in four styles, in a zone of its own with its city. SPEC.md beside this file.</summary>
public sealed class ClockModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("clock"),
        ConfigType = typeof(ClockConfig),
        CreateDefault = () => new ClockConfig(),
        Json = ClockJsonContext.Default,
        Keywords =
        [
            "time", "timezone", "watch", "world clock", "analog", "digital", "flip", "words",
        ],
        Label = ClockStr.Widget_Clock_Label.Local(),
        Description = ClockStr.WidgetsA_Catalog_Clock_Description.Local(),
        Glyph = Glyphs.Clock,
        Sizing = c => Sizing((ClockConfig)c),
        Traits = WidgetTraits.HasItems | WidgetTraits.OneReadout,
        Colours = static c => c is ClockConfig { Style: ClockStyle.Analog, DrawsSeconds: true } ? [CommonSlots.Main(Str.Widget_Colours_SecondHand)] : [],
        Add = new(AddFolderId.Time, 0, 0, Popular: 0),
    };

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => ClockMenu.Lines(menu, (ClockConfig)config);

    public FrameworkElement CreateView(IWidgetHost host) => new ClockView();

    /// <summary>[S-2438] A new card of each style; every other size is its plan's (<c>ClockFace</c>).</summary>
    internal static SizeDip Natural(ClockStyle style) => style switch
    {
        ClockStyle.Analog => new(170, 170),
        ClockStyle.Word => new(300, 130),
        ClockStyle.Flip => new(300, 120),
        _ => new(260, 80),
    };

    private static WidgetSizing Sizing(ClockConfig config)
    {
        var natural = Natural(config.Style);
        return WidgetSizing.Of(natural.Width, natural.Height);
    }
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ClockConfig))]
internal sealed partial class ClockJsonContext : JsonSerializerContext;
