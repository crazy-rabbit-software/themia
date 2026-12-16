using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18690]..[S-18694] The bases' controls part: where a kind's controls stand, how many a face keeps, what each adds.</summary>
public sealed class ItemControlsTests
{
    private static ItemControl C(string name, int keep = 0, bool? on = null) => new("", name, () => { }, On: on, Keep: keep);

    // The pomodoro's: Start, minus, plus, Restart, Skip; kept primary, Skip, Restart, then minus, plus.
    private static readonly ItemControl[] Pomodoro = [C("Start"), C("Shorter", 3), C("Longer", 4), C("Restart", 2), C("Skip", 1)];

    [Fact]
    public void S18690_the_place_is_the_bases_and_follows_the_most_a_kind_states()
    {
        Assert.Equal(ControlsPlace.None, ItemControls.Place(ItemBase.Row, 0));
        Assert.Equal(ControlsPlace.Slot, ItemControls.Place(ItemBase.Row, 1));
        Assert.Equal(ControlsPlace.Slot, ItemControls.Place(ItemBase.Row, 5));
        Assert.Equal(ControlsPlace.Inline, ItemControls.Place(ItemBase.Thin, 5));
        Assert.Equal(ControlsPlace.Corner, ItemControls.Place(ItemBase.Tile, 3));
    }

    [Fact]
    public void S18690_a_face_keeps_the_lowest_keep_in_their_own_order()
    {
        var shown = ItemControls.Shown(Pomodoro, ControlsPlace.Inline);
        Assert.Equal(["Start", "Restart", "Skip"], shown.Select(c => c.Name));
        Assert.Equal(["Shorter", "Longer"], ItemControls.Dropped(Pomodoro, ControlsPlace.Inline).Select(c => c.Name));

        // [S-18697] WR-69: at most three on the row too, the rest the menu's; WR-68: the tile keeps the primary alone.
        Assert.Equal(["Start", "Restart", "Skip"], ItemControls.Shown(Pomodoro, ControlsPlace.Slot).Select(c => c.Name));
        Assert.Equal(["Shorter", "Longer"], ItemControls.Dropped(Pomodoro, ControlsPlace.Slot).Select(c => c.Name));
        Assert.Equal(["Start"], ItemControls.Shown(Pomodoro, ControlsPlace.Corner).Select(c => c.Name));
        Assert.Equal(3, ItemControls.MostShown);
    }

    [Fact]
    public void S18690_equal_keeps_stay_in_their_order()
    {
        ItemControl[] three = [C("A", 1), C("B", 1), C("C", 0)];
        Assert.Equal(["A", "C"], ItemControls.Kept(three, 2).Select(c => c.Name));
        Assert.Empty(ItemControls.Kept(three, 0));
    }

    [Fact]
    public void S18691_the_rows_controls_stand_on_the_values_row_so_the_row_stays_60()
    {
        // WR-67: never a line of their own under the time, however many the kind has.
        var reading = new ItemShape(Lead: true, Subtitle: true, End: true, Bar: true, Note: false, Reading: true, BarAt: ItemBarAt.Value);
        var grid = ItemGrid.Default();
        Assert.Equal(60, ItemBases.Size(ItemBase.Row, reading with { Controls = 1 }, grid).Height);
        Assert.Equal(60, ItemBases.Size(ItemBase.Row, reading with { Controls = 5 }, grid).Height);
        Assert.Equal(ItemLayout.ListNatural(reading), ItemLayout.ListNatural(reading with { Controls = 5 }));

        // A state of two in the slot (the alarm ringing) keeps both there.
        Assert.Equal(2, ItemControls.Shown([C("Snooze"), C("Dismiss")], ControlsPlace.Slot).Count);
    }

    [Fact]
    public void S18695_a_bar_under_the_row_runs_across_the_items_foot()
    {
        // WR-65: the timers' bar runs across the whole item at its foot: 12 and its track under the face (76, 80 on the grid),
        // with controls or without (they stand on the value's row, WR-67).
        var under = new ItemShape(Lead: true, Subtitle: true, End: true, Bar: true, Note: false, Reading: true, BarAt: ItemBarAt.Under);
        var grid = ItemGrid.Default();
        Assert.True(under.Under);
        Assert.False(under.AtValue);
        Assert.Equal(76, ItemLayout.ListNatural(under));
        Assert.Equal(76, ItemLayout.ListNatural(under with { Controls = 5 }));
        Assert.Equal(80, ItemBases.Size(ItemBase.Row, under with { Controls = 5 }, grid).Height);

        // The thin row draws no bar and stays 30; the tile's bar is along its foot as every tile's.
        Assert.Equal(30, ItemBases.Size(ItemBase.Thin, under with { Controls = 5 }, grid).Height);
        Assert.Equal(ItemBases.Size(ItemBase.Tile, under with { BarAt = ItemBarAt.Value, Controls = 5 }, grid), ItemBases.Size(ItemBase.Tile, under with { Controls = 5 }, grid));
    }

