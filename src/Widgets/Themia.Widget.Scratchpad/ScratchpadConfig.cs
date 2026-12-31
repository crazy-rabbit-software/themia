using System.Text.Json.Serialization;
using Themia.Core.Settings;
using Themia.Sdk.Bases.Head;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Parts;
using Themia.Widget.Scratchpad;

namespace Themia.Core.Model;

/// <summary>
/// One stroke of ink: where it went, how thick it was and what colour it was.
/// <para>
/// A mutable class rather than a record struct because this is what is serialised, and the JSON
/// source generator wants a property bag with a parameterless constructor.
/// </para>
/// </summary>
public sealed class InkStroke
{
    /// <summary>The ink colour, as <c>#RRGGBB</c>. This one is content, not chrome: it is what was drawn.</summary>
    public string Color { get; set; } = string.Empty;

    /// <summary>The pen width in device-independent pixels. See <see cref="ScratchpadConfig"/> for why not normalised.</summary>
    public double Width { get; set; } = InkGeometry.DefaultWidth;

    /// <summary>The path, flattened to x, y, x, y in the pad's unit square. See <see cref="InkGeometry.Pack"/>.</summary>
    public List<double> Points { get; set; } = [];

    public InkStroke Clone() => new()
    {
        Color = Color,
        Width = Width,
        Points = [.. Points],
    };
}

/// <summary>
/// [S-24565] The scratchpad's options: which of the drawings kept on this PC it shows, its pen, its parts and its title bar. The drawing itself is a
/// document of its own (<see cref="PadDrawing"/>): it outlives the widget, and two widgets can show one.
/// </summary>
public sealed class ScratchpadConfig : WidgetConfig, IHeaded, IHasParts<ScratchpadPart>, IColoured
{
    /// <inheritdoc/>
    public IEnumerable<(ColourUse Use, string Hex)> SetColours()
        => string.Equals(PenColor, DefaultPenColor, StringComparison.OrdinalIgnoreCase) ? [] : [(ColourUse.Pen, PenColor)];

    /// <summary>The pen a new pad starts with: the first ink, the palette's default blue (also the app's own).</summary>
    public static readonly string DefaultPenColor = InkPalette.Inks[0].Hex;

    /// <summary>[S-24565] The drawing shown; null until the widget is first shown, which gives it one of its own.</summary>
    public string? DrawingId { get; set; }

    /// <summary>The ink colour, as <c>#RRGGBB</c>.</summary>
    public string PenColor { get; set; } = DefaultPenColor;

    /// <summary>The pen width in device-independent pixels.</summary>
    public double PenWidth { get; set; } = InkGeometry.DefaultWidth;

    /// <summary>[S-19000] The parts left out.</summary>
    [JsonConverter(typeof(PartsJsonConverter<ScratchpadPart>))]
    public List<ScratchpadPart> HiddenParts { get; set; } = [];

    /// <summary>
    /// The pen colour as something that can actually be drawn with. A colour that no longer parses
    /// — a hand-edited file, a half-typed value in settings — falls back rather than throwing on
    /// the render path.
    /// </summary>
    [JsonIgnore]
    public string EffectivePenColor
    {
        get
        {
            var normalised = HexColor.Normalise(PenColor);
            return normalised.Length > 0 ? normalised : DefaultPenColor;
        }
    }

    /// <summary>The pen width, clamped to what the pad can draw.</summary>
    [JsonIgnore]
    public double EffectivePenWidth => InkGeometry.ClampWidth(PenWidth);

    /// <summary>[S-20160] [S-20290] [S-20299] What its head remembers: where it stands, whether and how it rolls up. The title is the drawing's own ([S-24567]).</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-19006] [S-20160] The parts and the head repaired.</summary>
    public override IReadOnlyList<string> Repair() => [.. PartRules.Repair<ScratchpadPart, ScratchpadParts>(this, "scratchpad"), .. RollUps.Repair(this, "scratchpad")];

    public override WidgetConfig Clone()
    {
        return new ScratchpadConfig
        {
            DrawingId = DrawingId,
            PenColor = PenColor,
            PenWidth = PenWidth,
            HiddenParts = [.. HiddenParts ?? []],
            Head = Head.Clone(),
        };
    }
}

/// <summary>[S-19000] A part of the scratchpad's face that can be left out.</summary>
public enum ScratchpadPart
{
    /// <summary>[S-1501] The tools: the inks, the nibs, the eraser, undo and full screen.</summary>
    Tools = 0,
}

/// <summary>[S-19001] The scratchpad's part table: its tools are its controls.</summary>
public sealed class ScratchpadParts : IPartTable<ScratchpadPart>
{
    private ScratchpadParts()
    {
    }

    public static PartGroup Group(ScratchpadPart part) => part switch
    {
        ScratchpadPart.Tools => PartGroup.Controls,
    };

    public static string Name(ScratchpadPart part) => part switch
    {
        ScratchpadPart.Tools => ScratchpadStr.WidgetsC_Scratchpad_Settings_ShowTools_Label.Text(),
    };
}
