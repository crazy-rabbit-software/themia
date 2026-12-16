using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19300]..[S-19307] A view remembers the screen it was made on; a display paints that layout stretched over itself,
/// the content at one zoom, items whole cells of the stretched grid.
/// </summary>
public sealed class ScreenFitTests
{
    private static readonly SizeDip Made = new(1920, 1080);

    private static ScreenMetrics On(double width, double height) => GridGeometry.ViewScreen(new ScreenMetrics(width, height), Made);

    // ---- [S-19300] the view remembers it ---------------------------------------------------------------------------

    [Fact]
    public void S19300_the_made_on_screen_is_stored_and_read_back()
    {
        var state = AppState.CreateDefault();
        state.Views[0].OnlyLayout().MadeOn = new SizeDip(2560, 1440);

        var result = StateDocument.Parse(JsonSerializer.Serialize(state, StateJson.AppState));

        Assert.Equal(new SizeDip(2560, 1440), result.State!.Views[0].OnlyLayout().MadeOn);
        Assert.DoesNotContain(result.Repairs, r => r.Contains("made-on", StringComparison.Ordinal));
    }

    [Fact]
    public void S19300_a_view_with_none_stores_none()
    {
        var state = AppState.CreateDefault();
        var json = JsonSerializer.Serialize(state, StateJson.AppState);

        Assert.DoesNotContain("madeOn", json, StringComparison.Ordinal);
        Assert.Null(StateDocument.Parse(json).State!.Views[0].OnlyLayout().MadeOn);
    }

    [Theory]
    [InlineData("{\"width\":0,\"height\":1080}")]
    [InlineData("{\"width\":1920,\"height\":-5}")]
    public void S19300_a_made_on_screen_that_is_no_size_is_dropped_loudly(string madeOn)
    {
        var state = AppState.CreateDefault();
        var node = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(state, StateJson.AppState))!;
        node["views"]![0]!["layouts"]![0]!["madeOn"] = System.Text.Json.Nodes.JsonNode.Parse(madeOn);

        var result = StateDocument.Parse(node.ToJsonString());

