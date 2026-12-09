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
            Assert.True(sizing.Max.Width <= 480);

            // [S-17844] A dial scales as one: its natural face holds the reading at 28, its least is that face scaled.
            Assert.True(sizing.Natural.Width >= MeterSizing.ReadingWidth(MeterSizing.Identified(MeterLook.Gauge, worst)) + 24, "the reading is cut");
        }
    }

    [Fact]
    public void S17844_a_dial_and_its_reading_scale_as_one_in_whole_cells()
    {
        var look = MeterLook.Gauge;
        // WR-7, WR-14 (owner 2026-11-19: "All together, scaled"; "you should be able to make the clock even smaller"): the
        // dial's face at its natural diameter, scaled down to where its reading at 28 reaches the floor and up to the widest.
        var worst = MeterSizing.Identified(look, Percent);
        var sizing = MeterSizing.Reading(look, worst);

        // [S-17841] WR-21: the unit at the value's size on its line, measured so.
        Assert.True(worst.UnitAtValue);
        Assert.Equal(FamilyType.Big28.FontSize, ReadoutRules.UnitSize(FamilyType.Big28, worst));
        Assert.True(ReadoutRules.Width(FamilyType.Big28, worst) > ReadoutRules.Width(FamilyType.Big28, worst with { UnitAtValue = false }));
        Assert.Empty(sizing.Problems());
        Assert.Equal(StretchRoom.Face, sizing.Room);
        Assert.True(sizing.Min.Width < sizing.Natural.Width && sizing.Min.Height < sizing.Natural.Height, $"{look}: no least under the natural");

        // [S-17861] The meters' gauge is the gauge base's.
        var spec = new GaugeSpec(worst);
        Assert.Equal(GaugeLayout.Sizing(spec), sizing);
        var natural = GaugeLayout.Natural(spec);
        var least = natural * GaugeLayout.Least(spec);
        Assert.Equal(12.0 / 28, GaugeLayout.Least(spec), 9);
        Assert.InRange(sizing.Min.Width - 24, least, least + 10);

        // WR-6: every box and the most height at every width whole cells (10), one cell a step.
        var grid = ItemGrid.Default();
        Assert.All(new[] { sizing.Min, sizing.Natural, sizing.Max }, box => Assert.True(grid.IsWhole(box.Width, 1e-9) && grid.IsWhole(box.Height, 1e-9), $"{box}"));
        for (var width = sizing.Min.Width; width <= 400; width += 10)
        {
            var most = sizing.MostHeight(width);
            Assert.True(grid.IsWhole(most, 1e-9), $"{look} at {width}: {most}");

            // The face fitted inside the card: at most one cell of room over and under it together.
            var face = GaugeLayout.Face(spec);
            var scale = Math.Min((width - 24) / face.Width, (most - 24) / face.Height);
            Assert.InRange(most - 24 - (scale * face.Height), -1e-9, 10);
        }
    }

    [Fact]
    public void S17190_a_reading_is_the_device_item_one_item_tall_its_width_relaxed_from_its_least()
    {
        // Owner, 2026-12-08, his pick "A: device item": "Same anatomy as the device widgets: icon, name + detail line, big value
        // right, bar under icon where there is a share. Fixed sizes, no giant icons."
        var one = MeterSizing.Reading(MeterLook.Item, Percent);
        Assert.Equal((60.0, 60.0, 60.0), (one.Min.Height, one.Natural.Height, one.Max.Height));
        Assert.True(one.KeepsHeight);
        Assert.Null(one.Shape);
        Assert.Equal(300, one.Natural.Width);
        Assert.InRange(one.Min.Width, 220, 260);
        Assert.True(one.Min.Width >= 12 + 36 + 8 + 12 + ItemLayout.ValueWidth(Percent) + 12, "the glyph, the start of the texts and the reading fit");

        // The network's download and upload: two such items, one list, as tall as they are together.
        var two = MeterSizing.Item(Rate, items: 2);
        Assert.Equal((120.0, 120.0), (two.Min.Height, two.Max.Height));
        Assert.True(two.Min.Width >= MeterSizing.Item(Percent).Min.Width);
    }

    [Theory]
    [InlineData(MeterLook.Item)]
    [InlineData(MeterLook.Gauge)]
    public void S12801_a_reading_leads_with_its_kinds_glyph(MeterLook look)
    {
        // A bare "31 %" in a group under one Header says which meter it is by its glyph, never by a word.
        Assert.True(MeterSizing.Identified(look, Percent).Lead);

        // The sizing counts the glyph where it is drawn: never narrower than the reading with it (a dial at its natural face,
        // which it scales as one, [S-17844]).
        var sizing = MeterSizing.Reading(look, Percent);
        Assert.True((look is MeterLook.Gauge ? sizing.Natural.Width : sizing.Min.Width) >= MeterSizing.ReadingWidth(MeterSizing.Identified(look, Percent)) + 24, $"{look}: the glyph and the reading fit");
    }

    [Fact]
    public void S11003_a_gauge_at_its_least_holds_the_reading()
    {
        var (gauge, _) = GaugeLayout.Diameters(new GaugeSpec(Percent));
        Assert.True(gauge - 48 >= MeterSizing.ReadingWidth(Percent));
        Assert.True((gauge / 2) - 8 >= 36);
        Assert.Equal(0, gauge % 4);
    }
}
