using Themia.Core.Geometry;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-886] One widget as an undo snapshot sees it, what every layout of its view shares: a copy of its shared part that
/// keeps its id (<see cref="ViewWidget.CopyLookFrom"/>: its own look), and its config by reference. Its boxes are its
/// layouts' (<see cref="ArrangementBoxes"/>).
/// </summary>
/// <param name="Look">The copy: every stored property of the widget's shared part, its config the widget's own object.</param>
/// <param name="Held">
/// [S-13010] A fence's items as they were (<see cref="IHoldsDesktopItems"/>), copied: which desktop items stand in a
/// fence and which on the free desktop is the arrangement, so a move into or out of a fence is undone with the icons'
/// places. Null for every other widget.
/// </param>
/// <param name="HeldLook">
/// [S-19954] A fence's own kind of list, density, item size and style as they were: the boxes it and its icons have are made of them, so the undo
/// of a change of them puts both back. Null for every other widget.
/// </param>
public sealed record WidgetShape(ViewWidget Look, IReadOnlyList<string>? Held, DesktopLook? HeldLook = null)
{
    public string Id => Look.Id;

    public WidgetId Kind => Look.Kind;

    public static WidgetShape Of(ViewWidget widget)
    {
        ArgumentNullException.ThrowIfNull(widget);

        var look = new ViewWidget { Id = widget.Id, Config = widget.Config };
        look.CopyLookFrom(widget);
        return new(look, widget.Config is IHoldsDesktopItems fence ? [.. fence.Items] : null, widget.Config is IHoldsDesktopItems own ? DesktopLook.Of(own) : null);
    }

    /// <summary>Everything but the config: see <see cref="LayoutShape"/> for why content is not compared.</summary>
    public bool SameLayout(WidgetShape other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id == other.Id && Kind == other.Kind && Look.SameLook(other.Look) && HeldLook == other.HeldLook
            && (Held is null ? other.Held is null : other.Held is not null && Held.SequenceEqual(other.Held, StringComparer.Ordinal));
    }
}

/// <summary>[S-19600] One widget's box in one layout, as an undo snapshot sees it.</summary>
public readonly record struct BoxShape(string Id, FracRect Box);

/// <summary>
/// [S-19600] One layout of a view as an undo snapshot sees it: every widget's box, in drawing order, and the grid it belongs
/// to ([S-19620]).
/// </summary>
/// <param name="Grid">
/// [S-19620] The grid it belongs to, carried so a layout an undo brings back has it again. [S-19354] One screen's grid
/// changed for another ("Fit to this display") is the arrangement: compared, and put back by its undo.
/// </param>
/// <param name="Bound">
/// Whether <paramref name="Grid"/> is a screen's, not a design's. An undo never unbinds a layout (a view's first display
/// binds it by itself, [S-19301]): a design's snapshot put back on a bound layout is put on that layout's lines.
/// </param>
/// <param name="Boxes">Each widget's box, in drawing order.</param>
public sealed record ArrangementBoxes(GridSpace Grid, bool Bound, IReadOnlyList<BoxShape> Boxes)
{
    /// <summary>Whether the two place the same widgets alike, in the same order, on the same grid where both are bound.</summary>
    public bool SameLayout(ArrangementBoxes other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return (!Bound || !other.Bound || Grid == other.Grid)
            && Boxes.SequenceEqual(other.Boxes);
    }
}

/// <summary>
/// One view as an undo snapshot sees it: its widgets' shared parts in the order they joined it, and its layouts, each
/// with its widgets' boxes in drawing order.
/// </summary>
public sealed record ViewShape(string Id, string Name, string? Icon, IReadOnlyList<WidgetShape> Widgets, IReadOnlyList<ArrangementBoxes> Layouts)
{
    /// <summary>[S-3810] The icon's colour, or null for the theme's.</summary>
    public string? Color { get; init; }

    /// <summary>[S-5528] Which desktop icons it shows: an undo of a switch to None brings the icons and the value back.</summary>
    public ViewDesktopIcons DesktopIcons { get; init; }
}

