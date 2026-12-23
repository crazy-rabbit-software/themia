using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-855] [S-6608] [S-19104] What is stored of a view against the taskbars of every display that shows it. Each display
/// begins the layout at the corner of its own visible desktop ([S-19100]), so a taskbar or a dock at a display's left or
/// top hides nothing and a stored place is never rewritten for one (owner, 2026-12-12: "the location of the widgets need to
/// be stable in every circumstance"). One rule, nothing else: <b>nothing is lost</b>. Every widget keeps the visible
/// minimum on the view's area on each axis (<see cref="GridGeometry.MinVisibleDip"/>), sliding back just that far, as a
/// gesture keeps it. A widget that reaches past the area's right or foot (hung there by the user, owner 2026-11-21: "the
/// widgets should be able to go over the screen"; or under a taskbar that grew or a smaller display's end) stays where it
/// is: the part past it is behind the taskbar, the surface clipping at the work area ([S-851]). Nothing is ever resized
/// by it. Pure: the host runs it in every mutation, on settled metrics ([S-854]); a placement lands clear by its own rule
/// (<see cref="GridGeometry.Land"/>).
/// </summary>
public static class WorkAreaSettle
{
    /// <summary>[S-11893] The one tolerance: the lattice's.</summary>
    private const double Eps = Lattice.Epsilon;

    /// <summary>
    /// [S-855] <paramref name="rects"/> (one view's widgets, in its order) settled on <paramref name="screen"/>'s allowed
    /// area (the area every display showing the view holds): the same list where nothing moves, each moved rect where it
    /// lands otherwise. A non-finite rect is left as it is.
    /// </summary>
    public static IReadOnlyList<FracRect> Settle(IReadOnlyList<FracRect> rects, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(rects);
        var start = rects.ToArray();
        var settled = Reachable(start, screen);
        return ReferenceEquals(settled, start) ? rects : settled;
    }

    /// <summary>
    /// [S-855] Settle every view a surface shows, in the state, on the area all the displays showing it hold (each
    /// surface's <see cref="SurfaceMetrics.Screen"/>, shared): the desktop's icons are left to their own rules
    /// ([S-11887], <c>DesktopGrid.Settle</c>); a view one of whose surfaces has not settled waits ([S-854]). Returns how
    /// many widgets moved.
    /// </summary>
    public static int Apply(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        var moved = 0;
        foreach (var (layout, screen) in LayoutsShown(state, surfaces))
        {
            var widgets = layout.Widgets.Where(w => w.Config is not IDesktopItemConfig).ToList();
            var settled = Settle([.. widgets.Select(w => w.Rect)], screen);
            for (var i = 0; i < widgets.Count; i++)
            {
                if (settled[i] != widgets[i].Rect)
                {
                    widgets[i].Rect = settled[i];
                    moved++;
                }
            }
        }

        return moved;
    }

    /// <summary>[S-855] Whether <see cref="Apply"/> would move a widget.</summary>
    public static bool Waits(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        return LayoutsShown(state, surfaces).Any(shown =>
        {
            IReadOnlyList<FracRect> rects = [.. shown.Layout.Widgets.Where(w => w.Config is not IDesktopItemConfig).Select(w => w.Rect)];
            return !ReferenceEquals(Settle(rects, shown.Screen), rects);
        });
    }

    /// <summary>
    /// [S-855] [S-19609] The layouts the surfaces show, each with the screen of its first surface as every surface showing
    /// it shares it (<see cref="GridGeometry.Shared"/>); a layout one of whose surfaces is not writable ([S-854]) left out.
    /// [S-19610] Every layout of the view a surface shows (<see cref="ArrangementScreens.Shows"/>); one no surface shows has no
    /// work area to settle in.
    /// </summary>
    public static IEnumerable<(Arrangement Layout, ScreenMetrics Screen)> LayoutsShown(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(surfaces);
        foreach (var showing in surfaces.GroupBy(s => s.ViewId, StringComparer.Ordinal))
        {
            if (!showing.All(s => s.Writable) || state.FindView(showing.Key) is not { } view)
            {
                continue;
            }

            foreach (var layout in view.Layouts)
            {
                var on = showing.Where(s => ArrangementScreens.Shows(s, layout)).ToList();
                if (on.Count > 0)
                {
                    yield return (layout, GridGeometry.Shared(on[0].Screen, on.Select(s => s.Screen)));
                }
            }
        }
    }

    /// <summary>
    /// The rule: every rect keeps the visible minimum on the area ([S-6608], <see cref="GridGeometry.Reach"/> of its
    /// own size: nothing is resized). A set of touching rects out of reach moves by one translation where one brings
    /// every member in reach (its joins kept), else each member on its own.
    /// </summary>
    private static FracRect[] Reachable(FracRect[] rects, ScreenMetrics screen)
    {
        bool InReach(FracRect r)
        {
            var (loX, hiX, loY, hiY) = GridGeometry.Reach(screen, r.W, r.H);
            return !r.IsFinite || (r.X >= loX - Eps && r.X <= hiX + Eps && r.Y >= loY - Eps && r.Y <= hiY + Eps);
        }

        if (rects.All(InReach))
        {
            return rects;
        }

        var settled = rects.ToArray();
        var all = Enumerable.Range(0, rects.Length).Where(i => rects[i].IsFinite).ToList();
        foreach (var group in Lattice.Touching([.. all.Select(i => rects[i])]).Select(g => g.Select(k => all[k]).ToList()))
        {
            if (group.All(i => InReach(rects[i])))
            {
                continue;
            }

            double loX = double.NegativeInfinity, hiX = double.PositiveInfinity;
            double loY = double.NegativeInfinity, hiY = double.PositiveInfinity;
            foreach (var i in group)
            {
                var r = rects[i];
                var (rLoX, rHiX, rLoY, rHiY) = GridGeometry.Reach(screen, r.W, r.H);
                loX = Math.Max(loX, rLoX - r.X);
                hiX = Math.Min(hiX, rHiX - r.X);
                loY = Math.Max(loY, rLoY - r.Y);
                hiY = Math.Min(hiY, rHiY - r.Y);
            }

            foreach (var i in group)
            {
                var r = rects[i];
                if (loX <= hiX + Eps && loY <= hiY + Eps)
                {
                    settled[i] = Moved(r, (Nearest(loX, hiX), Nearest(loY, hiY)));
                }
                else
                {
                    var (rLoX, rHiX, rLoY, rHiY) = GridGeometry.Reach(screen, r.W, r.H);
                    settled[i] = r with { X = GridGeometry.Between(r.X, rLoX, rHiX), Y = GridGeometry.Between(r.Y, rLoY, rHiY) };
                }
            }
        }

        return settled;
    }

    /// <summary>The value of [lo, hi] nearest none: a rect already where it may be on an axis is not moved along it.</summary>
    private static double Nearest(double lo, double hi)
    {
        var at = Math.Clamp(0, Math.Min(lo, hi), hi);
        return Math.Abs(at) < Eps ? 0 : at;
    }

    private static FracRect Moved(FracRect r, (double Dx, double Dy) by) => r with { X = r.X + by.Dx, Y = r.Y + by.Dy };
}
