using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19612] One undo history over every layout of a view: a step restores what it changed, a gesture's step the layout it
/// was made on, a step that adds or deletes a widget every layout; what the system changed on another layout since (an
/// arrival, a settle, a refit: no step) stays.
/// </summary>
public sealed class LayoutsUndoTests
{
    private static readonly WidgetId Clock = new("clock");
    private const string Desk = @"C:\Users\a\Desktop\";

    /// <summary>A view of clocks a, b and c on two layouts of two grids, every box whole cells of its own.</summary>
    private static (AppState State, ViewState View, Arrangement A, Arrangement B) TwoLayouts()
    {
        var view = ViewState.Create("Desk", new GridSpace(100, 100));
        var b = new Arrangement(view);
        b.Bind(new GridSpace(100, 20));
        view.AddLayout(b);
        foreach (var (id, x, y) in new[] { ("a", 0.1, 0.2), ("b", 0.3, 0.4), ("c", 0.5, 0.6) })
        {
            var widget = WidgetInstance.Create(Clock, new FracRect(x, 0.1, 0.1, 0.1));
            widget.Id = id;
            view.Add(widget, view.Layouts[0], _ => new FracRect(0.7, y, 0.2, 0.15));
        }

        Assert.Empty(view.CheckInvariants());
        return (new AppState { Views = [view], ActiveViewId = view.Id }, view, view.Layouts[0], b);
    }

    private static FracRect Box(Arrangement layout, string id) => layout.Find(id)!.Rect;

    [Fact]
    public void S19612_an_undo_of_a_gesture_on_one_layout_keeps_what_the_system_changed_on_another_since()
    {
        var (state, _, a, b) = TwoLayouts();
        var history = new LayoutHistory(state);
        var (aWas, bWas) = (Box(a, "a"), Box(b, "b"));

        // The gesture on A: a step.
        a.Find("a")!.Rect = new FracRect(0.4, 0.4, 0.1, 0.1);
        Assert.True(history.Commit(state, UndoAction.Move));
        var aMoved = Box(a, "a");

        // The system on B (an arrival's spot, a settle, a refit): no step.
        var bSettled = new FracRect(0.1, 0.8, 0.2, 0.15);
        b.Find("b")!.Rect = bSettled;
        history.Rebase(state);

        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Equal(aWas, Box(a, "a"));
        Assert.Equal(bSettled, Box(b, "b"));
        Assert.NotEqual(bWas, Box(b, "b"));
        Assert.Empty(a.View.CheckInvariants());

        Assert.Equal(UndoAction.Move, history.Redo(state));
        Assert.Equal(aMoved, Box(a, "a"));
        Assert.Equal(bSettled, Box(b, "b"));
    }

    [Fact]
    public void S19612_two_steps_on_different_layouts_are_undone_newest_first_each_its_own()
    {
        var (state, _, a, b) = TwoLayouts();
        var history = new LayoutHistory(state);
        var (aWas, cWas) = (Box(a, "a"), Box(b, "c"));

        a.Find("a")!.Rect = new FracRect(0.4, 0.4, 0.1, 0.1);
        Assert.True(history.Commit(state, UndoAction.Move));
        var aMoved = Box(a, "a");
        b.Find("c")!.Rect = new FracRect(0.1, 0.8, 0.2, 0.15);
        Assert.True(history.Commit(state, UndoAction.Resize));

        Assert.Equal(UndoAction.Resize, history.Undo(state));
        Assert.Equal(cWas, Box(b, "c"));
        Assert.Equal(aMoved, Box(a, "a"));

        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Equal(aWas, Box(a, "a"));
        Assert.Equal(cWas, Box(b, "c"));
    }

