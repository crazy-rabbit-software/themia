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

    [Theory]
    [InlineData(320, 180, 30, 1)]
    [InlineData(600, 20, 20, 2.0 / 3)]
    [InlineData(400, 40, 30, 1)]
    [InlineData(800, 800, 48, 1.6)]
    public void S20884_a_foot_band_is_a_lists_row_smaller_only_in_a_strip(double width, double height, double room, double scale)
    {
        var spec = new PictureSpec(Item: ItemBase.Thin).Banded(width, height, new SizeDip(320, 180));
        Assert.Equal(room, spec.ItemRoom!.Value, 6);
        Assert.Equal(scale, spec.ItemFit!.Value.Scale, 6);
        Assert.Equal(width, spec.ItemFit.Value.Width * scale, 6);
        Assert.True(scale * Themia.Sdk.Kit.FamilyType.Body.FontSize >= ScaleFloor.Text);
        Assert.Null(spec.Banded(width, 19, new SizeDip(320, 180)).Item);
    }

    [Fact]
    public void S20872_across_the_card_the_items_controls_leave_first_then_the_item_and_nothing_is_cut()
    {
        foreach (var spec in new[] { ThinOver, RowOver, new PictureSpec(Item: ItemBase.Thin, Controls: 3, Titled: false) })
        {
            var forms = PictureLayout.FootForms(spec);
            Assert.Equal(spec.Titled ? [3, 1, 0] : [3, 1], forms.Select(f => f.Controls).ToArray());
            Assert.All(forms.Zip(forms.Skip(1)), p => Assert.True(p.First.Width > p.Second.Width));
            foreach (var form in forms)
            {
                Assert.Equal(form.Controls, PictureLayout.Lay(spec, form.Width, 400).Controls);
                Assert.NotNull(PictureLayout.Lay(spec, form.Width, 400).Item);
            }

            Assert.Null(PictureLayout.Lay(spec, forms[^1].Width - 1, 400).Item);
        }

        Assert.True(PictureLayout.HoldsChip(100, 84));
        Assert.False(PictureLayout.HoldsChip(99, 84));
    }

    [Fact]
    public void S20873_an_item_with_a_stated_room_has_it_over_under_or_beside_the_picture()
    {
        var beside = PictureLayout.Lay(RowUnder with { At = PictureItemAt.Beside, ItemRoom = 200 }, 300, 100);
        Assert.Equal((new Themia.Core.Geometry.DipRect(0, 0, 100, 100), new Themia.Core.Geometry.DipRect(100, 0, 200, 100)), (beside.Picture, beside.Item!.Value));
        var under = PictureLayout.Lay(RowUnder with { ItemRoom = 90 }, 300, 400);
        Assert.Equal((310, 90), (under.Picture.Height, under.Item!.Value.Height));
        var over = PictureLayout.Lay(RowOver with { ItemRoom = 90 }, 300, 400);
        Assert.Equal((400, 90), (over.Picture.Height, over.Item!.Value.Height));
        Assert.True(over.Over);
    }

    [Fact]
    public void S18715_a_new_card_holds_every_part_whole()
    {
        Assert.Equal(new SizeDip(320, 180), PictureLayout.Sizing(ThinOver, 320, 180).Natural);
        Assert.Equal(PictureLayout.Least(ThinOver), PictureLayout.Sizing(ThinOver, 20, 20).Natural);
    }

    [Fact]
    public void S18716_the_scrim_is_a_family_role_of_its_own()
    {
        Assert.Equal("ThemiaScrimBrush", ColourRoles.Key(ColourRole.Scrim));
        Assert.Equal(ColourRole.Scrim, ColourRoles.Of("ThemiaScrimBrush"));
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
