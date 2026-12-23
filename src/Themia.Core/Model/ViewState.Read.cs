using Themia.Core.Geometry;

namespace Themia.Core.Model;

public sealed partial class ViewState
{
    /// <summary>The file's widgets, until the read binds them (<see cref="Bind"/>).</summary>
    private IReadOnlyList<ViewWidget>? _readWidgets;

    /// <summary>The file's layouts, until the read binds them (<see cref="Bind"/>).</summary>
    private IReadOnlyList<StoredArrangement>? _readLayouts;

    /// <summary>What the bind had to mend, until the repair says it (<see cref="Repair"/>).</summary>
    private List<string>? _readProblems;

    /// <summary>The placements the bind made for a widget no layout of the file had a box for: the repair lays them.</summary>
    private List<WidgetInstance>? _unboxed;

    /// <summary>
    /// [S-19606] The placements the bind made for a widget one layout of the file had no box for, each with the widget's
    /// placement in the first layout that had one and that layout's grid: the repair spreads them from there.
    /// </summary>
    private List<(WidgetInstance Placed, WidgetInstance From, GridSpace Grid)>? _spread;

    /// <summary>[S-19600] Every read of a view (the store's, an import's, a snapshot's) binds its layouts' boxes to its widgets.</summary>
    void System.Text.Json.Serialization.IJsonOnDeserialized.OnDeserialized() => Bind();

    /// <summary>
    /// [S-19600] [S-44] Bind the file's layouts to the file's widgets: each box becomes a placement of the widget its id
    /// names, in the layout's drawing order. What does not fit is mended and said by the repair (<see cref="Repair"/>):
    /// a widget with no id or the id of one before it gets an id of its own; a box naming no widget of the view goes, as
    /// does a second box for one widget in a layout (the first is kept); no layout at all is one layout; a widget a layout
    /// has no box for joins it last, placed by the repair: [S-19606] by the spread from the first layout that has a box
    /// for it, else at its natural size. So the view holds its invariants (<see cref="CheckInvariants"/>) whatever the file
    /// held.
    /// </summary>
    private void Bind()
    {
        var read = _readWidgets ?? [];
        var stored = _readLayouts;
        _readWidgets = null;
        _readLayouts = null;
        var problems = new List<string>();

        var widgets = new List<ViewWidget>(read.Count);
        var byId = new Dictionary<string, ViewWidget>(StringComparer.Ordinal);
        foreach (var widget in read)
        {
            if (widget is null)
            {
                problems.Add($"view '{Id}': dropped a widget that was empty");
                continue;
            }

            if (string.IsNullOrWhiteSpace(widget.Id) || byId.ContainsKey(widget.Id))
            {
                var was = widget.Id;
                widget.Id = Guid.NewGuid().ToString("n");
                problems.Add($"view '{Id}': widget '{was}' had a missing or duplicate id; it is '{widget.Id}' now, its boxes found anew");
            }

            byId[widget.Id] = widget;
            widgets.Add(widget);
        }

        if (stored is null || stored.Count == 0)
        {
            problems.Add($"view '{Id}' had no layout; its widgets are laid anew on a design");
            stored = [new StoredArrangement { Design = new StoredGrid { Columns = Arrangement.DesignGrid.Cols, Rows = Arrangement.DesignGrid.Rows } }];
        }

        // [S-19620] Each layout's grid: one of a screen or a design's, of a sane size; a view holds one layout of a grid, and
        // a design only alone (the first display that shows it binds it).
        var keys = new List<(GridSpace Grid, bool Bound, double Across, double Down)>(stored.Count);
        var kept = new List<StoredArrangement?>(stored.Count);
        for (var l = 0; l < stored.Count; l++)
        {
            var key = Key(stored[l], l, problems);
            if (key.Bound && keys.Exists(k => k.Bound && k.Grid == key.Grid))
            {
                problems.Add($"view '{Id}': layout {l} was a second layout of the grid {key.Grid.Cols} x {key.Grid.Rows}; dropped");
                continue;
            }

            keys.Add(key);
            kept.Add(stored[l]);
        }

        if (keys.Count > 1 && keys.Exists(k => !k.Bound))
        {
            for (var l = keys.Count - 1; l >= 0; l--)
            {
                if (!keys[l].Bound)
                {
                    problems.Add($"view '{Id}': a design layout ({keys[l].Grid.Cols} x {keys[l].Grid.Rows}) stood beside layouts of a screen's grid; dropped");
                    keys.RemoveAt(l);
                    kept.RemoveAt(l);
                }
            }
        }

        // The boxes the file gave, layout by layout: a widget a layout misses takes its box from the first that has one.
        var layouts = new List<Arrangement>(kept.Count);
        var boxed = new List<Dictionary<string, WidgetInstance>>(kept.Count);
        for (var l = 0; l < kept.Count; l++)
        {
            var (grid, bound, across, down) = keys[l];
            var layout = new Arrangement(this);
            layout.KeyFrom(grid, bound);
            var placed = new Dictionary<string, WidgetInstance>(StringComparer.Ordinal);
            if (kept[l] is null)
            {
                problems.Add($"view '{Id}': layout {l} was empty; its widgets are laid anew");
            }

            foreach (var box in kept[l]?.Boxes ?? [])
            {
                if (box?.Id is not { } id || !byId.TryGetValue(id, out var widget))
                {
                    problems.Add($"view '{Id}': layout {l} dropped the box of '{box?.Id}', no widget of the view");
                }
                else if (placed.ContainsKey(id))
                {
                    problems.Add($"view '{Id}': layout {l} had widget '{id}' twice; the first box is kept");
                }
                else if (box.Columns < 1 || box.Rows < 1)
                {
                    // [S-19620] A box of no cell: no place to keep; laid at its natural size like a widget with no box.
                    var instance = new WidgetInstance(widget);
                    (_unboxed ??= []).Add(instance);
                    placed[id] = instance;
                    layout.Place(instance);
                    problems.Add($"view '{Id}': layout {l} had a box of no cell for widget '{id}' ({box.Columns} x {box.Rows}); it is laid at its natural size");
                }
                else
                {
                    // A grid read as another (one of no sane size): the box keeps its place on the screen, on the new lines.
                    var rect = new FracRect(box.Column * across, box.Row * down, box.Columns * across, box.Rows * down);
                    var instance = new WidgetInstance(widget) { Rect = GridBoxes.OnLines(rect, grid) };
                    placed[id] = instance;
                    layout.Place(instance);
                }
            }

            layouts.Add(layout);
            boxed.Add(placed);
        }

        for (var l = 0; l < layouts.Count; l++)
        {
            foreach (var widget in widgets.Where(w => !boxed[l].ContainsKey(w.Id)))
            {
                var instance = new WidgetInstance(widget);
                if (boxed.FindIndex(b => b.TryGetValue(widget.Id, out var had) && _unboxed?.Contains(had) != true) is var k and >= 0)
                {
                    // [S-19606] Placed there by the spread from that layout, once the repair has put the file's boxes right.
                    (_spread ??= []).Add((instance, boxed[k][widget.Id], layouts[k].Grid));
                    problems.Add($"view '{Id}': layout {l} had no box for widget '{widget.Id}'; it is placed there from layout {k}");
                }
                else
                {
                    (_unboxed ??= []).Add(instance);
                    problems.Add($"view '{Id}': layout {l} had no box for widget '{widget.Id}'; it is laid at its natural size");
                }

                layouts[l].Place(instance);
            }
        }

        Arrange(widgets, layouts);
        if (problems.Count > 0)
        {
            (_readProblems ??= []).AddRange(problems);
        }
    }

