using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-20891] [S-20895] What a display shows of its view: the view's design on a screen of the design's own grid, else the
/// design scaled onto the display's (<see cref="ArrangementScaling"/>). A scaled one is never in the state and never in the
/// file. It is held here, one per view and grid, so displays of one size showing the view show the same object, and derived
/// again in place after every change and display pass (<see cref="Refresh"/>: the same placements at new boxes, so the cards
/// showing them keep running).
/// <para>
/// A change works on what a display shows (<see cref="Open"/>, <see cref="Edit"/>): the view's
/// <see cref="ViewState.Arrangement"/> is that scaled one until <see cref="Close"/> writes what the change left there into the
/// design, still inside the change, so the state it commits holds one arrangement; a change that throws leaves nothing open
/// (<see cref="Drop"/>).
/// </para>
/// </summary>
public sealed class ScaledArrangements
{
    private readonly Dictionary<(string View, GridSpace Grid), Shown> _held = [];
    private readonly List<Work> _open = [];

    private readonly Func<Func<string, string, bool>?>? _fenceShows;

    /// <summary>What the displays show; <paramref name="fenceShows"/> gives which items a searched fence shows now ([S-18810]; null: no fence is searched).</summary>
    public ScaledArrangements(Func<Func<string, string, bool>?>? fenceShows = null) => _fenceShows = fenceShows;

    private Func<string, string, bool>? FenceShows => _fenceShows?.Invoke();

    /// <summary>
    /// One scaled arrangement and what it was scaled for. <paramref name="Target"/>'s area is the least seen while it is held:
    /// a taskbar or a dock that hides and comes back moves no widget ([S-19100]).
    /// </summary>
    private sealed record Shown(Arrangement Arrangement, ScaleTarget Target);

    /// <summary>A scaled arrangement a change works on, and the boxes it had when it began.</summary>
    private sealed record Work(Shown On, Dictionary<ViewWidget, FracRect> Before);

    /// <summary>The scaled arrangements held now.</summary>
    public IReadOnlyCollection<Arrangement> Held => [.. _held.Values.Select(s => s.Arrangement)];

    /// <summary>Whether <paramref name="arrangement"/> is a scaled one held here, not a view's design.</summary>
    public bool IsScaled(Arrangement arrangement)
    {
        ArgumentNullException.ThrowIfNull(arrangement);
        return _held.TryGetValue((arrangement.View.Id, arrangement.Grid), out var held) && ReferenceEquals(held.Arrangement, arrangement);
    }

    /// <summary>
    /// [S-20891] What a display of <paramref name="metrics"/> shows of <paramref name="view"/>: its design where the display is of
    /// the design's grid, else the design scaled to it.
    /// </summary>
    public Arrangement On(ViewState view, ArrangementMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(view);
        var grid = GridGeometry.GridDims(metrics.Screen);
        if (grid == view.Design.Grid || !metrics.Screen.IsUsable || !GridBoxes.IsSane(grid))
        {
            return view.Design;
        }

        if (_held.TryGetValue((view.Id, grid), out var held) && ReferenceEquals(held.Arrangement.View, view))
        {
            return held.Arrangement;
        }

        var scaled = new Shown(new Arrangement(view), Target(metrics, null));
        ArrangementScaling.Derive(view.Design, scaled.Arrangement, scaled.Target, FenceShows);
        _held[(view.Id, grid)] = scaled;
        return scaled.Arrangement;
    }

    /// <summary>
    /// [S-20895] Work on every view as it is shown, as a change begins: one shown on no display of its design's grid is worked on
    /// as the first display (<paramref name="surfaces"/>: the primary first) that may write geometry shows it, so what the
    /// change lays there (an icon that arrives, a sort, a fence) is laid on a screen the user sees. The rest on the design.
    /// </summary>
    public void Open(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(surfaces);
        foreach (var showing in surfaces.Where(s => s.Writable).GroupBy(s => s.ViewId, StringComparer.Ordinal))
        {
            if (state.FindView(showing.Key) is { } view && ReferenceEquals(view.Arrangement, view.Design) && !showing.Any(s => s.Grid == view.Design.Grid))
            {
                _ = Edit(state, view, showing.First()); // ignore: the view works on it, which is all that is asked
            }
        }
    }

