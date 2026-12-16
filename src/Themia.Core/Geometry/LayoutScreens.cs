using Themia.Core.Model;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-19605] [S-19606] The metrics a layout is laid out on: the screen its boxes are fractions of (with the area and the bars
/// of the displays that show it), the display scale its widgets' content is sized at, and whether those may write geometry
/// ([S-854]).
/// </summary>
public readonly record struct LayoutMetrics(ScreenMetrics Screen, double Scale, bool Settled)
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
public static class LayoutScreens
{
    /// <summary>[S-19620] The screen <paramref name="layout"/>'s grid is of: its extent in DIPs, no work area, no bars.</summary>
    public static ScreenMetrics Own(ViewLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return new ScreenMetrics(layout.Extent.Width, layout.Extent.Height);
    }

    /// <summary>[S-19605] The metrics of a layout no display shows: its own grid's screen (<see cref="Own"/>) at scale 1, settled.</summary>
    public static LayoutMetrics Unshown(ViewLayout layout) => new(Own(layout), 1, Settled: true);

    /// <summary>
    /// [S-19601] Whether <paramref name="surface"/> shows <paramref name="layout"/>. Stands in until a display shows the
    /// layout of its own size (stage 3d, [S-19602]): a view's first layout is shown on every display that shows the view,
    /// stretched ([S-19302]), and no other layout is shown anywhere.
    /// </summary>
    public static bool Shows(SurfaceMetrics surface, ViewLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return string.Equals(surface.ViewId, layout.View.Id, StringComparison.Ordinal) && ReferenceEquals(layout.View.Layouts[0], layout);
    }

    /// <summary>
    /// [S-19605] The metrics <paramref name="layout"/> is laid out on among <paramref name="surfaces"/> (the primary
    /// first): the first that shows it, settled or not ([S-854]: a refit waits for it); none showing it, <see cref="Unshown"/>.
    /// </summary>
    public static LayoutMetrics Of(ViewLayout layout, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(surfaces);
        foreach (var surface in surfaces)
        {
            if (Shows(surface, layout))
            {
                return new LayoutMetrics(surface.Screen, surface.DisplayScale, surface.Writable);
            }
        }

        return Unshown(layout);
    }
}
