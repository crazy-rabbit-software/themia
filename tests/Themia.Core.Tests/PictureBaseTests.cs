using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18710]..[S-18716] The picture base (WR-101): its layout, its foot item's height, its least size and what gives way under it.</summary>
public sealed class PictureBaseTests
{
    /// <summary>A lead, a title over its subtitle: the row's two lines.</summary>
    private static readonly ItemShape Lines = new(Lead: true, Subtitle: true, End: false, Bar: false, Note: false);

    private static readonly PictureSpec ThinOver = new(Chip: true, Item: ItemBase.Thin, Shape: Lines, Controls: 3);
    private static readonly PictureSpec RowOver = new(Chip: true, Item: ItemBase.Row, Shape: Lines, Controls: 3);
    private static readonly PictureSpec RowUnder = new(Item: ItemBase.Row, At: PictureItemAt.Under, Shape: Lines, Controls: 3);

    [Fact]
    public void S18711_the_picture_alone_fills_the_card_edge_to_edge()
    {
        var lay = PictureLayout.Lay(PictureSpec.Bare, 320, 180);
        Assert.Equal(new Themia.Core.Geometry.DipRect(0, 0, 320, 180), lay.Picture);
        Assert.Null(lay.Chip);
        Assert.Null(lay.Item);
    }

    [Fact]
    public void S18712_the_chip_stands_at_the_pictures_top_start_one_caption_line_tall()
    {
        var lay = PictureLayout.Lay(ThinOver, 320, 180);
        Assert.NotNull(lay.Chip);
        Assert.Equal(PictureLayout.ChipInset, lay.Chip!.Value.X);
        Assert.Equal(PictureLayout.ChipInset, lay.Chip.Value.Y);
        Assert.Equal(FamilyType.CaptionLine + (2 * FamilySpace.S1), PictureLayout.ChipHeight);
    }

    [Fact]
    public void S18713_the_foot_item_is_its_item_bases_height_as_in_a_list()
    {
        Assert.Equal(30, PictureLayout.ItemHeight(ThinOver));
        Assert.Equal(60, PictureLayout.ItemHeight(RowOver));
        Assert.Equal(0, PictureLayout.ItemHeight(PictureSpec.Bare));
        Assert.Equal(ItemBases.Size(ItemBase.Row, Lines, ItemGrid.Default()).Height, PictureLayout.ItemHeight(RowOver));
    }

    [Fact]
    public void S18713_over_the_item_stands_on_the_pictures_foot_and_the_picture_runs_under_it()
    {
        var lay = PictureLayout.Lay(ThinOver, 320, 180);
        Assert.True(lay.Over);
        Assert.Equal(180, lay.Picture.Height);
        Assert.Equal(new Themia.Core.Geometry.DipRect(0, 150, 320, 30), lay.Item);
    }

    [Fact]
    public void S18713_under_the_picture_stands_over_the_item()
    {
        var lay = PictureLayout.Lay(RowUnder, 320, 240);
        Assert.False(lay.Over);
        Assert.Equal(180, lay.Picture.Height);
        Assert.Equal(new Themia.Core.Geometry.DipRect(0, 180, 320, 60), lay.Item);
    }

    [Fact]
    public void S18713_a_hover_item_keeps_the_same_room_as_one_always_shown()
    {
        foreach (var spec in new[] { ThinOver, RowOver, RowUnder })
        {
            Assert.Equal(PictureLayout.Lay(spec, 300, 200), PictureLayout.Lay(spec with { Shown = PictureItemShown.Pointer }, 300, 200));
        }
    }

