using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-19300] [S-19301] Which screen a view was made on (<see cref="ViewState.MadeOn"/>): the size, in DIPs, of the display
/// that first showed it with settled metrics ([S-854]). A view is not bound to a display (any view on any display, on
/// several at once, [S-18], [S-19101]); each display paints the view's layout stretched over itself
/// (<see cref="GridGeometry.ViewScreen"/>). Pure: the host runs it in every mutation, before anything that writes
/// geometry by the views' metrics.
/// </summary>
public static class ViewScreens
{
    /// <summary>[S-19300] Whether <paramref name="size"/> is a screen's: both sides finite and positive.</summary>
    public static bool IsSize(SizeDip size)
        => double.IsFinite(size.Width) && double.IsFinite(size.Height) && size.Width > 0 && size.Height > 0;

    /// <summary>
    /// [S-19301] Give every view that has no made-on screen yet the size of the display that shows it
    /// (<see cref="Of"/>). Returns the views given one, each with its size.
    /// </summary>
    public static List<(ViewState View, SizeDip MadeOn)> Assign(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        var given = new List<(ViewState, SizeDip)>();
        foreach (var view in state.Views)
        {
            if (view.MadeOn is null && Of(view.Id, surfaces) is { } size)
            {
                view.MadeOn = size;
                given.Add((view, size));
            }
        }

        return given;
    }

    /// <summary>[S-19301] Whether <see cref="Assign"/> would give a view its made-on screen.</summary>
    public static bool Waits(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Views.Exists(v => v.MadeOn is null && Of(v.Id, surfaces) is not null);
    }

    /// <summary>
    /// [S-19301] The screen a view with no made-on screen takes, or null while it waits: the size of the display that shows
    /// it (<see cref="ScreenMetrics.Shown"/>), once that display's metrics have settled ([S-854]). Shown on several: the
    /// primary's where the primary shows it (waiting for the primary to settle), else the first that has settled. Shown
    /// nowhere: none.
    /// </summary>
    public static SizeDip? Of(string viewId, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(surfaces);
        var showing = surfaces.Where(s => string.Equals(s.ViewId, viewId, StringComparison.Ordinal)).ToList();
        var primary = showing.FindIndex(s => s.Primary);
        var at = primary >= 0 ? (showing[primary].Writable ? primary : -1) : showing.FindIndex(s => s.Writable);
        return at >= 0 && IsSize(showing[at].Screen.Shown) ? showing[at].Screen.Shown : null;
    }
}
