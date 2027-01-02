using Themia.Core.Geometry;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Model;

/// <summary>
/// [S-13010] [S-25062] One fence as an undo snapshot sees it, a tab of its frame: which desktop icons it holds, which stand on the free desktop
/// being the arrangement, and [S-19954] the kind of list, item size and style its boxes and its icons' are made of.
/// </summary>
/// <param name="Id">What tells it from the other tabs (<see cref="IHoldsDesktopItems.TabId"/>).</param>
/// <param name="Config">Its config, by reference as a widget's.</param>
/// <param name="Head">Its title bar, which is the frame's while it is a tab, for a fence that comes back as one of its own.</param>
public sealed record FenceShape(string? Id, WidgetConfig Config, IReadOnlyList<string> Items, DesktopLook Look, string? Colour, HeadConfig Head)
{
    internal static FenceShape Of(IHoldsDesktopItems fence) => new(fence.TabId, (WidgetConfig)fence, [.. fence.Items], DesktopLook.Of(fence), fence.TabColour, fence.Head.Clone());

    /// <summary>Whether the two hold the same alike; not their config, as for every widget.</summary>
    internal bool SameLayout(FenceShape other) => Id == other.Id && Look == other.Look && Colour == other.Colour && Items.SequenceEqual(other.Items, StringComparer.Ordinal);

    /// <summary>What it holds and is laid by, put back on <paramref name="fence"/>.</summary>
    internal void Onto(IHoldsDesktopItems fence)
    {
        (fence.TabId, fence.TabColour, fence.Items) = (Id, Colour, [.. Items]);
        (fence.IconSize, fence.IconLayout, fence.Style) = (Look.Size, Look.Layout, Look.Kind);
        if (Look.IsRow)
        {
            fence.Density = Look.Density;
        }
    }
}

/// <summary>
/// [S-886] One widget as an undo snapshot sees it, what is its own wherever it stands: a copy of its shared part that
/// keeps its id (<see cref="ViewWidget.CopyLookFrom"/>: its own look), and its config by reference. Its box is its
/// view's arrangement's (<see cref="ArrangementBoxes"/>).
/// </summary>
/// <param name="Look">The copy: every stored property of the widget's shared part, its config the widget's own object.</param>
/// <param name="Tabs">
/// [S-25062] A fence's tabs in their order, each as it was (<see cref="FenceShape"/>), one for a fence without tabs: joining a frame, leaving it and
/// a tab's removal are the arrangement, which tab is shown is not. Null for every other widget.
/// </param>
/// <param name="EveryView">
/// [S-24620] The id it stands on every view by (<see cref="IOnEveryView"/>; empty before it has one), null where it stands on one
/// view alone: which views have it is the arrangement, so an undo puts it back with them.
/// </param>
/// <param name="Head">
/// [S-24996] Where its title bar stands (<see cref="HeadConfig.Place"/>), null for a widget that has none: a style given to it sets that with the
/// rest of its look, so an undo takes all of it back.
/// </param>
public sealed record WidgetShape(ViewWidget Look, IReadOnlyList<FenceShape>? Tabs, string? EveryView = null, HeadPlace? Head = null)
{
    /// <summary>[S-24996] What <see cref="Head"/> is for a config as it stands.</summary>
    internal static HeadPlace? HeadOf(WidgetConfig config) => config is IHeaded { Head: { } head } ? head.Place : null;

    /// <summary>[S-24620] What <see cref="EveryView"/> is for a config as it stands.</summary>
    internal static string? EveryViewOf(WidgetConfig config) => config is IOnEveryView { EveryView: true } every ? every.EveryViewId ?? string.Empty : null;

    /// <summary>[S-25062] What <see cref="Tabs"/> is for a config as it stands.</summary>
    internal static IReadOnlyList<FenceShape>? TabsOf(WidgetConfig config)
        => config is IHoldsDesktopItems fence ? [.. FenceTabs.Of(fence).Select(FenceShape.Of)] : null;

    internal static bool SameTabs(IReadOnlyList<FenceShape>? a, IReadOnlyList<FenceShape>? b)
        => a is null || b is null ? a is null && b is null : a.Count == b.Count && a.Zip(b, static (x, y) => x.SameLayout(y)).All(static same => same);

    public string Id => Look.Id;

    public WidgetId Kind => Look.Kind;

    public static WidgetShape Of(ViewWidget widget)
    {
        ArgumentNullException.ThrowIfNull(widget);

        var look = new ViewWidget { Id = widget.Id, Config = widget.Config };
        look.CopyLookFrom(widget);
        return new(look, TabsOf(widget.Config), EveryViewOf(widget.Config), HeadOf(widget.Config));
    }

