using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-884] [S-889] [S-19600] An undo and a change taken back restore a view with two layouts whole: both layouts' boxes
/// and drawing order, and every object that survives is the one it was (a widget's shared part by its id, a layout by its
/// place, a placement by its layout and id), so no card is rebuilt.
/// </summary>
public sealed class LayoutsRestoreTests : IDisposable
{
    private static readonly WidgetId Clock = new("clock");

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "themia-tests", Guid.NewGuid().ToString("n"));

    public LayoutsRestoreTests() => Directory.CreateDirectory(_dir);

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

    /// <summary>
    /// A view of widgets a, b and c; its second layout places them c, a, b at boxes of its own.
    /// </summary>
    private static (AppState State, ViewState View) TwoLayouts()
    {
        // [S-19620] Two layouts of two grids, every box whole cells of its own.
        var view = ViewState.Create("Desk", new GridSpace(100, 100));
        foreach (var (id, x) in new[] { ("a", 0.1), ("b", 0.3), ("c", 0.5) })
        {
            var widget = WidgetInstance.Create(Clock, new FracRect(x, 0.1, 0.1, 0.1));
            widget.Id = id;
            view.Add(widget);
        }

        var second = new Arrangement(view);
        second.Bind(new GridSpace(100, 20));
        foreach (var (id, y) in new[] { ("c", 0.6), ("a", 0.2), ("b", 0.4) })
        {
            second.Place(new WidgetInstance(view.Find(id)!) { Rect = new FracRect(0.7, y, 0.2, 0.15) });
        }

        view.AddLayout(second);
        Assert.Empty(view.CheckInvariants());
        return (new AppState { Views = [view], ActiveViewId = view.Id }, view);
    }

    /// <summary>Every layout of the view, a line each: its made-on screen, then each widget's id and box in drawing order.</summary>
    private static List<string> Shape(ViewState view)
        => [.. view.Layouts.Select(l => $"{(l.Bound ? "grid" : "design")} {l.Grid}: {string.Join("; ", l.Widgets.Select(w => $"{w.Id} {w.Rect}"))}")];

    /// <summary>The objects of the view: its shared parts, its layouts and each layout's placements.</summary>
    private static (List<ViewWidget> Widgets, List<Arrangement> Layouts, List<List<WidgetInstance>> Placed) Objects(ViewState view)
        => ([.. view.Widgets], [.. view.Layouts], [.. view.Layouts.Select(l => l.Widgets.ToList())]);

    private static void SameObjects((List<ViewWidget> Widgets, List<Arrangement> Layouts, List<List<WidgetInstance>> Placed) was, ViewState view)
    {
        Assert.Equal(was.Widgets.Count, view.Widgets.Count);
        Assert.All(was.Widgets.Zip(view.Widgets), pair => Assert.Same(pair.First, pair.Second));
        Assert.Equal(was.Layouts.Count, view.Layouts.Count);
        Assert.All(was.Layouts.Zip(view.Layouts), pair => Assert.Same(pair.First, pair.Second));
        for (var l = 0; l < was.Placed.Count; l++)
        {
            var now = view.Layouts[l].Widgets;
            Assert.Equal(was.Placed[l].Count, now.Count);
            Assert.All(was.Placed[l].Zip(now), pair => Assert.Same(pair.First, pair.Second));
        }
    }

    /// <summary>
    /// Both layouts written: a box in each and the second layout's order. [S-19620] Not a layout's grid: a layout of another
    /// grid is another layout object (a restore reuses a layout by its view and its grid).
    /// </summary>
    private static void Rearrange(ViewState view)
    {
        view.Layouts[0].Find("a")!.Rect = new FracRect(0.4, 0.4, 0.1, 0.1);
        view.Layouts[1].Find("b")!.Rect = new FracRect(0.1, 0.8, 0.2, 0.15);
        Assert.True(view.Layouts[1].BringToFront("c"));
        Assert.True(view.Layouts[0].SendToBack("c"));
    }

    [Fact]
    public void S19600_an_undo_restores_both_layouts_boxes_and_order_on_the_same_objects()
    {
        var (state, view) = TwoLayouts();
        var shape = Shape(view);
        var objects = Objects(view);
        var history = new LayoutHistory(state);

        Rearrange(view);
        Assert.True(history.Commit(state, UndoAction.Move));
        var moved = Shape(view);

        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Equal(shape, Shape(view));
        SameObjects(objects, view);
        Assert.Empty(view.CheckInvariants());

        Assert.Equal(UndoAction.Move, history.Redo(state));
        Assert.Equal(moved, Shape(view));
        Assert.Equal(objects.Widgets, view.Widgets);
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19600_an_undo_of_a_delete_puts_the_widget_back_in_every_layout_at_its_box_and_place()
    {
        var (state, view) = TwoLayouts();
        var shape = Shape(view);
        var (layouts, kept) = (view.Layouts.ToList(), view.Layouts[1].Find("c")!);
        var config = view.Find("a")!.Config;
        var history = new LayoutHistory(state);

        Assert.True(view.Remove("a"));
        Assert.True(history.Commit(state, UndoAction.Delete));
        Assert.Equal(UndoAction.Delete, history.Undo(state));

        Assert.Equal(shape, Shape(view));
        Assert.Same(config, view.Find("a")!.Config);
        Assert.Same(view.Find("a"), view.Layouts[1].Find("a")!.Widget);
        Assert.All(layouts.Zip(view.Layouts), pair => Assert.Same(pair.First, pair.Second));
        Assert.Same(kept, view.Layouts[1].Find("c"));
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19600_a_change_taken_back_restores_both_layouts_on_the_same_objects()
    {
        var (state, view) = TwoLayouts();
        var writer = new StateWriter(state, new AppStateStore(Path.Combine(_dir, "state.json")), () => { });
        writer.StartHistory();
        var json = JsonSerializer.Serialize(state, StateJson.AppState);
        var shape = Shape(view);
        var objects = Objects(view);

        var written = writer.Write(
            s =>
            {
                Rearrange(s.Views[0]);
                s.Views[0].Remove("b");
                s.Views[0].Find("a")!.Scale = 2;
                throw new InvalidOperationException("a command's bug");
            },
            UndoAction.Move);

        Assert.False(written);
        Assert.Equal(json, JsonSerializer.Serialize(state, StateJson.AppState));
        Assert.Same(view, Assert.Single(state.Views));
        Assert.Equal(shape, Shape(view));
        SameObjects(objects, view);
        Assert.Equal(1.0, view.Find("a")!.Scale);
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S15660_a_box_moved_in_the_second_layout_alone_is_a_move()
    {
        var (state, view) = TwoLayouts();
        var before = StateMarks.Of(state);

        view.Layouts[1].Find("b")!.Rect = new FracRect(0.1, 0.8, 0.2, 0.15);
        var change = StateMarks.Of(state).Since(before);

        Assert.True(change.Arranged);
        Assert.Contains("b", change.Moved);
    }

    [Fact]
    public void S15660_an_order_changed_in_the_second_layout_alone_is_arranged()
    {
        var (state, view) = TwoLayouts();
        var before = StateMarks.Of(state);

        Assert.True(view.Layouts[1].SendToBack("b"));

        Assert.True(StateMarks.Of(state).Since(before).Arranged);
    }

    [Fact]
    public void S886_the_snapshot_tells_a_change_in_the_second_layout_from_none()
    {
        var (state, view) = TwoLayouts();
        var before = LayoutShape.Capture(state);
        Assert.True(before.SameLayout(LayoutShape.Capture(state)));

        view.Layouts[1].Find("a")!.Rect = new FracRect(0.1, 0.1, 0.2, 0.15);

        Assert.False(before.SameLayout(LayoutShape.Capture(state)));
    }
}
