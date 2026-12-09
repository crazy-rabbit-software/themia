using Themia.App.Widgets.Meters;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;


/// <summary>
/// [S-11000]..[S-11009] The sizes of a system subject's atoms and where their parts stand, on the family's
/// tokens (inset 12, header 36, the reading at 28, rows 28): one rule for the sizing a kind states and
/// the view that draws it, so the two agree. Pure.
/// <list type="bullet">
/// <item>A <b>reading</b> is the item base's item (<see cref="Item"/>): one item tall, its width the item's; the gauge its
/// own sizing.</item>
/// </list>
/// </summary>
public static class MeterSizing
{
    public const double ReadingMinWidth = 120;

    public const double ReadingNaturalWidth = 160;

    public const double ReadingMaxWidth = 320;

    /// <summary>The reading's line: the family's 28 ([S-2449]).</summary>
    public static double Line => FamilyType.Big28.LineHeight;

    /// <summary>A gauge: the largest diameter offered.</summary>
    public const double DialMax = ReadingMaxWidth - (2 * FamilySpace.Inset);

    /// <summary>The widest reading at 28 (its lead glyph, value and unit).</summary>
    public static double ReadingWidth(ReadoutText worst) => Math.Ceiling(ReadoutRules.Width(FamilyType.Big28, worst));

    /// <summary>
    /// [S-11001] A reading atom's sizing in <paramref name="look"/>, for its widest reading <paramref name="worst"/>: the item
    /// (with its graph or without), or the gauge.
    /// </summary>
    public static WidgetSizing Reading(MeterLook look, ReadoutText worst)
        => IsItem(look) ? Item(worst, look: look) : Dial(look, DialNatural(look, Identified(look, worst)), lead: true);

    /// <summary>
    /// [S-17190] A reading as the item base's item (<see cref="MeterLook.Item"/>; owner, 2026-12-08: "Fixed sizes, no giant
    /// icons"): <paramref name="items"/> List items of the device item's one size (60) from the card's top edge, the card as
    /// tall as they are (<c>KeepsHeight</c>), never narrower than its glyph, the start of its name and detail and its widest
    /// value block <paramref name="worst"/> (<see cref="ItemLayout.ValueWidth"/>, <see cref="ItemLayout.Face"/>), relaxed across: more width is room between the
    /// texts and the value.
    /// </summary>
    /// <remarks>
    /// [S-17603] With its graph (<paramref name="look"/> <see cref="MeterLook.GraphBehind"/> or <see cref="MeterLook.GraphUnder"/>):
    /// behind, the same sizing; under, the items and a plot under them (<see cref="ItemGraphs.Sizing"/>).
    /// </remarks>
    public static WidgetSizing Item(ReadoutText worst, int items = 1, MeterLook look = MeterLook.Item)
    {
        var face = ItemLayout.Face(ItemShape.Device with { Even = false }, ItemLayout.WidestLine(["000.0 GB of 000 GB"]), ItemLayout.ValueWidth(worst with { Lead = false }), items);
        return GraphAt(look) is { } at ? ItemGraphs.Sizing(face, at) : face;
    }

    /// <summary>[S-17603] Whether <paramref name="look"/> draws the reading as the item base's item (with a graph or without).</summary>
    public static bool IsItem(MeterLook look) => look is MeterLook.Item or MeterLook.GraphBehind or MeterLook.GraphUnder;

    /// <summary>[S-17603] Where <paramref name="look"/>'s graph stands; null for a look without one.</summary>
    public static ItemGraphAt? GraphAt(MeterLook look) => look switch
    {
        MeterLook.GraphBehind => ItemGraphAt.Behind,
        MeterLook.GraphUnder => ItemGraphAt.Under,
        _ => null,
    };

    /// <summary>
    /// [S-12801] The widest reading as <paramref name="look"/> draws it: with its kind's lead glyph (what it measures, so a
    /// bare "31 %" in a group says it is the processor's, the Header widget naming the group); [S-17841] its unit at the
    /// value's size on its line (WR-21, owner 2026-12-09: "the unit should be shown in the same font size as the value
    /// itself"), as the item's value block draws it.
    /// </summary>
    public static ReadoutText Identified(MeterLook look, ReadoutText worst) => worst with { Lead = true, UnitAtValue = true };

    /// <summary>
    /// [S-17844] The gauge's face with the reading in it at scale 1: <paramref name="diameter"/> wide and its half and half a
    /// stroke tall.
    /// </summary>
    public static SizeDip DialFace(MeterLook look, double diameter) => new(diameter, ChartRules.GaugeHeight(diameter));

    /// <summary>
    /// [S-17844] The diameter the gauge's face is drawn at, scale 1, for its widest reading <paramref name="worst"/>: the
    /// natural one, which holds that reading at 28 in its bowl.
    /// </summary>
    public static double DialNatural(MeterLook look, ReadoutText worst) => GaugeDiameters(worst).Natural;

    /// <summary>
    /// [S-17844] The least scale of a dial's face: where its reading at 28 (its glyph, where it leads, at 28 too) reaches the
    /// legibility floor (WR-14: 9 DIP, a glyph 12).
    /// </summary>
    public static double DialLeast(bool lead) => ScaleFloor.Least(FamilyType.Big28.FontSize, lead ? FamilyType.Big28.FontSize : 0);

    /// <summary>
    /// [S-17844] A dial's sizing (WR-7, WR-14: the dial and its reading one face, scaled as one up and down, owner 2026-11-19:
    /// "All together, scaled"): its face at <paramref name="natural"/> in the card's inset, from its least scale
    /// (<see cref="DialLeast"/>) to the widest dial (<see cref="DialMax"/>), each box up to whole cells and the most height at a
    /// width too (WR-6, <see cref="WidgetSizing.Whole"/>): the card is whole cells and the face is fitted inside it.
    /// </summary>
    private static WidgetSizing Dial(MeterLook look, double natural, bool lead)
    {
        var inset = 2 * FamilySpace.Inset;
        SizeDip Card(double diameter)
        {
            var face = DialFace(look, diameter);
            return new(face.Width + inset, face.Height + inset);
        }

        var most = Math.Max(natural, DialMax);
        return WidgetSizing.Range(Card(natural * DialLeast(lead)), Card(natural), Card(most))
            .ScalesAsOne(DialFace(look, natural))
            .Whole();
    }

    /// <summary>[S-11003] The gauge's least diameter (the reading at 28 in its bowl: 24 either side, 8 over its foot) and its natural one.</summary>
    public static (double Least, double Natural) GaugeDiameters(ReadoutText worst)
    {
        var least = Four(Math.Max(MeterPlan.GaugeFloor, Math.Max(ReadingWidth(worst) + (2 * FamilySpace.S6), 2 * (Line + FamilySpace.S2))));
        return (least, Math.Max(least, 136));
    }


    /// <summary>A length up to the next multiple of 4, the family's scale ([S-6703]).</summary>
    private static double Four(double length) => Math.Ceiling(length / FamilySpace.S1) * FamilySpace.S1;
}
