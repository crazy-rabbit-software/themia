using Themia.Core.Geometry;

namespace Themia.Core.Model;

public sealed partial class ViewState
{
    /// <summary>The file's widgets, until the read binds them (<see cref="Bind"/>).</summary>
    private IReadOnlyList<ViewWidget>? _readWidgets;

    /// <summary>The file's arrangement, until the read binds it (<see cref="Bind"/>).</summary>
    private StoredArrangement? _readDesign;

    /// <summary>What the bind had to mend, until the repair says it (<see cref="Repair"/>).</summary>
    private List<string>? _readProblems;

    /// <summary>The placements the bind made for a widget the file had no box for: the repair lays them.</summary>
    private List<WidgetInstance>? _unboxed;

    /// <summary>[S-19600] Every read of a view (the store's, an import's, a snapshot's) binds its arrangement's boxes to its widgets.</summary>
    void System.Text.Json.Serialization.IJsonOnDeserialized.OnDeserialized() => Bind();

    /// <summary>
    /// [S-19600] [S-44] [S-20890] Bind the file's arrangement to the file's widgets: each box becomes a placement of the widget
    /// its id names, in drawing order. What does not fit is mended and said by the repair (<see cref="Repair"/>): a widget with
    /// no id or the id of one before it gets an id of its own; a box naming no widget of the view goes, as does a second box
    /// for one widget (the first is kept); a widget the arrangement has no box for, or one of no cell, is laid by the repair at
    /// its natural size, last where it had none. So the view holds its invariants (<see cref="CheckInvariants"/>) whatever the
    /// file held.
    /// </summary>
    private void Bind()
    {
        var read = _readWidgets ?? [];
        var stored = _readDesign;
        _readWidgets = null;
        _readDesign = null;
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
                problems.Add($"view '{Id}': widget '{was}' had a missing or duplicate id; it is '{widget.Id}' now, its box found anew");
            }

            byId[widget.Id] = widget;
            widgets.Add(widget);
        }

        var (across, down) = ReadGrid(stored, problems);
        var placed = new List<WidgetInstance>(widgets.Count);
        var boxed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var box in stored?.Boxes ?? [])
        {
            if (box?.Id is not { } id || !byId.TryGetValue(id, out var widget))
            {
                problems.Add($"view '{Id}': dropped the box of '{box?.Id}', no widget of the view");
            }
            else if (!boxed.Add(id))
            {
                problems.Add($"view '{Id}': widget '{id}' had two boxes; the first is kept");
            }
            else if (box.Columns < 1 || box.Rows < 1)
            {
                // [S-19620] A box of no cell: no place to keep; laid at its natural size like a widget with no box.
                var instance = new WidgetInstance(widget);
                (_unboxed ??= []).Add(instance);
                placed.Add(instance);
                problems.Add($"view '{Id}': widget '{id}' had a box of no cell ({box.Columns} x {box.Rows}); it is laid at its natural size");
            }
            else
            {
                // A grid read as another (one of no sane size): the box keeps its place on the screen, on the new lines.
                var rect = new FracRect(box.Column * across, box.Row * down, box.Columns * across, box.Rows * down);
                placed.Add(new WidgetInstance(widget) { Rect = GridBoxes.OnLines(rect, Design.Grid) });
            }
        }

        foreach (var widget in widgets.Where(w => !boxed.Contains(w.Id)))
        {
            var instance = new WidgetInstance(widget);
            (_unboxed ??= []).Add(instance);
            placed.Add(instance);
            problems.Add($"view '{Id}': widget '{widget.Id}' had no box; it is laid at its natural size");
        }

        Arrange(widgets);
        Design.Hold(placed);
        if (problems.Count > 0)
        {
            (_readProblems ??= []).AddRange(problems);
        }
    }

    /// <summary>
    /// [S-19620] [S-20890] Put the design on the grid the file names and say what a stored cell is as a fraction of the screen
    /// across and down. No arrangement, no grid, or one of no or of an absurd size: the design is on
    /// <see cref="Model.Arrangement.DesignGrid"/>, its boxes keeping their place where the stored grid was a size, else read as
    /// cells of it. Each said.
    /// </summary>
    private (double Across, double Down) ReadGrid(StoredArrangement? stored, List<string> problems)
    {
        var design = Model.Arrangement.DesignGrid;
        if (stored?.Grid is not { } named)
        {
            problems.Add(stored is null
                ? $"view '{Id}' had no arrangement; its widgets are laid anew"
                : $"view '{Id}': its arrangement named no grid; it is read on {design.Cols} x {design.Rows}");
            Design.MadeOn(design);
            return (1.0 / design.Cols, 1.0 / design.Rows);
        }

        var grid = new GridSpace(named.Columns, named.Rows);
        if (GridBoxes.IsSane(grid))
        {
            GridSpace? area = stored.Area is { } visible ? new GridSpace(visible.Columns, visible.Rows) : null;
            if (area is { } part && (part.Cols < 1 || part.Rows < 1 || part.Cols > grid.Cols || part.Rows > grid.Rows))
            {
                problems.Add($"view '{Id}': its arrangement's visible area ({part.Cols} x {part.Rows}) is none of its grid ({grid.Cols} x {grid.Rows}); the next edit states it");
                area = null;
            }

            Design.MadeOn(grid, area);
            return (1.0 / grid.Cols, 1.0 / grid.Rows);
        }

        problems.Add($"view '{Id}': its arrangement had a grid of no or of an absurd size ({named.Columns} x {named.Rows}); it is put on {design.Cols} x {design.Rows}");
        Design.MadeOn(design);
        return grid.Cols > 0 && grid.Rows > 0 ? (1.0 / grid.Cols, 1.0 / grid.Rows) : (1.0 / design.Cols, 1.0 / design.Rows);
    }

    /// <summary>
    /// [S-19600] Lay each placement the bind made without a box (<see cref="_unboxed"/>) at its widget's natural size in
    /// the free spot nearest the top left; at that corner when none is free.
    /// </summary>
    private void LayUnboxed()
    {
        foreach (var instance in _unboxed ?? [])
        {
            // ignore: one the repair took out of the view (no config) has nothing to lay
            if (Design.Widgets.Contains(instance))
            {
                instance.Rect = instance.Natural(Design);
            }
        }

        _unboxed = null;
    }
}
