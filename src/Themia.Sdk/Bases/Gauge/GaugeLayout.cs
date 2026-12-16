using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Gauge;

/// <summary>
/// [S-17861] The gauge base's layout and sizing, one rule for every widget drawn on it (owner, 2026-12-09: "if we change
/// something in the layout it should then automatically change for all the widgets because they use the base"): an arc of
/// 240 degrees of the track's stroke ([S-6302]), open 120 at its foot (owner, 2026-12-09, WR-36: "i like the 240 deg one.
/// the text should be more centered though"), round its text: the value at 28 and at most one line under it (Caption, the
/// kind's name) are one block centred on the ring's centre, every corner of it inside the ring's inner edge. The ring is as
/// wide as that block takes. One face scaled as one ([S-17844]: WR-7, WR-14) in whole cells ([S-17840]: WR-6), every part
/// kept down to its least ([S-17842]: WR-18), the unit at the value's size ([S-17841]: WR-21). Pure.
/// </summary>
public static class GaugeLayout
{
    /// <summary>The least gauge drawn at scale 1.</summary>
    public const double Floor = FamilyShape.IconHuge;

    /// <summary>The natural diameter's least: a gauge drawn for a short reading is never under it.</summary>
    public const double NaturalFloor = 136;

    /// <summary>The widest gauge a card grows to (a 320 card less its insets).</summary>
    public const double Most = 320 - (2 * FamilySpace.Inset);

    /// <summary>The ring's stroke at scale 1: the family's track (a meter's bar, 4).</summary>
    public const double Stroke = FamilyShape.Track;

    /// <summary>The least room between the text's corners and the ring's inner edge.</summary>
    public const double Room = FamilySpace.S1;

    /// <summary>Where the arc starts, in degrees clockwise from three o'clock: lower left, 60 under nine o'clock.</summary>
    public const double Start = 150;

    /// <summary>How far the arc sweeps: 240 degrees, open 120 at its foot.</summary>
    public const double Sweep = 240;

    /// <summary>[S-18661] The gap between two segments of the track at scale 1, rounded to whole device pixels where drawn: the family's stroke, 2.</summary>
    public const double Gap = FamilyShape.Stroke;

    /// <summary>
    /// [S-18661] How strong a coloured segment's colour stands on the track (an opacity on its role's brush): the scale reads
    /// without shouting, the value arc in the full colour is the loud part.
    /// </summary>
    public const double SegmentTone = 0.4;

    /// <summary>The value's line: the family's 28.</summary>
    public static double Line => FamilyType.Big28.LineHeight;

    /// <summary>The line under the value: Caption.</summary>
    public static double LineUnder => FamilyType.Caption.LineHeight;

    /// <summary>The widest value at 28 as the gauge draws it (its glyph, value and unit on one line).</summary>
    public static double ValueWidth(GaugeSpec spec) => Math.Ceiling(ReadoutRules.Width(FamilyType.Big28, spec.Drawn));

    /// <summary>The text block: the value's line and the line under it.</summary>
    public static double Stack(GaugeSpec spec) => Line + (spec.Lines * LineUnder);

    /// <summary>The angle of <paramref name="share"/> (0..1, held there; not finite is 0) on the ring, clockwise from three o'clock.</summary>
    public static double Angle(double share) => Start + ((double.IsFinite(share) ? Math.Clamp(share, 0, 1) : 0) * Sweep);

    /// <summary>
    /// The ring's box at <paramref name="diameter"/>: its whole width, and from its top down to the arc's two ends' feet,
    /// half the radius under the centre and the stroke's half (the round caps inside).
    /// </summary>
    public static double Height(double diameter) => (0.75 * (diameter - Stroke)) + Stroke;

    /// <summary>
    /// [S-11003] The gauge's least diameter and its natural one: the text block centred on the ring's centre, its corners
    /// (the widest value's, the block's half height over the centre) <see cref="Room"/> inside the ring's inner edge; the
    /// line under the value is cut to the chord at the block's foot (<see cref="LineWidth"/>).
    /// </summary>
    public static (double Least, double Natural) Diameters(GaugeSpec spec)
    {
        var corner = Math.Sqrt(Math.Pow(ValueWidth(spec) / 2, 2) + Math.Pow(Stack(spec) / 2, 2));
        var least = Four(Math.Max(Floor, 2 * (corner + Room + Stroke)));
        return (least, Math.Max(least, NaturalFloor));
    }

    /// <summary>The diameter the face is drawn at, scale 1: the natural one.</summary>
    public static double Natural(GaugeSpec spec) => Diameters(spec).Natural;

    /// <summary>[S-17861] Where the text block's top stands in the face at scale 1: the block centred on the ring's centre.</summary>
    public static double TextTop(GaugeSpec spec) => (Natural(spec) - Stack(spec)) / 2;

    /// <summary>
    /// The width the line under the value has at scale 1: the chord at the block's foot, less <see cref="Room"/> either side;
    /// a longer line is cut with an ellipsis.
    /// </summary>
    public static double LineWidth(GaugeSpec spec)
    {
        var inner = (Natural(spec) / 2) - Stroke - Room;
        var foot = Stack(spec) / 2;
        return Math.Floor(2 * Math.Sqrt(Math.Max(0, (inner * inner) - (foot * foot))));
    }

