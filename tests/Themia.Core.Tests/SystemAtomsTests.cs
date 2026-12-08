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
            Assert.True(sizing.Min.Width >= MeterSizing.ReadingMinWidth);
            Assert.True(sizing.Min.Width >= MeterSizing.ReadingWidth(MeterSizing.Identified(look, worst)) + 24, $"{look}: the reading is cut at its least");
            Assert.True(sizing.Max.Width <= 480);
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

        // [S-15748] The rows right under the reading's line (its first ink on the content's top), at their one size, to their foot.
        Assert.Equal(12 + 36 - LineInk.Of(FamilyType.Big28).Over + 60, MeterSizing.Reading(MeterLook.Rows, Percent, rows: 2).Natural.Height, 6);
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

        // The sizing counts the glyph where it is drawn: never narrower than the reading with it.
        var sizing = MeterSizing.Reading(look, Percent, rows: 2);
        Assert.True(sizing.Min.Width >= MeterSizing.ReadingWidth(MeterSizing.Identified(look, Percent)) + 24, $"{look}: the glyph and the reading fit");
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

    [Fact]
    public void S11005_items_hold_and_S11006_rows_of_items_follow_their_count()
    {
        foreach (var sizing in new[] { MeterSizing.Columns, MeterSizing.Tiles, MeterSizing.Graphs, MeterSizing.ItemRows(4) })
        {
            Assert.Empty(sizing.Problems());
        }

        // [S-14500] Four rows at their optimal (30) edge to edge; every cell taller too, the rows stretched to fill it.
        Assert.Equal(4 * 30, MeterSizing.ItemRows(4).Natural.Height);
        Assert.Equal(4 * 30, MeterSizing.ItemRows(4).Min.Height);
        Assert.Equal(137, Themia.Sdk.SizeStretch.Relax(MeterSizing.ItemRows(4)).FitHeight(137));
    }
}
