using Themia.Core.Geometry;

namespace Themia.Core.Model;

public sealed partial class ViewState
{
    /// <summary>The file's widgets, until the read binds them (<see cref="Bind"/>).</summary>
    private IReadOnlyList<ViewWidget>? _readWidgets;

    /// <summary>The file's layouts, until the read binds them (<see cref="Bind"/>).</summary>
    private IReadOnlyList<StoredLayout>? _readLayouts;

    /// <summary>What the bind had to mend, until the repair says it (<see cref="Repair"/>).</summary>
    private List<string>? _readProblems;

    /// <summary>The placements the bind made for a widget no layout of the file had a box for: the repair lays them.</summary>
    private List<WidgetInstance>? _unboxed;

    /// <summary>[S-19600] Every read of a view (the store's, an import's, a snapshot's) binds its layouts' boxes to its widgets.</summary>
    void System.Text.Json.Serialization.IJsonOnDeserialized.OnDeserialized() => Bind();

    /// <summary>
    /// [S-19600] [S-44] Bind the file's layouts to the file's widgets: each box becomes a placement of the widget its id
    /// names, in the layout's drawing order. What does not fit is mended and said by the repair (<see cref="Repair"/>):
    /// a widget with no id or the id of one before it gets an id of its own; a box naming no widget of the view goes, as
    /// does a second box for one widget in a layout (the first is kept); no layout at all is one layout; a widget a layout
    /// has no box for joins it last, at its box in the first layout that has one, else laid by the repair at its natural
    /// size. So the view holds its invariants (<see cref="CheckInvariants"/>) whatever the file held.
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
            problems.Add($"view '{Id}' had no layout; its widgets are laid anew");
            stored = [new StoredLayout()];
        }

        // The boxes the file gave, layout by layout: a widget a layout misses takes its box from the first that has one.
        var layouts = new List<ViewLayout>(stored.Count);
        var boxed = new List<Dictionary<string, WidgetInstance>>(stored.Count);
        for (var l = 0; l < stored.Count; l++)
        {
            var layout = new ViewLayout(this) { MadeOn = stored[l]?.MadeOn };
            var placed = new Dictionary<string, WidgetInstance>(StringComparer.Ordinal);
            if (stored[l] is null)
            {
                problems.Add($"view '{Id}': layout {l} was empty; its widgets are laid anew");
            }

            foreach (var box in stored[l]?.Boxes ?? [])
            {
                if (box?.Id is not { } id || !byId.TryGetValue(id, out var widget))
                {
                    problems.Add($"view '{Id}': layout {l} dropped the box of '{box?.Id}', no widget of the view");
                }
                else if (placed.ContainsKey(id))
                {
                    problems.Add($"view '{Id}': layout {l} had widget '{id}' twice; the first box is kept");
                }
                else
                {
                    var instance = new WidgetInstance(widget) { Rect = new FracRect(box.X, box.Y, box.W, box.H) };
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
                if (boxed.FindIndex(b => b.ContainsKey(widget.Id)) is var k and >= 0)
                {
                    instance.CopyBoxFrom(boxed[k][widget.Id]);
                    problems.Add($"view '{Id}': layout {l} had no box for widget '{widget.Id}'; it takes its box in layout {k}");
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
