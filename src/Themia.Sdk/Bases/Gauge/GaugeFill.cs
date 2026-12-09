using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Gauge;

/// <summary>
/// [S-17860] What fills the gauge base (owner, 2026-12-09: "gauge style should be its own base"): the arc's share of its
/// sweep, the value with its unit and a title and a detail line under it, all in the arc's bowl, the colour roles. Each part is optional
/// (WR-29: "individual components can be used or left out but ... it still looks very similar"): a widget maps its reading
/// to this and builds no layout of its own.
/// </summary>
/// <param name="Share">The arc's share of the sweep, 0..1; null: the empty track (no reading, WR-10).</param>
/// <param name="Value">The figure in the bowl ("31", "--").</param>
/// <param name="Unit">Its unit with its space ("%", " EAQI"), drawn at the value's size ([S-17841]); empty for none.</param>
/// <param name="Glyph">The kind's glyph before the value; null for none.</param>
/// <param name="Title">A title line under the value (the kind's name, [S-17860]); null for none.</param>
/// <param name="Detail">A detail line under the title (the air index's band); null for none.</param>
/// <param name="Role">The arc's role (the accent, Caution, Critical, a band's).</param>
/// <param name="ValueRole">The value's role (the primary, the disabled one without a reading, a band's tone).</param>
/// <param name="GlyphRole">The glyph's role (the secondary, Caution or Critical under pressure).</param>
/// <param name="Aside">[S-11914] A word beside the value (a moment's time while the value stands at it); null for none.</param>
public sealed record GaugeFill(
    double? Share,
    string Value,
    string Unit = "",
    string? Glyph = null,
    string? Title = null,
    string? Detail = null,
    ColourRole Role = ColourRole.Accent,
    ColourRole ValueRole = ColourRole.TextPrimary,
    ColourRole GlyphRole = ColourRole.TextSecondary,
    string? Aside = null)
{
    /// <summary>The arc's share as drawn: 0..1, none (NaN, null) the empty track.</summary>
    public double Sweep => Share is { } share && double.IsFinite(share) ? Math.Clamp(share, 0, 1) : 0;
}

/// <summary>
/// [S-17861] What a widget's gauge holds at its widest, for its sizing: its widest value and unit (<see cref="Worst"/>, its
/// <see cref="ReadoutText.Lead"/> the glyph before it) and whether a title or a detail line stands under it.
/// </summary>
public readonly record struct GaugeSpec(ReadoutText Worst, bool Title = false, bool Detail = false)
{
    /// <summary>The lines under the value.</summary>
    public int Lines => (Title ? 1 : 0) + (Detail ? 1 : 0);

    /// <summary>[S-17841] The widest reading as the gauge draws it: its unit on the value's line at the value's size.</summary>
    public ReadoutText Drawn => Worst with { UnitAtValue = true };
}
