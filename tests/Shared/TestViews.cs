namespace Themia.Core.Model;

/// <summary>[S-19600] The tests' views: one written whole in an initialiser. Shared by both test projects, in the model's namespace.</summary>
internal static class TestViews
{
    /// <summary>[S-19600] <paramref name="view"/> with each of <paramref name="widgets"/> joined, in order.</summary>
    public static ViewState Holding(this ViewState view, IEnumerable<WidgetInstance> widgets)
    {
        ArgumentNullException.ThrowIfNull(view);
        view.AddRange(widgets);
        return view;
    }
}
