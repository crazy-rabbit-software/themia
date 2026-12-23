using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-19610] [S-11876] Desktop icons that join a view get a cell on every layout of it at once (WR-95), each by the arrival
/// rule on that layout's grid (<see cref="DesktopGrid.Arrive(Occupancy, ValueTuple{double, double}, double?, double?, ScreenMetrics)"/>,
/// on the screen the layout is laid out on): the layout a drop names at the drop point, every other layout at its first free
/// spot; a layout with no free spot at the relative place of the icon's cell on the first layout that had one (overlapping,
/// as widgets may). One room per layout for the whole pass: the arrivals of one change never share a spot. An icon that
/// joins a fence takes that fence's corner on every layout instead; the fence lays it on its cell there
/// (<see cref="DesktopFences.Lay"/>).
/// </summary>
public sealed class DesktopArrivals
{
    private readonly SizeDip _cell;
    private readonly Func<Arrangement, ScreenMetrics> _screenOf;
    private readonly Dictionary<Arrangement, Occupancy> _rooms = new(ReferenceEqualityComparer.Instance);

    /// <summary>Arrivals at the icon's cell <paramref name="cell"/> (DIPs), each layout laid out on <paramref name="screenOf"/>'s screen.</summary>
    public DesktopArrivals(SizeDip cell, Func<Arrangement, ScreenMetrics> screenOf)
    {
        ArgumentNullException.ThrowIfNull(screenOf);
        (_cell, _screenOf) = (cell, screenOf);
    }

    /// <summary>
    /// [S-19605] Arrivals on the metrics <paramref name="metricsOf"/> gives each layout (<see cref="ArrangementScreens.Of"/>): those
    /// that may write geometry and are of the layout's grid, else the layout's own grid's screen ([S-854]).
    /// </summary>
    public static DesktopArrivals On(SizeDip cell, Func<Arrangement, ArrangementMetrics> metricsOf)
    {
        ArgumentNullException.ThrowIfNull(metricsOf);
        return new DesktopArrivals(cell, layout => ArrangementScreens.WriteScreen(layout, metricsOf));
    }

    /// <summary>The screen <paramref name="layout"/>'s arrivals are laid out on.</summary>
    public ScreenMetrics ScreenOf(Arrangement layout) => _screenOf(layout);

    /// <summary>An icon's box on <paramref name="layout"/>: the cell in whole grid cells there (<see cref="DesktopGrid.IconSize"/>).</summary>
    public (double W, double H) SizeOn(Arrangement layout) => DesktopGrid.IconSize(_cell, ScreenOf(layout));

    /// <summary>
    /// [S-11876] The spot an icon arrives at on <paramref name="layout"/> (at the point, or the first free one), taken in the
    /// pass's room; null when the layout has none.
    /// </summary>
    public FracRect? Spot(Arrangement layout, double? x, double? y)
    {
        ArgumentNullException.ThrowIfNull(layout);
        var screen = ScreenOf(layout);
        return screen.IsUsable ? DesktopGrid.Arrive(Room(layout), SizeOn(layout), x, y, screen) : null;
    }

    /// <summary>
    /// [S-19610] An icon arrives on <paramref name="view"/>: a spot on every layout (<paramref name="at"/>, the layout a drop
    /// names, at (<paramref name="x"/>, <paramref name="y"/>), every other at its first free spot), made by
    /// <paramref name="create"/> at its spot on the first layout that had one and joined there; a full layout takes the
    /// relative place of that spot. Null, and nothing joins, when no layout has a free spot.
    /// </summary>
    public WidgetInstance? Arrive(ViewState view, Arrangement? at, double? x, double? y, Func<FracRect, WidgetInstance> create)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(create);
        var order = at is not null && view.Layouts.Contains(at) ? [at, .. view.Layouts.Where(l => !ReferenceEquals(l, at))] : view.Layouts.ToList();
        var spots = order.Select(layout => (Layout: layout, Spot: ReferenceEquals(layout, at) ? Spot(layout, x, y) : Spot(layout, null, null))).ToList();
        if (spots.Find(s => s.Spot is not null) is not { Spot: { } first } anchor)
        {
            return null;
        }

