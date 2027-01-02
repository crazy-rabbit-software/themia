using Themia.Core.Geometry;
using Themia.Core.Licensing;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Themia.Widget.ViewSwitcher;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24620] A widget that stands on every view is one: <see cref="EveryView"/>, its undo step and what it counts for.</summary>
public sealed class EveryViewTests
{
    private static readonly WidgetId Kind = new("viewSwitcher");
    private static readonly FracRect At = new(0.25, 0.25, 0.25, 0.125);

    private static (AppState State, EveryView Marks) Views(params string[] names)
    {
        var state = new AppState();
        foreach (var name in names)
        {
            var view = ViewState.Create(name, new GridSpace(160, 80));
            view.Id = name;
            state.Views.Add(view);
        }

        state.ActiveViewId = names[0];
        return (state, EveryView.Of(state));
    }

    /// <summary>A change and what follows it, as the host runs them.</summary>
    private static EveryView Do(AppState state, EveryView marks, Action change)
    {
        change();
        _ = EveryView.Follow(state, marks);
        Assert.All(state.Views, v => Assert.Empty(v.CheckInvariants()));
        var after = EveryView.Of(state);

        // Settled: nothing is left to do, or it would never end.
        Assert.False(EveryView.Follow(state, after));
        return after;
    }

    private static (AppState State, EveryView Marks) Placed(params string[] names)
    {
        var (state, marks) = Views(names);
        return (state, Do(state, marks, () => state.Views[0].Add(WidgetInstance.Create(new WidgetPick(Kind), At))));
    }

    private static WidgetInstance On(AppState state, string view) => Assert.Single(state.FindView(view)!.Design.Widgets, w => w.Kind == Kind);

    private static ViewSwitcherConfig Config(AppState state, string view) => (ViewSwitcherConfig)On(state, view).Config;

    [Fact]
    public void S24620_put_on_one_view_it_is_on_all_and_a_view_made_later_gets_it()
    {
        var (state, marks) = Placed("a", "b");
        Assert.Equal(At, On(state, "b").Rect);
        Assert.NotEqual(On(state, "a").Id, On(state, "b").Id);
        Assert.Equal(Config(state, "a").EveryViewId, Config(state, "b").EveryViewId);

        Do(state, marks, () => state.Views.Add(new ViewState { Id = "c", Name = "c" }));
        Assert.Equal(Config(state, "a").EveryViewId, Config(state, "c").EveryViewId);
    }

    [Fact]
    public void S24620_what_is_done_to_it_on_one_view_is_done_on_all()
    {
        var (state, marks) = Placed("a", "b", "c");
        var ids = state.Views.Select(v => v.Widgets[0].Id).ToList();
        marks = Do(state, marks, () => On(state, "b").Rect = At with { X = 0.5 });
        marks = Do(state, marks, () => Config(state, "c").Style = ViewBarType.Dots);
        Do(state, marks, () => On(state, "a").Scale = 1.5);

        foreach (var view in state.Views)
        {
            Assert.Equal((0.5, ViewBarType.Dots, 1.5), (On(state, view.Id).X, Config(state, view.Id).Style, On(state, view.Id).Scale));
        }

        Assert.Equal(ids, state.Views.Select(v => v.Widgets[0].Id));
    }

    [Fact]
    public void S24620_deleted_on_one_view_it_goes_from_all_and_a_deleted_view_takes_none_with_it()
    {
        var (state, marks) = Placed("a", "b", "c");
        marks = Do(state, marks, () => ViewOps.Delete(state, "c"));
        Assert.All(state.Views, v => Assert.Single(v.Widgets));

        Do(state, marks, () => state.FindView("b")!.Remove(On(state, "b").Id));
        Assert.All(state.Views, v => Assert.Empty(v.Widgets));
    }

    [Fact]
    public void S24620_let_go_it_stands_on_its_view_alone_and_taken_back_it_is_on_all()
    {
        var (state, marks) = Placed("a", "b");
        marks = Do(state, marks, () => Config(state, "b").EveryView = false);
        Assert.Empty(state.FindView("a")!.Widgets);
        Assert.Null(Config(state, "b").EveryViewId);

        Do(state, marks, () => Config(state, "b").EveryView = true);
        Assert.Single(state.FindView("a")!.Widgets);
    }

