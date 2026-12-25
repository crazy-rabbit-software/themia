using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Widget.Gallery.Tests;

/// <summary>Where the gallery's pictures stand in every card, the styles that went, and the config's clone and slide time.</summary>
public class GalleryLayoutTests
{
    private const double Gap = GalleryPlan.Gap;

    private static GalleryPlan Plan(GalleryStyle style, double width, double height, int available = 24)
        => GalleryPlan.For(new WidgetArea(width, height), new GalleryConfig { Path = @"D:\Photos", Style = style }, available);

    // ---- styles ------------------------------------------------------------------------------------

    [Theory]
    [InlineData("slideshow", GalleryStyle.Slideshow, false)]
    [InlineData("grid", GalleryStyle.Grid, false)]
    [InlineData("mosaic", GalleryStyle.Grid, true)]
    [InlineData("scatter", GalleryStyle.Grid, true)]
    public void S21344_a_saved_style_loads_and_one_that_went_loads_as_its_successor_said_once(string saved, GalleryStyle style, bool went)
    {
        var parsed = ConfigJson.Parse("Gallery", $$"""{"kind":"gallery","path":"D:\\Photos","style":"{{saved}}"}""");
        Assert.Equal(style, Assert.IsType<GalleryConfig>(parsed.State!.Views[0].Find("w")!.Config).Style);
        Assert.Equal(went ? 1 : 0, parsed.Repairs.Count(r => r.Contains("style retired", StringComparison.Ordinal)));
    }

    [Fact]
    public void S21342_a_new_gallery_is_one_size_in_either_style()
    {
        foreach (var style in Enum.GetValues<GalleryStyle>())
        {
            Assert.Equal(new SizeDip(300, 200), GalleryPlan.Sizing(new GalleryConfig { Style = style }).Natural);
        }

        // [S-22842] Without its title bar a new card is that much lower.
        Assert.Equal(new SizeDip(300, 200 - HeadLayout.NaturalBand), GalleryPlan.Sizing(new GalleryConfig { Head = new HeadConfig { Place = HeadPlace.Hidden } }).Natural);
        Assert.Equal(["slideshow", "grid"], ((IStyled)new GalleryConfig()).Styles.Select(s => s.Name));
    }

    // ---- one picture ---------------------------------------------------------------------------------

    [Theory]
    [InlineData(20, 20, 1)]
    [InlineData(80, 20, 1)]
    [InlineData(60, 60, 1)]
    [InlineData(300, 200, 1)]
    [InlineData(300, 130, 1)]
    [InlineData(600, 400, 1)]
    [InlineData(300, 30, 8)]
    [InlineData(300, 60, 4)]
    [InlineData(800, 200, 3)]
    [InlineData(200, 400, 3)]
    public void S21342_one_picture_fills_the_card_and_a_strip_or_a_column_shows_the_next_ones(double width, double height, int pictures)
    {
        var plan = Plan(GalleryStyle.Slideshow, width, height);
        Assert.Equal(pictures, plan.Cells.Count);
        Assert.True(plan.Turns);
        Assert.Equal((0, 0), (plan.Cells[0].X, plan.Cells[0].Y));
        if (pictures > 1)
        {
            // The one on show is the largest.
            Assert.All(plan.Cells.Skip(1), c => Assert.True(c.Width * c.Height < plan.Cells[0].Width * plan.Cells[0].Height));
        }
    }

    [Fact]
    public void S21342_too_few_pictures_share_a_strip_alike()
    {
        var cells = Plan(GalleryStyle.Slideshow, 800, 60, available: 2).Cells;
        Assert.Equal([new GalleryRect(0, 0, 398, 60), new GalleryRect(402, 0, 398, 60)], cells);
    }

    [Fact]
    public void S21342_one_file_the_photo_of_the_day_and_a_folder_of_one_are_that_picture_whatever_the_shape()
    {
        foreach (var style in Enum.GetValues<GalleryStyle>())
        {
            foreach (var source in new[] { GallerySource.File, GallerySource.Bing })
            {
                var plan = GalleryPlan.For(new WidgetArea(800, 60), new GalleryConfig { Source = source, Style = style }, 1);
                Assert.Equal([new GalleryRect(0, 0, 800, 60)], plan.Cells);
                Assert.False(plan.Turns);
            }

            var single = Plan(style, 60, 800, available: 1);
            Assert.Single(single.Cells);
            Assert.False(single.Turns);
        }
    }

    // ---- many pictures --------------------------------------------------------------------------------

    [Theory]
    [InlineData(60, 60, 1)]
    [InlineData(110, 100, 4)]
    [InlineData(200, 100, 6)]
    [InlineData(300, 30, 3)]
    [InlineData(300, 60, 3)]
    [InlineData(300, 130, 6)]
    [InlineData(300, 200, 9)]
    [InlineData(400, 300, 16)]
    [InlineData(200, 400, 15)]
    [InlineData(600, 400, 24)]
    [InlineData(800, 200, 24)]
    public void S21343_many_pictures_are_as_many_as_the_card_holds(double width, double height, int pictures)
    {
        var plan = Plan(GalleryStyle.Grid, width, height);
        Assert.Equal(pictures, plan.Cells.Count);
        Assert.False(plan.Turns);
    }