    /// <summary>
    /// [S-20895] What <paramref name="surface"/> shows of <paramref name="view"/>, to be edited: the view works on it from here
    /// on. Another one the change worked on before is written into the design first.
    /// </summary>
    public Arrangement Edit(AppState state, ViewState view, SurfaceMetrics surface)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(view);
        var shown = On(view, new ArrangementMetrics(surface.Screen, surface.DisplayScale, surface.Settled));
        if (ReferenceEquals(shown, view.Arrangement))
        {
            return shown;
        }

        if (_open.Find(w => ReferenceEquals(w.On.Arrangement.View, view)) is { } other)
        {
            // The design may take the grid of the one or the other: what this display shows is asked again.
            _ = WriteBack(state, other); // ignore: what the design shows now is asked again below
            _open.Remove(other);
            ScaleAgain(view);
            shown = On(view, new ArrangementMetrics(surface.Screen, surface.DisplayScale, surface.Settled));
        }

        if (IsScaled(shown))
        {
            // As the design and the display stand now: the change may have written the one before it came here, and the display
            // may have settled since it was first shown ([S-854]), its taskbar known only now.
            var had = _held[(view.Id, shown.Grid)];
            var held = had with { Target = Target(new ArrangementMetrics(surface.Screen, surface.DisplayScale, surface.Settled), had.Target) };
            _held[(view.Id, shown.Grid)] = held;
            ArrangementScaling.Derive(view.Design, held.Arrangement, held.Target, FenceShows);
            _open.Add(new Work(held, Boxes(shown)));
            view.WorkOn(shown);
        }

