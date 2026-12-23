using Themia.Core.Desktop;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-19605] [S-20891] The metrics an arrangement is laid out on: the screen its boxes are fractions of (with the area and the bars
/// of the displays that show it), the display scale its widgets' content is sized at, and whether those may write geometry
/// ([S-854]).
/// </summary>
public readonly record struct ArrangementMetrics(ScreenMetrics Screen, double Scale, bool Settled)
{
    /// <summary>[S-854] Geometry may be written by these metrics: settled and usable.</summary>
    public bool Writable => Settled && Screen.IsUsable;
}

/// <summary>
/// [S-19605] The one rule that gives an arrangement its metrics: one a display shows is laid out on that display's metrics
/// (<see cref="SurfaceMetrics.Screen"/>, every display showing it shares them, [S-19101]) at its scale, settled when that
/// display's are; one no display shows on the screen it was made on (<see cref="Own"/>) at scale 1, always settled. Pure: the
/// host and the rules that write geometry ask it.
/// </summary>
public static class ArrangementScreens
{
    /// <summary>[S-20890] The screen <paramref name="layout"/> was made on: its grid's, its visible area the one allowed, no bars.</summary>
    public static ScreenMetrics Own(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return new ScaleScreen(layout.Grid, layout.Area).Metrics;
    }

    /// <summary>
    /// [S-20901] The screen <paramref name="layout"/> counts as made on where a display of <paramref name="on"/> shows it: its grid and
    /// the area it states; one that states none counts as made on that very display where it is of its grid, on the whole grid
    /// anywhere else.
    /// </summary>
    internal static ScaleScreen Made(Arrangement layout, ScaleScreen on)
        => new(layout.Grid, layout.KnownArea ?? (on.Grid == layout.Grid ? on.Area : layout.Grid));

    /// <summary>
    /// [S-6608] Whether every widget of <paramref name="layout"/> can be reached on <paramref name="on"/>, a screen of its grid: the visible
    /// minimum of each, an icon whole. One it holds that cannot be is shown slid in ([S-20891]), never stored so.
    /// </summary>
    internal static bool InReach(Arrangement layout, ScaleScreen on)
        => layout.Widgets.All(w => GridBoxes.Cells(FenceCells.Standing(w, on.Grid), on.Grid).Box is var box && ArrangementScale.Reached(box, w.Config is IDesktopItemConfig, on) == box);

    /// <summary>[S-19605] The metrics of one no display shows: the screen it was made on (<see cref="Own"/>) at scale 1, settled.</summary>
    public static ArrangementMetrics Unshown(Arrangement layout) => new(Own(layout), 1, Settled: true);

    /// <summary>
    /// [S-20891] Whether <paramref name="surface"/> shows <paramref name="layout"/> as it is: the surface shows its view, is of
    /// its grid (<see cref="SurfaceMetrics.Grid"/>) and has all of its area visible. On any other display it is shown scaled.
    /// </summary>
    public static bool Shows(SurfaceMetrics surface, Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return string.Equals(surface.ViewId, layout.View.Id, StringComparison.Ordinal) && surface.Grid == layout.Grid
            && (layout.KnownArea is null || (ScaleScreen.Of(surface.Screen).Area is var area && area.Cols >= layout.Area.Cols && area.Rows >= layout.Area.Rows));
    }

    /// <summary>
    /// [S-19605] The screen geometry is written on for <paramref name="layout"/>: the metrics <paramref name="metricsOf"/> gives
    /// it (the host's: the display's that shows it) where they may write and are of its grid, else the screen it was made on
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
