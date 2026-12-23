#if DEBUG
using Themia.Core.Geometry;
using Themia.Core.Model;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-19600] The renders' and checks' scratch views: a view built for one picture or one check holds one layout, the
/// view's first (<see cref="ViewState.FirstLayout"/>), and its widgets are placed there alone, on no display's metrics.
/// </summary>
internal static class ScratchViews
{
    /// <summary>The one layout of <paramref name="view"/>, a scratch view (or a check's view of one display).</summary>
    public static Arrangement Layout(ViewState view) => view.FirstLayout;

    /// <summary>Place <paramref name="widget"/> on <paramref name="view"/>'s one layout at its own rect.</summary>
    public static void Place(ViewState view, WidgetInstance widget) => view.Add(widget, view.FirstLayout, ArrangementScreens.Unshown);
}
#endif