/// <summary>
/// [S-886] The part of the state an undo restores: the views (name, icon, colour, which desktop icons
/// they show, order), every widget's own look (<see cref="WidgetShape"/>) and every layout's boxes and drawing order
/// (<see cref="ArrangementBoxes"/>), but no widget's config.
/// <para>
/// <b>Not</b> the widgets' content. A config is the widget's own data — the text of a note, a
/// timer's state — and is changed by using the widget, not by arranging the
/// desktop. Undoing a move must not also take back the sentence typed into a note since, so a
/// restore keeps every surviving widget's <i>current</i> config. A snapshot still holds each config
/// by reference (no copy), which is exactly what a widget that the undo brings back needs: a
/// deleted widget's config object is no longer reachable from the state, so nothing changed it
/// after it was deleted.
/// </para>
/// <para>
/// Not the display assignments either: showing another view is navigating, not editing, and is not
/// undone. The assignments are captured only so a view an undo brings back returns to the displays
/// that were showing it.
/// </para>
/// </summary>
public sealed class LayoutShape
{
    private LayoutShape(IReadOnlyList<ViewShape> views, IReadOnlyDictionary<string, string> monitorViews)
    {
        Views = views;
        MonitorViews = monitorViews;
    }

    public IReadOnlyList<ViewShape> Views { get; }

    /// <summary>Display to view, as captured; read only for views a restore brings back.</summary>
    public IReadOnlyDictionary<string, string> MonitorViews { get; }

    /// <summary>[S-19612] A shape made of <paramref name="views"/>: a scoped restore's (<see cref="StepShapes.Scoped"/>).</summary>
    internal static LayoutShape Of(IReadOnlyList<ViewShape> views, IReadOnlyDictionary<string, string> monitorViews) => new(views, monitorViews);

    public static LayoutShape Capture(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var views = new List<ViewShape>(state.Views.Count);
        foreach (var view in state.Views)
        {
            var widgets = new WidgetShape[view.Widgets.Count];
            for (var i = 0; i < widgets.Length; i++)
            {
                widgets[i] = WidgetShape.Of(view.Widgets[i]);
            }

            var layouts = new ArrangementBoxes[view.Layouts.Count];
            for (var l = 0; l < layouts.Length; l++)
            {
                var layout = view.Layouts[l];
                var boxes = new BoxShape[layout.Widgets.Count];
                for (var i = 0; i < boxes.Length; i++)
                {
                    boxes[i] = new BoxShape(layout.Widgets[i].Id, layout.Widgets[i].Rect);
                }

                layouts[l] = new ArrangementBoxes(layout.Grid, layout.Bound, boxes);
            }

            views.Add(new ViewShape(view.Id, view.Name, view.Icon, widgets, layouts)
            {
                Color = view.Color,
                DesktopIcons = view.DesktopIcons,
            });
        }

        return new LayoutShape(views, new Dictionary<string, string>(state.MonitorViews, StringComparer.Ordinal));
    }

