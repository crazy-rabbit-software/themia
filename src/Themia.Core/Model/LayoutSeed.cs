using Themia.Core.Geometry;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-19613] A ready-made view is made for the first screen that shows it (WR-98: "Yes, for its screen"). A view whose only
/// layout is a design (<see cref="ViewLayout.Bound"/> false: the first-run views, [S-893]) is bound at its first show on
/// settled metrics ([S-854]) to that display's grid by the preview's fit (<see cref="LayoutFit.Bind"/>) and stored as its
/// one layout. Shown on several displays at once, the primary binds it where it shows the view (the view waits for it),
/// else the first that has settled; the others then show a preview of it. The one write a display causes ([S-19608]),
/// once a view; the one rule that reads the design mark.
/// </summary>
public static class LayoutSeed
{
    /// <summary>
    /// [S-19613] Bind every design that a settled display of <paramref name="surfaces"/> (the primary first) shows, by
    /// <see cref="Of"/>, on that display's metrics and widget scale. Returns the views bound, each with its grid.
    /// </summary>
    public static List<(ViewState View, GridSpace Grid)> Bind(AppState state, IReadOnlyList<SurfaceMetrics> surfaces, SizeDip iconCell)
    {
        ArgumentNullException.ThrowIfNull(state);
        var bound = new List<(ViewState, GridSpace)>();
        foreach (var view in state.Views)
        {
            if (Design(view) is { } design && Of(view.Id, surfaces) is { } surface && LayoutGrids.IsSane(surface.Grid))
            {
                LayoutFit.Bind(design, surface.Screen, surface.DisplayScale, iconCell);
                bound.Add((view, surface.Grid));
            }
        }

        return bound;
    }

    /// <summary>[S-19613] Whether <see cref="Bind"/> would bind a view now.</summary>
    public static bool Waits(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Views.Exists(v => Design(v) is not null && Of(v.Id, surfaces) is { } surface && LayoutGrids.IsSane(surface.Grid));
    }

    /// <summary>[S-19613] The design <paramref name="view"/> is still made of (its only layout, bound to no screen), or null.</summary>
    public static ViewLayout? Design(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Layouts is [{ Bound: false } design] ? design : null;
    }

    /// <summary>
    /// [S-19613] The display that binds view <paramref name="viewId"/>'s design, or null while it waits: the primary where the
    /// primary shows it (once it has settled), else the first that shows it and has settled. Shown nowhere: none.
    /// </summary>
    public static SurfaceMetrics? Of(string viewId, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(surfaces);
        var showing = surfaces.Where(s => string.Equals(s.ViewId, viewId, StringComparison.Ordinal)).ToList();
        var primary = showing.FindIndex(s => s.Primary);
        var at = primary >= 0 ? (showing[primary].Writable ? primary : -1) : showing.FindIndex(s => s.Writable);
        return at >= 0 ? showing[at] : null;
    }
}