    [Fact]
    public void S19612_a_delete_and_an_add_are_undone_on_every_layout_and_a_later_system_move_stays()
    {
        var (state, view, a, b) = TwoLayouts();
        var history = new LayoutHistory(state);
        var (onA, onB) = (Box(a, "b"), Box(b, "b"));
        var orderB = b.Widgets.Select(w => w.Id).ToList();

        Assert.True(view.Remove("b"));
        Assert.True(history.Commit(state, UndoAction.Delete));
        var settled = new FracRect(0.6, 0.6, 0.1, 0.1);
        a.Find("c")!.Rect = settled;
        history.Rebase(state);

        Assert.Equal(UndoAction.Delete, history.Undo(state));
        Assert.Equal(onA, Box(a, "b"));
        Assert.Equal(onB, Box(b, "b"));
        Assert.Equal(orderB, b.Widgets.Select(w => w.Id));
        Assert.Equal(settled, Box(a, "c"));
        Assert.Empty(view.CheckInvariants());

        var added = WidgetInstance.Create(Clock, new FracRect(0.1, 0.7, 0.1, 0.1));
        view.Add(added, a, _ => new FracRect(0.1, 0.1, 0.2, 0.15));
        Assert.True(history.Commit(state, UndoAction.Add));
        b.Find("a")!.Rect = new FracRect(0.4, 0.2, 0.2, 0.15);
        history.Rebase(state);

        Assert.Equal(UndoAction.Add, history.Undo(state));
        Assert.Null(view.Find(added.Id));
        Assert.Null(a.Find(added.Id));
        Assert.Null(b.Find(added.Id));
        Assert.Equal(new FracRect(0.4, 0.2, 0.2, 0.15), Box(b, "a"));
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19612_the_undo_of_a_layout_saved_by_a_step_removes_that_layout_alone_and_keeps_the_others_as_they_are_now()
    {
        var (state, view, a, b) = TwoLayouts();
        var history = new LayoutHistory(state);
        var aWas = Box(a, "a");

        // The step saves a third layout (a preview adopted with its edit), put first in the list so no index matches.
        var c = new Arrangement(view);
        c.Bind(new GridSpace(50, 50));
        foreach (var placed in a.Widgets)
        {
            c.Place(new WidgetInstance(placed.Widget) { Rect = placed.Rect });
        }

        view.Arrange([.. view.Widgets], [c, a, b]);
        c.Find("a")!.Rect = new FracRect(0.2, 0.2, 0.2, 0.2);
        Assert.Empty(view.CheckInvariants());
        Assert.True(history.Commit(state, UndoAction.Move));

        // Since, without a step: the system moves b on B.
        var bSettled = new FracRect(0.1, 0.8, 0.2, 0.15);
        b.Find("b")!.Rect = bSettled;
        history.Rebase(state);

        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Equal([a.Grid, b.Grid], view.Layouts.Select(l => l.Grid));
        Assert.Same(a, view.Layouts[0]);
        Assert.Same(b, view.Layouts[1]);
        Assert.Equal(aWas, Box(a, "a"));
        Assert.Equal(bSettled, Box(b, "b"));
        Assert.Empty(view.CheckInvariants());

        // Its redo saves it again with the edit, and B keeps what the system did.
        Assert.Equal(UndoAction.Move, history.Redo(state));
        Assert.Equal(3, view.Layouts.Count);
        Assert.Equal(new FracRect(0.2, 0.2, 0.2, 0.2), Box(view.Layouts.Single(l => l.Grid == new GridSpace(50, 50)), "a"));
        Assert.Equal(bSettled, Box(b, "b"));
    }

    [Fact]
    public void S19612_layouts_are_matched_by_their_grid_not_their_place_in_the_list()
    {
        var (state, view, a, b) = TwoLayouts();
        var history = new LayoutHistory(state);
        var bWas = Box(b, "c");

        // The step on B, then, without a step, the list is B then A (a restore keeps the objects) and the system moves c on A.
        b.Find("c")!.Rect = new FracRect(0.1, 0.8, 0.2, 0.15);
        Assert.True(history.Commit(state, UndoAction.Resize));
        view.Arrange([.. view.Widgets], [b, a]);
        a.Find("c")!.Rect = new FracRect(0.6, 0.6, 0.1, 0.1);
        history.Rebase(state);

        Assert.Equal(UndoAction.Resize, history.Undo(state));
        Assert.Equal(bWas, Box(b, "c"));
        Assert.Equal(new FracRect(0.6, 0.6, 0.1, 0.1), Box(a, "c"));
    }

    [Fact]
    public void S19612_a_move_into_a_fence_on_one_layout_is_undone_with_its_items_and_the_boxes_of_every_layout()
    {
        var wide = new ScreenMetrics(1920, 1080);
        var small = new ScreenMetrics(1280, 800);
        var view = ViewState.Create("Desk", GridGeometry.GridDims(wide));
        var b = new Arrangement(view);
        b.Bind(GridGeometry.GridDims(small));
        view.AddLayout(b);
        var a = view.Layouts[0];
        var state = new AppState { Views = [view], ActiveViewId = view.Id };

        var fence = WidgetInstance.Create(new WidgetId("fence"), a.Grid.Frac(new Themia.Core.Widgets.CellBox(100, 20, 40, 40)));
        fence.Id = "fence";
        view.Add(fence, a, l => l.Grid.Frac(new Themia.Core.Widgets.CellBox(10, 30, 40, 40)));
        var icon = WidgetInstance.Create(new WidgetId("desktopItem"), a.Grid.Frac(new Themia.Core.Widgets.CellBox(10, 60, 9, 10)));
        ((IDesktopItemConfig)icon.Config!).Item = Desk + "a.txt";
        view.Add(icon, a, l => l.Grid.Frac(new Themia.Core.Widgets.CellBox(80, 60, 9, 10)));
        var history = new LayoutHistory(state);
        var (onA, onB) = (Box(a, icon.Id), Box(b, icon.Id));

        // Into the fence on A: the fence's items once, the icon laid on its cell on each layout.
        Assert.Equal(1, DesktopFences.MoveIn(a, "fence", [Desk + "a.txt"], 0));
        DesktopFences.Lay(a, wide);
        DesktopFences.Lay(b, small);
        Assert.True(history.Commit(state, UndoAction.Move));
        Assert.NotEqual(onA, Box(a, icon.Id));
        Assert.NotEqual(onB, Box(b, icon.Id));

        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Empty(((IHoldsDesktopItems)view.Find("fence")!.Config!).Items);
        Assert.Equal(onA, Box(a, icon.Id));
        Assert.Equal(onB, Box(b, icon.Id));
        Assert.Equal(2, DesktopFences.FreeIcons(a).Count + DesktopFences.FreeIcons(b).Count);
        Assert.Empty(view.CheckInvariants());
    }
    [Fact]
    public void S19954_an_undo_puts_a_fences_item_size_and_style_back_with_its_boxes()
    {
        var screen = new ScreenMetrics(1920, 1080);
        var view = ViewState.Create("Desk", GridGeometry.GridDims(screen));
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        var layout = view.OnlyLayout();
        var fence = WidgetInstance.Create(new WidgetId("fence"), layout.Grid.Frac(new Themia.Core.Widgets.CellBox(60, 20, 60, 40)));
        view.Add(fence);
        var config = (IHoldsDesktopItems)fence.Config;
        var icon = string.Empty;
        foreach (var name in new[] { "a.txt", "b.txt" })
        {
            var held = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0, 0, 0, 0));
            ((IDesktopItemConfig)held.Config).Item = Desk + name;
            view.Add(held);
            config.Items.Add(Desk + name);
            icon = held.Id;
        }

