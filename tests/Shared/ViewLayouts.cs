using Xunit;

namespace Themia.Core.Model;

/// <summary>
/// [S-19600] The layouts of the tests' views: a test of a rule that works on what one surface shows hands it the view's
/// one layout. Shared by both test projects, in the model's namespace so every test of a view has it.
/// </summary>
internal static class ViewLayouts
{
    /// <summary>The view's layout, asserting it has exactly one: a test built on one layout says so.</summary>
    public static Arrangement OnlyLayout(this ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return Assert.Single(view.Layouts);
    }

    /// <summary>
    /// [S-19606] <paramref name="widget"/> joins <paramref name="view"/> of one layout, placed on it as it is: a test built on
    /// one layout says so (<see cref="OnlyLayout"/>). A view of several layouts is added to with the layout named.
    /// </summary>
    public static void Add(this ViewState view, WidgetInstance widget)
    {
        ArgumentNullException.ThrowIfNull(view);
        view.Add(widget, view.OnlyLayout(), Themia.Core.Geometry.ArrangementScreens.Unshown);
    }

    /// <summary>[S-19600] <paramref name="view"/> with each of <paramref name="widgets"/> joined, in order: a view written whole in an initialiser.</summary>
    public static ViewState Holding(this ViewState view, IEnumerable<WidgetInstance> widgets)
    {
        view.AddRange(widgets);
        return view;
    }

    /// <summary>[S-19600] Each of <paramref name="widgets"/> joins <paramref name="view"/>, in order (<see cref="ViewState.Add"/>).</summary>
    public static void AddRange(this ViewState view, IEnumerable<WidgetInstance> widgets)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(widgets);
        foreach (var widget in widgets)
        {
            view.Add(widget);
        }
    }
}
