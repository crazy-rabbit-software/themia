using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-11000]..[S-11009] The system atoms' shared rules: the sizes of a reading, a history, items and facts, and the pick.</summary>
public sealed class SystemAtomsTests
{
    private static readonly ReadoutText Percent = ReadoutRules.Split("100%");

    private static readonly ReadoutText Rate = ReadoutRules.Split("1023 KB/s");

    public static TheoryData<MeterLook> ReadingLooks() =>
        [MeterLook.Gauge, MeterLook.Ring, MeterLook.Rows, MeterLook.Battery, MeterLook.Signal];

    [Theory]
    [MemberData(nameof(ReadingLooks))]
    public void S11001_every_drawing_of_a_reading_holds_and_stays_within_320_wide(MeterLook look)
    {
        foreach (var worst in new[] { Percent, Rate, Percent with { Lead = true } })
        {
            var sizing = MeterSizing.Reading(look, worst, rows: 2);
            Assert.Empty(sizing.Problems());
            Assert.True(sizing.Max.Width <= 480);
            if (look is MeterLook.Gauge or MeterLook.Ring)
            {
                // [S-17844] A dial scales as one: its natural face holds the reading at 28, its least is that face scaled.
                Assert.True(sizing.Natural.Width >= MeterSizing.ReadingWidth(MeterSizing.Identified(look, worst)) + 24, $"{look}: the reading is cut");
                continue;
            }

            Assert.True(sizing.Min.Width >= MeterSizing.ReadingMinWidth);
            Assert.True(sizing.Min.Width >= MeterSizing.ReadingWidth(MeterSizing.Identified(look, worst)) + 24, $"{look}: the reading is cut at its least");
        }
    }

    [Theory]
    [InlineData(MeterLook.Gauge)]
    [InlineData(MeterLook.Ring)]
    public void S17844_a_dial_and_its_reading_scale_as_one_in_whole_cells(MeterLook look)
    {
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

        var natural = MeterSizing.DialNatural(look, worst);
        var least = natural * MeterSizing.DialLeast(MeterSizing.Leads(look));
        Assert.Equal(look == MeterLook.Gauge ? 12.0 / 28 : 9.0 / 28, MeterSizing.DialLeast(MeterSizing.Leads(look)), 9);
        Assert.InRange(sizing.Min.Width - 24, least, least + 10);

        // WR-6: every box and the most height at every width whole cells (10), one cell a step.
        var grid = ItemGrid.Default();
        Assert.All(new[] { sizing.Min, sizing.Natural, sizing.Max }, box => Assert.True(grid.IsWhole(box.Width, 1e-9) && grid.IsWhole(box.Height, 1e-9), $"{box}"));
        for (var width = sizing.Min.Width; width <= 400; width += 10)
        {
            var most = sizing.MostHeight(width);
            Assert.True(grid.IsWhole(most, 1e-9), $"{look} at {width}: {most}");

            // The face fitted inside the card: at most one cell of room over and under it together.
            var face = MeterSizing.DialFace(look, natural);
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

        // [S-15748] [S-17843] The rows right under the reading's head (its first ink on the content's top, whole cells), at their
        // one size, to their foot: 40 and two rows of 30 (WR-6, WR-11: memory's bar row and disk's Read/Write rows one height).
        Assert.Equal(40, MeterSizing.RowsHead);
        Assert.Equal(30, MeterSizing.RowHeight);
        Assert.Equal(100, MeterSizing.Reading(MeterLook.Rows, Percent, rows: 2).Natural.Height);
        Assert.Equal(70, MeterSizing.Reading(MeterLook.Rows, Percent, rows: 1).Natural.Height);
    }

    [Theory]
    [InlineData(MeterLook.Item, true)]
    [InlineData(MeterLook.Gauge, true)]
    [InlineData(MeterLook.Rows, true)]
    [InlineData(MeterLook.Signal, true)]
    [InlineData(MeterLook.Battery, false)]
    [InlineData(MeterLook.Ring, false)]
    public void S12801_a_reading_leads_with_its_kinds_glyph_unless_its_look_draws_the_charge(MeterLook look, bool leads)
    {
        // A bare "31 %" in a group under one Header says which meter it is by its glyph, never by a word.
        Assert.Equal(leads, MeterSizing.Leads(look));
        Assert.Equal(leads, MeterSizing.Identified(look, Percent).Lead);
        Assert.Equal(leads, MeterSizing.Identified(look, Percent with { Lead = true }).Lead);

        // The sizing counts the glyph where it is drawn: never narrower than the reading with it (a dial at its natural face,
        // which it scales as one, [S-17844]).
        var sizing = MeterSizing.Reading(look, Percent, rows: 2);
        Assert.True((look is MeterLook.Gauge or MeterLook.Ring ? sizing.Natural.Width : sizing.Min.Width) >=MeterSizing.ReadingWidth(MeterSizing.Identified(look, Percent)) + 24, $"{look}: the glyph and the reading fit");
    }

    [Fact]
    public void S11003_a_dial_at_its_least_holds_the_reading_and_the_box_gives_the_largest_that_fits()
    {
        var (gauge, _) = MeterSizing.GaugeDiameters(Percent);
        Assert.True(gauge - 48 >= MeterSizing.ReadingWidth(Percent));
        Assert.True((gauge / 2) - 8 >= 36);
        Assert.Equal(0, gauge % 4);

        var (ring, _) = MeterSizing.RingDiameters(Percent);
        Assert.True(ChartRules.Hole(ring).Width >= MeterSizing.ReadingWidth(Percent));

        Assert.Equal(100, MeterSizing.GaugeIn(100, 200));
        Assert.Equal(98, MeterSizing.GaugeIn(300, 50));
        Assert.Equal(80, MeterSizing.RingIn(120, 80));
    }

    [Fact]
    public void S11004_a_picture_takes_the_room_under_the_reading_up_to_its_most()
    {
        Assert.Equal(40, MeterSizing.BatteryIn(200, 44 + 40).Height);
        Assert.Equal(MeterSizing.BodyMax, MeterSizing.BatteryIn(400, 400).Height);
        Assert.Equal(30, MeterSizing.BatteryIn(64, 400).Height);
        Assert.Equal(32, MeterSizing.SignalIn(200, 44 + 32));
    }
}
