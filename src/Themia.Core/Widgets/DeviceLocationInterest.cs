using Themia.Core.Model;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-2851] Which widgets Windows' location is asked for: while any view on any display holds a
/// widget about a place with its device-location switch on, whether or not it is on screen, as the
/// sync keeps every view's places (so a view switched to has its weather). None: nothing is asked,
/// no access is requested and no locator runs.
/// </summary>
public static class DeviceLocationInterest
{
    /// <summary>The widgets, by id, whose switch is on; none: the location is not wanted.</summary>
    public static IReadOnlySet<string> Of(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        return state.Views.SelectMany(view => view.Widgets).Where(widget => widget.Config is IUsesDevicePlace { UsesDevicePlace: true }).Select(widget => widget.Id).ToHashSet(StringComparer.Ordinal);
    }
}
