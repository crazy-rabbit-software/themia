using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-20210]..[S-20216] A fence is set like any other list widget (owner, 2026-12-22: "try to make them more similar, with maybe
/// differnt base settings"): Transparent, its items stand one block apart; its item background and text are its own, the
/// desktop icon's look their default.
/// </summary>
public sealed class FenceLookTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static readonly ScreenMetrics Screen = new(1920, 1080);

    private static readonly GridSpace Grid = GridGeometry.GridDims(Screen);

    private static double BlockX => 1.0 / Grid.Cols;

    private static double BlockY => 1.0 / Grid.Rows;

    private static (ViewState View, WidgetInstance Fence, FenceFake Config) Made(ItemStyle kind, FillChoice background, int cols, int rows, int count)
    {
        var view = ViewState.Create("Home", Grid);
        var config = new FenceFake { Style = kind, Items = [.. Enumerable.Range(0, count).Select(i => $"{Desk}{i}")] };
        var fence = new WidgetInstance { Id = "fence", Config = config, Rect = Grid.Frac(new CellBox(20, 10, cols, rows)), Background = background };
        fence.Rect = FenceCells.Boxed(fence.Rect, Screen, config, FenceCells.GroundOf(fence));
        view.Add(fence);
        view.AddRange(config.Items.Select((key, i) => new WidgetInstance { Id = $"icon-{i}", Config = new DeskIconFake { Item = key }, Rect = new FracRect(0, 0, 0, 0) }));
        DesktopFences.Lay(view.Design, Screen);
        return (view, fence, config);
    }

    private static FracRect Icon(Arrangement layout, int index) => layout.Find($"icon-{index}")!.Rect;

    [Theory]
    [InlineData(ItemStyle.Grid)]
    [InlineData(ItemStyle.List)]
    [InlineData(ItemStyle.RowList)]
    public void S20210_a_transparent_fences_items_stand_one_block_apart_and_touch_on_its_card(ItemStyle kind)
    {
        foreach (var (background, block) in new[] { (FillChoice.Default(), 0), (FillChoice.Transparent(), 1) })
        {
            var (view, fence, config) = Made(kind, background, 40, 40, 12);
        var layout = view.Design;
            var body = FenceCells.Of(fence, config, Screen);
            var (first, second) = (Icon(layout, 0), Icon(layout, 1));
            if (kind == ItemStyle.List)
            {
                Assert.Equal(fence.W, first.W, 9);
                Assert.Equal(block * BlockY, second.Y - first.Bottom, 9);
            }
            else
            {
                Assert.Equal(block * BlockX, second.X - first.Right, 9);
                Assert.Equal(first.Y, second.Y, 9);
            }

            if (kind == ItemStyle.Grid)
            {
                Assert.True(body.Columns > 1);
                Assert.Equal(block * BlockY, Icon(layout, body.Columns).Y - first.Bottom, 9);
            }

            // The first box stands right under the title and the last one the body holds ends on the fence's own edges.
            Assert.Equal(fence.Y + FenceCells.TitleHeight(Screen), first.Y, 9);
            var last = FenceCells.Cell(body, body.First + body.Shown - 1);
            Assert.Equal(fence.X + fence.W, last.Right, 9);
            if (kind != ItemStyle.RowList)
            {
                // A line is one row whatever height it was given; its sizing keeps the height.
                Assert.Equal(fence.Y + fence.H, last.Bottom, 9);
            }

            // Laid, it stands: every box on the grid's lines, and a second pass moves nothing.
            Assert.False(DesktopFences.Lay(layout, Screen));
        }
    }

    [Fact]
    public void S20210_an_apart_fence_scrolls_by_whole_rows()
    {
        var (view, fence, config) = Made(ItemStyle.Grid, FillChoice.Transparent(), 30, 30, 30);
        var layout = view.Design;
        var body = FenceCells.Of(fence, config, Screen);
        Assert.True(body.MaxScroll(30) > 0);
        config.Scroll = 1;
        DesktopFences.Lay(layout, Screen);

        // The second row stands where the first did, and what is scrolled out or past the foot is hidden.
        Assert.Equal(fence.Y + FenceCells.TitleHeight(Screen), Icon(layout, body.Columns).Y, 9);
        var hidden = DesktopFences.Hidden(layout, Screen);
        Assert.Contains("icon-0", hidden);
        Assert.DoesNotContain($"icon-{body.Columns}", hidden);
        Assert.Equal(30 - body.Shown, hidden.Count);
    }

    [Fact]
    public void S20211_a_point_on_the_block_between_two_items_is_the_nearer_ones()
    {
        var body = FenceGrid.Body(ItemStyle.Grid, 0, 0, 320, 210, 100, 100, 0, 10, 10);
        Assert.Equal((3, 2), (body.Columns, body.Rows));
        Assert.Equal(0, body.SlotAt(104, 50));
        Assert.Equal(1, body.SlotAt(106, 50));
        Assert.Equal(1, body.SlotAt(106, 104));
        Assert.Equal(4, body.SlotAt(106, 106));
        Assert.Equal(-1, body.SlotAt(320, 50));
        Assert.Equal(-1, body.SlotAt(50, 210));
        Assert.Equal(-1, body.SlotAt(-1, 50));
    }

    [Fact]
    public void S20211_a_drop_in_an_apart_fence_takes_the_cell_it_is_laid_on()
    {
        var (view, fence, config) = Made(ItemStyle.Grid, FillChoice.Transparent(), 50, 40, 3);
        var layout = view.Design;
        var body = FenceCells.Of(fence, config, Screen);
        var target = FenceCells.Cell(body, 1);
        var icon = new WidgetInstance { Id = "x", Config = new DeskIconFake { Item = Desk + "x" }, Rect = target };
        view.Add(icon);
        var moving = new HashSet<string>(["x"], StringComparer.Ordinal);
        Assert.Equal(target, DesktopFences.DropCell(layout, target, Screen, moving));

        Assert.Equal(1, DesktopFences.Land(layout, ["x"], "x", Screen, (target.W, target.H)));
        Assert.Equal(1, config.Items.IndexOf(Desk + "x"));
        DesktopFences.Lay(layout, Screen);
        Assert.Equal(target, layout.Find("x")!.Rect);
    }

    [Fact]
    public void S20214_a_fences_default_item_background_is_the_desktop_icons_none_whatever_the_app_wide_one()
    {
        var design = new DesignState { ItemBackground = FillChoice.Of("#336699", 1), ItemTextColours = ColourPair.Of("#DDEEFF") };
        var fence = new WidgetInstance { Id = "fence", Config = new FenceFake() };
        Assert.Equal(FillKind.Transparent, ItemLook.Effective(design, fence).Kind);
        Assert.Equal(string.Empty, ItemLook.TextColour(design, fence, dark: true));
        Assert.Equal(new FenceItemInk(string.Empty, 0, string.Empty), ItemLook.OnFence(design, fence, dark: true));

        // Another widget follows the app-wide ones.
        var icon = new WidgetInstance { Id = "icon", Config = new DeskIconFake() };
        Assert.Equal("#336699", ItemLook.Effective(design, icon).Colours.Dark);
        Assert.Equal("#DDEEFF", ItemLook.TextColour(design, icon, dark: true));
    }

    [Fact]
    public void S20214_a_chosen_item_background_and_text_reach_the_icons_as_they_reach_the_card()
    {
        var design = new DesignState();
        var fence = new WidgetInstance { Id = "fence", Config = new FenceFake(), ItemBackground = FillChoice.Of("#336699", 0.8), ItemTextColours = ColourPair.Of("#ffcc00") };
        Assert.Equal(new FenceItemInk("#336699", 0.8, "#FFCC00"), ItemLook.OnFence(design, fence, dark: true));
        Assert.Equal("#FFCC00", ItemLook.TextColour(design, fence, dark: true));

        // A background shown before it is kept takes the place of the fence's own.
        Assert.Equal("#101010", ItemLook.OnFence(design, fence, dark: true, FillChoice.Of("#101010", 1)).Fill);
        Assert.Equal("#336699", ItemLook.OnFence(design, fence, dark: true).Fill);
    }

    [Fact]
    public void S20219_an_item_on_a_card_of_its_own_takes_that_cards_corners()
    {
        var design = new DesignState { CornerRadiusPx = 12 };
        var fence = new WidgetInstance { Id = "fence", Config = new FenceFake() };
        Assert.Null(ItemLook.OnFence(design, fence, dark: true).Radius);
        fence.Background = FillChoice.Transparent();
        Assert.Equal(12, ItemLook.OnFence(design, fence, dark: true).Radius);
    }

    [Theory]
    [InlineData("#101010", 1, "#FFFFFF", true)]
    [InlineData("#F0F0F0", 1, "#000000", true)]
    [InlineData("#F0F0F0", 0.3, "", false)]
    public void S20215_a_default_name_reads_on_a_background_that_covers_its_ground(string fill, double opacity, string text, bool covers)
    {
        var fence = new WidgetInstance { Id = "fence", Config = new FenceFake(), ItemBackground = FillChoice.Of(fill, opacity) };
        var ink = ItemLook.OnFence(new DesignState(), fence, dark: true);
        Assert.Equal(text, ink.Text);
        Assert.Equal(covers, ink.Covers);
    }
}
