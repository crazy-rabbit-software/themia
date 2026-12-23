using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Sdk.Kit;

/// <summary>[S-6715] [S-18657] The two looks of a Tile, the button.</summary>
public enum TileLook
{
    /// <summary>The glyph centred with its label and state line under it; on, the whole tile is the accent.</summary>
    Tile,

    /// <summary>The glyph in a circle (the accent when on) with its label and state line under it.</summary>
    Round,
}

/// <summary>[S-6736] What a Tile says by its colours: the state of what it switches or runs.</summary>
public enum TileState
{
    /// <summary>Off, or a button at rest: the item layer's tile, the text primary.</summary>
    Off,

    /// <summary>On: the whole tile (or the round look's circle) in the accent.</summary>
    On,

    /// <summary>Asked, not answered yet: every part secondary, nothing filled.</summary>
    Unknown,

    /// <summary>Missing on this PC ([S-1940]): every part disabled.</summary>
    Unavailable,

    /// <summary>What the next click does is grave, or the last one failed (a power button armed or failed): the glyph, the text and the ring critical.</summary>
    Critical,
}

/// <summary>
/// [S-6715] The roles a Tile's parts are drawn in. <see cref="Fill"/> and <see cref="Circle"/> are the
/// accent or null; null is the item layer's own fill (a row's for the tile, a tile's for the round
/// look's circle, [S-6513]), so a tile that is not on reads as every other item on the card.
/// </summary>
public readonly record struct TileRoles(ColourRole? Fill, ColourRole? Circle, ColourRole Glyph, ColourRole Label, ColourRole State);

/// <summary>
/// [S-6715] The Tile block, for the one-readout widgets (the thirteen quick toggles, the seven power
/// buttons): the glyph centred on the Readout and Hero steps, one Body label under it 8 below, one
/// Caption state line. On is the whole tile in the accent (text and glyph on it), never a tinted
/// glyph; Round puts the glyph in a circle instead. A
/// power button's arm ring is the Tile's ring, the Chart's stroke. A part missing on this PC is drawn
/// in the disabled role, never the accent ([S-1940]).
/// </summary>
public static class TileRules
{
    /// <summary>[S-6736] A ringed glyph's share of its ring at most: the glyph stands clear of the ring's stroke.</summary>
    public const double RingShare = 0.75;

    /// <summary>[S-6736] Windows' toggle switch's track, 40 × 20 (an item's switch, <see cref="ControlsRules.SwitchWidth"/>).</summary>
    public const double SwitchWidth = 40;

    /// <summary>The label and state lines under a Tile's glyph, with the gap above them.</summary>
    public static double Below(bool label, bool state)
        => (label || state ? FamilySpace.S2 : 0) + (label ? FamilyType.Body.LineHeight : 0) + (state ? FamilyType.Caption.LineHeight : 0);

    /// <summary>
    /// [S-15740] A ringed tile's arm ring (a power button's) round its glyph of <paramref name="glyph"/>: the glyph is
    /// <see cref="RingShare"/> of the ring, so the ring stands clear of it. The ring is drawn over the glyph's box, past
    /// it on every side, never laid out: the glyph is the face's mark at its full step as every tile's, its name 8 under it
    /// (WR-7: "Keep them together"; the ring's room had stood as a band between them, a 16 glyph in a 28 mark, the name 34
    /// under a 27 glyph at 300 × 100); armed, the ring is the face's ink and the face is centred on it with its sentence.
    /// </summary>
    public static double RingAround(double glyph) => glyph > 0 && double.IsFinite(glyph) ? glyph / RingShare : 0;

    /// <summary>[S-6715] [S-6736] The roles of a tile of <paramref name="look"/> in <paramref name="state"/>.</summary>
    public static TileRoles Roles(TileLook look, TileState state) => (look, state) switch
    {
        (_, TileState.Unavailable) => new TileRoles(null, null, ColourRole.TextDisabled, ColourRole.TextDisabled, ColourRole.TextDisabled),
        (_, TileState.Unknown) => new TileRoles(null, null, ColourRole.TextSecondary, ColourRole.TextSecondary, ColourRole.TextSecondary),
        (_, TileState.Critical) => new TileRoles(null, null, ColourRole.Critical, ColourRole.Critical, ColourRole.Critical),
        (TileLook.Tile, TileState.On) => new TileRoles(ColourRole.Accent, null, ColourRole.TextOnAccent, ColourRole.TextOnAccent, ColourRole.TextOnAccentSecondary),
        (TileLook.Round, TileState.On) => new TileRoles(null, ColourRole.Accent, ColourRole.TextOnAccent, ColourRole.TextPrimary, ColourRole.TextSecondary),
        _ => new TileRoles(null, null, ColourRole.TextPrimary, ColourRole.TextPrimary, ColourRole.TextSecondary),
    };

    // ---- the free tile ([S-11882]) -----------------------------------------------------------

    /// <summary>[S-11804] The lines a tile's name may take before it is cut with its ellipsis.</summary>
    public const int NameLines = 2;

    /// <summary>
    /// [S-11882] The glyph's steps a Tile or Round tile climbs as its box grows (a round tile's circle, a
    /// ringed tile's ring): the Readout steps, then the Hero steps up to 136 ([S-6737]: a one-readout widget).
    /// </summary>
    public static IReadOnlyList<TypeStep> GlyphSteps => [FamilyType.Big28, FamilyType.Big40, FamilyType.Hero68, FamilyType.Hero96, FamilyType.Hero136];

    /// <summary>
    /// [S-11882] The room a name needs beside nothing, on <paramref name="name"/>'s step: a short name
    /// ("Wi-Fi", "Lock") on one line, as the 100-wide tile always held at Body (76 in the inset), grown
    /// with the name's step.
    /// </summary>
    public static double NameRoom(TypeStep name) => 76 * name.FontSize / FamilyType.BodySize;

    /// <summary>[S-12806] The least inset round a glyph in a box too small for the family's: 4.</summary>
    public const double TightInset = FamilySpace.S1;

    /// <summary>
    /// [S-11882] [S-11804] Where a new Tile or Round tile lands: the 28 glyph, its name on two lines and (a
    /// toggle's) the state line in the inset, on the 4 grid, at least 100: a quick toggle 116, a power
    /// button 100.
    /// </summary>
    public static double NaturalSide(bool stateLine = true)
    {
        var (name, state) = (FamilyType.Body, FamilyType.Caption);
        var needed = (2 * FamilySpace.Inset) + FamilyType.Big28.FontSize + FamilySpace.S2 + (NameLines * name.LineHeight) + (stateLine ? state.LineHeight : 0);
        return Math.Max(100, Math.Ceiling(needed / FamilySpace.S1) * FamilySpace.S1);
    }

    /// <summary>
    /// [S-11882] A new quick toggle's or power button's card: <see cref="NaturalSide"/> square (<paramref name="stateLine"/>: a
    /// toggle's, which says on or off under its name), both looks the same. What it draws in its box is <see cref="ButtonForms.Face"/>.
    /// </summary>
    public static WidgetSizing Sizing(TileLook look, bool stateLine = true) => WidgetSizing.Of(NaturalSide(stateLine), NaturalSide(stateLine));
}
