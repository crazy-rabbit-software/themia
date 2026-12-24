using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-884] [S-889] [S-20897] An undo and a change taken back restore a view's arrangement whole: its grid, its boxes and its
/// drawing order, every surviving object the one it was. What the system changed since (an arrival, a settle: no step) stays.
/// </summary>
public sealed class ArrangementUndoTests : IDisposable
{
    private static readonly WidgetId Clock = new("clock");
    private const string Desk = @"C:\Users\a\Desktop\";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "themia-tests", Guid.NewGuid().ToString("n"));

    public ArrangementUndoTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch (IOException)
        {
            // ignore: temp cleanup is best effort and must not fail a test run
        }
    }

    /// <summary>A view of clocks a, b and c on a grid of 100 x 100.</summary>
    private static (AppState State, ViewState View) Three()
    {
        var view = ViewState.Create("Desk", new GridSpace(100, 100));
        foreach (var (id, x) in new[] { ("a", 10), ("b", 30), ("c", 50) })
        {
            var widget = WidgetInstance.Create(Clock, view.Design.Grid.Frac(new CellBox(x, 10, 10, 10)));
            widget.Id = id;
            view.Add(widget);
        }

        return (new AppState { Views = [view], ActiveViewId = view.Id }, view);
    }

    private static string Shape(ViewState view) => $"{view.Design.Grid} {view.Design.Area}: {string.Join("; ", view.Design.Widgets.Select(w => $"{w.Id} {GridBoxes.Cells(w.Rect, view.Design.Grid).Box}"))}";

    private static void Move(ViewState view, string id, int x, int y) => view.Design.Find(id)!.Rect = view.Design.Grid.Frac(new CellBox(x, y, 10, 10));

    /// <summary>What an edit on a finer display does to the design: its grid and every box anew.</summary>
    private static void Finer(ViewState view)
    {
        view.Design.MadeOn(new GridSpace(200, 200), new GridSpace(200, 190));
        foreach (var (widget, i) in view.Design.Widgets.Select((w, i) => (w, i)))
        {
            widget.Rect = view.Design.Grid.Frac(new CellBox(21 + (40 * i), 21, 21, 21));
        }
    }

    [Fact]
    public void S20897_an_undo_restores_the_boxes_and_the_order_on_the_same_objects()
    {
        var (state, view) = Three();
        var shape = Shape(view);
        var (widgets, design, placed) = (view.Widgets.ToList(), view.Design, view.Design.Widgets.ToList());
        var history = new LayoutHistory(state);

        Move(view, "a", 40, 40);
        Assert.True(view.Design.SendToBack("c"));
        Assert.True(history.Commit(state, UndoAction.Move));
        var moved = Shape(view);

        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Equal(shape, Shape(view));
        Assert.Same(design, view.Design);
        Assert.All(widgets.Zip(view.Widgets), pair => Assert.Same(pair.First, pair.Second));
        Assert.All(placed.Zip(view.Design.Widgets), pair => Assert.Same(pair.First, pair.Second));
        Assert.Empty(view.CheckInvariants());

        Assert.Equal(UndoAction.Move, history.Redo(state));
        Assert.Equal(moved, Shape(view));
    }

    [Fact]
    public void S20897_an_undo_of_an_edit_that_moved_the_design_to_another_grid_brings_the_grid_back_with_its_boxes()
    {
        var (state, view) = Three();
        var shape = Shape(view);
        var before = LayoutShape.Capture(state);
        var history = new LayoutHistory(state);

        Finer(view);
        Assert.False(before.SameLayout(LayoutShape.Capture(state)));
        Assert.True(history.Commit(state, UndoAction.Move));
        var finer = Shape(view);

        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Equal(shape, Shape(view));
        Assert.Equal(UndoAction.Move, history.Redo(state));
        Assert.Equal(finer, Shape(view));
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S20897_an_undo_keeps_what_the_system_changed_since()
    {
        var (state, view) = Three();
        var history = new LayoutHistory(state);
        Move(view, "a", 40, 40);
        Assert.True(history.Commit(state, UndoAction.Move));

        // An arrival's spot, a settle, a refit: no step.
        Move(view, "b", 70, 70);
        history.Rebase(state);

        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Contains("a " + new CellBox(10, 10, 10, 10), Shape(view), StringComparison.Ordinal);
        Assert.Contains("b " + new CellBox(70, 70, 10, 10), Shape(view), StringComparison.Ordinal);
    }

    [Fact]
    public void S20897_a_delete_and_an_add_are_undone_at_their_box_and_place()
    {
        var (state, view) = Three();
        var shape = Shape(view);
        var config = view.Find("b")!.Config;
        var history = new LayoutHistory(state);

        Assert.True(view.Remove("b"));
        Assert.True(history.Commit(state, UndoAction.Delete));
        Assert.Equal(UndoAction.Delete, history.Undo(state));
        Assert.Equal(shape, Shape(view));
        Assert.Same(config, view.Find("b")!.Config);
        Assert.Same(view.Find("b"), view.Design.Find("b")!.Widget);

        view.Add(WidgetInstance.Create(Clock, new FracRect(0.1, 0.7, 0.1, 0.1)));
        Assert.True(history.Commit(state, UndoAction.Add));
        Assert.Equal(UndoAction.Add, history.Undo(state));
        Assert.Equal(shape, Shape(view));
        Assert.Empty(view.CheckInvariants());
    }

    [Theory]
    [InlineData(DeskThingKind.Drive, @"E:\")]
    [InlineData(DeskThingKind.Bluetooth, "endpoint")]
    [InlineData(DeskThingKind.Battery, "container")]
    public void S21763_a_deleted_icon_of_a_drive_or_a_device_comes_back_with_undo(DeskThingKind kind, string id)
    {
        var (state, view) = Three();
        var icon = WidgetInstance.Create(new WidgetId("desktopItem"), view.Design.Grid.Frac(new CellBox(70, 10, 8, 10)));
        ((IDesktopItemConfig)icon.Config).Thing = new DeskThing { Kind = kind, Id = id, Name = "Mine" };
        view.Add(icon);
        var shape = Shape(view);
        var history = new LayoutHistory(state);

        view.RemoveAll(w => w.Id == icon.Id);
        Assert.True(history.Commit(state, UndoAction.Delete));
        Assert.Null(view.Find(icon.Id));

        Assert.Equal(UndoAction.Delete, history.Undo(state));
        Assert.Equal(shape, Shape(view));
        var back = ((IDesktopItemConfig)view.Find(icon.Id)!.Config).Thing!;
        Assert.Equal((kind, id, "Mine"), (back.Kind, back.Id, back.Name));
    }

    [Fact]
    public void S20897_a_change_taken_back_restores_the_grid_and_the_boxes_on_the_same_objects_even_from_a_scaled_arrangement()
    {
        var (state, view) = Three();
        var writer = new StateWriter(state, new AppStateStore(Path.Combine(_dir, "state.json")), () => { });
        writer.StartHistory();
        var json = JsonSerializer.Serialize(state, StateJson.AppState);
        var placed = view.Design.Widgets.ToList();
        var scaled = new ScaledArrangements();
        var display = new SurfaceMetrics(view.Id, new ScreenMetrics(1920, 1080), 1, Settled: true);

        var written = writer.Write(
            s =>
            {
                Finer(s.Views[0]);
                s.Views[0].Remove("b");
                s.Views[0].Find("a")!.Scale = 2;
                scaled.Edit(s, s.Views[0], display).Widgets[0].Rect = new FracRect(0, 0, 0.1, 0.1);
                throw new InvalidOperationException("a command's bug");
            },
            UndoAction.Move);
        scaled.Drop();

        Assert.False(written);
        Assert.Equal(json, JsonSerializer.Serialize(state, StateJson.AppState));
        Assert.All(placed.Zip(view.Design.Widgets), pair => Assert.Same(pair.First, pair.Second));
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S20901_one_undo_takes_back_the_first_edit_and_the_area_it_stated()
    {
        var (state, view) = Three();
        var writer = new StateWriter(state, new AppStateStore(Path.Combine(_dir, "state.json")), () => { });
        writer.StartHistory();
        var scaled = new ScaledArrangements();
        SurfaceMetrics[] displays = [new(view.Id, new ScreenMetrics(1000, 1000) { Allowed = new FracRect(0, 0, 1, 0.95) }, 1, Settled: true) { Primary = true }];
        var before = Shape(view);
        Assert.Null(view.Design.KnownArea);

        Assert.True(writer.Write(
            s =>
            {
                scaled.Open(s, displays);
                scaled.Edit(s, s.Views[0], displays[0]).Find("a")!.Rect = view.Design.Grid.Frac(new CellBox(12, 40, 10, 10));
                scaled.Close(s, displays, edits: true);
                scaled.Drop();
            },
            UndoAction.Move));
        Assert.Equal(new GridSpace(100, 95), view.Design.KnownArea);
        var after = Shape(view);

        Assert.Equal(UndoAction.Move, writer.History!.Undo(state));
        Assert.Null(view.Design.KnownArea);
        Assert.Equal(before, Shape(view));

        Assert.Equal(UndoAction.Move, writer.History!.Redo(state));
        Assert.Equal((new GridSpace(100, 95), after), (view.Design.KnownArea!.Value, Shape(view)));
    }

    [Fact]
    public void S19954_an_undo_puts_a_fences_item_size_and_style_back_with_its_boxes()
    {
        var screen = new ScreenMetrics(1920, 1080);
        var view = ViewState.Create("Desk", GridGeometry.GridDims(screen));
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        var layout = view.Design;
        var fence = WidgetInstance.Create(new WidgetId("fence"), layout.Grid.Frac(new CellBox(60, 20, 60, 40)));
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
        Assert.Equal(before, (view.Design.Find(fence.Id)!.Rect, view.Design.Find(icon)!.Rect));
        Assert.False(DesktopFences.Lay(view.Design, screen));

        Assert.Equal(UndoAction.Change, history.Redo(state));
        Assert.Equal((DesktopIconSize.Large, DesktopIconLayout.Beside), (config.IconSize, config.IconLayout));
        Assert.Equal(after, (view.Design.Find(fence.Id)!.Rect, view.Design.Find(icon)!.Rect));

        // [S-19957] Its kind of list too, with a List's density.
        (config.Style, config.Density) = (Themia.Sdk.Items.ItemStyle.List, Themia.Sdk.Items.ItemDensity.Dense);
        DesktopFences.Lay(view.Design, screen);
        Assert.True(history.Commit(state, UndoAction.Change));
        Assert.Equal(UndoAction.Change, history.Undo(state));
        Assert.Equal((Themia.Sdk.Items.ItemStyle.Grid, after.Item2), (config.Style, view.Design.Find(icon)!.Rect));
        config.Density = Themia.Sdk.Items.ItemDensity.Compact;
        Assert.Equal(UndoAction.Change, history.Redo(state));
        Assert.Equal((Themia.Sdk.Items.ItemStyle.List, Themia.Sdk.Items.ItemDensity.Dense), (config.Style, config.Density));
    }
}
