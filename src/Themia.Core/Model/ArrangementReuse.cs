using Themia.Core.Geometry;

namespace Themia.Core.Model;

/// <summary>
/// [S-884] [S-889] [S-19600] The live objects of a state by the keys an undo and a change taken back put them back by: a
/// view by its id, a widget's shared part by its id, a layout by its view and its grid ([S-19620]), a placement by its
/// layout and its widget's id. Cards and caches hold these objects (a surface matches a card's model by reference), so
/// a restore reuses every one that is still there and builds only what comes back.
/// </summary>
internal sealed class ArrangementReuse
{
    private readonly Dictionary<string, ViewState> _views = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ViewWidget> _widgets = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Arrangement[]> _layouts = new(StringComparer.Ordinal);
    private readonly Dictionary<(string View, GridSpace Grid, bool Bound, string Id), WidgetInstance> _placed = [];
    private readonly Dictionary<ViewWidget, List<WidgetInstance>> _ofWidget = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<ViewWidget> _claimed = new(ReferenceEqualityComparer.Instance);

    private ArrangementReuse()
    {
    }

    /// <summary>The objects <paramref name="state"/> holds now.</summary>
    public static ArrangementReuse Of(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var reuse = new ArrangementReuse();
        foreach (var view in state.Views)
        {
            reuse._views.TryAdd(view.Id, view);
            reuse._layouts.TryAdd(view.Id, [.. view.Layouts]);
            foreach (var widget in view.Widgets)
            {
                reuse._widgets.TryAdd(widget.Id, widget);
            }

            foreach (var layout in view.Layouts)
            {
                foreach (var placed in layout.Widgets)
                {
                    reuse._placed.TryAdd((view.Id, layout.Grid, layout.Bound, placed.Id), placed);
                    if (!reuse._ofWidget.TryGetValue(placed.Widget, out var all))
                    {
                        reuse._ofWidget[placed.Widget] = all = [];
                    }

                    all.Add(placed);
                }
            }
        }

        return reuse;
    }

    /// <summary>The view <paramref name="id"/> was, or null.</summary>
    public ViewState? View(string id) => _views.GetValueOrDefault(id);

    /// <summary>
    /// The shared part of widget <paramref name="id"/>, once: a second ask for the same id (an id two views hold) has
    /// none, so no two views ever share one.
    /// </summary>
    public ViewWidget? Claim(string id)
        => _widgets.TryGetValue(id, out var widget) && _claimed.Add(widget) ? widget : null;

    /// <summary>
    /// [S-19620] A layout for <paramref name="view"/> of each of <paramref name="keys"/> (a grid and whether it is a
    /// screen's): its own of before of that grid, a new one of it where it had none.
    /// </summary>
    public List<Arrangement> Layouts(ViewState view, IReadOnlyList<(GridSpace Grid, bool Bound)> keys)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(keys);

        var had = (_layouts.GetValueOrDefault(view.Id) ?? []).Where(l => ReferenceEquals(l.View, view)).ToList();
        var layouts = new List<Arrangement>(keys.Count);
        foreach (var (grid, bound) in keys)
        {
            var layout = had.Find(l => l.Grid == grid && l.Bound == bound);
            if (layout is null)
            {
                layout = new Arrangement(view);
                layout.KeyFrom(grid, bound);
            }
            else
            {
                had.Remove(layout);
            }

            layouts.Add(layout);
        }

        return layouts;
    }

    /// <summary>
    /// Give every layout of <paramref name="plans"/> its placements, at their boxes and in their order: the placement it held
    /// of that widget before where there was one, else one of the widget's from another layout or view that nothing else
    /// takes (a widget moved back to the view it came from), else a new one.
    /// </summary>
    public void Place(IReadOnlyList<LayoutPlacements> plans)
    {
        ArgumentNullException.ThrowIfNull(plans);

        var taken = new HashSet<WidgetInstance>(ReferenceEqualityComparer.Instance);
        var chosen = new WidgetInstance?[plans.Count][];
        for (var p = 0; p < plans.Count; p++)
        {
            var plan = plans[p];
            chosen[p] = new WidgetInstance?[plan.Boxes.Count];
            for (var i = 0; i < plan.Boxes.Count; i++)
            {
                var widget = plan.Boxes[i].Widget;
                if (_placed.TryGetValue((plan.ViewId, plan.Layout.Grid, plan.Layout.Bound, widget.Id), out var placed)
                    && ReferenceEquals(placed.Widget, widget) && taken.Add(placed))
                {
                    chosen[p][i] = placed;
                }
            }
        }

        for (var p = 0; p < plans.Count; p++)
        {
            var plan = plans[p];
            for (var i = 0; i < plan.Boxes.Count; i++)
            {
                if (chosen[p][i] is not null)
                {
                    continue;
                }

                var widget = plan.Boxes[i].Widget;
                chosen[p][i] = _ofWidget.TryGetValue(widget, out var all) ? all.FirstOrDefault(taken.Add) : null;
                chosen[p][i] ??= new WidgetInstance(widget);
            }

            for (var i = 0; i < plan.Boxes.Count; i++)
            {
                chosen[p][i]!.Rect = plan.Boxes[i].Box;
            }

            plan.Layout.Hold(chosen[p]!);
        }
    }
}

/// <summary>What one layout is to hold: each widget's shared part and its box, in drawing order.</summary>
/// <param name="Layout">The layout given them.</param>
/// <param name="ViewId">Its view's id, a placement's key with <paramref name="Index"/>.</param>
/// <param name="Index">Its place in its view's list of layouts.</param>
/// <param name="Boxes">The widgets it places and where, in drawing order.</param>
internal readonly record struct LayoutPlacements(Arrangement Layout, string ViewId, int Index, IReadOnlyList<(ViewWidget Widget, FracRect Box)> Boxes);
