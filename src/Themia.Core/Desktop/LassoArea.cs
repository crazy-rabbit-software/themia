using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-13018] A lasso drawn over empty desktop names an area (the owner, 2026-11-19: "when creating a lasso over a certain
/// area it should show the option to add a widget over that area or add a fence over that area"; 2027-01-02: "remove the add
/// widget here"): at its release a small menu offers Create fence here. These are its rules, pure: when the area is
/// offered, the area on the grid, and the icons a fence made there takes in.
/// </summary>
public static class LassoArea
{
    /// <summary>The smallest area offered, in grid cells each way: smaller is a selection gesture that missed, not an area.</summary>
    public const int MinCells = 2;

    /// <summary>
    /// The area a lasso of <paramref name="band"/> (fractions of its display) offers, snapped out to whole grid cells and
    /// kept on the display; null when it touched anything (<paramref name="caught"/>: then it is a selection), is smaller
    /// than <see cref="MinCells"/> cells either way, or the display is not measured.
    /// </summary>
    public static FracRect? Offered(FracRect band, int caught, ScreenMetrics screen)
    {
        if (caught > 0 || !screen.IsUsable || !band.IsFinite)
        {
            return null;
        }

        var (cols, rows) = GridGeometry.GridDims(screen);
        if ((band.W * cols) < MinCells - Lattice.Epsilon || (band.H * rows) < MinCells - Lattice.Epsilon)
        {
            return null;
        }

        return DesktopFences.Snap(band, screen);
    }

    /// <summary>
    /// The desktop icons of <paramref name="layout"/> whose icon's middle lies inside <paramref name="area"/>, in the
    /// layout's order: what a fence made on the area takes in (the snapped area may reach icons the band itself missed).
    /// </summary>
    public static IReadOnlyList<string> IconsInside(Arrangement layout, FracRect area)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return [.. layout.Widgets
            .Where(w => w.Config is IDesktopItemConfig && Inside(w.Rect, area))
            .Select(w => DesktopItemKeys.Of((IDesktopItemConfig)w.Config))];
    }

    private static bool Inside(FracRect icon, FracRect area)
    {
        var x = icon.X + (icon.W / 2);
        var y = icon.Y + (icon.H / 2);
        return x >= area.X && x < area.X + area.W && y >= area.Y && y < area.Y + area.H;
    }
}
