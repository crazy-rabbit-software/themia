using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19611] The Views page's commands on a view's layouts: Delete takes one out (never the view's only one) and an undo
/// brings it back exactly; Remake from lays one again as the fit from another, and an undo brings its old boxes back. Each is
/// one undo step.
/// </summary>
public sealed class LayoutCommandsTests
{
    private static readonly WidgetId Clock = new("clock");

    private static readonly GridSpace Full = new(192, 108);

    private static readonly GridSpace Wide = new(256, 144);

    private static readonly SizeDip IconCell = new(76, 84);

    /// <summary>A view of clocks a, b and c on 1920 × 1080 and 2560 × 1440, each layout's boxes and drawing order its own.</summary>
    private static (AppState State, ViewState View, Arrangement Full, Arrangement Wide) TwoLayouts()
    {
        var view = ViewState.Create("Desk", Full);
        var wide = new Arrangement(view);
        wide.Bind(Wide);
        view.AddLayout(wide);
        foreach (var (id, x, y) in new[] { ("a", 0.1, 0.2), ("b", 0.3, 0.4), ("c", 0.5, 0.6) })
        {
            var widget = WidgetInstance.Create(Clock, GridBoxes.OnLines(new FracRect(x, 0.1, 0.1, 0.1), Full));
            widget.Id = id;
            view.Add(widget, view.FirstLayout, _ => GridBoxes.OnLines(new FracRect(0.7, y, 0.2, 0.15), Wide));
        }

        Assert.True(wide.BringToFront("a"));
        Assert.Empty(view.CheckInvariants());
        return (new AppState { Views = [view], ActiveViewId = view.Id }, view, view.FirstLayout, wide);
    }

    private static List<(string Id, FracRect Box)> Boxes(Arrangement layout) => [.. layout.Widgets.Select(w => (w.Id, w.Rect))];

    [Fact]
    public void S19611_delete_takes_the_layout_out_and_an_undo_brings_it_back_with_its_boxes_and_order()
    {
        var (state, view, _, wide) = TwoLayouts();
        var history = new LayoutHistory(state);
        var was = Boxes(wide);

        Assert.True(LayoutCommands.Delete(view, Wide));
        Assert.True(history.Commit(state, UndoAction.Change));

        Assert.Null(LayoutPreviews.Saved(view, Wide));
        Assert.Equal([Full], view.Layouts.Select(l => l.Grid));
        Assert.Empty(view.CheckInvariants());

        Assert.Equal(UndoAction.Change, history.Undo(state));
        var back = LayoutPreviews.Saved(view, Wide);
        Assert.NotNull(back);
        Assert.Equal(was, Boxes(back));
        Assert.Equal(["b", "c", "a"], back.Widgets.Select(w => w.Id));
        Assert.Equal([Full, Wide], view.Layouts.Select(l => l.Grid));
        Assert.Empty(view.CheckInvariants());

        // Its redo deletes it again.
        Assert.Equal(UndoAction.Change, history.Redo(state));
        Assert.Null(LayoutPreviews.Saved(view, Wide));
    }

    [Fact]
    public void S19611_a_views_only_layout_and_a_design_are_never_deleted()
    {
        var (_, view, full, _) = TwoLayouts();
        Assert.True(LayoutCommands.Delete(view, Wide));

        Assert.False(LayoutCommands.CanDelete(full));
        Assert.False(LayoutCommands.Delete(view, Full));
        Assert.Same(full, Assert.Single(view.Layouts));

        // A grid the view has no layout of: nothing.
        Assert.False(LayoutCommands.Delete(view, new GridSpace(136, 76)));

        var design = ViewState.Create("Fresh");
        Assert.False(LayoutCommands.CanDelete(design.FirstLayout));
        Assert.Throws<InvalidOperationException>(() => design.RemoveLayout(design.FirstLayout));
    }

    [Fact]
    public void S19611_remake_lays_the_layout_as_the_fit_from_the_other_and_an_undo_brings_its_boxes_back()
    {
        var (state, view, full, wide) = TwoLayouts();
        var history = new LayoutHistory(state);
        var was = Boxes(wide);
        var held = wide.Widgets.ToList();

        // What the fit makes of Full on Wide's own screen (no display shows it), laid on a scratch layout of the same grid.
        var fit = new Arrangement(view);
        fit.KeyFrom(Wide, bound: true);
        var own = ArrangementScreens.Unshown(wide);
        LayoutFit.Derive(full, fit, own.Screen, own.Scale, IconCell);

        Assert.Equal([full], LayoutCommands.RemakeSources(wide));
        Assert.True(LayoutCommands.Remake(view, Wide, Full, own, IconCell));
        Assert.True(history.Commit(state, UndoAction.Change));

        Assert.Equal(Boxes(fit), Boxes(wide));
        Assert.NotEqual(was, Boxes(wide));
        Assert.All(wide.Widgets, w => Assert.Contains(w, held));
        Assert.Empty(view.CheckInvariants());

        Assert.Equal(UndoAction.Change, history.Undo(state));
        Assert.Equal(was, Boxes(LayoutPreviews.Saved(view, Wide)!));
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19611_remake_needs_two_saved_layouts_of_the_view()
    {
        var (_, view, _, _) = TwoLayouts();
        var own = new ArrangementMetrics(new ScreenMetrics(2560, 1440), 1, Settled: true);

        Assert.False(LayoutCommands.Remake(view, Wide, Wide, own, IconCell));
        Assert.False(LayoutCommands.Remake(view, Wide, new GridSpace(136, 76), own, IconCell));
        Assert.False(LayoutCommands.Remake(view, new GridSpace(136, 76), Full, own, IconCell));
        Assert.Empty(LayoutCommands.RemakeSources(ViewState.Create("Fresh").FirstLayout));
    }
}