    [Fact]
    public void S18715_the_least_holds_every_part_whole_with_a_band_of_picture_clear()
    {
        Assert.Equal(30, PictureLayout.Band);
        Assert.Equal(new SizeDip(ItemLayout.LeastWidth, PictureLayout.ChipRoom + 30 + 30), PictureLayout.Least(ThinOver));
        Assert.Equal(new SizeDip(ItemLayout.LeastWidth, PictureLayout.ChipRoom + 30 + 60), PictureLayout.Least(RowOver));
        Assert.Equal(new SizeDip(0, 30), PictureLayout.Least(PictureSpec.Bare));

        foreach (var spec in new[] { ThinOver, RowOver, RowUnder })
        {
            var least = PictureLayout.Least(spec);
            var lay = PictureLayout.Lay(spec, least.Width, least.Height);
            Assert.NotNull(lay.Item);
            Assert.Equal(spec.Chip, lay.Chip is not null);
        }
    }

    [Fact]
    public void S18715_an_item_of_controls_alone_is_as_narrow_as_its_controls()
    {
        var slideshow = new PictureSpec(Item: ItemBase.Thin, Shown: PictureItemShown.Pointer, Controls: 3, Titled: false);
        Assert.Equal(ItemControls.Width(3) + (2 * FamilySpace.Inset), PictureLayout.ItemLeast(slideshow));
    }

    [Fact]
    public void S18715_under_its_least_the_chip_gives_way_first_then_the_item_never_the_picture()
    {
        var least = PictureLayout.Least(ThinOver);
        var noChip = PictureLayout.Lay(ThinOver, 300, least.Height - 1);
        Assert.Null(noChip.Chip);
        Assert.NotNull(noChip.Item);

        var nothing = PictureLayout.Lay(ThinOver, 300, 40);
        Assert.Null(nothing.Chip);
        Assert.Null(nothing.Item);
        Assert.Equal(40, nothing.Picture.Height);
    }

    [Fact]
    public void S18715_a_widgets_sizing_is_raised_to_the_least_and_stays_relaxed()
    {
        var own = WidgetSizing.Range(new SizeDip(160, 90), new SizeDip(320, 180), new SizeDip(800, 600)) with { Room = StretchRoom.Picture };
        var sizing = PictureLayout.Sizing(ThinOver, own);
        Assert.Equal(new SizeDip(ItemLayout.LeastWidth, PictureLayout.Least(ThinOver).Height), sizing.Min);
        Assert.Equal(own.Natural, sizing.Natural);
        Assert.Equal(StretchRoom.Picture, sizing.Room);
    }

    [Fact]
    public void S18716_the_scrim_is_a_family_role_of_its_own()
    {
        Assert.Equal("ThemiaScrimBrush", ColourRoles.Key(ColourRole.Scrim));
        Assert.Equal(ColourRole.Scrim, ColourRoles.Of("ThemiaScrimBrush"));
    }

    [Fact]
    public void S18718_a_square_picture_stops_the_cards_height_where_it_is_square_an_item_under_it_adding_its_height()
    {
        var own = WidgetSizing.Range(new(160, 90), new(300, 360), new(SizeStretch.Ceiling, SizeStretch.Ceiling));
        var under = PictureLayout.Shaped(RowUnder, own, 1);
        Assert.Equal(StretchRoom.Face, under.Room);
        var item = PictureLayout.ItemHeight(RowUnder);
        Assert.Equal(400 + item, under.MostHeight(400), 6);

        var over = PictureLayout.Shaped(RowOver, own, 1);
        Assert.Equal(400, over.MostHeight(400), 6);

        // No shape to keep: the sizing as it was.
        Assert.Equal(own, PictureLayout.Shaped(RowOver, own, 0));
    }

    [Fact]
    public void S18719_an_item_that_states_its_least_decides_the_cards_least_width()
    {
        Assert.Equal(ItemLayout.LeastWidth, PictureLayout.ItemLeast(RowOver));
        Assert.Equal(156, PictureLayout.ItemLeast(RowOver with { ItemLeast = 155.5 }));
        Assert.Equal(156, PictureLayout.Least(RowUnder with { ItemLeast = 156 }).Width);

        // No item: no least, whatever it states.
        Assert.Equal(0, PictureLayout.ItemLeast(PictureSpec.Bare with { ItemLeast = 156 }));
    }
}
