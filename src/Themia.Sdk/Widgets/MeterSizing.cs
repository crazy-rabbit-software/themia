using Themia.App.Widgets.Meters;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-11004] The battery picture of a reading atom: its body's height (its width twice that, the cap beside it).</summary>
public readonly record struct BatteryBody(double Height)
{
    public double Width => 2 * Height;
}

/// <summary>
/// [S-11000]..[S-11009] The sizes of a system subject's atoms and where their parts stand, on the family's
/// tokens (inset 12, header 36, the reading at 28, rows 28): one rule for the sizing a kind states and
/// the view that draws it, so the two agree. Pure.
/// <list type="bullet">
/// <item>A <b>reading</b> is the item base's item (<see cref="Item"/>): one item tall, its width the item's; its other
/// drawings (a gauge, a ring, a bar row, the battery, the signal bars) each their own sizing.</item>
/// </list>
/// </summary>
public static class MeterSizing
{
    public const double ReadingMinWidth = 120;

    public const double ReadingNaturalWidth = 160;

    public const double ReadingMaxWidth = 320;

    /// <summary>The reading's line: the family's 28 ([S-2449]).</summary>
    public static double Line => FamilyType.Big28.LineHeight;

    /// <summary>Where a part under the reading starts: the reading's line, then 8.</summary>
    public static double PartTop => Line + FamilySpace.S2;

    /// <summary>A gauge, a ring: the smallest and largest diameters offered.</summary>
    public const double DialMax = ReadingMaxWidth - (2 * FamilySpace.Inset);

    /// <summary>The battery's body: least, natural and most height.</summary>
    public const double BodyMin = 24;

    public const double BodyNatural = 40;

    public const double BodyMax = 64;

    /// <summary>The signal bars' box: least, natural and most height.</summary>
    public const double SignalMin = 24;

    public const double SignalNatural = 32;

    public const double SignalMax = 48;

    /// <summary>The battery's terminal cap's width.</summary>
    public const double Cap = FamilySpace.S1;

    /// <summary>The widest reading at 28 (its lead glyph, value and unit).</summary>
    public static double ReadingWidth(ReadoutText worst) => Math.Ceiling(ReadoutRules.Width(FamilyType.Big28, worst));

    /// <summary>[S-11001] The width range of a reading whose content is <paramref name="content"/> wide at least.</summary>
    private static (double Min, double Natural, double Max) Widths(double content, double natural = 0)
    {
        var least = Math.Max(ReadingMinWidth, Four(content + (2 * FamilySpace.Inset)));
        var start = Math.Max(least, Math.Max(ReadingNaturalWidth, natural));
        return (least, start, Math.Max(start, ReadingMaxWidth));
    }

    /// <summary>
    /// [S-11001] A reading atom's sizing in <paramref name="look"/>, for its widest reading
    /// <paramref name="worst"/>; <paramref name="rows"/>: the bar rows a <see cref="MeterLook.Rows"/> reading draws.
    /// </summary>
    public static WidgetSizing Reading(MeterLook look, ReadoutText worst, int rows = 1)
    {
        if (IsItem(look))
        {
            return Item(worst, look: look);
        }

        // [S-17100] A reading scales as one with its drawing (a dial, the battery, the bars): its height follows its width;
        // [S-17101] its bar rows are as many as it states, so the Rows look is as tall as they are.
        var sizing = Stated(look, worst, rows);
        return look == MeterLook.Rows ? sizing with { KeepsHeight = true } : sizing.Room == StretchRoom.Face ? sizing : sizing.ScalesAsOne();
    }

    private static WidgetSizing Stated(MeterLook look, ReadoutText worst, int rows)
    {
        worst = Identified(look, worst);
        var reading = ReadingWidth(worst);
        var top = FamilySpace.ContentTop;
        var foot = FamilySpace.Inset;

        switch (look)
        {
            case MeterLook.Gauge or MeterLook.Ring:
                return Dial(look, DialNatural(look, worst), worst.Lead);

            case MeterLook.Rows:
            {
                // [S-11001] The bar row keeps its meter between its two figures only from 240 wide. [S-15748] As tall as what
                // it draws (WR-1, WR-5): the reading's head, then its rows touching, to the last row's foot; no inset under the
                // rows, which carry their own. [S-17843] The head and the rows whole cells (WR-6, WR-11).
                var h = RowsHead + (Math.Max(1, rows) * RowHeight);
                return WidgetSizing.Range(new(240, h), new(280, h), new(480, h));
            }

            case MeterLook.Battery:
            {
                double Height(double body) => top + PartTop + body + foot;
                double Width(double body) => Math.Max(ReadingMinWidth, Four(Math.Max(reading, (2 * body) + Cap) + (2 * FamilySpace.Inset)));
                return WidgetSizing.Range(
                    new(Width(BodyMin), Height(BodyMin)),
                    new(Math.Max(ReadingNaturalWidth, Width(BodyNatural)), Height(BodyNatural)),
                    new(Math.Max(ReadingMaxWidth, Width(BodyMax)), Height(BodyMax)));
            }

            case MeterLook.Signal:
            {
                double Height(double box) => top + PartTop + box + foot;
                var w = Widths(Math.Max(reading, Math.Round(SignalMax * MeterPlan.SignalAspect)));
                return WidgetSizing.Range(new(w.Min, Height(SignalMin)), new(w.Natural, Height(SignalNatural)), new(w.Max, Height(SignalMax)));
            }

            default:
            {
                // A reading alone on its line.
                var w = Widths(reading);
                var h = top + Line + foot;
                return WidgetSizing.Range(new(w.Min, h), new(w.Natural, h), new(w.Max, h));
            }
        }
    }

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
    /// [S-12801] Whether a reading in <paramref name="look"/> leads with a glyph: its kind's (what it measures, so a bare
    /// "31 %" in a group says it is the processor's, the Header widget naming the group), the battery's level, the
    /// network items' arrows; not where the look draws the charge itself (the battery's body, the ring).
    /// </summary>
    public static bool Leads(MeterLook look) => look is not (MeterLook.Battery or MeterLook.Ring);

