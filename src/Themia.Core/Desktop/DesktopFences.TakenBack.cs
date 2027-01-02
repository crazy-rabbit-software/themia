using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-25127] An item that can't be free: <paramref name="Fence"/> would take it in again at once.</summary>
public sealed record TakenBack(FenceOn Fence, DesktopItem Item);

/// <summary>[S-25127] The one answer to "would a fence take it back?", read by the collecting itself and by everything that would let an icon go on the free desktop.</summary>
public static partial class DesktopFences
{
    /// <summary>Whether <paramref name="fence"/> takes <paramref name="item"/> in by itself where it is free: a collecting one whose rules match it. One that routes new items only ([S-13004]) holds on to none.</summary>
    private static bool Collects(IHoldsDesktopItems fence, DesktopItem item) => fence.Source == FenceSource.Desktop && FenceRules.Matches(fence.Rules, item);

    /// <summary>
    /// [S-25127] The first of <paramref name="keys"/> that a fence of the view would take in again were it free, and that fence: the one
    /// that holds it where that collects it, else the first that does. Null: all of them may stand on the free desktop.
    /// <paramref name="listed"/> says an item of the desktop's listing by its key; an own icon and a file Windows does not list are collected by none.
    /// </summary>
    public static TakenBack? TakesBack(FenceIndex fences, IEnumerable<string> keys, Func<string, DesktopItem?> listed)
    {
        ArgumentNullException.ThrowIfNull(fences);
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(listed);
        var collecting = fences.Fences.Where(on => on.Fence.Source == FenceSource.Desktop).ToList();
        if (collecting.Count == 0)
        {
            return null;
        }

        foreach (var key in keys)
        {
            if (DesktopItemKeys.IsOwn(key) || listed(key) is not { } item)
            {
                continue;
            }

            if (fences.Holding(key) is { } holder && Collects(holder.Fence, item))
            {
                return new TakenBack(holder, item);
            }

            if (collecting.Find(on => Collects(on.Fence, item)) is { Widget: not null } fence)
            {
                return new TakenBack(fence, item);
            }
        }

        return null;
    }
}
