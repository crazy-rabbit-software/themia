using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Gauge;

/// <summary>
/// [S-17861] The gauge base's layout and sizing, one rule for every widget drawn on it (owner, 2026-12-09: "if we change
/// something in the layout it should then automatically change for all the widgets because they use the base"): the
/// Chart block's half ring ([S-6302]) with the value at 28 in its bowl and its lines (a title, a detail) under it, Caption, one
/// face scaled as one ([S-17844]: WR-7, WR-14) in whole cells ([S-17840]: WR-6), every part kept down to its least
/// ([S-17842]: WR-18), the unit at the value's size ([S-17841]: WR-21). Pure.
/// </summary>
public static class GaugeLayout
{
    /// <summary>The least gauge drawn at scale 1.</summary>
    public const double Floor = FamilyShape.IconHuge;

    /// <summary>The natural diameter's least: a gauge drawn for a short reading is never under it.</summary>
    public const double NaturalFloor = 136;

    /// <summary>The widest gauge a card grows to (a 320 card less its insets).</summary>
    public const double Most = 320 - (2 * FamilySpace.Inset);

    /// <summary>The value's line: the family's 28.</summary>
    public static double Line => FamilyType.Big28.LineHeight;

    /// <summary>A line under the arc: Caption.</summary>
    public static double LineUnder => FamilyType.Caption.LineHeight;

    /// <summary>The widest value at 28 as the gauge draws it (its glyph, value and unit on one line).</summary>
    public static double ValueWidth(GaugeSpec spec) => Math.Ceiling(ReadoutRules.Width(FamilyType.Big28, spec.Drawn));

    /// <summary>
    /// [S-11003] The gauge's least diameter (the value at 28 in its bowl: 24 either side, 8 over its foot) and its natural one.
    /// </summary>
    public static (double Least, double Natural) Diameters(GaugeSpec spec)
    {
        var least = Four(Math.Max(Floor, Math.Max(ValueWidth(spec) + (2 * FamilySpace.S6), 2 * (Line + FamilySpace.S2))));
        return (least, Math.Max(least, NaturalFloor));
    }

    /// <summary>The diameter the face is drawn at, scale 1: the natural one.</summary>
    public static double Natural(GaugeSpec spec) => Diameters(spec).Natural;

    /// <summary>
    /// [S-17844] The face at <paramref name="scale"/> of its natural: the half ring (its half and half a stroke tall) and the
    /// lines under it.
    /// </summary>
    public static SizeDip Face(GaugeSpec spec, double scale = 1)
    {
        var diameter = Natural(spec) * scale;
        return new(diameter, ChartRules.GaugeHeight(diameter) + (spec.Lines * LineUnder * scale));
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
    /// [S-17842] The face's parts as a kind states them (<see cref="FaceParts"/>): the arc with the value in its bowl, the
    /// lines under it at Caption; at its least every part is drawn.
    /// </summary>
    public static FaceParts Parts(GaugeSpec spec)
    {
        var diameter = Natural(spec);
        List<FaceRow> rows = [new FaceRow([FacePiece.Box(diameter, ChartRules.GaugeHeight(diameter)), new FacePiece(0, 0, FamilyType.Big28.FontSize)])];
        for (var i = 0; i < spec.Lines; i++)
        {
            rows.Add(new FaceRow([FacePiece.Text(FamilyType.Caption, diameter, FamilyType.Caption.FontSize)]));
        }

        return new FaceParts(FamilyType.Big28.FontSize, rows);
    }

    /// <summary>A length up to the next multiple of 4, the family's scale ([S-6703]).</summary>
    private static double Four(double length) => Math.Ceiling(length / FamilySpace.S1) * FamilySpace.S1;
}
