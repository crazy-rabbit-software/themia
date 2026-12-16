using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19601] [S-19620] A layout belongs to a grid and its boxes are whole cells of it: a first run's views are designs on
/// 256 x 144 cells, which the first display that shows them binds to its own grid in the same mutation.
/// </summary>
public sealed class LayoutGridTests
{
    private static readonly SizeDip IconCell = new(76, 86);

    private static SurfaceMetrics Surface(string view, double width, double height)
        => new(view, new ScreenMetrics(width, height), 1.0, Settled: true) { Primary = true };

    private static bool OnLines(ViewLayout layout)
        => layout.Widgets.All(w => LayoutGrids.Cells(w.Rect, layout.Grid).Whole);

    [Fact]
    public void S19620_a_first_runs_views_are_designs_on_256_by_144_whole_cells()
    {
        var state = AppState.CreateDefault();

        Assert.NotEmpty(state.Views[0].Widgets);
        Assert.All(state.Views, v =>
        {
            Assert.False(v.OnlyLayout().Bound);
            Assert.Equal(new GridSpace(256, 144), v.OnlyLayout().Grid);
            Assert.True(OnLines(v.OnlyLayout()));
        });
    }

    [Fact]
    public void S19620_a_design_is_stored_marked_as_one()
    {
        var json = JsonSerializer.Serialize(AppState.CreateDefault(), StateJson.AppState);
        var layout = System.Text.Json.Nodes.JsonNode.Parse(json)!["views"]![0]!["layouts"]![0]!;

        Assert.Equal("""{"columns":256,"rows":144}""", layout["design"]!.ToJsonString());
        Assert.Null(layout["grid"]);
    }

    [Fact]
    public void S19613_the_first_settled_display_binds_a_design_to_its_grid_by_the_fit()
    {
        var state = AppState.CreateDefault();
        var layout = state.Views[0].OnlyLayout();
        var before = layout.Widgets.Select(w => w.Rect).ToList();

        var bound = LayoutSeed.Bind(state, [Surface(state.Views[0].Id, 1536, 864)], IconCell);

        // 1536 x 864 DIPs (1920 x 1080 at 125 %) are 153 x 86 whole cells.
        Assert.Equal((state.Views[0], new GridSpace(153, 86)), Assert.Single(bound));
        Assert.True(layout.Bound);
        Assert.Equal(new GridSpace(153, 86), layout.Grid);
        Assert.True(OnLines(layout));

        // [S-19603] The fit: a card that stood wholly on the design's screen stands wholly on the display's, any other in
        // reach; none overlapping another it did not overlap before.
        var after = layout.Widgets.Select(w => w.Rect).ToList();
        for (var i = 0; i < after.Count; i++)
        {
            Assert.True(Inside(before[i]) ? Inside(after[i]) : InReach(after[i]), $"{i} off the screen: {before[i]} -> {after[i]}");
            for (var j = i + 1; j < after.Count; j++)
            {
                Assert.True(Overlap(before[i], before[j]) || !Overlap(after[i], after[j]), $"{i} and {j} overlap now");
            }
        }

        static bool InReach(FracRect r) => r.X < 1 && r.Right > 0 && r.Y >= -1e-9 && r.Y < 1;
        static bool Inside(FracRect r) => r.X >= -1e-9 && r.Y >= -1e-9 && r.Right <= 1 + 1e-9 && r.Bottom <= 1 + 1e-9;
        static bool Overlap(FracRect a, FracRect b) => a.X < b.Right - 1e-9 && b.X < a.Right - 1e-9 && a.Y < b.Bottom - 1e-9 && b.Y < a.Bottom - 1e-9;
    }

    [Fact]
    public void S19620_a_design_of_the_displays_grid_binds_without_moving()
    {
        var state = AppState.CreateDefault();
        var layout = state.Views[0].OnlyLayout();
        var before = layout.Widgets.Select(w => w.Rect).ToList();

        LayoutSeed.Bind(state, [Surface(state.Views[0].Id, 2560, 1440)], IconCell);

        Assert.True(layout.Bound);
        Assert.Equal(before, layout.Widgets.Select(w => w.Rect));
    }