    /// <summary>Whether the two arrange the desktop identically (configs and display assignments aside).</summary>
    public bool SameLayout(LayoutShape other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (Views.Count != other.Views.Count)
        {
            return false;
        }

        for (var v = 0; v < Views.Count; v++)
        {
            var mine = Views[v];
            var theirs = other.Views[v];
            if (mine.Id != theirs.Id || mine.Name != theirs.Name || mine.Icon != theirs.Icon || mine.Color != theirs.Color || mine.DesktopIcons != theirs.DesktopIcons
                || mine.Widgets.Count != theirs.Widgets.Count || mine.Layouts.Count != theirs.Layouts.Count)
            {
                return false;
            }

            for (var w = 0; w < mine.Widgets.Count; w++)
            {
                if (!mine.Widgets[w].SameLayout(theirs.Widgets[w]))
                {
                    return false;
                }
            }

            for (var l = 0; l < mine.Layouts.Count; l++)
            {
                if (!mine.Layouts[l].SameLayout(theirs.Layouts[l]))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Make <paramref name="state"/> arranged as this snapshot is.
    /// <para>
    /// Objects are reused by their keys (<see cref="ArrangementReuse"/>): a view by its id, a widget's shared part by its id
    /// (and so its current config), a layout by its view and place, a placement by its layout and id. One that survives
    /// keeps its object, and so its card on screen, which the surface matches by reference; one that comes back is rebuilt
    /// from the snapshot. Every reference to a view that goes is repaired as a delete repairs it ([S-902]): no display,
    /// active view, new-display default or view bar is left pointing at nothing.
    /// </para>
    /// </summary>
    public void RestoreInto(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var reuse = ArrangementReuse.Of(state);
        var restored = new List<ViewState>(Views.Count);
        var returning = new HashSet<string>(StringComparer.Ordinal);
        var plans = new List<LayoutPlacements>();

        foreach (var shape in Views)
        {
            var view = reuse.View(shape.Id);
            if (view is null)
            {
                view = new ViewState { Id = shape.Id, Name = shape.Name };
                returning.Add(shape.Id);
            }

            view.Name = shape.Name;
            view.Icon = shape.Icon;
            view.Color = shape.Color;
            view.DesktopIcons = shape.DesktopIcons;

            var widgets = new List<ViewWidget>(shape.Widgets.Count);
            var byId = new Dictionary<string, ViewWidget>(StringComparer.Ordinal);
            foreach (var w in shape.Widgets)
            {
                var widget = reuse.Claim(w.Id) is { } found && found.Kind == w.Kind
                    ? found
                    : new ViewWidget { Id = w.Id, Config = w.Look.Config };
                widget.CopyLookFrom(w.Look);

                // [S-13010] A fence's items come back with the arrangement, [S-19954] and the kind of list, item size and style its boxes were made of.
                if (w.Held is { } held && widget.Config is IHoldsDesktopItems fence)
                {
                    fence.Items = [.. held];
                    if (w.HeldLook is { } look)
                    {
                        (fence.IconSize, fence.IconLayout, fence.Style) = (look.Size, look.Layout, look.Kind);
                        if (look.IsRow)
                        {
                            fence.Density = look.Density;
                        }
                    }
                }

                widgets.Add(widget);
                byId.TryAdd(w.Id, widget);
            }

            // [S-19354] [S-19620] A screen's grid comes back with the arrangement laid on it; a design's snapshot never unbinds
            // a layout the view's display has bound since: its boxes go on that layout's lines.
            var bound = reuse.View(shape.Id) is { } live && ReferenceEquals(live, view) && live.Layouts is [{ Bound: true } only]
                ? only.Grid
                : (GridSpace?)null;
            var keys = shape.Layouts.Select(e => !e.Bound && bound is { } g ? (g, true) : (e.Grid, e.Bound)).ToList();
            var layouts = reuse.Layouts(view, keys);
            for (var l = 0; l < layouts.Count; l++)
            {
                var entry = shape.Layouts[l];
                var onto = !entry.Bound && layouts[l].Bound ? layouts[l].Grid : (GridSpace?)null;
                plans.Add(new LayoutPlacements(layouts[l], view.Id, l,
                    [.. entry.Boxes.Select(b => (byId[b.Id], onto is { } grid ? GridBoxes.OnLines(b.Box, grid) : b.Box))]));
            }

            view.Arrange(widgets, layouts);
            restored.Add(view);
        }

        reuse.Place(plans);
        state.Views = restored;

        var exists = new HashSet<string>(restored.Select(v => v.Id), StringComparer.Ordinal);

        // A view the undo brings back goes back on the displays that showed it.
        foreach (var (monitor, viewId) in MonitorViews)
        {
            if (returning.Contains(viewId))
            {
                state.MonitorViews[monitor] = viewId;
            }
        }

        foreach (var monitor in state.MonitorViews.Where(kv => !exists.Contains(kv.Value)).Select(kv => kv.Key).ToList())
        {
            state.MonitorViews.Remove(monitor);
        }

        if (state.ActiveViewId is { } active && !exists.Contains(active))
        {
            state.ActiveViewId = restored.Count > 0 ? restored[0].Id : null;
        }

        if (state.DefaultViewForNewDisplays is { } fallback && !exists.Contains(fallback))
        {
            state.DefaultViewForNewDisplays = null;
        }

        foreach (var bar in state.ViewBars.Values)
        {
            bar?.VisibleViews.RemoveAll(id => !exists.Contains(id));
        }
    }
}

/// <summary>
/// [S-19612] One step of the history: the arrangement before it and after it. An undo writes the before-values of exactly
/// what differs between the two onto the arrangement as it is now (<see cref="Scoped"/>), a redo the after-values; every
/// other part (another layout's boxes the system moved since, a widget an arrival added) stays as it is now.
/// </summary>
public sealed record StepShapes(LayoutShape Before, LayoutShape After)
{
    /// <summary>
    /// [S-19612] <paramref name="now"/> with every part a step changed from <paramref name="from"/> to <paramref name="to"/>
    /// put to <paramref name="to"/>'s: the views (which, their order, each one's name, icon, colour and desktop icons), every
    /// widget's membership and own look (a fence's items with it), and per layout its grid, each widget's box and the drawing
    /// order. A part the step left alone keeps <paramref name="now"/>'s. With nothing changed since the step,
    /// <paramref name="now"/> is <paramref name="from"/> and the result is <paramref name="to"/>.
    /// </summary>
    public static LayoutShape Scoped(LayoutShape now, LayoutShape from, LayoutShape to)
    {
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        var nowById = now.Views.ToDictionary(v => v.Id, StringComparer.Ordinal);
        var fromById = from.Views.ToDictionary(v => v.Id, StringComparer.Ordinal);
        var toById = to.Views.ToDictionary(v => v.Id, StringComparer.Ordinal);

        // Which views, in which order: the step's where it changed them (a view added, deleted or moved), else as they are now;
        // a view made since without a step (a display's) stays.
        var ids = from.Views.Select(v => v.Id).SequenceEqual(to.Views.Select(v => v.Id), StringComparer.Ordinal)
            ? now.Views.Select(v => v.Id).ToList()
            : [.. to.Views.Select(v => v.Id), .. now.Views.Select(v => v.Id).Where(id => !fromById.ContainsKey(id) && !toById.ContainsKey(id))];

        var views = new List<ViewShape>(ids.Count);
        foreach (var id in ids)
        {
            nowById.TryGetValue(id, out var current);
            fromById.TryGetValue(id, out var was);
            toById.TryGetValue(id, out var target);
            if (current is null || was is null || target is null)
            {
                // A view the step brought or took (now has it not, or the step did not know it): the step's, else as it is.
                if ((target ?? current) is { } whole)
                {
                    views.Add(whole);
                }

                continue;
            }

            views.Add(View(current, was, target));
        }

        return LayoutShape.Of(views, to.MonitorViews);
    }

    private static ViewShape View(ViewShape now, ViewShape from, ViewShape to)
    {
        var same = from.Name == to.Name && from.Icon == to.Icon && from.Color == to.Color && from.DesktopIcons == to.DesktopIcons;
        var props = same ? now : to;

        // Membership: what the step added leaves, what it took comes back at its place; the order the step's where it changed it.
        var fromW = from.Widgets.ToDictionary(w => w.Id, StringComparer.Ordinal);
        var toW = to.Widgets.ToDictionary(w => w.Id, StringComparer.Ordinal);
        var nowW = now.Widgets.ToDictionary(w => w.Id, StringComparer.Ordinal);
        var order = Order(now.Widgets.Select(w => w.Id), from.Widgets.Select(w => w.Id), to.Widgets.Select(w => w.Id), fromW.ContainsKey, toW.ContainsKey);
        var widgets = order.Select(id => fromW.TryGetValue(id, out var f) && toW.TryGetValue(id, out var t) && !f.SameLayout(t)
            ? t
            : nowW.TryGetValue(id, out var n) ? n : toW[id]).ToList();

        // The layouts, matched by their grid (never by their place in the list): one the step saved comes (a preview adopted,
        // [S-19604]), one it took goes, every other as it is now with the step's own changes to it.
        var layouts = Layouts(now.Layouts, from.Layouts, to.Layouts, order);
        return new ViewShape(now.Id, props.Name, props.Icon, widgets, layouts) { Color = props.Color, DesktopIcons = props.DesktopIcons };
    }

    /// <summary>
    /// [S-19612] The layouts of a view put to what a step made of them, each matched by its key (<see cref="Keys"/>): in the
    /// order they are in now, the one the step saved where <paramref name="to"/> has it and the one it took left out. Every
    /// widget of <paramref name="members"/> has a box on each: one a layout misses (a widget that joined since, on a layout the
    /// step brings back) stands at its box on another layout, on this one's lines.
    /// </summary>
    private static List<ArrangementBoxes> Layouts(IReadOnlyList<ArrangementBoxes> now, IReadOnlyList<ArrangementBoxes> from, IReadOnlyList<ArrangementBoxes> to, IReadOnlyList<string> members)
    {
        var (nowK, fromK, toK) = Keys(now, from, to);
        var order = Order(nowK.Keys, fromK.Keys, toK.Keys, fromK.ContainsKey, toK.ContainsKey);
        var memberSet = new HashSet<string>(members, StringComparer.Ordinal);
        var layouts = new List<ArrangementBoxes>(order.Count);
        foreach (var key in order)
        {
            fromK.TryGetValue(key, out var was);
            toK.TryGetValue(key, out var target);
            nowK.TryGetValue(key, out var current);
            layouts.Add(was is not null && target is not null
                ? Layout(current ?? target, was, target, memberSet)
                : (target ?? current)!);
        }

        // Each layout holds every member: a box it misses comes from another layout's, on its own lines.
        for (var l = 0; l < layouts.Count; l++)
        {
            var layout = layouts[l];
            var have = new HashSet<string>(layout.Boxes.Select(b => b.Id), StringComparer.Ordinal);
            var boxes = layout.Boxes.Where(b => memberSet.Contains(b.Id)).ToList();
            foreach (var id in members.Where(id => !have.Contains(id)))
            {
                if (layouts.Concat(now).Concat(to).SelectMany(o => o.Boxes).FirstOrDefault(b => b.Id == id) is { Id: not null } other)
                {
                    boxes.Add(new BoxShape(id, GridBoxes.OnLines(other.Box, layout.Grid)));
                }
            }

            layouts[l] = boxes.Count == layout.Boxes.Count && have.SetEquals(boxes.Select(b => b.Id)) ? layout : layout with { Boxes = boxes };
        }

        return layouts;
    }

    /// <summary>
    /// [S-19612] [S-19613] Each side's layouts by their key: a screen's grid. A design is its view's only layout, and the one
    /// layout of a side that holds a design is that design on another side (the view's first display bound it between
    /// them), so there the one layout of each side is keyed alike.
    /// </summary>
    private static (Dictionary<string, ArrangementBoxes> Now, Dictionary<string, ArrangementBoxes> From, Dictionary<string, ArrangementBoxes> To) Keys(
        IReadOnlyList<ArrangementBoxes> now, IReadOnlyList<ArrangementBoxes> from, IReadOnlyList<ArrangementBoxes> to)
    {
        var design = new[] { now, from, to }.Any(side => side.Count == 1 && !side[0].Bound);
        string Key(IReadOnlyList<ArrangementBoxes> side, ArrangementBoxes layout)
            => design && side.Count == 1 ? "design" : $"{layout.Grid.Cols}x{layout.Grid.Rows}";
        Dictionary<string, ArrangementBoxes> Of(IReadOnlyList<ArrangementBoxes> side)
        {
            var keyed = new Dictionary<string, ArrangementBoxes>(StringComparer.Ordinal);
            foreach (var layout in side)
            {
                keyed.TryAdd(Key(side, layout), layout);
            }

            return keyed;
        }

        return (Of(now), Of(from), Of(to));
    }

    private static ArrangementBoxes Layout(ArrangementBoxes now, ArrangementBoxes from, ArrangementBoxes to, IReadOnlySet<string> members)
    {
        var fromB = from.Boxes.ToDictionary(b => b.Id, b => b.Box, StringComparer.Ordinal);
        var toB = to.Boxes.ToDictionary(b => b.Id, b => b.Box, StringComparer.Ordinal);
        var nowB = now.Boxes.ToDictionary(b => b.Id, b => b.Box, StringComparer.Ordinal);
        var regrid = from.Grid != to.Grid || from.Bound != to.Bound;
        var (grid, bound) = regrid ? (to.Grid, to.Bound) : (now.Grid, now.Bound);

        // A box of the step's on a layout of another grid since (a design bound between them) is put on this one's lines.
        FracRect Onto(FracRect box, GridSpace of) => of == grid ? box : GridBoxes.OnLines(box, grid);
        var order = Order(now.Boxes.Select(b => b.Id), from.Boxes.Select(b => b.Id), to.Boxes.Select(b => b.Id), fromB.ContainsKey, toB.ContainsKey)
            .Where(members.Contains);
        var boxes = order.Select(id => new BoxShape(id, toB.TryGetValue(id, out var t) && (!fromB.TryGetValue(id, out var f) || f != t)
            ? Onto(t, to.Grid)
            : nowB.TryGetValue(id, out var n) ? Onto(n, now.Grid) : Onto(toB[id], to.Grid))).ToList();
        return new ArrangementBoxes(grid, bound, boxes);
    }

    /// <summary>
    /// The ids in order: <paramref name="now"/>'s where the step kept the order of what it knew, the ids it added left out
    /// and the ids it took put back at their place in <paramref name="to"/>; where it changed the order, <paramref name="to"/>'s
    /// order and after it what came since.
    /// </summary>
    private static List<string> Order(IEnumerable<string> now, IEnumerable<string> from, IEnumerable<string> to, Func<string, bool> inFrom, Func<string, bool> inTo)
    {
        var nowIds = now.ToList();
        var toIds = to.ToList();
        var fromIds = from.ToList();
        var common = fromIds.Where(inTo).ToList();
        if (!common.SequenceEqual(toIds.Where(inFrom), StringComparer.Ordinal))
        {
            return [.. toIds, .. nowIds.Where(id => !inFrom(id) && !inTo(id))];
        }

        // What the step added (in from alone) leaves; what it took (in to alone) comes back after the id before it in to.
        var result = nowIds.Where(id => !(inFrom(id) && !inTo(id))).ToList();
        for (var i = 0; i < toIds.Count; i++)
        {
            var id = toIds[i];
            if (inFrom(id) || result.Contains(id, StringComparer.Ordinal))
            {
                continue;
            }

            var at = i == 0 ? 0 : result.IndexOf(toIds[i - 1]) + 1;
            result.Insert(Math.Clamp(at, 0, result.Count), id);
        }

        return result;
    }
}

/// <summary>
/// [S-884]..[S-887] The desktop's undo history, kept beside the single write path.
/// <para>
/// The host calls <see cref="Commit"/> after every change it makes; the history compares the
/// layout with the one it last saw (the <i>baseline</i>) and records a step only when the
/// arrangement really changed. A change that does not move anything — a design slider, a widget's
/// settings, a view switch — records nothing, so nothing has to be classified as "undoable" up
/// front and no feature can forget to record itself.
/// </para>
/// <para>
/// A change made without a commit (a geometry write that skipped it, a display's view created by
/// the system) is "drift". Drift is folded into the next recorded step, or recorded on its own
/// before an undo — never silently lost under a restore, which would take back a change the user
/// can still see. <see cref="Rebase"/> adopts drift the user did not make (a view created for a
/// new display) without making it undoable.
/// </para>
/// </summary>
public sealed class LayoutHistory
{
    private readonly UndoLog<StepShapes> _log;
    private LayoutShape _baseline;

    public LayoutHistory(AppState state, int capacity = UndoLog<StepShapes>.DefaultCapacity)
    {
        ArgumentNullException.ThrowIfNull(state);
        _log = new UndoLog<StepShapes>(capacity);
        _baseline = LayoutShape.Capture(state);
    }

    public bool CanUndo => _log.CanUndo;

    public bool CanRedo => _log.CanRedo;

    public int UndoCount => _log.UndoCount;

    /// <summary>[S-13103] The step Ctrl+Z would take back, or null (drift not yet recorded aside).</summary>
    public UndoAction? NextUndo => _log.NextUndo;

    /// <summary>[S-13103] What that step did outside the state, or null.</summary>
    public IUndoEffect? NextUndoEffect => _log.NextEffect(undo: true);

    /// <summary>
    /// Bumped by every recorded step, undo, redo and clear. An "Undo" button on a notice keeps the
    /// version it was offered at and acts only while it is unchanged: after anything else happened,
    /// the newest step is no longer the one the notice named.
    /// </summary>
    public long Version { get; private set; }

    /// <summary>
    /// The state just changed: record a step when the arrangement differs from the baseline.
    /// Returns whether a step was recorded.
    /// </summary>
    public bool Commit(AppState state, UndoAction action, IUndoEffect? effect = null)
    {
        ArgumentNullException.ThrowIfNull(state);

        var now = LayoutShape.Capture(state);

        // [S-13102] A step that did something outside the state (a rename of a file) is a step even where the arrangement stays.
        var changed = !now.SameLayout(_baseline) || effect is not null;
        if (changed)
        {
            _log.Record(action, new StepShapes(_baseline, now), effect);
            Version++;
        }

        // Even when nothing moved: the new snapshot holds the current config references.
        _baseline = now;
        return changed;
    }

    /// <summary>Adopt the current arrangement without recording it: a change the system made, not the user.</summary>
    public void Rebase(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _baseline = LayoutShape.Capture(state);
    }

    /// <summary>Forget the history and start again from <paramref name="state"/> (an import, a reset).</summary>
    public void Clear(AppState state)
    {
        _log.Clear();
        Version++;
        Rebase(state);
    }

    /// <summary>
    /// [S-885] Take back the newest step. Returns what it was, or null when there is nothing to undo. [S-5597]
    /// <paramref name="effect"/> carries out what the step did outside the state first (puts a desktop delete's files
    /// back); where it answers false the step is not taken and stays where it was.
    /// </summary>
    public UndoAction? Undo(AppState state, Func<IUndoEffect, bool>? effect = null) => Step(state, undo: true, effect);

    /// <summary>[S-885] Put back the newest undone step, as <see cref="Undo"/>. Returns what it was, or null when there is nothing to redo.</summary>
    public UndoAction? Redo(AppState state, Func<IUndoEffect, bool>? effect = null) => Step(state, undo: false, effect);

    private UndoAction? Step(AppState state, bool undo, Func<IUndoEffect, bool>? effect)
    {
        ArgumentNullException.ThrowIfNull(state);

        // Drift first, so the step taken is the newest change the user can see. Recording it also
        // forgets the redo side, which is right: redo after a further change would restore over it.
        Commit(state, UndoAction.Change);

        // [S-5597] What the step did outside the state, before its state comes back.
        if (_log.NextEffect(undo) is { } outside && effect is not null && !effect(outside))
        {
            return null;
        }

        // [S-19612] The step goes to the other side as it is: its before and after both ways.
        if (_log.Next(undo) is not { } shapes)
        {
            return null;
        }

        var ok = undo
            ? _log.TryUndo(shapes, out var step)
            : _log.TryRedo(shapes, out step);

        if (!ok)
        {
            return null;
        }

        // [S-19612] Exactly what the step changed goes back (an undo) or comes again (a redo); what changed since without a
        // step (an arrival, a settle, a refit on another layout) stays.
        var (from, to) = undo ? (step.State.After, step.State.Before) : (step.State.Before, step.State.After);
        StepShapes.Scoped(_baseline, from, to).RestoreInto(state);
        _baseline = LayoutShape.Capture(state);
        Version++;
        return step.Action;
    }
}
