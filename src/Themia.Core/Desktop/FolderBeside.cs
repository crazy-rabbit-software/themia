using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-24981] Where the widget of a folder's contents stands: beside the folder's icon, which stays. Pure.</summary>
public static class FolderBeside
{
    /// <summary>
    /// The place of a box of <paramref name="size"/> on <paramref name="layout"/>: the free one nearest to the right of the icon of
    /// <paramref name="key"/>, or of the fence that holds it. Where nothing is free it stands right of the icon over what is there,
    /// inside the screen. Null on an unusable screen or where no icon of it stands.
    /// </summary>
    public static FracRect? Place(Arrangement layout, string key, (double W, double H) size, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!screen.IsUsable || layout.Widgets.FirstOrDefault(w => w.Config is IDesktopItemConfig icon && DesktopItemKeys.Comparer.Equals(DesktopItemKeys.Of(icon), key)) is not { } icon)
        {
            return null;
        }

        // An icon in a fence may be scrolled away or rolled up: the fence is what is seen.
        var from = DesktopFences.Members(layout).TryGetValue(icon.Id, out var held) ? held.Fence.Widget.Rect : icon.Rect;
        var occupied = Occupancy.Of(DesktopGrid.Occupied(layout, DesktopFences.Members(layout).Keys.ToHashSet(StringComparer.Ordinal)), screen);
        return DesktopGrid.NearestFree(size, from.Right, from.Y, occupied, screen)
            ?? GridBoxes.OnLines(new FracRect(Math.Clamp(from.Right, 0, Math.Max(0, 1 - size.W)), Math.Clamp(from.Y, 0, Math.Max(0, 1 - size.H)), size.W, size.H), layout.Grid);
    }
}