        Assert.Null(result.State!.Views[0].OnlyLayout().MadeOn);
        Assert.Contains(result.Repairs, r => r.Contains("made-on", StringComparison.Ordinal));
    }

    [Fact]
    public void S19300_a_duplicate_takes_the_made_on_screen()
    {
        var state = AppState.CreateDefault();
        state.Views[0].OnlyLayout().MadeOn = new SizeDip(2560, 1440);

        var copy = ViewOps.Duplicate(state, state.Views[0].Id);

        Assert.Equal(new SizeDip(2560, 1440), copy!.OnlyLayout().MadeOn);
    }

    [Fact]
    public void S19300_an_undo_that_brings_a_view_back_brings_its_made_on_screen()
    {
        var state = AppState.CreateDefault();
        var view = state.Views[0];
        view.OnlyLayout().MadeOn = new SizeDip(2560, 1440);
        var shape = LayoutShape.Capture(state);
        state.Views.Remove(view);
        state.Views.Add(ViewState.Create("Other"));

        shape.RestoreInto(state);

        Assert.Equal(new SizeDip(2560, 1440), state.Views.Single(v => v.Id == view.Id).OnlyLayout().MadeOn);
    }

    [Fact]
    public void S19300_an_undo_keeps_the_made_on_screen_of_a_view_that_stayed()
    {
        var state = AppState.CreateDefault();
        var shape = LayoutShape.Capture(state);
        state.Views[0].OnlyLayout().MadeOn = new SizeDip(1920, 1080);

        shape.RestoreInto(state);

        Assert.Equal(new SizeDip(1920, 1080), state.Views[0].OnlyLayout().MadeOn);
    }

    // ---- [S-19301] which screen a view takes -----------------------------------------------------------------------

    private static SurfaceMetrics Surface(string view, double width, double height, bool settled = true, bool primary = false)
        => new(view, new ScreenMetrics(width, height), 1.0, settled) { Primary = primary };

    [Fact]
    public void S19301_a_view_takes_the_screen_of_the_settled_display_that_shows_it()
    {
        var state = AppState.CreateDefault();
        var id = state.Views[0].Id;

        var given = ViewScreens.Assign(state, [Surface(id, 2560, 1440)]);

        Assert.Equal(new SizeDip(2560, 1440), state.Views[0].OnlyLayout().MadeOn);
        Assert.Single(given);
    }

    [Fact]
    public void S19301_a_view_waits_while_its_display_has_not_settled()
    {
        var state = AppState.CreateDefault();
        var id = state.Views[0].Id;

        Assert.Empty(ViewScreens.Assign(state, [Surface(id, 2560, 1440, settled: false)]));
        Assert.Null(state.Views[0].OnlyLayout().MadeOn);
        Assert.False(ViewScreens.Waits(state, [Surface(id, 2560, 1440, settled: false)]));
    }

    [Fact]
    public void S19301_on_several_the_primary_is_taken_and_waited_for()
    {
        var state = AppState.CreateDefault();
        var id = state.Views[0].Id;
        var other = Surface(id, 1366, 768);

        Assert.Null(ViewScreens.Of(id, [other, Surface(id, 3440, 1440, settled: false, primary: true)]));
        Assert.Equal(new SizeDip(3440, 1440), ViewScreens.Of(id, [other, Surface(id, 3440, 1440, primary: true)]));
    }

    [Fact]
    public void S19301_without_the_primary_the_first_settled_is_taken()
    {
        var id = "v";

        var size = ViewScreens.Of(id, [Surface(id, 1280, 720, settled: false), Surface(id, 1536, 864), Surface(id, 2560, 1440), Surface("other", 800, 600, primary: true)]);

        // [S-19621] Its whole cells: 1536 x 864 DIPs are a screen of 1530 x 860.
        Assert.Equal(new SizeDip(1530, 860), size);
    }

    [Fact]
    public void S19301_a_view_that_has_one_keeps_it()
    {
        var state = AppState.CreateDefault();
        state.Views[0].OnlyLayout().MadeOn = Made;

        Assert.Empty(ViewScreens.Assign(state, [Surface(state.Views[0].Id, 2560, 1440)]));
        Assert.False(ViewScreens.Waits(state, [Surface(state.Views[0].Id, 2560, 1440)]));
        Assert.Equal(Made, state.Views[0].OnlyLayout().MadeOn);
    }

    // ---- [S-19302] the view's metrics on a display -----------------------------------------------------------------

    [Fact]
    public void S19302_the_layout_is_the_made_on_screen_and_the_display_is_shown()
    {
        var screen = On(3440, 1440);

        Assert.Equal((1920.0, 1080.0), (screen.Width, screen.Height));
        Assert.Equal(new SizeDip(3440, 1440), screen.Shown);
        Assert.Equal(GridGeometry.GridDims(new ScreenMetrics(1920, 1080)), GridGeometry.GridDims(screen));
    }

    [Fact]
    public void S19302_no_made_on_screen_lays_out_on_the_display()
    {
        var display = new ScreenMetrics(2560, 1440);

        Assert.Equal(display, GridGeometry.ViewScreen(display, null));
        Assert.Equal(display, GridGeometry.ViewScreen(display, new SizeDip(0, 1080)));
        Assert.Equal(1.0, display.Zoom);
    }

    [Fact]
    public void S19302_a_picture_on_a_page_is_on_the_displays_own_grid()
    {
        var own = On(2560, 1440).DisplayLayout();

        Assert.Equal((2560.0, 1440.0), (own.Width, own.Height));
        Assert.Equal(1.0, own.Zoom);
    }

    [Fact]
    public void S19302_the_doors_count_in_the_display()
    {
        var screen = On(3840, 2160);

        Assert.Equal((0.5, 0.25), GridGeometry.FractionAt(new DipPoint(1920, 540), screen));
        Assert.Equal(new DipPoint(1920, 540), GridGeometry.PointAt(0.5, 0.25, screen));
        Assert.Equal(new FracRect(0.25, 0.5, 0.5, 0.25), GridGeometry.FractionOf(new DipRect(960, 1080, 1920, 540), screen));
    }

    // ---- [S-19303] painted in the stored fraction ------------------------------------------------------------------

    [Theory]
    [InlineData(1920, 1200)]
    [InlineData(3440, 1440)]
    [InlineData(1080, 1920)]
    [InlineData(1366, 768)]
    public void S19303_touching_cards_touch_on_every_display(double width, double height)
    {
        var screen = On(width, height);
        var left = new FracRect(0, 0.2, 300 / 1920.0, 210 / 1080.0);
        var right = new FracRect(left.Right, 0.2, 110 / 1920.0, 100 / 1080.0);
        var under = new FracRect(0, left.Bottom, 110 / 1920.0, 100 / 1080.0);

        var (a, b, c) = (GridGeometry.PaintedCell(left, screen, 1), GridGeometry.PaintedCell(right, screen, 1), GridGeometry.PaintedCell(under, screen, 1));

        Assert.Equal(a.Right, b.X, 6);
        Assert.Equal(a.Bottom, c.Y, 6);
        // [S-19621] The display's whole cells (1366 x 768 is 1360 x 760).
        var whole = GridGeometry.PaintedCell(new FracRect(0, 0, 1, 1), screen, 1);
        Assert.Equal((GridGeometry.Extent(width), GridGeometry.Extent(height)), (whole.Width, whole.Height));
    }

    // ---- [S-19304] one zoom ----------------------------------------------------------------------------------------

    [Theory]
    [InlineData(1920, 1200, 1.0, 1.0, 1200 / 1080.0)]
    [InlineData(3440, 1440, 1440 / 1080.0, (3440 / 1920.0) / (1440 / 1080.0), 1.0)]
    [InlineData(1366, 768, 760 / 1080.0, (1360 / 1920.0) / (760 / 1080.0), 1.0)]
    [InlineData(1080, 1920, 1080 / 1920.0, 1.0, (1920 / 1080.0) / (1080 / 1920.0))]
    public void S19304_one_zoom_both_axes_the_rest_stretches_the_cells(double width, double height, double zoom, double across, double down)
    {
        var screen = On(width, height);

        Assert.Equal(zoom, screen.Zoom, 9);
        Assert.Equal(across, screen.StretchAcross, 9);
        Assert.Equal(down, screen.StretchDown, 9);
        // [S-19621] Over the display's whole cells (1366 x 768 is 1360 x 760).
        Assert.Equal(GridGeometry.Extent(width), screen.Width * screen.Zoom * screen.StretchAcross, 6);
        Assert.Equal(GridGeometry.Extent(height), screen.Height * screen.Zoom * screen.StretchDown, 6);
    }

    [Fact]
    public void S19304_on_the_screen_it_was_made_on_nothing_zooms_or_stretches()
    {
        var screen = On(1920, 1080);

        Assert.Equal((1.0, 1.0, 1.0), (screen.Zoom, screen.StretchAcross, screen.StretchDown));
    }

    // ---- [S-19305] items are whole stretched cells -----------------------------------------------------------------

    [Fact]
    public void S19305_an_item_is_as_many_cells_as_where_it_was_made_each_stretched()
    {
        var plain = new ItemGrid(10);
        var stretched = new ItemGrid(10) { StretchAcross = 1.2, StretchDown = 1.5 };

        Assert.Equal(60, ItemSize.Optimal(60, plain.Down));
        Assert.Equal(90, ItemSize.Optimal(60, stretched.Down), 9);
        Assert.Equal(132, ItemSize.Optimal(110, stretched.Across), 9);
        Assert.Equal(60, stretched.Whole(60), 9);
    }

    [Fact]
    public void S19305_a_list_shows_the_same_rows_in_a_box_stretched_down()
    {
        var plain = ItemSize.RowsOf(210, 30, new ItemGrid(10));
        var stretched = ItemSize.RowsOf(210 * 1.5, 30, new ItemGrid(10) { StretchDown = 1.5 });

        Assert.Equal(45, stretched.Pitch, 9);
        Assert.Equal(plain.Shown, stretched.Shown);
    }

    [Fact]
    public void S19305_a_tile_stands_on_stretched_cells()
    {
        var (w, h) = TileLayout.Size(new ItemGrid(10) { StretchAcross = 1.25, StretchDown = 1 });

        Assert.Equal(110 * 1.25, w, 9);
        Assert.Equal(100, h, 9);
    }

    [Fact]
    public void S19305_an_unusable_stretch_is_none()
    {
        var grid = new ItemGrid(10) { StretchAcross = double.NaN, StretchDown = 0 };

        Assert.Equal(60, grid.Across.Whole(60));
        Assert.Equal(60, grid.Down.Whole(60));
    }

    // ---- [S-19307] editing on a stretched display ------------------------------------------------------------------

    [Fact]
    public void S19307_a_box_drawn_on_a_stretched_display_settles_on_the_views_grid()
    {
        var screen = On(3440, 1440);
        var pitch = GridGeometry.CellDip;

        var drawn = GridGeometry.FractionOf(new DipRect(503, 211, 777, 333), screen);
        var settled = GridGeometry.Settle(drawn, screen);

        foreach (var edge in new[] { settled.X * 1920, settled.Right * 1920 })
        {
            Assert.Equal(Math.Round(edge / pitch), edge / pitch, 6);
        }

        var pitchDown = 1080.0 / GridGeometry.GridDims(screen).Rows;
        foreach (var edge in new[] { settled.Y * 1080, settled.Bottom * 1080 })
        {
            Assert.Equal(Math.Round(edge / pitchDown), edge / pitchDown, 6);
        }
    }
}
