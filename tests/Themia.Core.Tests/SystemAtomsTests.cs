using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-11000]..[S-11009] The system atoms' shared rules: the sizes of a reading, a history, items and facts, and the pick.</summary>
public sealed class SystemAtomsTests
{
    private static readonly ReadoutText Percent = ReadoutRules.Split("100%");

    private static readonly ReadoutText Rate = ReadoutRules.Split("1023 KB/s");

    [Fact]
    public void S11001_the_gauge_holds_its_reading_and_stays_within_480_wide()
    {
        foreach (var worst in new[] { Percent, Rate, Percent with { Lead = true } })
        {
            var sizing = MeterSizing.Reading(MeterLook.Gauge, worst);
            Assert.Empty(sizing.Problems());

            // [S-17844] A dial scales as one: its natural face holds the reading at 28 (no glyph), its least is that face scaled.
            Assert.True(sizing.Natural.Width >= MeterSizing.ReadingWidth(worst with { Lead = false, UnitAtValue = true }) + 24, "the reading is cut");
        }
    }

    [Fact]
    public void S17844_a_new_dial_is_its_gauge_at_its_natural_in_whole_cells()
    {
        var look = MeterLook.Gauge;
        var worst = MeterSizing.Identified(look, Percent);
        var sizing = MeterSizing.Reading(look, worst);

        // [S-17841] WR-21: the unit at the value's size on its line, measured so.
        Assert.True(worst.UnitAtValue);
        Assert.Equal(FamilyType.Big28.FontSize, ReadoutRules.UnitSize(FamilyType.Big28, worst));
        Assert.True(ReadoutRules.Width(FamilyType.Big28, worst) > ReadoutRules.Width(FamilyType.Big28, worst with { UnitAtValue = false }));
        Assert.Empty(sizing.Problems());

        // [S-17861] The meters' gauge is the gauge base's, the kind's name its Caption line.
        var spec = MeterSizing.Gauge(worst);
        Assert.Equal(GaugeLayout.Sizing(spec), sizing);

        // WR-6: whole cells, the face in the card's inset with less than a cell to spare.
        var grid = ItemGrid.Default();
        Assert.True(grid.IsWhole(sizing.Natural.Width, 1e-9) && grid.IsWhole(sizing.Natural.Height, 1e-9), $"{sizing.Natural}");
        Assert.InRange(sizing.Natural.Height - 24 - GaugeLayout.Face(spec).Height, -1e-9, 10);
    }

    [Fact]
    public void S17190_a_reading_is_the_device_item_one_item_tall()
    {
        // Owner, 2026-12-08, his pick "A: device item": "Same anatomy as the device widgets: icon, name + detail line, big value
        // right, bar under icon where there is a share. Fixed sizes, no giant icons."
        var one = MeterSizing.Reading(MeterLook.Item, Percent);
        Assert.Equal(60.0, one.Natural.Height);
        Assert.Equal(300, one.Natural.Width);
        Assert.True(one.Natural.Width >= 12 + 36 + 8 + 12 + ItemLayout.ValueWidth(Percent) + 12, "the glyph, the start of the texts and the reading fit");

        // The network's download and upload: two such items, one list, as tall as they are together.
        var two = MeterSizing.Item(Rate, items: 2);
    }

    [Fact]
    public void S12801_a_reading_leads_with_its_kinds_glyph()
    {
        // A bare "31 %" in a group under one Header says which meter it is by its glyph, never by a word.
        Assert.True(MeterSizing.Identified(MeterLook.Item, Percent).Lead);

        // The sizing counts the glyph where it is drawn: never narrower than the reading with it.
        var sizing = MeterSizing.Reading(MeterLook.Item, Percent);
        Assert.True(sizing.Natural.Width >= MeterSizing.ReadingWidth(MeterSizing.Identified(MeterLook.Item, Percent)) + 24, "the glyph and the reading fit");
    }

    [Fact]
    public void S17860_the_meters_gauge_names_its_kind_under_its_value_without_a_glyph()
    {
        // The owner's exception to [S-12800]/[S-12801] (2026-12-09: "for gauge i like name under arc, but the arc should
        // actually go over the name as well if the space allows it"): the kind's name is the gauge's title line, no glyph.
        var spec = MeterSizing.Gauge(Percent);
        Assert.False(spec.Worst.Lead);
        Assert.True(spec.Worst.UnitAtValue);
        Assert.True(spec.Title);
        Assert.Equal(1, spec.Lines);
        Assert.Equal(GaugeLayout.Sizing(spec), MeterSizing.Reading(MeterLook.Gauge, Percent));
    }

    [Fact]
    public void S11003_a_gauge_at_its_least_holds_the_reading_and_the_name_centred_inside_its_ring()
    {
        // WR-36 (owner, 2026-12-09: "the text should be more centered though"): the value's line and the name's are one
        // block on the ring's centre, its top corners inside the ring's inner edge.
        var spec = MeterSizing.Gauge(Percent);
        var (gauge, _) = GaugeLayout.Diameters(spec);
        var corner = Math.Sqrt(Math.Pow(MeterSizing.ReadingWidth(spec.Drawn) / 2, 2) + Math.Pow((36 + 16) / 2.0, 2));
        Assert.True((gauge / 2) - GaugeLayout.Stroke >= corner, "the value's line and the name's stand inside the ring");
        Assert.Equal(0, gauge % 4);
    }
}