        DesktopFences.Lay(layout, screen);
        var history = new LayoutHistory(state);
        var before = (layout.Find(fence.Id)!.Rect, layout.Find(icon)!.Rect);

        (config.IconSize, config.IconLayout) = (DesktopIconSize.Large, DesktopIconLayout.Beside);
        DesktopFences.Lay(layout, screen);
        Assert.True(history.Commit(state, UndoAction.Change));
        var after = (layout.Find(fence.Id)!.Rect, layout.Find(icon)!.Rect);
        Assert.NotEqual(before, after);

        Assert.Equal(UndoAction.Change, history.Undo(state));
        Assert.Equal((DesktopIconSize.Medium, DesktopIconLayout.Below), (config.IconSize, config.IconLayout));
        Assert.Equal(before, (view.OnlyLayout().Find(fence.Id)!.Rect, view.OnlyLayout().Find(icon)!.Rect));
        Assert.False(DesktopFences.Lay(view.OnlyLayout(), screen));

        Assert.Equal(UndoAction.Change, history.Redo(state));
        Assert.Equal((DesktopIconSize.Large, DesktopIconLayout.Beside), (config.IconSize, config.IconLayout));
        Assert.Equal(after, (view.OnlyLayout().Find(fence.Id)!.Rect, view.OnlyLayout().Find(icon)!.Rect));

        // [S-19957] Its kind of list too, with a List's density.
        (config.Style, config.Density) = (Themia.Sdk.Items.ItemStyle.List, Themia.Sdk.Items.ItemDensity.Dense);
        DesktopFences.Lay(view.OnlyLayout(), screen);
        Assert.True(history.Commit(state, UndoAction.Change));
        Assert.Equal(UndoAction.Change, history.Undo(state));
        Assert.Equal((Themia.Sdk.Items.ItemStyle.Grid, after.Item2), (config.Style, view.OnlyLayout().Find(icon)!.Rect));
        config.Density = Themia.Sdk.Items.ItemDensity.Compact;
        Assert.Equal(UndoAction.Change, history.Redo(state));
        Assert.Equal((Themia.Sdk.Items.ItemStyle.List, Themia.Sdk.Items.ItemDensity.Dense), (config.Style, config.Density));
    }
}
