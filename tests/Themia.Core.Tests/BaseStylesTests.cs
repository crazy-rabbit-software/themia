using Themia.Sdk;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18700] The timers' Style picker is their base: one option set, the card the base's with its controls counted.</summary>
public sealed class BaseStylesTests
{
    private enum Look { Row, Thin, Tile, Gauge }

    private static readonly ItemShape Shape = new(Lead: true, Subtitle: true, End: true, Bar: false, Note: false, Reading: true, BarAt: ItemBarAt.Value, Controls: 3);

    private static readonly GaugeSpec Gauge = new(new ReadoutText("88:88"), Title: true, Controls: 3);

    [Fact]
    public void S18700_the_four_options_carry_their_values_and_distinct_glyphs()
    {
        StyleOption[] options = [BaseStyles.Row(Look.Row), BaseStyles.Thin(Look.Thin), BaseStyles.Tile(Look.Tile), BaseStyles.Gauge(Look.Gauge)];
        Assert.Equal([0, 1, 2, 3], options.Select(o => o.Value));
        Assert.Equal(4, options.Select(o => o.Glyph).Distinct().Count());
    }

    [Fact]
    public void S18700_no_base_is_the_gauges_sizing_and_a_base_counts_its_controls()
    {
        Assert.Equal(GaugeLayout.Sizing(Gauge), BaseStyles.Sizing(null, Shape, 100, 40, Gauge));
        Assert.Equal(60, BaseStyles.Sizing(ItemBase.Row, Shape, 100, 40, Gauge).Natural.Height);
        Assert.Equal(30, BaseStyles.Sizing(ItemBase.Thin, Shape, 100, 40, Gauge).Natural.Height);
        Assert.Equal(new SizeDip(110, 100), BaseStyles.Sizing(ItemBase.Tile, Shape, 100, 40, Gauge).Natural);
    }

    [Fact]
    public void S18700_controls_on_the_values_row_take_their_room_the_tiles_none()
    {
        Assert.Equal(FamilySpace.S3 + ItemControls.Width(3), BaseStyles.Beside(ControlsPlace.Inline, 5));
        Assert.Equal(FamilySpace.S3 + ControlsRules.SwitchWidth, BaseStyles.Beside(ControlsPlace.Slot, 1, aSwitch: true));

        // WR-67, WR-69, WR-71: the row's slot holds an icon square for each control, three at most, at the row's button size
        // (WR-70: one size); a switch's state of two squares (the alarm ringing) has their room.
        Assert.Equal(FamilySpace.S3 + (3 * ItemControls.SlotSquare) + (2 * ItemControls.Gap), BaseStyles.Beside(ControlsPlace.Slot, 3));
        Assert.Equal(BaseStyles.Beside(ControlsPlace.Slot, 3), BaseStyles.Beside(ControlsPlace.Slot, 5));
        Assert.Equal(FamilySpace.S3 + ItemControls.SlotSquare, BaseStyles.Beside(ControlsPlace.Slot, 1));
        Assert.Equal(FamilySpace.S3 + ItemControls.SlotWidth(2), BaseStyles.Beside(ControlsPlace.Slot, 2, aSwitch: true));
        Assert.Equal(ItemControls.SlotSquare, ItemLayout.ActionButton(ItemStyle.List).Height);
        Assert.Equal(0, BaseStyles.Beside(ControlsPlace.Corner, 3));
    }
}