    /// <summary>
    /// [S-12801] The widest reading as <paramref name="look"/> draws it: with its lead glyph where it <see cref="Leads"/>;
    /// [S-17841] its unit at the value's size on its line (WR-21, owner 2026-12-09: "the unit should be shown in the same font
    /// size as the value itself"), as the item's value block draws it.
    /// </summary>
    public static ReadoutText Identified(MeterLook look, ReadoutText worst) => worst with { Lead = Leads(look), UnitAtValue = true };

    /// <summary>
    /// [S-17843] The Rows look's head: the card's top, the reading's line from its first ink to its foot, up to whole cells
    /// (WR-6), so the rows under it stand on whole cells too.
    /// </summary>
    public static double RowsHead => ItemGrid.Default().Whole(FamilySpace.ContentTop + Line - LineInk.Of(FamilyType.Big28).Over);

    /// <summary>[S-17843] One bar row of the Rows look: the family's row in whole cells, the one height of every such row (WR-11).</summary>
    public static double RowHeight => ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default());

    /// <summary>
    /// [S-17844] A dial's face (the gauge or the ring with the reading in it) at scale 1: <paramref name="diameter"/> wide and
    /// as tall as its look draws it (the gauge its half and half a stroke, the ring its diameter).
    /// </summary>
    public static SizeDip DialFace(MeterLook look, double diameter)
        => new(diameter, look == MeterLook.Gauge ? ChartRules.GaugeHeight(diameter) : diameter);

    /// <summary>
    /// [S-17844] The diameter a dial's face is drawn at, scale 1, in <paramref name="look"/> for its widest reading
    /// <paramref name="worst"/>: the natural one, which holds that reading at 28 in its bowl or hole.
    /// </summary>
    public static double DialNatural(MeterLook look, ReadoutText worst)
        => look == MeterLook.Gauge ? GaugeDiameters(worst).Natural : RingDiameters(worst).Natural;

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

    /// <summary>[S-11003] The ring's least diameter (the reading at 28 in its hole, [S-6717]) and its natural one.</summary>
    public static (double Least, double Natural) RingDiameters(ReadoutText worst)
    {
        var least = Four(Math.Max(MeterPlan.GaugeFloor, Math.Max((ReadingWidth(worst) / 0.75) + (2 * FamilyShape.Stroke), (2 * Line) + (2 * FamilyShape.Stroke))));
        return (least, Math.Max(least, 104));
    }

    /// <summary>A length up to the next multiple of 4, the family's scale ([S-6703]).</summary>
    private static double Four(double length) => Math.Ceiling(length / FamilySpace.S1) * FamilySpace.S1;

    /// <summary>[S-11003] The gauge in a content box: as wide as it is, while its half fits the height.</summary>
    public static double GaugeIn(double width, double height)
        => Math.Max(0, Math.Floor(Math.Min(width, 2 * (height - (FamilyShape.Stroke / 2)))));

    /// <summary>[S-11003] The ring in a content box: its short side.</summary>
    public static double RingIn(double width, double height) => Math.Max(0, Math.Floor(Math.Min(width, height)));

    /// <summary>[S-11004] The battery under the reading in a content box: as tall as the room under the reading, while twice that and its cap fit the width.</summary>
    public static BatteryBody BatteryIn(double width, double height)
        => new(Math.Clamp(Math.Floor(Math.Min(height - PartTop, (width - Cap) / 2)), 0, BodyMax));

    /// <summary>[S-11004] The signal bars' box height under the reading in a content box.</summary>
    public static double SignalIn(double width, double height)
        => Math.Clamp(Math.Floor(Math.Min(height - PartTop, width / MeterPlan.SignalAspect)), 0, SignalMax);
}