    [Fact]
    public void S19620_a_bound_layout_is_not_bound_again()
    {
        var state = AppState.CreateDefault();
        state.Views[0].OnlyLayout().Bind(new GridSpace(192, 108));

        Assert.Empty(LayoutSeed.Bind(state, [Surface(state.Views[0].Id, 2560, 1440)], IconCell));
        Assert.Equal(new GridSpace(192, 108), state.Views[0].OnlyLayout().Grid);
    }

    [Fact]
    public void S19620_a_box_bound_onto_a_grid_keeps_at_least_one_cell()
    {
        var view = ViewState.Create("v");
        view.Add(WidgetInstance.Create(new WidgetId("clock"), ViewLayout.DesignGrid.Frac(new CellBox(10, 10, 1, 1))));

        view.OnlyLayout().Bind(new GridSpace(64, 36));

        Assert.Equal(new GridSpace(64, 36).Frac(new CellBox(3, 3, 1, 1)), view.OnlyLayout().Widgets[0].Rect);
    }

    [Fact]
    public void S19620_a_view_made_for_a_display_belongs_to_its_grid_and_one_made_for_none_is_a_design()
    {
        Assert.Equal((new GridSpace(192, 108), true), (ViewState.Create("a", new GridSpace(192, 108)).OnlyLayout().Grid, ViewState.Create("a", new GridSpace(192, 108)).OnlyLayout().Bound));
        Assert.False(ViewState.Create("b").OnlyLayout().Bound);
    }

    [Fact]
    public void S19620_a_duplicate_copies_a_designs_mark()
    {
        var state = AppState.CreateDefault();

        var copy = ViewOps.Duplicate(state, state.Views[0].Id)!;

        Assert.False(copy.OnlyLayout().Bound);
        Assert.Equal(state.Views[0].OnlyLayout().Grid, copy.OnlyLayout().Grid);
    }

    [Fact]
    public void S19620_an_undo_to_before_the_binding_keeps_the_layout_bound_on_its_lines()
    {
        var state = AppState.CreateDefault();
        var shape = LayoutShape.Capture(state);
        LayoutSeed.Bind(state, [Surface(state.Views[0].Id, 1536, 864)], IconCell);
        var layout = state.Views[0].OnlyLayout();

        shape.RestoreInto(state);

        Assert.Same(layout, state.Views[0].OnlyLayout());
        Assert.True(layout.Bound);
        Assert.Equal(new GridSpace(153, 86), layout.Grid);
        Assert.True(OnLines(layout));
    }

    [Fact]
    public void S19620_an_undo_of_a_grid_change_brings_the_grid_back()
    {
        var state = AppState.CreateDefault();
        state.Views[0].OnlyLayout().Bind(new GridSpace(192, 108));
        var shape = LayoutShape.Capture(state);
        state.Views[0].OnlyLayout().KeyFrom(new GridSpace(128, 80), bound: true);

        Assert.False(shape.SameLayout(LayoutShape.Capture(state)));
        shape.RestoreInto(state);

        Assert.Equal(new GridSpace(192, 108), state.Views[0].OnlyLayout().Grid);
    }

    [Fact]
    public void S19620_a_grid_past_any_screen_is_no_grid()
    {
        Assert.True(LayoutGrids.IsSane(new GridSpace(1, 1)));
        Assert.True(LayoutGrids.IsSane(new GridSpace(2048, 2048)));
        Assert.False(LayoutGrids.IsSane(new GridSpace(0, 108)));
        Assert.False(LayoutGrids.IsSane(new GridSpace(2049, 108)));
        Assert.Throws<ArgumentOutOfRangeException>(() => ViewState.Create("v").OnlyLayout().Bind(new GridSpace(-1, 5)));
    }
}