    [Fact]
    public void S24620_a_copy_beside_it_is_another_and_a_copied_view_has_the_same()
    {
        var (state, marks) = Placed("a", "b");
        marks = Do(state, marks, () => ViewOps.Duplicate(state, "a"));
        Assert.All(state.Views, v => Assert.Single(v.Widgets));
        Assert.Single(state.Views.Select(v => ((ViewSwitcherConfig)v.Widgets[0].Config).EveryViewId).Distinct());

        Do(state, marks, () => state.Views[0].Add(On(state, "a").Clone()));
        Assert.All(state.Views, v => Assert.Equal(2, v.Widgets.Select(w => ((ViewSwitcherConfig)w.Config).EveryViewId).Distinct().Count()));
    }

    [Fact]
    public void S24620_moved_to_another_view_by_hand_one_is_left_on_each()
    {
        var (state, marks) = Placed("a", "b");
        Do(state, marks, () =>
        {
            var held = On(state, "a");
            state.FindView("a")!.Remove(held.Id);
            held.Rect = At with { X = 0 };
            state.FindView("b")!.Add(held);
        });
        Assert.Equal([0.0, 0.0], state.Views.Select(v => On(state, v.Id).X));
    }

    [Fact]
    public void S24620_on_another_grid_it_keeps_its_cells_and_its_edge()
    {
        var (from, to) = (new GridSpace(160, 80), new GridSpace(200, 120));
        var corner = from.Frac(new(140, 70, 20, 10));
        Assert.Equal(to.Frac(new(180, 110, 20, 10)), EveryView.On(corner, from, to));
        Assert.Equal(to.Frac(new(0, 0, 20, 10)), EveryView.On(from.Frac(new(0, 0, 20, 10)), from, to));
        Assert.Equal(to.Frac(new(90, 55, 20, 10)), EveryView.On(from.Frac(new(70, 35, 20, 10)), from, to));
        Assert.Equal(new GridSpace(10, 5).Frac(new(0, 0, 10, 5)), EveryView.On(corner, from, new GridSpace(10, 5)));
    }

    [Fact]
    public void S24620_an_undo_of_letting_go_puts_it_back_on_every_view()
    {
        var (state, marks) = Placed("a", "b");
        var before = LayoutShape.Capture(state);
        var was = StateMarks.Of(state);
        marks = Do(state, marks, () => Config(state, "a").EveryView = false);
        Assert.False(before.SameLayout(LayoutShape.Capture(state)));
        Assert.True(StateMarks.Of(state).Since(was).Arranged);

        Do(state, marks, () => before.RestoreInto(state));
        Assert.True(before.SameLayout(LayoutShape.Capture(state)));
        Assert.Equal(Config(state, "a").EveryViewId, Config(state, "b").EveryViewId);
    }

    /// <summary>A setting is no undo step: what the one that stayed was told since is every one's, not what the others were as they went.</summary>
    [Fact]
    public void S24620_undone_it_is_back_as_it_is_set_now()
    {
        var (state, marks) = Placed("a", "b");
        var before = LayoutShape.Capture(state);
        marks = Do(state, marks, () => Config(state, "b").EveryView = false);
        marks = Do(state, marks, () => Config(state, "b").Style = ViewBarType.Dots);

        Do(state, marks, () => before.RestoreInto(state));
        Assert.All(state.Views, v => Assert.Equal(ViewBarType.Dots, Config(state, v.Id).Style));
    }

    [Fact]
    public void S24620_it_counts_as_one_widget()
    {
        var (state, _) = Placed("a", "b", "c");
        state.Views[1].Add(WidgetInstance.Create(new WidgetPick(new WidgetId("clock")), At));
        Assert.Equal(new LicenseUsage(2, 3), LicenseUsage.Of(state));
    }
}
