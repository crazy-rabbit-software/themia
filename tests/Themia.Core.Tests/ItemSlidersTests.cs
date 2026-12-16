using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-19740]..[S-19744] The bases' slider part: where it stands, its room on the thin row, the bar beside it, the least widths.</summary>
public sealed class ItemSlidersTests
{
    private static readonly ItemShape Level = new(Lead: true, Subtitle: false, End: true, Bar: true, Note: false, Reading: true, BarAt: ItemBarAt.Value, Slider: true);

    [Fact]
    public void S19740_the_row_item_and_the_thin_row_draw_the_slider_the_others_do_not()
    {
        Assert.True(ItemSliders.Shows(ItemStyle.List));
        Assert.True(ItemSliders.Shows(ItemStyle.ColumnList));
        Assert.False(ItemSliders.Shows(ItemStyle.Grid));
        Assert.False(ItemSliders.Shows(ItemStyle.Table));
        Assert.False(ItemSliders.Shows(ItemStyle.DenseList));
        Assert.False(ItemSliders.Shows(ItemStyle.RowList));
    }

    [Fact]
    public void S19741_the_row_item_keeps_its_60_with_the_title_over_the_slider()
    {
        // The title's line over the thumb's band, centred down the row: room over and under it, the row its base's one height (WR-19).
        Assert.Equal(20 + 22, ItemSliders.RowStack);
        var row = ItemSize.Optimal(ItemLayout.ListNatural(Level), ItemGrid.Default());
        Assert.Equal(60, row);
        Assert.True((row - ItemSliders.RowStack) / 2 >= FamilySpace.S2);
        Assert.Equal(60, ItemBases.Face(ItemBase.Row, Level, 40, ItemLayout.ReadingWidth).Natural.Height);
        Assert.Equal(30, ItemBases.Face(ItemBase.Thin, Level, 40, ItemLayout.ReadingWidth).Natural.Height);
    }

    [Fact]
    public void S19742_the_thin_row_gives_the_slider_three_fifths_never_under_its_least()
    {
        Assert.Equal((72.0, 120.0), ItemSliders.Split(200));
        // At the least the name is gone: the slider its 80 and no more.
        Assert.Equal((0.0, 80.0), ItemSliders.Split(80));
        var (name, slider) = ItemSliders.Split(100);
        Assert.Equal(80, slider);
        Assert.Equal(12, name);

        // A room narrower than the least travel: the slider takes it all, the name none; nothing is negative.
        Assert.Equal((0.0, 50.0), ItemSliders.Split(50));
        Assert.Equal((0.0, 0.0), ItemSliders.Split(double.NaN));
    }

    [Fact]
    public void S19743_a_slider_shown_is_the_share_the_tile_draws_the_bar_instead()
    {
        Assert.False(ItemSliders.DrawsBar(ItemStyle.List, slider: true));
        Assert.True(ItemSliders.DrawsBar(ItemStyle.List, slider: false));
        Assert.True(ItemSliders.DrawsBar(ItemStyle.Grid, slider: true));

        // WR-42: the thin row draws no bar either way.
        Assert.False(ItemSliders.DrawsBar(ItemStyle.ColumnList, slider: false));
    }

    [Fact]
    public void S19744_a_shares_value_block_on_the_thin_row_is_100_percent_in_its_type()
    {
        // "100 %" in BodyStrong 14, as the fit estimates it (39.3 drawn): 41, never under what is drawn.
        Assert.Equal(Math.Ceiling(HeroFit.Ems("100 %") * FamilyType.BodyStrong.FontSize), ItemSliders.ThinValue);
        Assert.Equal(41, ItemSliders.ThinValue);
    }

