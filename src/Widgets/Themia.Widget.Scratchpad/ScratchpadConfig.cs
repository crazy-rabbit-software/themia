using System.Text.Json.Serialization;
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
/// A pad to draw on, kept as strokes rather than as a picture.
/// <para>
/// <b>Why geometry and not a bitmap.</b> The original web widget serialised the canvas to a base64
/// PNG and put that string in its config. Here that would be wrong three times over. The state file
/// is a single document written atomically by one writer, so a few hundred kilobytes of base64
/// would be rewritten in full every time <i>any</i> widget anywhere saved — dragging a clock would
/// rewrite the sketch. A bitmap is also fixed to the size it was captured at, so every resize
/// resamples it and the drawing goes soft, while strokes are redrawn at whatever size the widget
/// now is and stay crisp. And strokes can be undone, erased individually and inspected in the file;
/// a PNG can only be replaced.
/// </para>
/// <para>
/// The <i>path</i> is normalised to the unit square of the pad it was drawn on, whose proportions
/// and width are kept beside it (<see cref="Shape"/>, <see cref="Across"/>), so it is shown as large as it was made, smaller where
/// the card is too small for it and never stretched; the pen <i>width</i> is in pixels.
/// </para>
/// </summary>
public sealed class ScratchpadConfig : WidgetConfig, IHeaded, IHasParts<ScratchpadPart>
{
    /// <summary>The pen a new pad starts with: the first ink, the palette's default blue (also the app's own).</summary>
    public static readonly string DefaultPenColor = InkPalette.Inks[0].Hex;


    /// <summary>The drawing, oldest stroke first. Drawing order is paint order.</summary>
    public List<InkStroke> Strokes { get; set; } = [];

    /// <summary>[S-21713] The width over the height of the pad the drawing's unit square is; 0: a new pad's.</summary>
    public double Shape { get; set; }

    /// <summary>[S-21713] How wide that pad was, in DIPs, so the drawing is never shown larger than it was made; 0: not kept (<see cref="PadFrame.Made"/>).</summary>
    public double Across { get; set; }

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

    /// <summary>[S-20160] [S-20290] [S-20299] What its head remembers: where it stands, whether and how it rolls up, the user's name for the pad.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-19006] [S-20160] The parts and the head repaired.</summary>
    public override IReadOnlyList<string> Repair() => [.. PartRules.Repair<ScratchpadPart, ScratchpadParts>(this, "scratchpad"), .. RollUps.Repair(this, "scratchpad")];

    public override WidgetConfig Clone()
    {
        var copy = new ScratchpadConfig
        {
            Shape = Shape,
            Across = Across,
            PenColor = PenColor,
            PenWidth = PenWidth,
            HiddenParts = [.. HiddenParts ?? []],
            Head = Head.Clone(),
        };

        // A deep copy: a duplicated pad must not share a stroke list with the one it came from, or
        // drawing on one would draw on both.
        foreach (var stroke in Strokes)
        {
            copy.Strokes.Add(stroke.Clone());
        }

        return copy;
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
