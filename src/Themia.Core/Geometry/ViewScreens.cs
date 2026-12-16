using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-19300] [S-19301] [S-19620] Which screen a view was made on (<see cref="ViewLayout.Screen"/>): the grid of the display
/// that first showed it with settled metrics ([S-854]), which binds the view's design layout to it (<see cref="ViewLayout.Bind"/>). A view is not bound to a display (any view on any display, on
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
    /// [S-19301] [S-19620] Bind every view whose layout is still a design to the grid of the display that shows it
    /// (<see cref="Of"/>, its whole cells): its boxes on the nearest lines of that grid, in this same mutation; a design of
    /// that grid binds without moving. Returns the views bound, each with its grid.
    /// </summary>
    public static List<(ViewState View, GridSpace Grid)> Assign(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        var given = new List<(ViewState, GridSpace)>();
        foreach (var view in state.Views)
        {
            if (!view.Layouts[0].Bound && Of(view.Id, surfaces) is { } size && LayoutGrids.Of(size) is var grid && LayoutGrids.IsSane(grid))
            {
                view.Layouts[0].Bind(grid);
                given.Add((view, grid));
            }
        }

        return given;
    }

    /// <summary>[S-19301] Whether <see cref="Assign"/> would give a view its made-on screen.</summary>
    public static bool Waits(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Views.Exists(v => !v.Layouts[0].Bound && Of(v.Id, surfaces) is not null);
    }

    /// <summary>
    /// [S-19340] Whether a layout of <paramref name="from"/> needs carrying onto <paramref name="to"/>'s: a known screen
    /// of another size (a layout of no known screen is carried as it is).
    /// </summary>
    public static bool Differs(SizeDip? from, ScreenMetrics to)
        => from is { } made && IsSize(made) && to.IsUsable
            && (Math.Abs(made.Width - to.Width) > Lattice.Epsilon || Math.Abs(made.Height - to.Height) > Lattice.Epsilon);

    /// <summary>
    /// [S-19340] Widgets taken from a layout of the screen <paramref name="from"/> (DIPs: their rects are fractions of it)
    /// put onto the layout of <paramref name="to"/>, by the sizing rule (content decides the size): each keeps its size
    /// in DIPs of content and its offset from <paramref name="pivot"/> (a fraction of the source layout, which stays
    /// where it is), then the boxes are fitted as one block on <paramref name="to"/>'s grid (<see cref="GridFit.Layout"/>:
    /// whole cells, each held to its kind's sizing there at <paramref name="scale"/>, the edges they shared still shared).
    /// Never the raw fractions, which would make a widget larger or smaller with the screen it came from. The same screen
    /// (or none known): the rects as they are.
    /// </summary>
    public static IReadOnlyList<FracRect> Carry(IReadOnlyList<WidgetInstance> widgets, SizeDip? from, ScreenMetrics to, (double X, double Y) pivot, double scale)
    {
        ArgumentNullException.ThrowIfNull(widgets);
        if (!Differs(from, to) || from is not { } made)
        {
            return [.. widgets.Select(w => w.Rect)];
        }

        var (kx, ky) = (made.Width / to.Width, made.Height / to.Height);
        var boxes = widgets.Select(w => new FracRect(
            pivot.X + ((w.Rect.X - pivot.X) * kx),
            pivot.Y + ((w.Rect.Y - pivot.Y) * ky),
            w.Rect.W * kx,
            w.Rect.H * ky)).ToList();
        var s = double.IsFinite(scale) && scale > 0 ? scale : 1;
        return GridFit.Layout(boxes, [.. widgets.Select(w => SizeFit.Limits(w, to, WidgetScale.For(w, s)))], to);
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