    [Fact]
    public void S19744_a_card_with_a_slider_keeps_its_least_travel()
    {
        Assert.Equal(40, ItemSliders.Middle(ItemBase.Row, slider: false, 40));
        Assert.Equal(80, ItemSliders.Middle(ItemBase.Row, slider: true, 40));
        Assert.Equal(40 + 8 + 80, ItemSliders.Middle(ItemBase.Thin, slider: true, 40));
        Assert.Equal(48 + 8 + 80, ItemSliders.Middle(ItemBase.Thin, slider: true, 200));

        // The thin row's least: the insets, the 16 lead and its gap, the start of the name, the slider's 80, 12 and "100 %".
        var thin = ItemBases.Face(ItemBase.Thin, Level, 200, 40);
        Assert.Equal(Math.Max(ItemLayout.LeastWidth, 24 + 16 + 8 + 136 + 12 + 40.0), thin.Min.Width);
        Assert.True(ItemSliders.ListLeast(ItemStyle.ColumnList, Level) >= ItemLayout.LeastWidth);
        Assert.Equal(ItemSliders.ListLeast(ItemStyle.ColumnList, Level), ItemLayout.Sizing(ItemStyle.ColumnList, 3, 0, Level).Min.Width);

        // Without a slider nothing changes.
        Assert.Equal(ItemLayout.LeastWidth, ItemLayout.Sizing(ItemStyle.ColumnList, 3, 0, Level with { Slider = false }).Min.Width);
    }

    [Fact]
    public void S19744_a_list_without_a_value_but_with_a_button_counts_the_button_not_the_value()
    {
        // The mixer's apps ([S-2771]): the lead, the name's start, the slider, no value, the mute's square beside it.
        var mute = Level with { End = false, Reading = false, Controls = 1 };
        var thin = 24 + 16 + 8 + 136 + 12 + ItemControls.Width(1);
        var row = 24 + ItemBases.LeadSide(ItemBase.Row) + 8 + 80 + 12 + ItemControls.SlotWidth(1);

        Assert.Equal(Math.Max(ItemLayout.LeastWidth, Math.Ceiling(thin)), ItemSliders.ListLeast(ItemStyle.ColumnList, mute));
        Assert.Equal(Math.Max(ItemLayout.LeastWidth, Math.Ceiling(row)), ItemSliders.ListLeast(ItemStyle.List, mute));
        Assert.Equal(ItemSliders.ListLeast(ItemStyle.ColumnList, mute), ItemLayout.Sizing(ItemStyle.ColumnList, 4, 0, mute).Min.Width);
    }

    [Fact]
    public void S19784_a_thin_row_with_no_name_gives_its_slider_the_whole_line()
    {
        Assert.Equal((0.0, 200.0), ItemSliders.Split(200, named: false));
        Assert.Equal(ItemSliders.Split(200), ItemSliders.Split(200, named: true));
        Assert.Equal((0.0, 0.0), ItemSliders.Split(double.NaN, named: false));
    }

    [Fact]
    public void S19782_S19783_a_slider_stands_in_the_subtitles_place_with_steps_of_one_unless_it_says_otherwise()
    {
        var part = new ItemSlider(50, _ => { });
        Assert.False(part.KeepsSubtitle);
        Assert.Equal(1, part.Step);
    }

    [Fact]
    public void S19791_a_single_sliders_name_goes_first_and_the_slider_takes_the_rest_never_under_its_least()
    {
        Assert.Equal((200.0, 400 - 200 - ItemSliders.Gap), ItemSliders.NameFirst(400, 200));
        Assert.Equal((400 - ItemSliders.Least - ItemSliders.Gap, ItemSliders.Least), ItemSliders.NameFirst(400, 1000));
        Assert.Equal((0.0, 50.0), ItemSliders.NameFirst(50, 10));
        Assert.Equal(150, ItemSliders.NameFirst(ItemSliders.NameFirstMiddle(150), 150).Name);
        Assert.False(new ItemSlider(50, _ => { }).NameWhole);
    }

    [Fact]
    public void S19407_a_reading_and_a_text_end_hold_their_room_an_action_never()
    {
        Assert.True(ItemEnd.Reading("55", "%").Holds);
        Assert.True(ItemEnd.Text("1:14 / 3:42").Holds);
        Assert.False(ItemEnd.Action("Join").Holds);
    }
}
