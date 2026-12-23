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

    /// <summary>
    /// [S-19100] [S-20896] The least visible area seen of each view and grid while a display shows it: a taskbar or a dock that hides
    /// and comes back moves no widget, on a display of the design's own grid as on any.
    /// </summary>
    private readonly Dictionary<(string View, GridSpace Grid), GridSpace> _least = [];

    private readonly Func<Func<string, string, bool>?>? _fenceShows;

    /// <summary>What the displays show; <paramref name="fenceShows"/> gives which items a searched fence shows now ([S-18810]; null: no fence is searched).</summary>
    public ScaledArrangements(Func<Func<string, string, bool>?>? fenceShows = null) => _fenceShows = fenceShows;

    private Func<string, string, bool>? FenceShows => _fenceShows?.Invoke();

    /// <summary>One scaled arrangement and what it was scaled for.</summary>
    private sealed record Shown(Arrangement Arrangement, ScaleTarget Target)
    {
        public ScaleSolution Solution { get; } = new();

        /// <summary>[S-20904] What a gesture on it asked last.</summary>
        public Asked Asked { get; } = new();
    }

    /// <summary>[S-20904] The place a gesture asked last, held for its landing.</summary>
    private sealed class Asked
    {
        public Settling? Last { get; set; }
    }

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
    /// the design's grid and visible area, else the design scaled to it.
    /// </summary>
    public Arrangement On(ViewState view, ArrangementMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(view);
        var grid = GridGeometry.GridDims(metrics.Screen);
        if (!metrics.Screen.IsUsable || !GridBoxes.IsSane(grid))
        {
            return view.Design;
        }

        var target = Target(view, metrics);
        if (target.Screen == new ScaleScreen(view.Design.Grid, view.Design.Area))
        {
            return view.Design;
        }

        if (_held.TryGetValue((view.Id, grid), out var held) && ReferenceEquals(held.Arrangement.View, view))
        {
            return held.Arrangement;
        }

        var scaled = new Shown(new Arrangement(view), target);
        ArrangementScaling.Derive(view.Design, scaled.Arrangement, scaled.Target, FenceShows, scaled.Solution);
        _held[(view.Id, grid)] = scaled;
        return scaled.Arrangement;
    }

    /// <summary>
    /// [S-20895] Work on every view as it is shown, as a change begins: one no display shows as its design stands is worked on
    /// as the first display (<paramref name="surfaces"/>: the primary first) that may write geometry shows it, so what the
    /// change lays there (an icon that arrives, a sort, a fence) is laid on a screen the user sees. The rest on the design.
    /// </summary>
    public void Open(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(surfaces);
        Learn(state, surfaces);
        foreach (var showing in surfaces.Where(s => s.Writable).GroupBy(s => s.ViewId, StringComparer.Ordinal))
        {
            if (state.FindView(showing.Key) is { } view && ReferenceEquals(view.Arrangement, view.Design) && !showing.Any(s => ReferenceEquals(On(view, Metrics(s)), view.Design)))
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
        var shown = On(view, Metrics(surface));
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
            shown = On(view, Metrics(surface));
        }

        if (IsScaled(shown))
        {
            // As the design and the display stand now: the change may have written the one before it came here, and the display
            // may have settled since it was first shown ([S-854]), its taskbar known only now.
            var had = _held[(view.Id, shown.Grid)];
            var held = had with { Target = Target(view, Metrics(surface)) };
            _held[(view.Id, shown.Grid)] = held;
            ArrangementScaling.Derive(view.Design, held.Arrangement, held.Target, FenceShows, held.Solution);
            _open.Add(new Work(held, Boxes(shown)));
            view.WorkOn(shown);
        }

        return shown;
    }

    /// <summary>
    /// [S-20904] Where the widgets of <paramref name="places"/> (id to the box a gesture on <paramref name="surface"/> has each stand in, rolled up its
    /// head) will stand there once it lands: the search its landing stores the outcome of (<see cref="Close"/>), the same one while the
    /// same is asked, so what is shown and what is stored cannot differ. Null where they land just where they are, on a display of the
    /// design's own grid or a finer one: nothing is worked out there. The state is read, never written.
    /// </summary>
    /// <param name="fences">What the fences would make of it ([S-20220]): an icon one takes is its fence's to place.</param>
    public SettledPlaces? Settle(ViewState view, SurfaceMetrics surface, IReadOnlyDictionary<string, FracRect> places, FencePreview? fences = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(places);
        if (Settled(view, surface) is not { } shown)
        {
            return null;
        }

        return Settle(
            shown,
            shown.Arrangement.Widgets.Select(w => At(w, places.TryGetValue(w.Id, out var rect) ? fences?.Free.TryGetValue(w.Id, out var free) == true ? free : rect : null)),
            id => !places.ContainsKey(id) ? null : fences?.Landed.Contains(id) == true ? true : fences?.Free.ContainsKey(id) == true ? false : null);
    }

    /// <summary>[S-20904] The same for a placement: the widgets <paramref name="plan"/> adds and the ones it moves, as <see cref="WidgetTransfer.ApplyPlacement"/> lands them.</summary>
    public SettledPlaces? Settle(ViewState view, SurfaceMetrics surface, PastePlan plan)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(plan);

        // [S-13015] An icon the view has already moves that one, or none: only the landing knows.
        if (Settled(view, surface) is not { } shown
            || plan.Added.Any(w => view.Find(w.Id) is null && w.Config is IDesktopItemConfig { Item.Length: > 0 } item && DesktopViews.ShowsItem(view, item.Item)))
        {
            return null;
        }

        // The moved ones last in the drawing order, then the new ones.
        var moved = plan.Added.Where(w => shown.Arrangement.Find(w.Id) is not null).ToList();
        var places = moved.ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal);
        return Settle(
            shown,
            [.. shown.Arrangement.Widgets.Where(w => !places.ContainsKey(w.Id)).Select(w => At(w, null)),
                .. moved.Select(w => At(shown.Arrangement.Find(w.Id)!, w.Rect)),
                .. plan.Added.Where(w => !places.ContainsKey(w.Id))],
            held: null);
    }

    /// <summary>[S-20904] Whether a gesture on <paramref name="surface"/> has anything to settle: not on a display of the design's own grid or a finer one.</summary>
    public bool Settles(ViewState view, SurfaceMetrics surface)
    {
        ArgumentNullException.ThrowIfNull(view);
        return Settled(view, surface) is not null;
    }

    /// <summary>What <paramref name="surface"/> shows of <paramref name="view"/>, where an edit on it is settled into the design ([S-20900]).</summary>
    private Shown? Settled(ViewState view, SurfaceMetrics surface)
        => surface.Writable && On(view, Metrics(surface)) is var shown && IsScaled(shown) && _held[(view.Id, shown.Grid)] is var held
            && view.Design.Widgets.Count > 0 && !ArrangementScaling.TakesIts(view.Design, held.Target) ? held : null;

    private static WidgetInstance At(WidgetInstance widget, FracRect? rect)
        => new(widget.Widget) { Rect = rect is { } to ? FenceCells.Landed(widget, to) : widget.Rect };

    private static SettledPlaces Settle(Shown shown, IEnumerable<WidgetInstance> placed, Func<string, bool?>? held)
    {
        var asked = new Arrangement(shown.Arrangement.View);
        asked.MadeOn(shown.Arrangement.Grid, shown.Arrangement.KnownArea);
        asked.Hold(placed);
        var search = Settling.Of(shown.Arrangement.View.Design, asked, Boxes(shown.Arrangement), shown.Target, held);
        if (shown.Asked.Last is { } last && last.Asks(search))
        {
            search = last;
        }
        else
        {
            shown.Asked.Last?.Stop();
            shown.Asked.Last = search;
        }

        return new SettledPlaces(search, asked.Widgets.Select((w, i) => (w.Id, i)).ToDictionary(w => w.Id, w => w.i, StringComparer.Ordinal));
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
    /// [S-20891] Every held arrangement scaled again from its view's design as the state and <paramref name="surfaces"/> are now, in
    /// place. One no display shows any more, one of a view gone, and one whose display shows the design itself now are
    /// dropped, and a display that shows its view scaled from now on gets its own. Returns whether a widget stands elsewhere now
    /// or a display shows another arrangement.
    /// </summary>
    public bool Refresh(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(surfaces);
        var showing = surfaces.GroupBy(s => (s.ViewId, s.Grid)).ToDictionary(g => g.Key, g => g.First());
        foreach (var key in _least.Keys.Where(k => !showing.ContainsKey(k)).ToList())
        {
            _least.Remove(key);
        }

        var held = _held.Values.Select(h => h.Arrangement).ToHashSet<Arrangement>(ReferenceEqualityComparer.Instance);
        var moved = false;
        foreach (var (key, shown) in _held.ToList())
        {
            if (state.FindView(key.View) is not { } view || !ReferenceEquals(view, shown.Arrangement.View) || !showing.TryGetValue(key, out var surface)
                || !surface.Screen.IsUsable || Target(view, Metrics(surface)) is var target && target.Screen == new ScaleScreen(view.Design.Grid, view.Design.Area))
            {
                _held.Remove(key);
                continue;
            }

            var now = shown with { Target = target };
            var stood = Boxes(now.Arrangement);
            ArrangementScaling.Derive(view.Design, now.Arrangement, now.Target, FenceShows, now.Solution);
            moved |= now.Arrangement.Widgets.Any(w => !stood.TryGetValue(w.Widget, out var rect) || rect != w.Rect);
            _held[key] = now;
        }

        foreach (var surface in showing.Values)
        {
            if (state.FindView(surface.ViewId) is { } view)
            {
                _ = On(view, Metrics(surface)); // ignore: made now where it is not held yet
            }
        }

        return moved || !held.SetEquals(_held.Values.Select(h => h.Arrangement));
    }

    /// <summary>
    /// [S-20901] A design that does not know how much of its grid was visible (a converted one) learns it from
    /// the first settled display of its own grid that shows it, once: that fact is stored and no box changes. It is the
    /// display's visible area; where a widget would be out of reach behind the taskbar there (an icon not whole, any other
    /// without its visible minimum, [S-6608]), as far as that widget reaches, so the display shows it scaled in.
    /// </summary>
    public static void Learn(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        foreach (var (view, surface) in Learners(state, surfaces).ToList())
        {
            var (grid, area) = (view.Design.Grid, ScaleScreen.Of(surface.Screen).Area);
            foreach (var widget in view.Design.Widgets)
            {
                var stands = FenceCells.Standing(widget, grid);
                var box = GridBoxes.Cells(stands, grid).Box;
                var (_, hiX, _, hiY) = GridGeometry.Reach(surface.Screen, stands.W, stands.H);
                var icon = widget.Config is IDesktopItemConfig;
                area = new GridSpace(
                    icon || stands.X > hiX + Lattice.Epsilon ? Math.Clamp(box.Right, area.Cols, grid.Cols) : area.Cols,
                    icon || stands.Y > hiY + Lattice.Epsilon ? Math.Clamp(box.Bottom, area.Rows, grid.Rows) : area.Rows);
            }

            view.Design.MadeOn(grid, area);
        }
    }

    /// <summary>[S-20901] Whether <see cref="Learn"/> has something to learn.</summary>
    public static bool Learns(AppState state, IReadOnlyList<SurfaceMetrics> surfaces) => Learners(state, surfaces).Any();

    private static IEnumerable<(ViewState View, SurfaceMetrics Surface)> Learners(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(surfaces);
        return surfaces.Where(s => s.Writable).GroupBy(s => (s.ViewId, s.Grid)).Select(g => g.First())
            .Select(s => (View: state.FindView(s.ViewId), Surface: s))
            .Where(s => s.View is { Design: { KnownArea: null } design } && design.Grid == s.Surface.Grid)
            .Select(s => (s.View!, s.Surface));
    }

    /// <summary>Forget every one: they are made again as they are asked for.</summary>
    public void Clear()
    {
        _held.Clear();
        _least.Clear();
    }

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

    /// <summary>[S-20902] How often an arrangement held now was worked out, over all of them.</summary>
    internal int Solved => _held.Values.Sum(h => h.Solution.Solved);

    private static ArrangementMetrics Metrics(SurfaceMetrics surface) => new(surface.Screen, surface.DisplayScale, surface.Settled);

    /// <summary>What a display of <paramref name="metrics"/> shows <paramref name="view"/> on: its grid and the least area seen of it.</summary>
    private ScaleTarget Target(ViewState view, ArrangementMetrics metrics)
    {
        var screen = ScaleScreen.Of(metrics.Screen);
        var key = (view.Id, screen.Grid);
        var own = screen.Grid == view.Design.Grid;
        if (!metrics.Settled || (own && view.Design.KnownArea is null))
        {
            // Metrics not settled yet know no work area, and a design that has not learnt its own is shown as it is.
            screen = screen with { Area = _least.TryGetValue(key, out var seen) ? seen : own ? view.Design.Area : screen.Grid };
        }
        else
        {
            var area = _least.TryGetValue(key, out var seen) ? new GridSpace(Math.Min(seen.Cols, screen.Area.Cols), Math.Min(seen.Rows, screen.Area.Rows)) : screen.Area;
            _least[key] = area;
            screen = screen with { Area = area };
        }

        return new ScaleTarget(screen, double.IsFinite(metrics.Scale) && metrics.Scale > 0 ? metrics.Scale : 1);
    }

    private void ScaleAgain(ViewState view)
    {
        foreach (var (key, shown) in _held.Where(h => ReferenceEquals(h.Value.Arrangement.View, view)).ToList())
        {
            if (shown.Target.Screen == new ScaleScreen(view.Design.Grid, view.Design.Area))
            {
                _held.Remove(key);
            }
            else
            {
                ArrangementScaling.Derive(view.Design, shown.Arrangement, shown.Target, FenceShows, shown.Solution);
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
        var how = ArrangementScaling.WriteBack(shown, work.Before, work.On.Target, work.On.Solution, work.On.Asked.Last);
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

/// <summary>[S-20904] Where the widgets a gesture asked for come to stand (<see cref="ScaledArrangements.Settle(ViewState, SurfaceMetrics, IReadOnlyDictionary{string, FracRect}, FencePreview?)"/>), once <see cref="Search"/> is done.</summary>
public sealed class SettledPlaces(Settling search, IReadOnlyDictionary<string, int> index)
{
    /// <summary>The search, run by whoever asked for it.</summary>
    public Settling Search { get; } = search;

    /// <summary>The box widget <paramref name="id"/> will stand in; null while the search goes on, for one the gesture does not move and for an icon a fence takes.</summary>
    public FracRect? Place(string id) => index.TryGetValue(id, out var at) ? Search.Place(at) : null;
}
