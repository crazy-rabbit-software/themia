using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-11876] Desktop icons that join a view, by the arrival rule on the grid of the arrangement the change works on
/// (<see cref="ViewState.Arrangement"/>, <see cref="DesktopGrid.Arrive(Occupancy, ValueTuple{double, double}, double?, double?, ScreenMetrics)"/>):
/// at the drop point or at the first free spot. One room per view for the whole pass: the arrivals of one change never share a
/// spot.
/// </summary>
public sealed class DesktopArrivals
{
    private readonly Func<ViewState, SizeDip> _cellOf;
    private readonly Func<Arrangement, ScreenMetrics> _screenOf;
    private readonly Dictionary<Arrangement, Occupancy> _rooms = new(ReferenceEqualityComparer.Instance);

    /// <summary>Arrivals at the icon's cell <paramref name="cellOf"/> its view has (DIPs), each arrangement laid out on <paramref name="screenOf"/>'s screen.</summary>
    public DesktopArrivals(Func<ViewState, SizeDip> cellOf, Func<Arrangement, ScreenMetrics> screenOf)
    {
        ArgumentNullException.ThrowIfNull(cellOf);
        ArgumentNullException.ThrowIfNull(screenOf);
        (_cellOf, _screenOf) = (cellOf, screenOf);
    }

    /// <summary>
    /// [S-11876] An icon arrives on <paramref name="view"/> at (<paramref name="x"/>, <paramref name="y"/>), or at its first free
    /// spot, made there by <paramref name="create"/>; [S-24801] with no free spot left at the last one, over what stands there.
    /// Null, and nothing joins, on a screen that cannot be laid out.
    /// </summary>
    public WidgetInstance? Arrive(ViewState view, double? x, double? y, Func<FracRect, WidgetInstance> create)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(create);
        var on = view.Arrangement;
        var screen = _screenOf(on);
        if (!screen.IsUsable)
        {
            return null;
        }

        var size = DesktopGrid.IconSize(_cellOf(view), screen);
        var icon = create(DesktopGrid.Arrive(Room(on), size, x, y, screen, IconCells.Of(on, screen)) ?? DesktopGrid.LastSpot(size, screen));
        view.Add(icon);
        return icon;
    }

    private Occupancy Room(Arrangement on)
    {
        if (!_rooms.TryGetValue(on, out var room))
        {
            room = Occupancy.Of(DesktopGrid.Occupied(on), _screenOf(on));
            _rooms[on] = room;
        }

        return room;
    }
}
