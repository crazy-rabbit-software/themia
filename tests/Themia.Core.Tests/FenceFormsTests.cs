using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20844] [S-20845] A fence at every size: its forms, and the grid's cells it stands on.</summary>
public sealed class FenceFormsTests
{
    private static readonly SizeDip Box = new(80, 100);
    private static readonly ScreenMetrics Screen = new(1536, 864);
    private static readonly GridSpace Grid = GridGeometry.GridDims(Screen);

    [Theory]
    [InlineData(20, 20, FenceForm.Alone)]
    [InlineData(100, 30, FenceForm.Alone)]
    [InlineData(600, 20, FenceForm.Strip)]
    [InlineData(60, 160, FenceForm.Marks)]
    [InlineData(300, 100, FenceForm.TitledMarks)]
    [InlineData(80, 400, FenceForm.Titled)]
    [InlineData(110, 130, FenceForm.Titled)]
    [InlineData(800, 800, FenceForm.Titled)]
    public void S20844_the_icon_boxes_go_before_the_name_and_the_icons_before_the_fence_itself(double w, double h, FenceForm form)
        => Assert.Equal(form, FenceForms.Fit(new FenceFake(), w, h, 30, Box));

    [Fact]
    public void S20844_a_column_of_small_boxes_without_room_for_the_name_is_the_icons()
        => Assert.Equal(FenceForm.Marks, FenceForms.Fit(new FenceFake(), 60, 160, 30, new SizeDip(60, 90)));

    [Fact]
    public void S20844_a_rolled_up_fence_is_its_title_bar_whatever_its_box()
    {
        var up = new FenceFake();
        up.Head.RolledUp = true;
        Assert.Equal(FenceForm.Titled, FenceForms.Fit(up, 60, 30, 30, Box));
    }

    [Fact]
    public void S20844_a_larger_fence_never_has_a_poorer_form()
    {
        for (var w = 20; w <= 800; w += 10)
        {
            for (var h = 20; h <= 800; h += 10)
            {
                var here = FenceForms.Fit(new FenceFake(), w, h, 30, Box);
                Assert.True(FenceForms.Fit(new FenceFake(), w + 10, h, 30, Box) <= here, $"wider than {w} x {h}");
                Assert.True(FenceForms.Fit(new FenceFake(), w, h + 10, 30, Box) <= here, $"taller than {w} x {h}");
            }
        }
    }

    [Fact]
    public void S20845_a_fence_stands_on_any_whole_cells_and_at_least_one()
    {
        for (var cols = 1; cols < 40; cols++)
        {
            var rect = new FracRect(3.0 / Grid.Cols, 5.0 / Grid.Rows, cols / (double)Grid.Cols, (cols + 1.0) / Grid.Rows);
            var snapped = FenceCells.Snap(rect, Screen);
            Assert.Equal(cols, snapped.W * Grid.Cols, 6);
            Assert.Equal(cols + 1, snapped.H * Grid.Rows, 6);
        }

        Assert.Equal(1, FenceCells.Snap(new FracRect(0, 0, 0, 0), Screen).W * Grid.Cols, 6);
    }

    [Fact]
    public void S20845_a_new_fence_is_whole_icon_boxes_and_one_cell_more_is_not()
    {
        var boxed = FenceCells.Boxed(new FracRect(0.1, 0.1, 0.2, 0.3), Screen, new FenceFake());
        Assert.Equal(boxed, FenceCells.Boxed(boxed, Screen, new FenceFake()));

        // One cell more is not whole boxes: made anew it would go back to them, laid it stays where the user left it.
        var wider = boxed with { W = boxed.W + (1.0 / Grid.Cols) };
        var taller = boxed with { H = boxed.H + (1.0 / Grid.Rows) };
        Assert.NotEqual(wider.W, FenceCells.Boxed(wider, Screen, new FenceFake()).W, 6);
        Assert.Equal(wider.W, FenceCells.Snap(wider, Screen).W, 6);
        Assert.Equal(taller.H, FenceCells.Snap(taller, Screen).H, 6);
    }

    [Fact]
    public void S20844_a_fence_too_small_for_an_icon_hides_its_icons_and_takes_a_drop_on_all_of_it()
    {
        var view = ViewState.Create("Home", Grid);
        var small = new FracRect(10.0 / Grid.Cols, 10.0 / Grid.Rows, 4.0 / Grid.Cols, 4.0 / Grid.Rows);
        var config = new FenceFake();
        view.Add(new WidgetInstance { Id = "fence", Config = config, Rect = small });

        Assert.Equal(FenceForm.Alone, FenceCells.Form(small, config, Screen));
        Assert.Equal(0, FenceCells.Of(small, config, Screen).Rows);
        var over = DesktopFences.RolledUnder(FenceIndex.Of(view.Design), small.X + (small.W * 0.9), small.Y + (small.H * 0.9), Screen, new HashSet<string>(StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal));
        Assert.NotNull(over);
        Assert.True(over.Value.OnHead);
    }
}
