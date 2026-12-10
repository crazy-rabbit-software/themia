using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.AirQuality;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-11130] [S-11131] The air index's two looks and their sizes. Number: one item of the item base ([S-16957]; owner,
/// 2026-12-08: "Same anatomy as the device widgets: icon, name + detail line, big value right, bar under icon where there is
/// a share. Fixed sizes, no giant icons"): the leaf, "Air quality", the band in words, the index with its scale at its end,
/// and the index's share of its scale as the bar in the band's role. Gauge: the gauge base ([S-17860]): the index and its
/// scale in the ring, the kind's name under it. Its pollutants and pollen are the air facts' atom.
/// </summary>
public static class AirLayout
{
    /// <summary>The parts the Number style's item has.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End, ItemPart.Bar];

    /// <summary>[S-11130] [S-17730] Where the index's bar lies: under the value at the item's end.</summary>
    public const ItemBarAt BarAt = ItemBarAt.Value;

    /// <summary>[S-16957] What the Number style's face draws: the parts, the index a reading at the end, its bar.</summary>
    public static ItemShape Shape { get; } = ItemShape.Of(Parts, [], reading: true, barAt: BarAt);

    /// <summary>[S-11131] [S-17180] The widest index's value block ("500 US AQI" on its one line, [S-17730]), for the least width.</summary>
    public static double EndWidth => ItemLayout.ValueWidth(Worst);

    /// <summary>[S-11130] The index as the Number style's item: the band its line, the share of its scale its bar in the band's role.</summary>
    public static Item Item(AirQualityScale scale, double index)
    {
        var band = AirQualityRules.Band(scale, index);
        var tone = AirQualityRules.Tone(band);
        var name = AirQualityStr.Online_Air_Label.Text();

        // [S-12801] The band alone: the place is the group's Header widget's to say, once.
        var words = AirText.Band(scale, band);
        var value = AirText.Index(index);
        var unit = " " + AirText.ScaleUnit(scale);
        return new Item(
            "air",
            name,
            new ItemLead(AirQualityModule.Glyph, ColourRole.TextPrimary),
            words,
            ItemEnd.Reading(value, unit),
            new ItemBar(AirQualityRules.ScalePosition(scale, index), 0, AirQualityRules.ArcRole(tone)),
            Tooltip: $"{name} · {value}{unit} · {words}");
    }

    /// <summary>[S-12813] No index: the item stays, "--", the empty track (WR-10) and why (<paramref name="why"/>; empty while not set up).</summary>
    public static Item Nothing(string why)
    {
        var name = AirQualityStr.Online_Air_Label.Text();
        return new Item("air", name, new ItemLead(AirQualityModule.Glyph, ColourRole.TextSecondary), why, ItemEnd.Reading("--", string.Empty), ItemBar.Track, Tooltip: why.Length > 0 ? $"{name} · {why}" : name);
    }

    /// <summary>The widest index the widget prints ("500 US AQI").</summary>
    public static readonly ReadoutText Worst = new("500", " US AQI");

    /// <summary>
    /// [S-6170] [S-17861] The Gauge style on the gauge base: the index and its scale, the kind's name its one line under it
    /// (no band's word, WR-36).
    /// </summary>
    public static GaugeSpec Gauge { get; } = new(Worst, Title: true);

    /// <summary>
    /// [S-6170] [S-18660] The gauge's segments on <paramref name="scale"/>: its six bands, each its sixth of the arc (the
    /// arc's share is the index's place on six equal bands, <see cref="AirQualityRules.ScalePosition"/>, so a band's segment
    /// is where its indexes stand; the open last band as wide as the one before), each in its band's colour
    /// (<see cref="AirQualityRules.ArcRole"/>: the accent, Caution, Critical), the value's arc over each in that band's
    /// colour ([S-18663], WR-43).
    /// </summary>
    public static IReadOnlyList<GaugeSegment> Bands(AirQualityScale scale)
    {
        var bands = Enum.GetValues<AirBand>();
        return [.. bands.Select(b => new GaugeSegment((int)b / (double)bands.Length, ((int)b + 1) / (double)bands.Length, AirQualityRules.ArcRole(AirQualityRules.Tone(b))))];
    }

    /// <summary>
    /// [S-12833] [S-17842] The gauge's parts (<see cref="FaceParts"/>), the gauge base's: every part kept down to its least.
    /// The Number style is an item of one fixed size: none.
    /// </summary>
    public static FaceParts? Face(AirQualityConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style == AirQualityStyle.Gauge ? GaugeLayout.Parts(Gauge) : null;
    }

    /// <summary>
    /// [S-11131] The index's sizing: the gauge the gauge base's ([S-17861]: scaled as one in whole cells, every part down to
    /// its least); the Number style one item tall (the item base's one face), from the least that holds the leaf, the band's
    /// start and the widest index to a relaxed most.
    /// </summary>
    public static WidgetSizing Sizing(AirQualityConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style == AirQualityStyle.Gauge
            ? GaugeLayout.Sizing(Gauge)
            : ItemLayout.Face(Shape, ItemLayout.WidestLine([AirText.Band(AirQualityScale.European, AirBand.Fifth)]), EndWidth);
    }
}