    /// <summary>
    /// [S-19620] The grid stored layout <paramref name="l"/> belongs to and whether it is a screen's, with what a stored
    /// cell is as a fraction of the screen across and down (a cell of the stored grid). A layout naming both a screen's grid
    /// and a design is its screen's; naming neither, or a grid of no or of an absurd size, it is a design on
    /// <see cref="Arrangement.DesignGrid"/>: its boxes keep their place where the stored grid was a size, else are read as
    /// cells of the design. Each said.
    /// </summary>
    private (GridSpace Grid, bool Bound, double Across, double Down) Key(StoredArrangement? stored, int l, List<string> problems)
    {
        var design = Arrangement.DesignGrid;
        if (stored is null)
        {
            return (design, false, 1.0 / design.Cols, 1.0 / design.Rows);
        }

        if (stored.Grid is not null && stored.Design is not null)
        {
            problems.Add($"view '{Id}': layout {l} named both a screen's grid and a design; it is the screen's");
        }

        var bound = stored.Grid is not null;
        if ((stored.Grid ?? stored.Design) is not { } named)
        {
            problems.Add($"view '{Id}': layout {l} named no grid; it is a design of {design.Cols} x {design.Rows}");
            return (design, false, 1.0 / design.Cols, 1.0 / design.Rows);
        }

        var grid = new GridSpace(named.Columns, named.Rows);
        if (GridBoxes.IsSane(grid))
        {
            return (grid, bound, 1.0 / grid.Cols, 1.0 / grid.Rows);
        }

        problems.Add($"view '{Id}': layout {l} had a grid of no or of an absurd size ({named.Columns} x {named.Rows}); it is a design of {design.Cols} x {design.Rows}");
        return grid.Cols > 0 && grid.Rows > 0
            ? (design, false, 1.0 / grid.Cols, 1.0 / grid.Rows)
            : (design, false, 1.0 / design.Cols, 1.0 / design.Rows);
    }

    /// <summary>
    /// [S-19606] Place each placement the bind made for a widget its layout had no box for, but another had
    /// (<see cref="_spread"/>), by the spread from that layout's box (<see cref="LayoutSpread"/>), on its layout's own grid's
    /// screen: no display has shown anything yet. Before <see cref="LayUnboxed"/>, so a widget laid anew keeps clear of it.
    /// </summary>
    private void LaySpread()
    {
        foreach (var (placed, from, grid) in _spread ?? [])
        {
            if (_layouts.Find(l => l.Widgets.Contains(placed)) is not { } layout)
            {
                // ignore: the repair took the widget out of the view (no config): nothing to place
                continue;
            }

            placed.Rect = LayoutSpread.Boxes([from], grid, layout, ArrangementScreens.Unshown(layout))[0];
        }

        _spread = null;
    }

    /// <summary>
    /// [S-19600] Lay each placement the bind made without a box (<see cref="_unboxed"/>) at its widget's natural size in
    /// the free spot nearest its layout's top left on the unit screen; at that corner when none is free.
    /// </summary>
    private void LayUnboxed()
    {
        foreach (var instance in _unboxed ?? [])
        {
            if (_layouts.Find(l => l.Widgets.Contains(instance)) is not { } layout)
            {
                // ignore: the repair took the widget out of the view (no config): nothing to lay
                continue;
            }

            instance.Rect = instance.Natural(layout);
        }

        _unboxed = null;
    }
}