    /// <summary>Everything but the config: see <see cref="LayoutShape"/> for why content is not compared.</summary>
    public bool SameLayout(WidgetShape other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id == other.Id && Kind == other.Kind && Look.SameLook(other.Look) && EveryView == other.EveryView && Head == other.Head && SameTabs(Tabs, other.Tabs);
    }
}

/// <summary>
/// [S-25062] The fences of a state about to be restored, before any is touched: a tab is its config, which may be in another frame now, or on its
/// own, than it was. So a fence keeps what it was told since (its name, its rules), whichever frame the undo puts it in.
/// </summary>
internal sealed class FenceTabsNow
{
    /// <summary>What each tab is called on a title bar, whose frame's that bar is while it is shown.</summary>
    private readonly Dictionary<object, (string Title, string Icon)> _names = new(ReferenceEqualityComparer.Instance);

    /// <summary>The tabs each widget had, by its id and the tab's: a config may have been replaced by another of the same tab.</summary>
    private readonly Dictionary<(string Widget, string Tab), IHoldsDesktopItems> _byId = [];

    /// <summary>What each frame showed, and its title bar.</summary>
    private readonly Dictionary<string, (IHoldsDesktopItems Shown, HeadConfig Head)> _frames = new(StringComparer.Ordinal);

    public static FenceTabsNow Of(AppState state)
    {
        var now = new FenceTabsNow();
        foreach (var widget in state.Views.SelectMany(v => v.Widgets))
        {
            if (widget.Config is not IHoldsDesktopItems fence)
            {
                continue;
            }

            now._frames.TryAdd(widget.Id, (fence, fence.Head));
            foreach (var tab in FenceTabs.Of(fence))
            {
                now._names.TryAdd(tab, (tab.Head.Title, tab.Head.Icon));
                now._byId.TryAdd((widget.Id, tab.TabId ?? string.Empty), tab);
            }
        }

        return now;
    }

    /// <summary>
    /// Make <paramref name="widget"/> the frame of the tabs of <paramref name="shape"/>, showing the one it shows now where that is among them.
    /// <paramref name="back"/>: the widget itself comes back, with the title bar it had.
    /// </summary>
    public void Restore(ViewWidget widget, WidgetShape shape, bool back)
    {
        var shapes = shape.Tabs!;
        var now = back ? ((IHoldsDesktopItems, HeadConfig)?)null : _frames.TryGetValue(widget.Id, out var frame) ? frame : null;
        var tabs = shapes.Select(tab => _names.ContainsKey(tab.Config) || now is null || !_byId.TryGetValue((widget.Id, tab.Id ?? string.Empty), out var same)
            ? (IHoldsDesktopItems)tab.Config : same).ToList();
        var was = Math.Max(0, shapes.ToList().FindIndex(tab => ReferenceEquals(tab.Config, shape.Look.Config)));
        var shown = tabs.Find(tab => ReferenceEquals(tab, now?.Item1)) ?? tabs[was];

        // The one the frame shows no more keeps what is its own of the title bar, which stays here.
        if (now is var (left, bar) && !tabs.Contains(left) && ReferenceEquals(left.Head, bar))
        {
            left.Head = Named(new HeadConfig(), left);
        }

        foreach (var (tab, held) in tabs.Zip(shapes))
        {
            tab.Head = Named(ReferenceEquals(tab, shown) ? now?.Item2 ?? shapes[was].Head.Clone() : new HeadConfig(), tab);
            tab.SetTabs([], 0);
            if (tab is IOnEveryView every)
            {
                (every.EveryView, every.EveryViewId) = (false, null);
            }

            held.Onto(tab);
        }

        widget.Config = (WidgetConfig)shown;
        shown.SetTabs([.. tabs.Where(tab => !ReferenceEquals(tab, shown))], tabs.IndexOf(shown));
    }

    private HeadConfig Named(HeadConfig head, IHoldsDesktopItems tab)
    {
        (head.Title, head.Icon) = _names.TryGetValue(tab, out var name) ? name : (tab.Head.Title, tab.Head.Icon);
        return head;
    }
}

/// <summary>[S-19600] One widget's box in its view's arrangement, as an undo snapshot sees it.</summary>
public readonly record struct BoxShape(string Id, FracRect Box);

