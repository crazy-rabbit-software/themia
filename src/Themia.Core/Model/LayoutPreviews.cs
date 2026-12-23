using Themia.Core.Geometry;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-19602] [S-19603] [S-19604] What a display shows of its view: the view's layout of the display's grid (its size in whole
/// 10-DIP cells, [S-19601]), or, where the view has none, a <b>preview</b>: a layout made from the nearest saved layout of the
/// view (<see cref="Source"/>) by the fit (<see cref="LayoutFit.Derive"/>). A preview is never in the state and never in the
/// file. It is held here, one per view and grid, so every display of that size showing the view shows the same object, and
/// it follows its source: <see cref="Refresh"/> derives it again in place (the same placements with new boxes, so the cards
/// showing them keep running) after every change and display pass. No settle runs on it. The first edit on a display that
/// shows one saves it (<see cref="Adopt"/>): the preview object becomes the view's layout of that grid, in the same change as
/// the edit; a change that throws takes it back (<see cref="Settle"/>). Only this class changes a preview's boxes: the host
/// checks it in a Debug build (<see cref="Marks"/>, <see cref="Moved"/>).
/// </summary>
public sealed class LayoutPreviews
{
    private readonly Dictionary<(string View, GridSpace Grid), Arrangement> _held = [];
    private readonly List<Arrangement> _adopting = [];

    /// <summary>The previews held now, each a layout of its view that its view does not hold.</summary>
    public IReadOnlyCollection<Arrangement> Held => _held.Values;

    /// <summary>
    /// [S-19602] [S-19603] The layout a display of <paramref name="metrics"/> (its screen, its widget scale) shows of
    /// <paramref name="view"/>: the view's saved layout of that screen's grid, else the preview of that grid (made the first
    /// time it is asked for). <paramref name="iconCell"/> is the desktop's icon cell in DIPs.
    /// </summary>
    public Arrangement Shown(ViewState view, ArrangementMetrics metrics, SizeDip iconCell)
    {
        ArgumentNullException.ThrowIfNull(view);
        var grid = GridGeometry.GridDims(metrics.Screen);
        if (Saved(view, grid) is { } saved)
        {
            return saved;
        }

        if (_held.TryGetValue((view.Id, grid), out var held) && ReferenceEquals(held.View, view))
        {
            return held;
        }

        var preview = new Arrangement(view);
        preview.KeyFrom(grid, bound: true);
        LayoutFit.Derive(Source(view, grid), preview, metrics.Screen, metrics.Scale, iconCell);
        _held[(view.Id, grid)] = preview;
        return preview;
    }

    /// <summary>[S-19602] The layout of <paramref name="grid"/> <paramref name="view"/> has saved, or null: a screen's, never a design.</summary>
    public static Arrangement? Saved(ViewState view, GridSpace grid)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Layouts.FirstOrDefault(l => l.Bound && l.Grid == grid);
    }

    /// <summary>Whether <paramref name="layout"/> is a preview held here (not one its view holds).</summary>
    public bool IsPreview(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return _held.TryGetValue((layout.View.Id, layout.Grid), out var held) && ReferenceEquals(held, layout);
    }

    /// <summary>
    /// [S-19603] The saved layout a preview of <paramref name="grid"/> is made from: of the same shape first (columns over rows
    /// within about 1 % of the grid's), then of the closest size (the least |ln| of the ratio of their areas), then the
    /// earliest in the view's list. A design (a view's only layout until a display binds it) is a source like any.
    /// </summary>
    public static Arrangement Source(ViewState view, GridSpace grid)
    {
        ArgumentNullException.ThrowIfNull(view);
        static double Shape(GridSpace g) => g.Cols / (double)Math.Max(1, g.Rows);
        static double Area(GridSpace g) => Math.Max(1.0, g.Cols) * Math.Max(1.0, g.Rows);
        var shape = Shape(grid);
        Arrangement? best = null;
        (bool Same, double Size) bestKey = default;
        foreach (var layout in view.Layouts)
        {
            var key = (Same: Math.Abs((Shape(layout.Grid) / shape) - 1) <= 0.01, Size: Math.Abs(Math.Log(Area(layout.Grid) / Area(grid))));
            if (best is null || (key.Same && !bestKey.Same) || (key.Same == bestKey.Same && key.Size < bestKey.Size - 1e-12))
            {
                (best, bestKey) = (layout, key);
            }
        }

        return best ?? throw new InvalidOperationException($"view '{view.Id}' has no layout");
    }

    /// <summary>
    /// [S-19604] The first edit on <paramref name="preview"/>: it becomes its view's layout of its grid, the same object (the
    /// cards showing its placements keep them), pending until the change it is made in is written (<see cref="Settle"/>).
    /// Returns it.
    /// </summary>
    public Arrangement Adopt(Arrangement preview)
    {
        ArgumentNullException.ThrowIfNull(preview);
        if (!IsPreview(preview))
        {
            throw new InvalidOperationException("a layout that is no preview held here");
        }

        _held.Remove((preview.View.Id, preview.Grid));
        preview.View.AddLayout(preview);
        _adopting.Add(preview);
        return preview;
    }

    /// <summary>
    /// [S-19604] [S-889] The change the adoptions since the last settle were made in is over: <paramref name="written"/>, they
    /// stay; taken back (it threw, and the state is what it was), each is a preview again where its view still lacks its grid.
    /// </summary>
    public void Settle(bool written)
    {
        if (!written)
        {
            foreach (var layout in _adopting)
            {
                if (!layout.View.Layouts.Contains(layout) && Saved(layout.View, layout.Grid) is null)
                {
                    _held[(layout.View.Id, layout.Grid)] = layout;
                }
            }
        }

        _adopting.Clear();
    }

    /// <summary>
    /// [S-19603] Every preview derived again from its source as the state is now, in place (<see cref="LayoutFit.Derive"/>:
    /// the same placements, new boxes, placements added or taken for the view's widgets), on the metrics
    /// <paramref name="metricsOf"/> gives it (those of a display that shows it). One no display shows any more (null), one of
    /// a view gone, and one of a grid its view has saved since are dropped.
    /// </summary>
    public void Refresh(AppState state, Func<Arrangement, ArrangementMetrics?> metricsOf, SizeDip iconCell)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(metricsOf);
        foreach (var ((viewId, grid), preview) in _held.ToList())
        {
            if (state.FindView(viewId) is not { } view || !ReferenceEquals(view, preview.View) || Saved(view, grid) is not null
                || metricsOf(preview) is not { } metrics || GridGeometry.GridDims(metrics.Screen) != grid)
            {
                _held.Remove((viewId, grid));
                continue;
            }

            LayoutFit.Derive(Source(view, grid), preview, metrics.Screen, metrics.Scale, iconCell);
        }
    }

    /// <summary>Forget every preview: a display pass or a change that replaced the views makes them again as they are asked for.</summary>
    public void Clear() => _held.Clear();

    /// <summary>[S-19604] Debug: every held preview's boxes as they are, for <see cref="Moved"/>.</summary>
    public IReadOnlyList<(Arrangement Preview, FracRect[] Boxes)> Marks()
        => [.. _held.Values.Select(p => (p, p.Widgets.Select(w => w.Rect).ToArray()))];

    /// <summary>
    /// [S-19604] Debug: the previews of <paramref name="marks"/> still held whose boxes a change moved without adopting them
    /// (a geometry write that did not resolve its layout through the host's edit layout), each named with its view and grid;
    /// empty when none did.
    /// </summary>
    public IReadOnlyList<string> Moved(IReadOnlyList<(Arrangement Preview, FracRect[] Boxes)> marks)
    {
        ArgumentNullException.ThrowIfNull(marks);
        return [.. marks
            .Where(m => IsPreview(m.Preview) && (m.Preview.Widgets.Count != m.Boxes.Length || m.Preview.Widgets.Where((w, i) => w.Rect != m.Boxes[i]).Any()))
            .Select(m => $"view '{m.Preview.View.Name}' preview {m.Preview.Grid.Cols} x {m.Preview.Grid.Rows}")];
    }
}
