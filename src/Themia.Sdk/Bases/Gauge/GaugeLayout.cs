using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Gauge;

/// <summary>
/// [S-17861] The gauge base's layout and sizing, one rule for every widget drawn on it (owner, 2026-12-09: "if we change
/// something in the layout it should then automatically change for all the widgets because they use the base"): a half ring
/// of the track's stroke ([S-6302]) over all of the gauge's text (owner, 2026-12-09: "for gauge i like name under arc, but
/// the arc should actually go over the name as well if the space allows it", WR-33): the value at 28 with its lines under it
/// (a title, a detail, Caption) stand in its bowl on its foot, the arc's ends coming down to the last line's foot. The ring
/// is as wide as that stack takes: its top corners keep 4 inside the ring. One face scaled as one ([S-17844]: WR-7, WR-14)
/// in whole cells ([S-17840]: WR-6), every part kept down to its least ([S-17842]: WR-18), the unit at the value's size
/// ([S-17841]: WR-21). Pure.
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

    /// <summary>The least room between the text's top corners and the ring's inner edge.</summary>
    public const double Room = FamilySpace.S1;

    /// <summary>The value's line: the family's 28.</summary>
    public static double Line => FamilyType.Big28.LineHeight;

    /// <summary>A line under the value: Caption.</summary>
    public static double LineUnder => FamilyType.Caption.LineHeight;

    /// <summary>The widest value at 28 as the gauge draws it (its glyph, value and unit on one line).</summary>
    public static double ValueWidth(GaugeSpec spec) => Math.Ceiling(ReadoutRules.Width(FamilyType.Big28, spec.Drawn));

    /// <summary>The text in the bowl: the value's line and the lines under it.</summary>
    public static double Stack(GaugeSpec spec) => Line + (spec.Lines * LineUnder);

    /// <summary>The ring's box at <paramref name="diameter"/>: its upper half and half a stroke under its centre.</summary>
    public static double Height(double diameter) => ChartRules.GaugeHeight(diameter, Stroke);

    /// <summary>
    /// [S-11003] The gauge's least diameter and its natural one: the ring holds the text standing on its foot, the value's
    /// line's top corners (the widest value, the stack's height over the ring's centre) <see cref="Room"/> inside its inner
    /// edge; the lines under it are on lower, wider chords.
    /// </summary>
    public static (double Least, double Natural) Diameters(GaugeSpec spec)
    {
        var corner = Math.Sqrt(Math.Pow(ValueWidth(spec) / 2, 2) + Math.Pow(Stack(spec) - (Stroke / 2), 2));
        var least = Four(Math.Max(Floor, 2 * (corner + Room + Stroke)));
        return (least, Math.Max(least, NaturalFloor));
    }

    /// <summary>The diameter the face is drawn at, scale 1: the natural one.</summary>
    public static double Natural(GaugeSpec spec) => Diameters(spec).Natural;

    /// <summary>
    /// The width a line under the value has at scale 1: the chord at its top (the title's, the higher), less
    /// <see cref="Room"/> either side; a longer line is cut with an ellipsis.
    /// </summary>
    public static double LineWidth(GaugeSpec spec)
    {
        var inner = (Natural(spec) / 2) - Stroke - Room;
        var top = (spec.Lines * LineUnder) - (Stroke / 2);
        return Math.Floor(2 * Math.Sqrt(Math.Max(0, (inner * inner) - (top * top))));
    }

    /// <summary>[S-17844] The face at <paramref name="scale"/> of its natural: the ring's box, its text inside it.</summary>
    public static SizeDip Face(GaugeSpec spec, double scale = 1)
    {
        var diameter = Natural(spec);
        return new(diameter * scale, Height(diameter) * scale);
    }

    /// <summary>
    /// [S-17844] [S-17842] The face's least scale: where its smallest text reaches the floor (WR-14: 9 DIP; a glyph 12) with
    /// every part drawn (WR-18): the lines' Caption where it has lines, else the value at 28 and its glyph.
    /// </summary>
    public static double Least(GaugeSpec spec)
        => ScaleFloor.Least(spec.Lines > 0 ? FamilyType.Caption.FontSize : FamilyType.Big28.FontSize, spec.Worst.Lead ? FamilyType.Big28.FontSize : 0);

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
    /// [S-17842] The face's parts as a kind states them (<see cref="FaceParts"/>): the ring's box with the value at 28 and a
    /// Caption line a line inside it; at its least every part is drawn.
    /// </summary>
    public static FaceParts Parts(GaugeSpec spec)
    {
        var diameter = Natural(spec);
        List<FacePiece> pieces = [FacePiece.Box(diameter, Height(diameter)), new FacePiece(0, 0, FamilyType.Big28.FontSize)];
        for (var i = 0; i < spec.Lines; i++)
        {
            pieces.Add(new FacePiece(0, 0, FamilyType.Caption.FontSize));
        }

        return new FaceParts(FamilyType.Big28.FontSize, [new FaceRow(pieces)]);
    }

    /// <summary>A length up to the next multiple of 4, the family's scale ([S-6703]).</summary>
    private static double Four(double length) => Math.Ceiling(length / FamilySpace.S1) * FamilySpace.S1;
}