    [Fact]
    public void S18692_the_thin_row_stays_30_with_at_most_three()
    {
        var shape = new ItemShape(Lead: true, Subtitle: true, End: true, Bar: false, Note: false, Reading: true, Controls: 5);
        Assert.Equal(30, ItemBases.Size(ItemBase.Thin, shape, ItemGrid.Default()).Height);
        Assert.Equal(3, ItemControls.Most(ControlsPlace.Inline));
        Assert.Equal(3 * 22 + 2 * 4, ItemControls.Width(3));
    }

    [Fact]
    public void S18693_the_tile_keeps_its_one_size_its_one_control_at_the_top_right_its_value_under_the_title()
    {
        // WR-68: one button, top right; the tile is every tile's 110 x 100.
        var shape = new ItemShape(Lead: true, Subtitle: true, End: true, Bar: true, Note: false, Reading: true, Controls: 3);
        Assert.Equal((110.0, 100.0), ItemBases.Natural(ItemBase.Tile, shape));
        Assert.Equal(ItemBases.Natural(ItemBase.Tile, shape with { Controls = 0 }), ItemBases.Natural(ItemBase.Tile, shape));
        Assert.Equal(1, ItemControls.TileMost);
        Assert.Equal(1, ItemControls.Most(ControlsPlace.Corner));

        // The control stands in the head band (where the end was); the value on the texts' second line, over the bar.
        var slots = TileLayout.Slots(110, 100);
        Assert.Equal(slots.Title.Bottom, slots.Value.Y);
        Assert.Equal(slots.Texts.Bottom, slots.Value.Bottom);
        Assert.Equal(FamilyType.Body.LineHeight, slots.Value.Height);
        Assert.True(slots.Value.Bottom <= slots.Bar.Y);
        Assert.True(slots.Band.Height >= ItemControls.Square);

        // Its value is the Body's step at most: its line's height.
        var step = TileLayout.ValueStep(new ReadoutText("88:88", OneReadout: true), lead: true, control: true);
        Assert.Equal(FamilyType.BodyStrong, step);
        Assert.True(step.LineHeight <= slots.Value.Height);
    }

    [Fact]
    public void S18694_the_gauge_keeps_few_controls_in_its_foot_and_more_under_the_ring()
    {
        var worst = new ReadoutText("88:88", LineUnder: true, OneReadout: true);
        var none = new GaugeSpec(worst, Title: true);
        var one = none with { Controls = 1 };
        var five = none with { Controls = 5 };
        var diameter = GaugeLayout.Natural(none);
        var ring = GaugeLayout.Height(diameter);

        // One square stands between the arc's ends, 4 under the name; the face as tall as it reaches.
        var top = GaugeLayout.TextTop(none) + GaugeLayout.Stack(none) + FamilySpace.S1;
        Assert.Equal(top, GaugeLayout.ControlsTop(one));
        Assert.True(top < ring);
        Assert.Equal(Math.Max(ring, top + ItemControls.Square), GaugeLayout.Face(one).Height);
        Assert.Equal(ring, GaugeLayout.Face(none).Height);
        Assert.Equal(ring + FamilySpace.S1, GaugeLayout.ControlsTop(five));
        Assert.Equal(ring + FamilySpace.S1 + ItemControls.Square, GaugeLayout.Face(five).Height);
    }

    [Fact]
    public void S19781_the_primary_is_the_one_that_says_so_else_the_first()
    {
        Assert.Equal(0, ItemControls.Primary([C("start"), C("reset")]));
        Assert.Equal(1, ItemControls.Primary([C("previous") with { Main = false }, C("play") with { Main = true }, C("next") with { Main = false }]));
        Assert.Equal(-1, ItemControls.Primary([C("previous") with { Main = false }, C("next") with { Main = false }]));
        Assert.Equal(-1, ItemControls.Primary([]));
    }

    [Fact]
    public void S19746_S19781_a_quiet_first_control_is_not_the_primary_unless_it_says_so()
    {
        // The mixer's mute ([S-2771]): one quiet control at a row's end takes no accent.
        Assert.Equal(-1, ItemControls.Primary([C("mute") with { Quiet = true }]));
        Assert.Equal(-1, ItemControls.Primary([C("mute") with { Quiet = true }, C("more")]));
        Assert.Equal(1, ItemControls.Primary([C("mute") with { Quiet = true }, C("play") with { Main = true }]));
    }
}