/// <summary>
/// [S-20890] A view's arrangement as an undo snapshot sees it: every widget's box, in drawing order, and the grid they are
/// cells of.
/// </summary>
/// <param name="Grid">The grid, compared and put back by an undo: an edit on a finer screen put the arrangement on that one's ([S-20895]).</param>
/// <param name="Area">How much of the grid was visible: put back with the grid, never a change of its own; null while it is not known.</param>
/// <param name="Boxes">Each widget's box, in drawing order.</param>
public sealed record ArrangementBoxes(GridSpace Grid, GridSpace? Area, IReadOnlyList<BoxShape> Boxes)
{
    /// <summary>Whether the two place the same widgets alike, in the same order, on the same grid.</summary>
    public bool SameLayout(ArrangementBoxes other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Grid == other.Grid && Boxes.SequenceEqual(other.Boxes);
    }
}

/// <summary>
/// One view as an undo snapshot sees it: its widgets' shared parts in the order they joined it, and its arrangement.
/// </summary>
public sealed record ViewShape(string Id, string Name, string? Icon, IReadOnlyList<WidgetShape> Widgets, ArrangementBoxes Arrangement)
{
    /// <summary>[S-3810] The icon's colour, or null for the theme's.</summary>
    public string? Color { get; init; }

    /// <summary>[S-24431] Its desktop icons' size and layout: the boxes are made of them, so an undo puts both back.</summary>
    public DesktopLook IconLook { get; init; }

    /// <summary>[S-25105] The grid its desktop icons stand in: the boxes are in its cells, so an undo puts both back.</summary>
    public Desktop.IconGrid IconGrid { get; init; }

    /// <summary>[S-24433] The picture it stands on, or null.</summary>
    public string? BackgroundImage { get; init; }

    /// <summary>Whether the two are alike in what is the view's own, its widgets and arrangement aside.</summary>
    public bool SameOwn(ViewShape other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Name == other.Name && Icon == other.Icon && Color == other.Color && IconLook == other.IconLook && IconGrid == other.IconGrid
            && BackgroundImage == other.BackgroundImage;
    }
}

/// <summary>
/// [S-886] The part of the state an undo restores: the views (name, icon, colour, what becomes of new desktop icons, how
/// the icons are drawn, its picture, order), every widget's own look (<see cref="WidgetShape"/>) and every arrangement's boxes and drawing order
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

            var design = view.Design;
            var boxes = new BoxShape[design.Widgets.Count];
            for (var i = 0; i < boxes.Length; i++)
            {
                boxes[i] = new BoxShape(design.Widgets[i].Id, design.Widgets[i].Rect);
            }

            views.Add(new ViewShape(view.Id, view.Name, view.Icon, widgets, new ArrangementBoxes(design.Grid, design.KnownArea, boxes))
            {
                Color = view.Color,
                IconLook = view.IconLook,
                IconGrid = view.IconGrid,
                BackgroundImage = view.BackgroundImage,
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
            if (mine.Id != theirs.Id || !mine.SameOwn(theirs)
                || mine.Widgets.Count != theirs.Widgets.Count || !mine.Arrangement.SameLayout(theirs.Arrangement))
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
        }

        return true;
    }

    /// <summary>
    /// Make <paramref name="state"/> arranged as this snapshot is.
    /// <para>
    /// Objects are reused by their keys (<see cref="ArrangementReuse"/>): a view by its id, a widget's shared part by its id
    /// (and so its current config), a placement by its view and id. One that survives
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
        var plans = new List<PlacementPlan>();
        var fences = FenceTabsNow.Of(state);
        var stayed = new HashSet<ViewWidget>(ReferenceEqualityComparer.Instance);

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
            view.IconLaw = new Desktop.IconLaw(shape.IconLook, shape.IconGrid);
            view.CameLaid();
            view.BackgroundImage = shape.BackgroundImage;

            var widgets = new List<ViewWidget>(shape.Widgets.Count);
            var byId = new Dictionary<string, ViewWidget>(StringComparer.Ordinal);
            foreach (var w in shape.Widgets)
            {
                var found = reuse.Claim(w.Id);
                var widget = found is not null && found.Kind == w.Kind
                    ? found
                    : new ViewWidget { Id = w.Id, Config = w.Look.Config };
                widget.CopyLookFrom(w.Look);
                if (ReferenceEquals(widget, found))
                {
                    stayed.Add(widget);
                }

                // [S-13010] A fence's tabs and their items come back with the arrangement.
                if (w.Tabs is not null)
                {
                    fences.Restore(widget, w, back: !ReferenceEquals(widget, found));
                }

                // [S-24996] And where its title bar stands.
                if (w.Head is { } place && widget.Config is IHeaded { Head: { } head } && head.Place != place)
                {
                    RollUps.Stand(head, place);
                }

                // [S-24620] And whether it stands on every view, with the views' own ones.
                if (widget.Config is IOnEveryView every)
                {
                    (every.EveryView, every.EveryViewId) = (w.EveryView is not null, w.EveryView is { Length: > 0 } id ? id : null);
                }

                widgets.Add(widget);
                byId.TryAdd(w.Id, widget);
            }

            // [S-20901] The visible area an edit stated goes with it.
            view.Design.MadeOn(shape.Arrangement.Grid, shape.Arrangement.Area);
            view.Arrange(widgets);
            plans.Add(new PlacementPlan(view, [.. shape.Arrangement.Boxes.Select(b => (byId[b.Id], b.Box))]));
            restored.Add(view);
        }

        reuse.Place(plans);
        state.Views = restored;

        // [S-24620] What was told since to the one that stayed is told to those that came back beside it.
        EveryView.CameBack(state, stayed);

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
/// other part (a box the system moved since, a widget an arrival added) stays as it is now.
/// </summary>
public sealed record StepShapes(LayoutShape Before, LayoutShape After)
{
    /// <summary>
    /// [S-19612] <paramref name="now"/> with every part a step changed from <paramref name="from"/> to <paramref name="to"/>
    /// put to <paramref name="to"/>'s: the views (which, their order, each one's name, icon, colour and desktop icons), every
    /// widget's membership and own look (a fence's items with it), and the arrangement's grid, each widget's box and the drawing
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
        var props = from.SameOwn(to) ? now : to;

