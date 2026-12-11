namespace Themia.App.Widgets.Meters;

/// <summary>
/// [S-6300] What a meter's face draws: the reading as the item (with its graph or without) or in the gauge. Each meter widget's own view draws it on the bases; a kind only says
/// which (<c>MeterSource.Look</c>). Pure, so the sizing rules (<see cref="Themia.Core.Widgets.MeterSizing"/>) read it.
/// </summary>
public enum MeterLook
{
    /// <summary>[S-6302] The reading inside a half-circle gauge of the same share.</summary>
    Gauge = 1,


    /// <summary>
    /// [S-17190] The reading as the item base's item (owner, 2026-12-08, his pick "A: device item": "Same anatomy as the
    /// device widgets: icon, name + detail line, big value right, bar under icon where there is a share. Fixed sizes, no
    /// giant icons."): the kind's glyph, its name over one detail, the value at 28 at the end; the network's two readings
    /// two such items.
    /// </summary>
    Item = 10,

    /// <summary>
    /// [S-17603] The item (<see cref="Item"/>) with the reading's history behind it (owner, 2026-12-08: "one design should be
    /// the graph behind the widget"): the same card and item, the plot faint behind it edge to edge.
    /// </summary>
    GraphBehind = 11,

    /// <summary>
    /// [S-17603] The item (<see cref="Item"/>) with the reading's history under it ("and one design should be the graph
    /// underneath"): the item row on top as it is, the plot under it to the card's foot and edges.
    /// </summary>
    GraphUnder = 12,

    /// <summary>
    /// [S-18910] The gauge (<see cref="Gauge"/>) with the reading's history behind it (WR-76, owner 2026-12-11: "gauge base
    /// style should also have the option to have the graph behind"): the same gauge, sized as it, the plot faint behind it
    /// over the card's whole box.
    /// </summary>
    GaugeGraphBehind = 13,
}
