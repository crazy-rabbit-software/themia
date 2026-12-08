namespace Themia.App.Widgets.Meters;

/// <summary>
/// [S-6300] What a meter's face draws: the reading in one of its drawings, or beside it the kind's items as rows. The shared <c>MeterView</c> lays each out; a kind only says which
/// (<c>MeterPart.Look</c>). Pure, so the sizing rules (<see cref="Themia.Core.Widgets.MeterSizing"/>) read it.
/// </summary>
public enum MeterLook
{
    /// <summary>[S-6302] The reading inside a half-circle gauge of the same share.</summary>
    Gauge = 1,

    /// <summary>[S-6304] A labelled bar row per item (<c>MeterPart.WatchItems</c>).</summary>
    Rows = 3,

    /// <summary>[S-6262] A battery filled to the reading, the figure over it.</summary>
    Battery = 6,

    /// <summary>[S-6266] A ring filled to the reading, the figure inside it.</summary>
    Ring = 7,

    /// <summary>[S-6263] Signal bars by the reading's latency, the figure over them.</summary>
    Signal = 8,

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
}