        // Membership: what the step added leaves, what it took comes back at its place; the order the step's where it changed it.
        var fromW = from.Widgets.ToDictionary(w => w.Id, StringComparer.Ordinal);
        var toW = to.Widgets.ToDictionary(w => w.Id, StringComparer.Ordinal);
        var nowW = now.Widgets.ToDictionary(w => w.Id, StringComparer.Ordinal);
        var order = Order(now.Widgets.Select(w => w.Id), from.Widgets.Select(w => w.Id), to.Widgets.Select(w => w.Id), fromW.ContainsKey, toW.ContainsKey);
        var widgets = order.Select(id => fromW.TryGetValue(id, out var f) && toW.TryGetValue(id, out var t) && !f.SameLayout(t)
            ? t
            : nowW.TryGetValue(id, out var n) ? n : toW[id]).ToList();

        var placed = Placed(now.Arrangement, from.Arrangement, to.Arrangement, new HashSet<string>(order, StringComparer.Ordinal));
        return new ViewShape(now.Id, props.Name, props.Icon, widgets, placed) { Color = props.Color, IconLook = props.IconLook, IconGrid = props.IconGrid, BackgroundImage = props.BackgroundImage };
    }

    /// <summary>[S-19612] The arrangement put to what a step made of it: the boxes, the order and the grid the step changed, with the visible area it stated ([S-20901]), every other box as it is now.</summary>
    private static ArrangementBoxes Placed(ArrangementBoxes now, ArrangementBoxes from, ArrangementBoxes to, IReadOnlySet<string> members)
    {
        var fromB = from.Boxes.ToDictionary(b => b.Id, b => b.Box, StringComparer.Ordinal);
        var toB = to.Boxes.ToDictionary(b => b.Id, b => b.Box, StringComparer.Ordinal);
        var nowB = now.Boxes.ToDictionary(b => b.Id, b => b.Box, StringComparer.Ordinal);
        var (grid, area) = from.Grid != to.Grid || (from.Area != to.Area && now.Grid == to.Grid) ? (to.Grid, to.Area) : (now.Grid, now.Area);

        // A box of the step's where the arrangement is on another grid since is put on this one's lines.
        FracRect Onto(FracRect box, GridSpace of) => of == grid ? box : GridBoxes.OnLines(box, grid);
        var order = Order(now.Boxes.Select(b => b.Id), from.Boxes.Select(b => b.Id), to.Boxes.Select(b => b.Id), fromB.ContainsKey, toB.ContainsKey)
            .Where(members.Contains);
        var boxes = order.Select(id => new BoxShape(id, toB.TryGetValue(id, out var t) && (!fromB.TryGetValue(id, out var f) || f != t)
            ? Onto(t, to.Grid)
            : nowB.TryGetValue(id, out var n) ? Onto(n, now.Grid) : Onto(toB[id], to.Grid))).ToList();
        return new ArrangementBoxes(grid, area, boxes);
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

    /// <inheritdoc cref="UndoLog{T}.Extend"/>
    public bool Extend(IUndoEffect effect, IUndoEffect more) => _log.Extend(effect, more);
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
        // step (an arrival, a settle) stays.
        var (from, to) = undo ? (step.State.After, step.State.Before) : (step.State.Before, step.State.After);
        StepShapes.Scoped(_baseline, from, to).RestoreInto(state);
        _baseline = LayoutShape.Capture(state);
        Version++;
        return step.Action;
    }
}