        var boxes = new Dictionary<Arrangement, FracRect>(ReferenceEqualityComparer.Instance);
        foreach (var (layout, spot) in spots)
        {
            boxes[layout] = spot ?? Relative(first, layout);
        }

        var icon = create(first);
        view.Add(icon, anchor.Layout, layout => boxes[layout]);
        return icon;
    }

    /// <summary>
    /// [S-19610] <paramref name="icon"/>, laid on <paramref name="on"/> at its box by the caller's own rule (a drop, a sort, a
    /// fence let go of it), joins its view: every other layout gives it a spot by the arrival rule, a full one the relative
    /// place of its box. Its box on <paramref name="on"/> is taken in the pass's room there.
    /// </summary>
    public void Join(WidgetInstance icon, Arrangement on)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(on);
        if (_rooms.TryGetValue(on, out var room))
        {
            room.Add(icon.Rect);
        }

        on.View.Add(icon, on, layout => Spot(layout, null, null) ?? Relative(icon.Rect, layout));
    }

    /// <summary>
    /// [S-13042] [S-19610] <paramref name="icon"/> joins its view into the fence <paramref name="fenceId"/>: on every layout at
    /// that fence's corner there, its box the one it has on <paramref name="on"/> on that layout's lines; the fence lays it on
    /// its cell in the same change.
    /// </summary>
    public static void IntoFence(WidgetInstance icon, Arrangement on, string fenceId)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(on);
        on.View.Add(icon, on, layout => layout.Find(fenceId) is { } fence
            ? new FracRect(fence.X, fence.Y, icon.Rect.W, icon.Rect.H)
            : icon.Rect);
    }

    /// <summary>
    /// [S-19610] The icons <paramref name="ids"/> of <paramref name="layout"/> left their fence on another layout: here they
    /// stand on that fence's cells no more, so each takes the first free spot by the arrival rule, at the desktop's box
    /// <paramref name="box"/> there ([S-19953]: never the fence's), on <paramref name="screen"/> (the layout's, <see cref="ArrangementScreens.WriteScreen"/>), in reading order; with none free it
    /// stays where it is.
    /// </summary>
    public static void StandFree(Arrangement layout, IReadOnlySet<string> ids, ScreenMetrics screen, (double W, double H) box)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(ids);
        var room = Occupancy.Of(DesktopGrid.Occupied(layout, ids), screen);
        foreach (var icon in layout.Widgets.Where(w => ids.Contains(w.Id)).OrderBy(w => w.Rect.Y).ThenBy(w => w.Rect.X).ToList())
        {
            if (DesktopGrid.Arrive(room, box, null, null, screen) is { } spot)
            {
                icon.Rect = spot;
            }
            else
            {
                icon.Rect = icon.Rect with { W = box.W, H = box.H };
                room.Add(icon.Rect);
            }
        }
    }

    /// <summary>The relative place of <paramref name="box"/> (fractions of another layout) on <paramref name="layout"/>: its corner there, an icon's box, on the lines.</summary>
    private FracRect Relative(FracRect box, Arrangement layout)
    {
        var (w, h) = SizeOn(layout);
        var x = Math.Clamp(box.X, 0, Math.Max(0, 1 - w));
        var y = Math.Clamp(box.Y, 0, Math.Max(0, 1 - h));
        return GridBoxes.OnLines(new FracRect(x, y, w, h), layout.Grid);
    }

    private Occupancy Room(Arrangement layout)
    {
        if (!_rooms.TryGetValue(layout, out var room))
        {
            room = Occupancy.Of(DesktopGrid.Occupied(layout), ScreenOf(layout));
            _rooms[layout] = room;
        }

        return room;
    }
}
