using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Gauge;

/// <summary>
/// [S-17860] What fills the gauge base (owner, 2026-12-09: "gauge style should be its own base"): the arc's share of its
/// sweep, the value with its unit and at most one line under it (the kind's name; owner, 2026-12-09, WR-36: "there should
/// not be a second text line like the air quality uses for the "Fair" word"), the colour roles and the arc's optional
/// segments ([S-18660]). Each part is optional (WR-29: "individual components can be used or left out but ... it still
/// looks very similar"): a widget maps its reading to this and builds no layout of its own.
/// </summary>
/// <param name="Share">The arc's share of the sweep, 0..1; null: the empty track (no reading, WR-10).</param>
/// <param name="Value">The figure in the ring ("31", "--").</param>
/// <param name="Unit">Its unit with its space ("%", " EAQI"), drawn at the value's size ([S-17841]); empty for none.</param>
/// <param name="Glyph">The kind's glyph before the value; null for none.</param>
/// <param name="Title">The line under the value (the kind's name, [S-17860]); null for none.</param>
/// <param name="Segments">
/// [S-18660] The track's segments, in order, none overlapping, inside 0..1 (<see cref="GaugeSegments.Checked"/>); null or
/// empty: the plain track.
/// </param>
/// <param name="Role">
/// [S-18663] The value arc's role where the widget states one (a thing not here: the disabled role; a kind's own pressure
/// without segments); null: each stretch of the value in its own segment's colour, the accent on a neutral one or without
/// segments (<see cref="GaugeSegments.Value"/>).
/// </param>
/// <param name="ValueRole">
/// The value's role where the widget states one for a reason of its own (the disabled role for a reading not there, a paused
/// stopwatch's secondary, an elapsed countdown's Critical); null: the gauge's rule (<see cref="ValueColour"/>).
/// </param>
/// <param name="GlyphRole">The glyph's role (the secondary, Caution or Critical under pressure).</param>
/// <param name="Aside">[S-11914] A word beside the value (a moment's time while the value stands at it); null for none.</param>
public sealed record GaugeFill(
    double? Share,
    string Value,
    string Unit = "",
    string? Glyph = null,
    string? Title = null,
    IReadOnlyList<GaugeSegment>? Segments = null,
    ColourRole? Role = null,
    ColourRole? ValueRole = null,
    ColourRole GlyphRole = ColourRole.TextSecondary,
    string? Aside = null)
{
    /// <summary>[S-20720] The kind's glyph, drawn in the arc where its value stands outside it, and alone where not even its figure is legible; null: <see cref="Glyph"/>.</summary>
    public string? Mark { get => field ?? Glyph; init; }

    /// <summary>[S-20728] Whether the line under the value is the user's own text (a countdown's name), of any length: it may be cut where no size shows it whole.</summary>
    public bool Own { get; init; }

    /// <summary>[S-20727] The value's first unit alone, shown where the whole one is not legible ("24" of "24:10", "1h" of "1:02:03"); null: its figure (<see cref="GaugeForms.Figure"/>).</summary>
    public string Short { get => field ?? GaugeForms.Figure(Value); init; }

    /// <summary>[S-18660] The segments as given, checked: a list out of order or overlapping is the widget's bug and throws.</summary>
    public IReadOnlyList<GaugeSegment> Segments { get; init; } = GaugeSegments.Checked(Segments);

    /// <summary>
    /// [S-19681] The value's role as drawn (WR-100): the one the widget states, else the warning colour of the segment its
    /// reading stands in, else the plain text colour (<see cref="GaugeSegments.TextRole"/>).
    /// </summary>
    public ColourRole ValueColour => ValueRole ?? GaugeSegments.TextRole(Segments, Share, Role);

    /// <summary>The arc's share as drawn: 0..1, none (NaN, null) the empty track.</summary>
    public double Sweep => Share is { } share && double.IsFinite(share) ? Math.Clamp(share, 0, 1) : 0;
}

/// <summary>
/// [S-17861] What a widget's gauge holds at its widest, for its sizing: its widest value and unit (<see cref="Worst"/>, its
/// <see cref="ReadoutText.Lead"/> the glyph before it) and whether the line under it (the title) stands there.
/// </summary>
/// <param name="Controls">[S-18694] The most controls the gauge shows under its name (icon squares); 0 for none.</param>
public readonly record struct GaugeSpec(ReadoutText Worst, bool Title = false, int Controls = 0)
{
    /// <summary>The lines under the value: one at most.</summary>
    public int Lines => Title ? 1 : 0;

    /// <summary>
    /// [S-19407] Its glyph and value held to <see cref="Worst"/>'s box (WR-15): a figure shorter than the widest is padded at its
    /// start, so neither moves as the reading runs ("0 %" to "12 %"); false sizes the line by what it shows.
    /// </summary>
    public bool Held { get; init; }

    /// <summary>[S-17841] The widest reading as the gauge draws it: its unit on the value's line at the value's size.</summary>
    public ReadoutText Drawn => Worst with { UnitAtValue = true };
}