    /// <summary>[S-17844] The face at <paramref name="scale"/> of its natural: the ring's box, its text inside it.</summary>
    public static SizeDip Face(GaugeSpec spec, double scale = 1)
    {
        var diameter = Natural(spec);
        var height = spec.Controls > 0 ? Math.Max(Height(diameter), ControlsTop(spec) + ItemControls.Square) : Height(diameter);
        return new(diameter * scale, height * scale);
    }

    /// <summary>
    /// [S-18694] Where the controls' line stands at scale 1 (its top): 4 under the text block inside the arc's open foot when its
    /// squares fit the ring's inner chord at its foot (<see cref="Room"/> either side), else 4 under the ring; the face then that
    /// much taller (<see cref="Face"/>).
    /// </summary>
    public static double ControlsTop(GaugeSpec spec)
    {
        var diameter = Natural(spec);
        var inside = TextTop(spec) + Stack(spec) + FamilySpace.S1;
        var inner = (diameter / 2) - Stroke - Room;
        var foot = inside + ItemControls.Square - (diameter / 2);
        var chord = 2 * Math.Sqrt(Math.Max(0, (inner * inner) - (foot * foot)));
        return ItemControls.Width(spec.Controls) <= chord ? inside : Height(diameter) + FamilySpace.S1;
    }

    /// <summary>
    /// [S-17844] [S-19680] The face's least scale (WR-99, owner 2026-12-16: "also allow the gauge base widgets to be made
    /// smaller"): where its value is still read, the value at 28 at the floor (WR-14: 9 DIP) and its glyph at 12; the line under
    /// it is not drawn under its own floor (<see cref="Titled"/>). [S-18694] A gauge with controls keeps them at every size:
    /// its least stays where its smallest text (its Caption line where it has one) and its controls' 16 glyphs reach the
    /// floor, 0.75.
    /// </summary>
    public static double Least(GaugeSpec spec)
        => spec.Controls > 0
            ? ScaleFloor.Least(spec.Lines > 0 ? FamilyType.Caption.FontSize : FamilyType.Big28.FontSize, FamilyShape.Icon)
            : ScaleFloor.Least(FamilyType.Big28.FontSize, spec.Worst.Lead ? FamilyType.Big28.FontSize : 0);

    /// <summary>
    /// [S-19680] The scale a room of <paramref name="width"/> × <paramref name="height"/> (the face's room, inside the card's
    /// insets) draws the face at: the face inks its whole box, so its width or its height stops it, whichever first.
    /// </summary>
    public static double Scale(GaugeSpec spec, double width, double height)
    {
        var face = Face(spec);
        var scale = Math.Min(width / face.Width, height / face.Height);
        return double.IsFinite(scale) ? Math.Max(0, scale) : 0;
    }

    /// <summary>[S-19680] Whether a text of <paramref name="size"/> DIP at the face's own size is drawn with the face at <paramref name="scale"/>: at the floor (WR-14: 9) or over it.</summary>
    public static bool Draws(double size, double scale) => size * scale >= ScaleFloor.Text - FaceFloor.Hair;

    /// <summary>
    /// [S-19680] Whether the line under the value is drawn with the face at <paramref name="scale"/>: where the spec has one and
    /// it is at least 9 DIP itself. Under that the value alone stands centred in the ring (<see cref="TextTop(GaugeSpec, bool)"/>).
    /// </summary>
    public static bool Titled(GaugeSpec spec, double scale) => spec.Title && Draws(FamilyType.Caption.FontSize, scale);

    /// <summary>[S-19680] Where the text block's top stands at scale 1, the line under the value drawn or not: the block drawn centred on the ring's centre.</summary>
    public static double TextTop(GaugeSpec spec, bool titled) => (Natural(spec) - Line - (titled ? LineUnder : 0)) / 2;

    /// <summary>
    /// [S-17844] [S-17840] The gauge's sizing: its face in the card's inset at its natural, from its least scale to the widest
    /// gauge (<see cref="Most"/>), scaled as one (its height follows its width) and every box whole cells.
    /// </summary>
    public static WidgetSizing Sizing(GaugeSpec spec)
    {
        var natural = Natural(spec);
        var inset = 2 * FamilySpace.Inset;
        SizeDip Card(double scale)
        {
            var face = Face(spec, scale);
            return new(face.Width + inset, face.Height + inset);
        }

        return WidgetSizing.Range(Card(Least(spec)), Card(1), Card(Math.Max(natural, Most) / natural))
            .ScalesAsOne(Face(spec))
            .Whole();
    }

    /// <summary>
    /// [S-17842] [S-19680] The face's parts as a kind states them (<see cref="FaceParts"/>): the ring's box with the value at 28
    /// and its Caption line inside it, the line giving way under its floor (<see cref="Titled"/>).
    /// </summary>
    public static FaceParts Parts(GaugeSpec spec)
    {
        var diameter = Natural(spec);
        List<FacePiece> pieces = [FacePiece.Box(diameter, Face(spec).Height), new FacePiece(0, 0, FamilyType.Big28.FontSize)];
        if (spec.Lines > 0)
        {
            pieces.Add(new FacePiece(0, 0, FamilyType.Caption.FontSize));
        }

        return new FaceParts(FamilyType.Big28.FontSize, [new FaceRow(pieces)]);
    }

    /// <summary>A length up to the next multiple of 4, the family's scale ([S-6703]).</summary>
    private static double Four(double length) => Math.Ceiling(length / FamilySpace.S1) * FamilySpace.S1;
}
