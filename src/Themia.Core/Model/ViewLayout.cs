namespace Themia.Core.Model;

/// <summary>
/// [S-19600] One layout of a view: a box for every widget of the view (its <see cref="WidgetInstance"/>, whose shared
/// part is the view's <see cref="ViewWidget"/>) and their drawing order, and nothing else. A view holds one for now
/// (<see cref="ViewState.Layouts"/>); a display shows its view's layout through the host, and every rule that places a
/// widget writes a layout's boxes.
/// </summary>
public sealed class ViewLayout
{
    internal ViewLayout(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        View = view;
    }

    /// <summary>The view this is a layout of.</summary>
    public ViewState View { get; }

    /// <summary>
    /// [S-19601] [S-19620] The grid this layout belongs to, whole 10-DIP cells across and down ([S-19621]): every box is whole
    /// cells of it (fractions of its <see cref="Extent"/>, on its lines). A layout is either <see cref="Bound"/> to that grid
    /// (the grid of a screen: a display's in whole cells) or a <b>design</b> on it: a layout no display has shown with
    /// settled metrics yet (a first run's, [S-893], <see cref="DesignGrid"/>), which the first display that shows it binds
    /// to its own grid (<see cref="Bind"/>, <see cref="Geometry.ViewScreens.Assign"/>).
    /// </summary>
    public Geometry.GridSpace Grid { get; private set; } = DesignGrid;

    /// <summary>[S-19620] Whether the layout belongs to a screen's grid; false while it is a design (<see cref="Grid"/>).</summary>
    public bool Bound { get; private set; }

    /// <summary>[S-19620] The grid a design is made on where nothing names one: 256 × 144 cells, a 2560 × 1440 screen at 100 %.</summary>
    public static Geometry.GridSpace DesignGrid { get; } = new(256, 144);

    /// <summary>[S-19620] The size in DIPs of the screen <see cref="Grid"/> is the grid of: 10 DIPs a cell.</summary>
    public Themia.Sdk.SizeDip Extent => new(Grid.Cols * Geometry.GridGeometry.CellDip, Grid.Rows * Geometry.GridGeometry.CellDip);

    /// <summary>
    /// [S-19300] The screen a bound layout was made on, <see cref="Extent"/>: what every display that shows it paints
    /// stretched over itself (<see cref="Geometry.GridGeometry.ViewScreen"/>). Null for a design, which a display shows as it
    /// is until it binds it ([S-19301]).
    /// </summary>
    public Themia.Sdk.SizeDip? Screen => Bound ? Extent : null;

    /// <summary>
    /// [S-19620] Bind this layout to <paramref name="grid"/>: every box goes to the nearest lines of the new grid, keeping
    /// its place and size relative to the screen (<see cref="Geometry.LayoutGrids.OnLines"/>), at least one cell; a grid equal
    /// to the one it has moves nothing. A bound layout's grid changes only by a fit, whose boxes are laid by it first
    /// (<see cref="ViewFit.Fit"/>).
    /// </summary>
    public void Bind(Geometry.GridSpace grid)
    {
        if (!Geometry.LayoutGrids.IsSane(grid))
        {
            throw new ArgumentOutOfRangeException(nameof(grid), grid, "a grid of no or of an absurd size");
        }

        foreach (var placed in _widgets)
        {
            placed.Rect = Geometry.LayoutGrids.OnLines(placed.Rect, grid);
        }

        (Grid, Bound) = (grid, true);
    }

    /// <summary>[S-19620] Take <paramref name="other"/>'s grid and whether it is bound, the boxes as they are: a copy's and a restore's.</summary>
    internal void KeyFrom(Geometry.GridSpace grid, bool bound) => (Grid, Bound) = (grid, bound);

    private readonly List<WidgetInstance> _widgets = [];

    /// <summary>
    /// The view's widgets as this layout places them, in drawing order (the first drawn first). Read only: a widget joins
    /// and leaves the view through <see cref="ViewState.Add"/>, <see cref="ViewState.Remove"/> and
    /// <see cref="ViewState.RemoveAll"/>, which keep every layout holding every widget; the order is the layout's own
    /// (<see cref="BringToFront"/>, <see cref="SendToBack"/>).
    /// </summary>
    public IReadOnlyList<WidgetInstance> Widgets => _widgets;

    /// <summary>
    /// Put <paramref name="instance"/> last in the drawing order, as it is: the view's membership calls this for each of its
    /// layouts, and the invariants' tests to build a layout that breaks them. Nothing else adds to a layout.
    /// </summary>
    internal void Place(WidgetInstance instance) => _widgets.Add(instance);

    /// <summary>
    /// [S-884] [S-889] Hold exactly <paramref name="placed"/>, in that order: an undo and a change taken back put a layout
    /// back whole (<see cref="ViewState.Arrange"/>).
    /// </summary>
    internal void Hold(IEnumerable<WidgetInstance> placed)
    {
        ArgumentNullException.ThrowIfNull(placed);

        var all = placed.ToList();
        _widgets.Clear();
        _widgets.AddRange(all);
    }

    /// <summary>Take out every instance whose shared part is one of <paramref name="widgets"/>; how many went.</summary>
    internal int Take(IReadOnlySet<ViewWidget> widgets) => _widgets.RemoveAll(w => widgets.Contains(w.Widget));

    /// <summary>The placement of widget <paramref name="id"/> in this layout, or null.</summary>
    public WidgetInstance? Find(string? id)
        => string.IsNullOrEmpty(id) ? null : _widgets.Find(w => string.Equals(w.Id, id, StringComparison.Ordinal));

    // [S-874] Which widget paints over which, and the two commands that change it. The order is the layout's widget list:
    // later paints over earlier. It is persisted because the list is, so "bring to front" survives a restart without a
    // second index that could disagree with it.

    /// <summary>[S-874] Whether <see cref="BringToFront"/> would change anything.</summary>
    public bool CanBringToFront(string id) => Find(id) is { } widget && !ReferenceEquals(Widgets[^1], widget);

    /// <summary>[S-874] Whether <see cref="SendToBack"/> would change anything.</summary>
    public bool CanSendToBack(string id) => Find(id) is { } widget && !ReferenceEquals(Widgets[0], widget);

    /// <summary>[S-874] Paint the widget over every other widget. False when nothing changed.</summary>
    public bool BringToFront(string id)
    {
        if (!CanBringToFront(id))
        {
            return false;
        }

        var widget = Find(id)!;
        _widgets.Remove(widget);
        _widgets.Add(widget);
        return true;
    }

    /// <summary>[S-874] Paint the widget under every other widget. False when nothing changed.</summary>
    public bool SendToBack(string id)
    {
        if (!CanSendToBack(id))
        {
            return false;
        }

        var widget = Find(id)!;
        _widgets.Remove(widget);
        _widgets.Insert(0, widget);
        return true;
    }
}
