using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Services;

/// <summary>
/// [S-13018] A lasso let go over empty desktop (locked or in edit mode): a menu of one line at the release, Create fence
/// here (a fence on the area taking in the free icons inside it). The rules are Core's (<see cref="LassoArea"/>).
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>
    /// [S-13018] The lasso from <paramref name="start"/> to <paramref name="end"/> (DIPs of <paramref name="surface"/>) was
    /// let go having touched <paramref name="caught"/> widgets: an area offers its menu at the release. True when the menu
    /// opened (the band stays drawn with it).
    /// </summary>
    public bool LassoReleased(DesktopWindow surface, Point start, Point end, int caught)
    {
        var metrics = surface.Metrics;
        if (!metrics.IsUsable || FenceKind is null)
        {
            return false;
        }

        var band = Fraction(start, end, metrics);
        if (LassoArea.Offered(band, caught, metrics) is not { } area)
        {
            return false;
        }

        var viewId = surface.CurrentViewId;
        void Fence()
        {
            if (State.FindView(viewId) is { } view)
            {
                CreateFence(surface, area, LassoArea.IconsInside(ShownArrangement(view, surface.Surface), area));
            }
        }

        if (!surface.OfferArea(end, FenceCreateEntries(Fence)))
        {
            Log.Warn(Scope, "the menu for a lassoed area did not open");
            return false;
        }

        return true;
    }
}
