using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19600] <see cref="ViewState.CheckInvariants"/>: every layout of a view holds every widget of the view exactly once,
/// and no instance whose shared part is not the view's.
/// </summary>
public sealed class ViewInvariantsTests
{
    private static readonly WidgetId Clock = new("clock");

    private static WidgetInstance Widget(string id, double x)
    {
        var widget = WidgetInstance.Create(Clock, new FracRect(x, 0.1, 0.1, 0.1));
        widget.Id = id;
        return widget;
    }

    /// <summary>A view of two widgets, a and b.</summary>
    private static ViewState TwoWidgets()
    {
        var view = ViewState.Create("Desk");
        view.Add(Widget("a", 0.1));
        view.Add(Widget("b", 0.3));
        return view;
    }

    /// <summary>A second layout of <paramref name="view"/> placing <paramref name="widgets"/>, taken by the view.</summary>
    private static Arrangement SecondLayout(ViewState view, params ViewWidget[] widgets)
    {
        var layout = new Arrangement(view);
        foreach (var widget in widgets)
        {
            layout.Place(new WidgetInstance(widget) { Rect = new FracRect(0.5, 0.5, 0.1, 0.1) });
        }

        view.AddLayout(layout);
        return layout;
    }

    [Fact]
    public void S19600_a_view_holds_one_layout_and_its_widgets_are_that_layouts()
    {
        var view = TwoWidgets();

        var layout = Assert.Single(view.Layouts);
        Assert.Same(view, layout.View);
        Assert.Equal(view.Widgets, layout.Widgets.Select(w => w.Widget));
        Assert.Same(view.Widgets[1], view.Find("b"));
        Assert.Same(view.Widgets[1], layout.Find("b")!.Widget);
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19600_an_empty_view_and_a_fresh_one_hold()
    {
        Assert.Empty(ViewState.Create("Empty").CheckInvariants());
        Assert.Empty(new ViewState { Id = "v", Name = "Read" }.CheckInvariants());
    }

    [Fact]
    public void S19600_a_widget_placed_twice_in_a_layout_is_named()
    {
        var view = TwoWidgets();
        view.OnlyLayout().Place(view.OnlyLayout().Widgets[0]);

        var problem = Assert.Single(view.CheckInvariants());
        Assert.Contains("'a' more than once", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S19600_two_instances_of_one_shared_part_in_a_layout_are_named()
    {
        var view = TwoWidgets();
        view.OnlyLayout().Place(new WidgetInstance(view.Widgets[1]));

        var problem = Assert.Single(view.CheckInvariants());
        Assert.Contains("'b' more than once", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S19600_a_second_layout_that_places_every_widget_once_holds()
    {
        var view = TwoWidgets();
        SecondLayout(view, view.Widgets[1], view.Widgets[0]);

        Assert.Equal(2, view.Layouts.Count);
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19600_a_layout_missing_a_widget_is_named()
    {
        var view = TwoWidgets();
        SecondLayout(view, view.Widgets[0]);

        var problem = Assert.Single(view.CheckInvariants());
        Assert.Contains("layout 1 misses widget 'b'", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S19600_an_instance_of_a_shared_part_not_the_views_is_named()
    {
        var view = TwoWidgets();
        var stray = Widget("a", 0.7);
        SecondLayout(view, view.Widgets[0], view.Widgets[1], stray.Widget);

        var problem = Assert.Single(view.CheckInvariants());
        Assert.Contains("widget 'a' whose shared part is not the view's", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S19606_a_widget_added_joins_every_layout_last_at_the_box_the_spread_gives_it_there()
    {
        var view = TwoWidgets();
        var second = SecondLayout(view, view.Widgets[0], view.Widgets[1]);
        var added = Widget("c", 0.5);
        var spread = LayoutSpread.Boxes([added], view.Layouts[0].Grid, second, ArrangementScreens.Unshown(second));

        view.Add(added, view.Layouts[0], ArrangementScreens.Unshown);

        Assert.Same(added.Widget, view.Widgets[^1]);
        Assert.Same(added, view.Layouts[0].Widgets[^1]);
        var there = second.Widgets[^1];
        Assert.Same(added.Widget, there.Widget);
        Assert.Equal(Assert.Single(spread), there.Rect);
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19600_a_widget_removed_leaves_every_layout()
    {
        var view = TwoWidgets();
        var second = SecondLayout(view, view.Widgets[1], view.Widgets[0]);

        Assert.True(view.Remove("a"));
        Assert.False(view.Remove("a"));

        Assert.Equal(["b"], view.Widgets.Select(w => w.Id));
        Assert.Equal(["b"], second.Widgets.Select(w => w.Id));
        Assert.Equal(1, view.RemoveAll(w => w.Id == "b"));
        Assert.Empty(second.Widgets);
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19600_a_layout_made_for_another_view_is_refused()
    {
        var view = TwoWidgets();

        Assert.Throws<ArgumentException>(() => view.AddLayout(new Arrangement(ViewState.Create("Other"))));
        Assert.Single(view.Layouts);
    }
}
