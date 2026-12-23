using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19600] <see cref="ViewState.CheckInvariants"/>: a view's arrangement holds every widget of the view exactly once,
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

    [Fact]
    public void S20890_a_view_holds_one_arrangement_and_its_widgets_are_that_ones()
    {
        var view = TwoWidgets();

        var layout = view.Design;
        Assert.Same(layout, view.Arrangement);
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
    public void S19600_a_widget_placed_twice_in_the_arrangement_is_named()
    {
        var view = TwoWidgets();
        view.Design.Place(view.Design.Widgets[0]);

        var problem = Assert.Single(view.CheckInvariants());
        Assert.Contains("'a' more than once", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S19600_two_instances_of_one_shared_part_in_the_arrangement_are_named()
    {
        var view = TwoWidgets();
        view.Design.Place(new WidgetInstance(view.Widgets[1]));

        var problem = Assert.Single(view.CheckInvariants());
        Assert.Contains("'b' more than once", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S19600_an_arrangement_missing_a_widget_is_named()
    {
        var view = TwoWidgets();
        view.Design.Hold([view.Design.Widgets[0]]);

        Assert.Contains("the arrangement misses widget 'b'", Assert.Single(view.CheckInvariants()), StringComparison.Ordinal);
    }

    [Fact]
    public void S19600_an_instance_of_a_shared_part_not_the_views_is_named()
    {
        var view = TwoWidgets();
        view.Design.Place(Widget("a", 0.7));

        Assert.Contains("widget 'a' whose shared part is not the view's", Assert.Single(view.CheckInvariants()), StringComparison.Ordinal);
    }

    [Fact]
    public void S19600_a_widget_removed_leaves_the_arrangement()
    {
        var view = TwoWidgets();

        Assert.True(view.Remove("a"));
        Assert.False(view.Remove("a"));

        Assert.Equal(["b"], view.Widgets.Select(w => w.Id));
        Assert.Equal(["b"], view.Design.Widgets.Select(w => w.Id));
        Assert.Equal(1, view.RemoveAll(w => w.Id == "b"));
        Assert.Empty(view.Design.Widgets);
        Assert.Empty(view.CheckInvariants());
    }
}
