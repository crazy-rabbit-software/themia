using Themia.App.Widgets.Meters;
using Themia.Sdk;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;


/// <summary>
/// [S-11000]..[S-11009] The sizes of a system subject's atoms and where their parts stand, on the family's
/// tokens (inset 12, header 36, the reading at 28, rows 28): one rule for the sizing a kind states and
/// the view that draws it, so the two agree. Pure.
/// <list type="bullet">
/// <item>A <b>reading</b> is the item base's item (<see cref="Item"/>): one item tall, its width the item's; the gauge the
/// gauge base's (<see cref="GaugeLayout"/>, [S-17861]).</item>
/// </list>
/// </summary>
public static class MeterSizing
{
    public const double ReadingMinWidth = 120;

    public const double ReadingNaturalWidth = 160;

    public const double ReadingMaxWidth = 320;

    /// <summary>The widest reading at 28 (its lead glyph, value and unit).</summary>
    public static double ReadingWidth(ReadoutText worst) => Math.Ceiling(ReadoutRules.Width(FamilyType.Big28, worst));

    /// <summary>
    /// [S-11001] A reading atom's sizing in <paramref name="look"/>, for its widest reading <paramref name="worst"/>: the item
    /// (with its graph or without), or the gauge ([S-18910]: with its graph behind or without, one sizing).
    /// </summary>
    public static WidgetSizing Reading(MeterLook look, ReadoutText worst)
        => IsItem(look) ? Item(worst, look: look) : GaugeLayout.Sizing(Gauge(worst));

    /// <summary>
    /// [S-17860] A reading as the gauge base draws it (<see cref="MeterLook.Gauge"/>): its widest value and unit with no glyph,
    /// the kind's name under it (owner, 2026-12-09: "for gauge i like name under arc").
    /// </summary>
    public static GaugeSpec Gauge(ReadoutText worst) => new(worst with { Lead = false, UnitAtValue = true }, Title: true);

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

    /// <summary>[S-17860] [S-18910] Whether <paramref name="look"/> draws the reading on the gauge base (with its graph behind or without).</summary>
    public static bool IsGauge(MeterLook look) => look is MeterLook.Gauge or MeterLook.GaugeGraphBehind;

    /// <summary>[S-18910] Whether <paramref name="look"/> is the gauge with the reading's history behind it.</summary>
    public static bool GaugeGraphBehind(MeterLook look) => look == MeterLook.GaugeGraphBehind;

    /// <summary>[S-17603] Where <paramref name="look"/>'s item graph stands; null for a look without one (the gauge's graph is its own, <see cref="GaugeGraphBehind"/>).</summary>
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
}