        return shown;
    }

    /// <summary>
    /// [S-20895] The change is over: what it left on every arrangement it worked on is in the designs, the stand-ins'
    /// records with it (<see cref="DesktopFallback"/>), and each view is its design again. Which views' designs changed for it,
    /// and how.
    /// </summary>
    public IReadOnlyList<(ViewState View, WrittenBack How)> Close(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var written = new List<(ViewState, WrittenBack)>();
        foreach (var work in _open)
        {
            if (WriteBack(state, work) is var how and not WrittenBack.Nothing)
            {
                written.Add((work.On.Arrangement.View, how));
            }
        }

        _open.Clear();
        return written;
    }

    /// <summary>[S-889] The change threw: nothing is written, every view is its design again.</summary>
    public void Drop()
    {
        foreach (var work in _open)
        {
            work.On.Arrangement.View.Rest();
        }

        _open.Clear();
    }

    /// <summary>
    /// [S-20891] Every held arrangement scaled again from its view's design as the state is now, in place, on the metrics
    /// <paramref name="metricsOf"/> gives it (those of a display that shows it). One no display shows any more (null), one of a
    /// view gone, and one of the grid its design has taken since are dropped. Returns whether a widget of one kept stands elsewhere now.
    /// </summary>
    public bool Refresh(AppState state, Func<Arrangement, ArrangementMetrics?> metricsOf)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(metricsOf);
        var moved = false;
        foreach (var ((viewId, grid), held) in _held.ToList())
        {
            if (state.FindView(viewId) is not { } view || !ReferenceEquals(view, held.Arrangement.View) || view.Design.Grid == grid
                || metricsOf(held.Arrangement) is not { } metrics || GridGeometry.GridDims(metrics.Screen) != grid)
            {
                _held.Remove((viewId, grid));
                continue;
            }

            var now = held with { Target = Target(metrics, held.Target) };
            var stood = Boxes(now.Arrangement);
            ArrangementScaling.Derive(view.Design, now.Arrangement, now.Target, FenceShows);
            moved |= now.Arrangement.Widgets.Any(w => !stood.TryGetValue(w.Widget, out var rect) || rect != w.Rect);
            _held[(viewId, grid)] = now;
        }

        return moved;
    }

    /// <summary>Forget every one: they are made again as they are asked for.</summary>
    public void Clear() => _held.Clear();

    /// <summary>Debug: the boxes of every held arrangement no change works on, for <see cref="Moved"/>.</summary>
    public IReadOnlyList<(Arrangement Scaled, FracRect[] Boxes)> Marks()
        => [.. _held.Values.Select(s => (s.Arrangement, s.Arrangement.Widgets.Select(w => w.Rect).ToArray()))];

    /// <summary>
    /// [S-20895] Debug: the arrangements of <paramref name="marks"/> a change moved without working on them (a geometry write
    /// that did not ask for what it edits, <see cref="Edit"/>), each named with its view and grid; empty when none did.
    /// </summary>
    public IReadOnlyList<string> Moved(IReadOnlyList<(Arrangement Scaled, FracRect[] Boxes)> marks)
    {
        ArgumentNullException.ThrowIfNull(marks);
        return [.. marks
            .Where(m => IsScaled(m.Scaled) && !ReferenceEquals(m.Scaled.View.Arrangement, m.Scaled) && !_open.Exists(w => ReferenceEquals(w.On.Arrangement.View, m.Scaled.View))
                && (m.Scaled.Widgets.Count != m.Boxes.Length || m.Scaled.Widgets.Where((w, i) => w.Rect != m.Boxes[i]).Any()))
            .Select(m => $"view '{m.Scaled.View.Name}' on {m.Scaled.Grid.Cols} x {m.Scaled.Grid.Rows}")];
    }

    private static ScaleTarget Target(ArrangementMetrics metrics, ScaleTarget? before)
    {
        var screen = ScaleScreen.Of(metrics.Screen);
        if (before is { } had && had.Screen.Grid == screen.Grid)
        {
            // Metrics not settled yet know no work area: what is held stays.
            var area = metrics.Settled ? new GridSpace(Math.Min(had.Screen.Area.Cols, screen.Area.Cols), Math.Min(had.Screen.Area.Rows, screen.Area.Rows)) : had.Screen.Area;
            screen = screen with { Area = area };
        }
        else if (!metrics.Settled)
        {
            screen = screen with { Area = screen.Grid };
        }

        return new ScaleTarget(screen, double.IsFinite(metrics.Scale) && metrics.Scale > 0 ? metrics.Scale : 1);
    }

    private void ScaleAgain(ViewState view)
    {
        foreach (var (key, shown) in _held.Where(h => ReferenceEquals(h.Value.Arrangement.View, view)).ToList())
        {
            if (key.Grid == view.Design.Grid)
            {
                _held.Remove(key);
            }
            else
            {
                ArrangementScaling.Derive(view.Design, shown.Arrangement, shown.Target, FenceShows);
            }
        }
    }

    private static Dictionary<ViewWidget, FracRect> Boxes(Arrangement arrangement)
    {
        var boxes = new Dictionary<ViewWidget, FracRect>(ReferenceEqualityComparer.Instance);
        foreach (var placed in arrangement.Widgets)
        {
            boxes[placed.Widget] = placed.Rect;
        }

        return boxes;
    }

    private static WrittenBack WriteBack(AppState state, Work work)
    {
        var shown = work.On.Arrangement;
        var view = shown.View;
        view.Rest();
        var was = (view.Design.Grid, Boxes: Boxes(view.Design));
        var how = ArrangementScaling.WriteBack(shown, work.Before, work.On.Target);
        if (state.Desktop.Fallbacks is { } records)
        {
            Follow(records, shown, was.Grid, was.Boxes, work.Before);
        }

        return how;
    }

    /// <summary>
    /// [S-5560] A stand-in's record names its cell on the design: one the change made or moved with its record names its cell on
    /// what the change worked on, and one the user left where it was may stand on another line of the design now; each follows.
    /// One the user moved keeps the cell it had, so the widget is the user's own.
    /// </summary>
    private static void Follow(List<DesktopFallback> records, Arrangement shown, GridSpace grid, Dictionary<ViewWidget, FracRect> design, Dictionary<ViewWidget, FracRect> before)
    {
        var view = shown.View;
        foreach (var record in records.Where(r => string.Equals(r.View, view.Id, StringComparison.Ordinal)))
        {
            if (view.Design.Find(record.Widget) is not { } placed || shown.Find(record.Widget) is not { } there)
            {
                continue;
            }

            var on = new GridSpace(record.Columns, record.Rows);
            var stood = on == shown.Grid && Lattice.Same(there.Rect, record.Rect);
            var left = on == grid && design.TryGetValue(placed.Widget, out var had) && Lattice.Same(had, record.Rect)
                && before.TryGetValue(placed.Widget, out var rect) && Lattice.Same(rect, there.Rect);
            if (stood || left)
            {
                (record.Columns, record.Rows, record.Rect) = (view.Design.Grid.Cols, view.Design.Grid.Rows, placed.Rect);
            }
        }
    }
}