    [Fact]
    public void S21343_few_pictures_all_stand_and_keep_a_pictures_shape()
    {
        for (var available = 2; available <= 24; available++)
        {
            foreach (var (width, height) in new[] { (300.0, 200.0), (800.0, 200.0), (200.0, 400.0), (800.0, 800.0) })
            {
                var cells = Plan(GalleryStyle.Grid, width, height, available).Cells;
                Assert.Equal(Math.Min(available, Plan(GalleryStyle.Grid, width, height, 60).Cells.Count), cells.Count);
                Assert.All(cells, c => Assert.InRange(c.Width / c.Height, 0.6, 3.2));
                Assert.True(cells[0].Width >= cells[^1].Width - 1, $"{width}x{height} of {available}");
            }
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(10)]
    [InlineData(24)]
    [InlineData(60)]
    public void S21343_a_larger_card_never_shows_fewer_pictures(int available)
    {
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var from = Plan(GalleryStyle.Grid, width, height, available).Cells.Count;
                Assert.True(Plan(GalleryStyle.Grid, width + 10, height, available).Cells.Count >= from, $"{width}x{height} of {available} wider");
                Assert.True(Plan(GalleryStyle.Grid, width, height + 10, available).Cells.Count >= from, $"{width}x{height} of {available} higher");
            }
        }
    }

    // ---- every card ------------------------------------------------------------------------------------

    public static TheoryData<GalleryStyle, int> Folders => new()
    {
        { GalleryStyle.Slideshow, 2 }, { GalleryStyle.Slideshow, 24 }, { GalleryStyle.Grid, 3 }, { GalleryStyle.Grid, 10 }, { GalleryStyle.Grid, 24 }, { GalleryStyle.Grid, 60 },
    };

    [Theory]
    [MemberData(nameof(Folders))]
    public void S21342_S21343_the_cells_fill_the_card_a_gap_apart_on_whole_places(GalleryStyle style, int available)
    {
        for (var width = 20; width <= 800; width += 13)
        {
            for (var height = 20; height <= 800; height += 13)
            {
                var cells = Plan(style, width, height, available).Cells;
                var at = $"{style} {width}x{height} of {available}";
                Assert.InRange(cells.Count, 1, available);
                Assert.Equal((width, height), (cells.Max(c => c.Right), cells.Max(c => c.Bottom)));
                var covered = 0.0;
                foreach (var cell in cells)
                {
                    Assert.True(cell.Width > 0 && cell.Height > 0 && cell.X >= 0 && cell.Y >= 0, at);
                    Assert.Equal((Math.Round(cell.X), Math.Round(cell.Y), Math.Round(cell.Width), Math.Round(cell.Height)), (cell.X, cell.Y, cell.Width, cell.Height));

                    // With its gap at the end and at the foot, each cell stands for its share of the card.
                    covered += (cell.Width + Gap) * (cell.Height + Gap);
                }

                Assert.Equal((width + Gap) * (height + Gap), covered, 6);
                for (var i = 0; i < cells.Count; i++)
                {
                    for (var j = i + 1; j < cells.Count; j++)
                    {
                        var (a, b) = (cells[i], cells[j]);
                        Assert.True(a.Right + Gap <= b.X || b.Right + Gap <= a.X || a.Bottom + Gap <= b.Y || b.Bottom + Gap <= a.Y, at);
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(24)]
    public void S21342_a_larger_card_never_shows_fewer_pictures_and_a_smaller_one_on_show(int available)
    {
        const GalleryStyle style = GalleryStyle.Slideshow;
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var from = Plan(style, width, height, available).Cells;
                foreach (var to in new[] { Plan(style, width + 10, height, available).Cells, Plan(style, width, height + 10, available).Cells })
                {
                    // The ones that follow go where the card is no strip any more: the one on show has their room.
                    Assert.True(to.Count >= from.Count || to[0].Width * to[0].Height > from[0].Width * from[0].Height, $"{style} {width}x{height} of {available}");
                }
            }
        }
    }

    [Theory]
    [InlineData(300, 200, 6)]
    [InlineData(800, 800, 24)]
    [InlineData(20, 400, 1)]
    public void S20885_a_stickers_outline_is_the_same_share_of_it_at_every_size(double width, double height, double stroke)
        => Assert.Equal(stroke, GalleryPlan.OutlineAt(6, width, height));

    // ---- the config --------------------------------------------------------------------------------------

    [Fact]
    public void S22842_its_title_bar_is_copied_and_repaired()
    {
        var config = new GalleryConfig { Head = new HeadConfig { Place = (HeadPlace)9, Title = "Holiday" } };
        Assert.Single(config.Repair());
        var copy = (GalleryConfig)config.Clone();
        Assert.Equal((HeadPlace.Top, "Holiday"), (copy.Head.Place, copy.Head.Title));
        Assert.NotSame(config.Head, copy.Head);
    }

    [Fact]
    public void S760_clone_carries_the_source_settings()
    {
        var config = new GalleryConfig
        {
            Source = GallerySource.File,
            FilePath = @"C:\Pictures\a.jpg",
            Style = GalleryStyle.Grid,
        };

        var clone = (GalleryConfig)config.Clone();

        Assert.Equal(GallerySource.File, clone.Source);
        Assert.Equal(@"C:\Pictures\a.jpg", clone.FilePath);
        Assert.Equal(GalleryStyle.Grid, clone.Style);
        Assert.True(clone.IsSingleSource);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(10, 10)]
    [InlineData(99999, GalleryConfig.MaxSlideSeconds)]
    public void S1620_a_slide_can_be_held_for_as_little_as_one_second(int stored, int effective)
    {
        var config = new GalleryConfig { SlideshowSeconds = stored };

        Assert.Equal(effective, config.EffectiveSlideshowSeconds);
        Assert.Equal(TimeSpan.FromSeconds(effective), config.SlideInterval);
    }
}
