using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.AirQuality;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-11130] [S-11131] The air index's two looks and their sizes. Number: one item of the item base ([S-16957]; owner,
/// 2026-12-08: "Same anatomy as the device widgets: icon, name + detail line, big value right, bar under icon where there is
/// a share. Fixed sizes, no giant icons"): the leaf, "Air quality", the band in words, the index with its scale at its end,
/// and the index's share of its scale as the bar in the band's role. Gauge: the index on the Chart's half ring ([S-6717]) of
/// a fixed 160, the index on 28 in its bowl, the band's words centred under it: one size. Its pollutants and pollen are the
/// air facts' atom.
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

    /// <summary>The widest index the widget prints ("500 US AQI") with its band under it.</summary>
    public static readonly ReadoutText Worst = new("500", " US AQI", LineUnder: true);

    /// <summary>[S-11131] The half ring's width.</summary>
    public const double Diameter = 160;

    /// <summary>
    /// [S-12833] The gauge's parts (<see cref="FaceParts"/>): its half ring scales with its index, at 9 in its least card; its
    /// band's words give way on the way down. The Number style is an item of one fixed size: none.
    /// </summary>
    public static FaceParts? Face(AirQualityConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Style != AirQualityStyle.Gauge)
        {
            return null;
        }

        var unit = FamilyType.Unit(FamilyType.Big28).FontSize;
        return new FaceParts(FamilyType.Big28.FontSize,
        [
            new FaceRow([FacePiece.Box(Diameter, ChartRules.GaugeHeight(Diameter)), new FacePiece(0, 0, unit)]),
            new FaceRow([FacePiece.Text(FamilyType.Caption, Diameter, FamilyType.Caption.FontSize)]),
        ]);
    }

    /// <summary>[S-11131] The index's sizing.</summary>
    public static WidgetSizing Sizing(AirQualityConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Style == AirQualityStyle.Gauge)
        {
            var gauge = ChartRules.GaugeHeight(Diameter) + FamilyType.Caption.LineHeight;
            return WidgetSizing.Fixed(new((2 * FamilySpace.Inset) + Diameter, FamilySpace.ContentTop + Math.Ceiling(gauge) + FamilySpace.Inset));
        }

        // [S-11131] Number: one item tall (the item base's one face), from the least that holds the leaf, the band's start
        // and the widest index to a relaxed most.
        return ItemLayout.Face(Shape, ItemLayout.WidestLine([AirText.Band(AirQualityScale.European, AirBand.Fifth)]), EndWidth);
    }

    /// <summary>
    /// [S-11131] The kind's sizing: the gauge [S-17842] scaling down as one to where its smallest text, the band's words, reaches
    /// the legibility floor with every part drawn (WR-18, owner 2026-12-08: "generally speaking a widget should not change its
    /// layout with its size": the index, its scale and its band at every size), [S-17840] in whole cells (WR-6); the Number
    /// style its item.
    /// </summary>
    public static WidgetSizing Scaled(AirQualityConfig config)
    {
        if (Face(config) is not { } face)
        {
            return Sizing(config);
        }

        var least = face.WholeLeastBox();
        var inset = 2 * FamilySpace.Inset;
        return Sizing(config).ScalesDownTo(new SizeDip(least.Width + inset, least.Height + inset)).Whole();
    }
}
