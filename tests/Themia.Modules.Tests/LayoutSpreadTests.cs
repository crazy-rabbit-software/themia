using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19606] [S-19607] [S-19612] A widget added on one layout of a view is placed on every other (its relative place, its
/// cells, its sizing there, the nearest free room, as one block with what it came with); one deleted leaves every layout and
/// its undo brings it back on each; a duplicate copies every layout. On hand-built views of layouts of different grids.
/// </summary>
public sealed class LayoutSpreadTests
{
    private static readonly WidgetId Clock = new("clock");

    /// <summary>1920 x 1080, 2560 x 1440 and 1500 x 1000 DIPs: three screens of three shapes.</summary>
    private static readonly GridSpace A = new(192, 108), B = new(256, 144), C = new(150, 100);

    /// <summary>A view with one layout of each grid, the first first.</summary>
    private static (AppState State, ViewState View) View(params GridSpace[] grids)
    {
        var view = ViewState.Create("Desk", grids[0]);
        foreach (var grid in grids.Skip(1))
        {
            var layout = new Arrangement(view);
            layout.Bind(grid);
            view.AddLayout(layout);
        }

        return (new AppState { Views = [view], ActiveViewId = view.Id }, view);
    }

    /// <summary>A clock's natural size in whole cells at scale 1: a cell is 10 DIP on every screen.</summary>
    private static (int W, int H) Natural()
    {
        var natural = SizeFit.Of(WidgetInstance.Create(Clock, default)).Natural;
        return (GridSpace.Up(natural.Width / GridGeometry.CellDip), GridSpace.Up(natural.Height / GridGeometry.CellDip));
    }

    /// <summary>A new clock <paramref name="id"/> at its natural cells from (<paramref name="col"/>, <paramref name="row"/>) of <paramref name="on"/>.</summary>
    private static WidgetInstance At(string id, Arrangement on, int col, int row)
    {
        var (w, h) = Natural();
        var widget = WidgetInstance.Create(Clock, on.Grid.Frac(new CellBox(col, row, w, h)));
        widget.Id = id;
        return widget;
    }

    /// <summary>Widget <paramref name="id"/>'s box on <paramref name="layout"/> as cells, asserting it is whole cells.</summary>
    private static CellBox Cells(Arrangement layout, string id)
    {
        var (box, whole) = GridBoxes.Cells(layout.Find(id)!.Rect, layout.Grid);
        Assert.True(whole, $"'{id}' stands off the lines of {layout.Grid}: {layout.Find(id)!.Rect}");
        return box;
    }

    private static List<string> Order(Arrangement layout) => [.. layout.Widgets.Select(w => w.Id)];

    /// <summary>Every layout: its grid, then each widget's id and box in drawing order.</summary>
    private static List<string> Shape(ViewState view)
        => [.. view.Layouts.Select(l => $"{l.Grid}: {string.Join("; ", l.Widgets.Select(w => $"{w.Id} {w.Rect}"))}")];

    [Fact]
    public void S19606_a_widget_added_on_one_layout_is_placed_on_every_other_at_its_relative_place_in_its_cells()
    {
        var (_, view) = View(A, B, C);
        var (w, h) = Natural();
        var clock = At("x", view.Layouts[0], 96, 27);

        view.Add(clock, view.Layouts[0], ArrangementScreens.Unshown);

        Assert.Same(clock, view.Layouts[0].Find("x"));
        Assert.Equal(new CellBox(96, 27, w, h), Cells(view.Layouts[0], "x"));
        // Half across and a quarter down on each, in the same cells.
        Assert.Equal(new CellBox(128, 36, w, h), Cells(view.Layouts[1], "x"));
        Assert.Equal(new CellBox(75, 25, w, h), Cells(view.Layouts[2], "x"));
        Assert.All(view.Layouts, l => Assert.Same(clock.Widget, l.Find("x")!.Widget));
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19606_on_a_layout_a_display_shows_it_is_held_to_its_sizing_at_that_displays_scale()
    {
        var (_, view) = View(A, B, C);
        var (second, third) = (view.Layouts[1], view.Layouts[2]);
        // One cell: under the clock's least size anywhere.
        var clock = WidgetInstance.Create(Clock, A.Frac(new CellBox(96, 27, 1, 1)));
        clock.Id = "x";

        // The second layout shown on a display whose widgets are at 200 %: the clock's content takes twice the DIPs there.
        view.Add(clock, view.Layouts[0], l => ReferenceEquals(l, second) ? new ArrangementMetrics(ArrangementScreens.Own(l), 2, Settled: true) : ArrangementScreens.Unshown(l));

        CellBox Least(Arrangement layout, double scale)
        {
            var limits = SizeFit.Limits(clock, ArrangementScreens.Own(layout), scale)!;
            var w = GridSpace.Nearest(limits.Width.Min * layout.Grid.Cols);
            return new CellBox(0, 0, w, GridSpace.Nearest(limits.At(limits.Width.Min).Height.Min * layout.Grid.Rows));
        }

        var (doubled, plain) = (Cells(second, "x"), Cells(third, "x"));
        Assert.Equal((Least(second, 2).W, Least(second, 2).H), (doubled.W, doubled.H));
        Assert.Equal((Least(third, 1).W, Least(third, 1).H), (plain.W, plain.H));
        Assert.True(doubled.W > plain.W);
        Assert.Equal((128, 36), (doubled.X, doubled.Y));
    }

    [Fact]
    public void S19606_a_display_not_settled_yet_writes_nothing_by_its_metrics_the_layouts_own_grid_stands_in()
    {
        var (_, view) = View(A, B);
        var second = view.Layouts[1];
        var (w, h) = Natural();

        view.Add(At("x", view.Layouts[0], 96, 27), view.Layouts[0], l => ReferenceEquals(l, second) ? new ArrangementMetrics(ArrangementScreens.Own(l), 2, Settled: false) : ArrangementScreens.Unshown(l));

        Assert.Equal(new CellBox(128, 36, w, h), Cells(second, "x"));
    }

    [Fact]
    public void S19606_a_place_taken_on_another_layout_moves_it_to_the_nearest_free_room()
    {
        var (_, view) = View(A, B);
        var second = view.Layouts[1];
        var (w, h) = Natural();
        view.Add(At("y", second, 128, 36), second, ArrangementScreens.Unshown);

        // Placed where y stands on the first layout (the user's own choice there); on the second its place is y's.
        view.Add(At("x", view.Layouts[0], 96, 27), view.Layouts[0], ArrangementScreens.Unshown);

        var (x, y) = (Cells(second, "x"), Cells(second, "y"));
        Assert.Equal(new CellBox(128, 36, w, h), y);
        Assert.False(x.Overlaps(y));
        Assert.Equal((w, h), (x.W, x.H));
        Assert.True(Math.Max(Math.Abs(x.X - 128), Math.Abs(x.Y - 36)) <= Math.Max(w, h), $"not the nearest room: {x}");
        Assert.Equal(new CellBox(96, 27, w, h), Cells(view.Layouts[0], "x"));
    }

    [Fact]
    public void S19606_with_no_free_room_it_stays_at_its_relative_place_overlapping()
    {
        var (_, view) = View(A, new GridSpace(60, 40));
        var full = view.Layouts[1];
        var (w, h) = Natural();
        var wall = WidgetInstance.Create(new WidgetId("notes"), full.Grid.Frac(new CellBox(0, 0, 60, 40)));
        wall.Id = "wall";
        view.Add(wall, full, ArrangementScreens.Unshown);

        view.Add(At("x", view.Layouts[0], 96, 27), view.Layouts[0], ArrangementScreens.Unshown);

        Assert.Equal(new CellBox(30, 10, w, h), Cells(full, "x"));
        Assert.True(Cells(full, "x").Overlaps(Cells(full, "wall")));
    }

    [Fact]
    public void S19606_a_block_spreads_as_one_and_touching_widgets_still_touch()
    {
        var (_, view) = View(A, B);
        var (w, h) = Natural();
        var block = new[] { At("x", view.Layouts[0], 10, 10), At("y", view.Layouts[0], 10 + w, 10) };

        view.Add(block, view.Layouts[0], ArrangementScreens.Unshown);

        var (x, y) = (Cells(view.Layouts[1], "x"), Cells(view.Layouts[1], "y"));
        // The block's corner at its relative place (10/192 and 10/108 of the second's 256 x 144), the offsets kept.
        Assert.Equal(new CellBox(13, 13, w, h), x);
        Assert.Equal(new CellBox(13 + w, 13, w, h), y);
        Assert.Equal(["x", "y"], Order(view.Layouts[1]));
    }

    [Fact]
    public void S19606_a_box_hung_over_the_edge_is_never_out_of_reach_on_another_layout()
    {
        var (_, view) = View(A, C);
        var narrow = view.Layouts[1];

        view.Add(At("x", view.Layouts[0], 190, 106), view.Layouts[0], ArrangementScreens.Unshown);

        var box = narrow.Find("x")!.Rect;
        Assert.Equal(GridGeometry.Clamp(box, ArrangementScreens.Own(narrow)), box);
        Cells(narrow, "x");
    }

    [Fact]
    public void S19606_a_widget_added_to_a_view_of_one_layout_is_placed_as_it_is()
    {
        var (_, view) = View(A);
        var clock = At("x", view.Layouts[0], 96, 27);
        var box = clock.Rect;

        view.Add(clock, view.Layouts[0], ArrangementScreens.Unshown);

        Assert.Same(clock, Assert.Single(view.OnlyLayout().Widgets));
        Assert.Equal(box, clock.Rect);
    }

    [Fact]
    public void S19606_a_widget_the_view_holds_already_or_a_layout_of_another_view_is_refused()
    {
        var (_, view) = View(A, B);
        var clock = At("x", view.Layouts[0], 96, 27);
        view.Add(clock, view.Layouts[0], ArrangementScreens.Unshown);

        Assert.Throws<ArgumentException>(() => view.Add(clock, view.Layouts[0], ArrangementScreens.Unshown));
        Assert.Throws<ArgumentException>(() => view.Add(At("y", view.Layouts[0], 0, 0), ViewState.Create("Other", A).Layouts[0], ArrangementScreens.Unshown));
        Assert.Empty(view.CheckInvariants());
    }

    /// <summary>The plan of a paste of <paramref name="ids"/> taken from <paramref name="from"/>, landing with its corner at (col, row) of <paramref name="on"/>.</summary>
    private static PastePlan Paste(Arrangement from, string[] ids, PlacementMode mode, Arrangement on, int col, int row)
    {
        var payload = PlacementPayload.FromView(from, ids, mode)!;
        var bounds = BlockGeometry.Bounds([.. payload.Widgets.Select(w => w.Rect)]);
        var (x, y) = (on.Grid.X(col) + (bounds.W / 2), on.Grid.Y(row) + (bounds.H / 2));
        return payload.Plan(x, y, ArrangementScreens.Own(on));
    }

    [Fact]
    public void S19606_a_copy_pasted_into_its_view_stands_by_its_original_on_every_layout_as_it_does_where_it_was_pasted()
    {
        var (state, view) = View(A, B, C);
        var (w, h) = Natural();
        view.Add(At("x", view.Layouts[0], 10, 10), view.Layouts[0], ArrangementScreens.Unshown);
        view.Layouts[1].Find("x")!.Rect = B.Frac(new CellBox(150, 100, w, h));

        var plan = Paste(view.Layouts[0], ["x"], PlacementMode.Copy, view.Layouts[0], 10 + w + 5, 10);
        state.ApplyPlacement(plan, view.Id, v => v.Layouts[0], ArrangementScreens.Unshown);

        var copy = Assert.Single(plan.Roots);
        Assert.Equal(new CellBox(10 + w + 5, 10, w, h), Cells(view.Layouts[0], copy));
        Assert.Equal(new CellBox(150 + w + 5, 100, w, h), Cells(view.Layouts[1], copy));
        var there = Cells(view.Layouts[2], "x");
        Assert.Equal(there with { X = there.X + w + 5 }, Cells(view.Layouts[2], copy));
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19606_a_copy_pasted_into_another_view_takes_its_relative_place_on_its_other_layouts()
    {
        var (state, view) = View(A, B);
        var (source, _) = View(A);
        var from = source.Views[0];
        from.Add(At("x", from.Layouts[0], 96, 27), from.Layouts[0], ArrangementScreens.Unshown);
        state.Views.Add(from);
        var (w, h) = Natural();

        var plan = Paste(from.Layouts[0], ["x"], PlacementMode.Copy, view.Layouts[0], 20, 20);
        state.ApplyPlacement(plan, view.Id, v => v.Layouts[0], ArrangementScreens.Unshown);

        var copy = Assert.Single(plan.Roots);
        Assert.Equal(new CellBox(20, 20, w, h), Cells(view.Layouts[0], copy));
        Assert.Equal(new CellBox(27, 27, w, h), Cells(view.Layouts[1], copy));
        Assert.NotNull(from.Layouts[0].Find("x"));
    }

    [Fact]
    public void S19606_a_cut_pasted_in_its_view_moves_on_the_layout_it_lands_on_alone()
    {
        var (state, view) = View(A, B);
        var (w, h) = Natural();
        view.Add([At("x", view.Layouts[0], 10, 10), At("y", view.Layouts[0], 100, 60)], view.Layouts[0], ArrangementScreens.Unshown);
        var placed = view.Layouts.Select(l => l.Find("x")).ToList();
        var elsewhere = view.Layouts[1].Find("x")!.Rect;
        var orderThere = Order(view.Layouts[1]);

        var plan = Paste(view.Layouts[0], ["x"], PlacementMode.Move, view.Layouts[0], 60, 40);
        state.ApplyPlacement(plan, view.Id, v => v.Layouts[0], ArrangementScreens.Unshown);

        Assert.Equal(new CellBox(60, 40, w, h), Cells(view.Layouts[0], "x"));
        Assert.Equal(["y", "x"], Order(view.Layouts[0]));
        Assert.Equal(elsewhere, view.Layouts[1].Find("x")!.Rect);
        Assert.Equal(orderThere, Order(view.Layouts[1]));
        Assert.Equal(placed, view.Layouts.Select(l => l.Find("x")));
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19607_a_widget_handed_to_another_view_leaves_every_layout_of_its_own_and_one_undo_brings_it_back_on_each()
    {
        var (state, view) = View(A, B);
        view.Add([At("x", view.Layouts[0], 10, 10), At("y", view.Layouts[0], 100, 60)], view.Layouts[0], ArrangementScreens.Unshown);
        Assert.True(view.Layouts[1].SendToBack("y"));
        view.Layouts[1].Find("x")!.Rect = B.Frac(new CellBox(150, 100, 20, 10));
        var (target, _) = View(A, C);
        var other = target.Views[0];
        state.Views.Add(other);
        var before = (Shape(view), Shape(other));
        var history = new LayoutHistory(state);

        // A drag handed to a display showing the other view: a move, landing on its first layout.
        var plan = Paste(view.Layouts[0], ["x"], PlacementMode.Move, other.Layouts[0], 40, 20);
        state.ApplyPlacement(plan, other.Id, v => v.Layouts[0], ArrangementScreens.Unshown);
        Assert.True(history.Commit(state, UndoAction.Move));
        var after = (Shape(view), Shape(other));

        Assert.All(view.Layouts, l => Assert.Null(l.Find("x")));
        Assert.Null(view.Find("x"));
        Assert.All(other.Layouts, l => Assert.NotNull(l.Find("x")));
        Assert.Equal((40, 20), (Cells(other.Layouts[0], "x").X, Cells(other.Layouts[0], "x").Y));
        Assert.Empty(view.CheckInvariants());
        Assert.Empty(other.CheckInvariants());

        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Equal(before.Item1, Shape(state.Views[0]));
        Assert.Equal(before.Item2, Shape(state.Views[1]));

        Assert.Equal(UndoAction.Move, history.Redo(state));
        Assert.Equal(after.Item1, Shape(state.Views[0]));
        Assert.Equal(after.Item2, Shape(state.Views[1]));
    }

    [Fact]
    public void S19607_a_widget_deleted_leaves_every_layout_its_undo_brings_it_back_on_each_at_its_box_and_place_and_redo_takes_it_again()
    {
        var (state, view) = View(A, B);
        var (w, h) = Natural();
        view.Add([At("x", view.Layouts[0], 10, 10), At("y", view.Layouts[0], 100, 60), At("z", view.Layouts[0], 10, 60)], view.Layouts[0], ArrangementScreens.Unshown);
        Assert.True(view.Layouts[1].SendToBack("y"));
        view.Layouts[1].Find("y")!.Rect = B.Frac(new CellBox(200, 100, w, h));
        var before = Shape(view);
        var history = new LayoutHistory(state);

        Assert.Equal(1, view.RemoveAll(widget => widget.Id == "y"));
        Assert.True(history.Commit(state, UndoAction.Delete));
        var after = Shape(view);
        Assert.All(view.Layouts, l => Assert.Null(l.Find("y")));

        Assert.Equal(UndoAction.Delete, history.Undo(state));
        Assert.Equal(before, Shape(view));
        Assert.Equal(["x", "y", "z"], Order(view.Layouts[0]));
        Assert.Equal(["y", "x", "z"], Order(view.Layouts[1]));
        Assert.Equal(new CellBox(200, 100, w, h), Cells(view.Layouts[1], "y"));
        Assert.Empty(view.CheckInvariants());

        Assert.Equal(UndoAction.Delete, history.Redo(state));
        Assert.Equal(after, Shape(view));
        Assert.All(view.Layouts, l => Assert.Null(l.Find("y")));
    }

    [Fact]
    public void S19612_a_duplicated_view_copies_every_layout_with_its_grid_boxes_and_order_under_new_ids()
    {
        var (state, view) = View(A, B);
        view.Add([At("x", view.Layouts[0], 10, 10), At("y", view.Layouts[0], 100, 60)], view.Layouts[0], ArrangementScreens.Unshown);
        Assert.True(view.Layouts[1].SendToBack("y"));
        view.Layouts[1].Find("x")!.Rect = B.Frac(new CellBox(150, 100, 30, 12));

        var copy = ViewOps.Duplicate(state, view.Id)!;

        Assert.Same(copy, state.Views[1]);
        Assert.Empty(copy.CheckInvariants());
        Assert.Equal(view.Layouts.Select(l => (l.Grid, l.Bound)), copy.Layouts.Select(l => (l.Grid, l.Bound)));
        var ids = view.Widgets.Zip(copy.Widgets).ToDictionary(pair => pair.Second.Id, pair => pair.First.Id);
        Assert.DoesNotContain(copy.Widgets, w => view.Find(w.Id) is not null);
        for (var l = 0; l < view.Layouts.Count; l++)
        {
            Assert.Equal(Order(view.Layouts[l]), Order(copy.Layouts[l]).Select(id => ids[id]));
            Assert.All(copy.Layouts[l].Widgets, w => Assert.Equal(view.Layouts[l].Find(ids[w.Id])!.Rect, w.Rect));
        }

        Assert.NotSame(view.Find("x")!.Config, copy.Find(ids.Single(pair => pair.Value == "x").Key)!.Config);
    }

    [Fact]
    public void S19612_a_duplicate_of_a_design_keeps_the_mark()
    {
        var state = new AppState { Views = [ViewState.Create("Seed")], ActiveViewId = string.Empty };

        var copy = ViewOps.Duplicate(state, state.Views[0].Id)!;

        Assert.False(copy.OnlyLayout().Bound);
        Assert.Equal(Arrangement.DesignGrid, copy.OnlyLayout().Grid);
    }
}
