using Themia.Core.Model;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-19605] [S-19606] The metrics a layout is laid out on: the screen its boxes are fractions of (with the area and the bars
/// of the displays that show it), the display scale its widgets' content is sized at, and whether those may write geometry
/// ([S-854]).
/// </summary>
public readonly record struct ArrangementMetrics(ScreenMetrics Screen, double Scale, bool Settled)
{
    /// <summary>[S-854] Geometry may be written by these metrics: settled and usable.</summary>
    public bool Writable => Settled && Screen.IsUsable;
}

/// <summary>
/// [S-19605] [S-19606] The one rule that gives a layout its metrics: a layout a display shows is laid out on that display's
/// metrics (<see cref="SurfaceMetrics.Screen"/>, every display showing it shares them, [S-19101]) at its scale, settled when
/// that display's are; a layout no display shows on its own grid's screen (<see cref="Own"/>: its extent, the whole of it
/// allowed, no bars) at scale 1, always settled. Pure: the host and the rules that write every layout ask it.
/// </summary>
public static class ArrangementScreens
{
    /// <summary>[S-19620] The screen <paramref name="layout"/>'s grid is of: its extent in DIPs, no work area, no bars.</summary>
    public static ScreenMetrics Own(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return new ScreenMetrics(layout.Extent.Width, layout.Extent.Height);
    }

    /// <summary>[S-19605] The metrics of a layout no display shows: its own grid's screen (<see cref="Own"/>) at scale 1, settled.</summary>
    public static ArrangementMetrics Unshown(Arrangement layout) => new(Own(layout), 1, Settled: true);

    /// <summary>
    /// [S-19601] [S-19602] Whether <paramref name="surface"/> shows <paramref name="layout"/>: the surface shows the layout's
    /// view and the layout is of the display's own grid (<see cref="SurfaceMetrics.Grid"/>, its size in whole cells), bound to
    /// it. A design, bound to no screen, is shown nowhere (a display shows a preview of it until the seed binds it, [S-19613]).
    /// </summary>
    public static bool Shows(SurfaceMetrics surface, Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return string.Equals(surface.ViewId, layout.View.Id, StringComparison.Ordinal) && layout.Bound && surface.Grid == layout.Grid;
    }

    /// <summary>
    /// [S-19605] The screen geometry is written on for <paramref name="layout"/>: the metrics <paramref name="metricsOf"/> gives
    /// it (the host's: the display's that shows it) where they may write and are of its grid, else its own grid's screen
    /// (<see cref="Own"/>; no <paramref name="metricsOf"/>, as no display shows it).
    /// </summary>
    public static ScreenMetrics WriteScreen(Arrangement layout, Func<Arrangement, ArrangementMetrics>? metricsOf)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return metricsOf?.Invoke(layout) is { Writable: true } metrics && GridGeometry.GridDims(metrics.Screen) == layout.Grid ? metrics.Screen : Own(layout);
    }

    /// <summary>
    /// [S-19605] The metrics <paramref name="layout"/> is laid out on among <paramref name="surfaces"/> (the primary
    /// first): the first that shows it, settled or not ([S-854]: a refit waits for it); none showing it, <see cref="Unshown"/>.
    /// </summary>
    public static ArrangementMetrics Of(Arrangement layout, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(surfaces);
        foreach (var surface in surfaces)
        {
            if (Shows(surface, layout))
            {
                return new ArrangementMetrics(surface.Screen, surface.DisplayScale, surface.Writable);
            }
        }

        return Unshown(layout);
    }
}
