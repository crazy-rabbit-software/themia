namespace Themia.Core.Model;

/// <summary>
/// [S-20890] Where a view's widgets stand: a box for every widget of the view (its <see cref="WidgetInstance"/>, whose shared
/// part is the view's <see cref="ViewWidget"/>) in whole cells of one grid, and their drawing order, and nothing else. A view
/// stores exactly one (<see cref="ViewState.Design"/>); a display of another grid shows it scaled to its own
/// (<see cref="ScaledArrangements"/>), an arrangement too, never stored.
/// </summary>
public sealed class Arrangement
{
    internal Arrangement(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        View = view;
    }

    /// <summary>The view this is an arrangement of.</summary>
    public ViewState View { get; }

    /// <summary>
    /// [S-19620] [S-20890] The grid the boxes are whole cells of ([S-19621]: 10 DIPs a cell on every screen): the design grid
    /// of a view's stored arrangement (the finest screen it was edited on), the display's own of one it
    /// shows scaled.
    /// </summary>
    public Geometry.GridSpace Grid { get; private set; } = DesignGrid;

    /// <summary>
    /// [S-20890] How much of <see cref="Grid"/> was visible where the boxes were laid: its first columns and rows, the rest
    /// behind a taskbar. What is flush on the visible part's edge is flush on it on every other screen ([S-20892]). All of it
    /// while nothing says (<see cref="KnownArea"/>).
    /// </summary>
    public Geometry.GridSpace Area => KnownArea ?? Grid;

    /// <summary>[S-20901] <see cref="Area"/> where it is known; null in a view whose file named none and no display of its grid has shown yet, which learns it then (<see cref="ScaledArrangements.Learn"/>).</summary>
    public Geometry.GridSpace? KnownArea { get; private set; }

    /// <summary>[S-20890] The grid of an arrangement nothing names one for: 256 × 144 cells, a 2560 × 1440 screen at 100 %.</summary>
    public static Geometry.GridSpace DesignGrid { get; } = new(256, 144);

    /// <summary>[S-19620] The size in DIPs of the screen <see cref="Grid"/> is the grid of: 10 DIPs a cell.</summary>
    public Themia.Sdk.SizeDip Extent => new(Grid.Cols * Geometry.GridGeometry.CellDip, Grid.Rows * Geometry.GridGeometry.CellDip);

    /// <summary>
    /// [S-20890] The boxes are of <paramref name="grid"/> from here on, <paramref name="area"/> of it visible (never more than
    /// the grid; null: not known, <see cref="KnownArea"/>): the caller lays them on it.
    /// </summary>
    internal void MadeOn(Geometry.GridSpace grid, Geometry.GridSpace? area = null)
    {
        if (!Geometry.GridBoxes.IsSane(grid))
        {
            throw new ArgumentOutOfRangeException(nameof(grid), grid, "a grid of no or of an absurd size");
        }

        (Grid, KnownArea) = (grid, area is { } visible ? new(Math.Clamp(visible.Cols, 1, grid.Cols), Math.Clamp(visible.Rows, 1, grid.Rows)) : null);
    }

    private readonly List<WidgetInstance> _widgets = [];

    /// <summary>
    /// The view's widgets as this arrangement places them, in drawing order (the first drawn first). Read only: a widget joins
    /// and leaves the view through <see cref="ViewState.Add"/>, <see cref="ViewState.Remove"/> and
    /// <see cref="ViewState.RemoveAll"/>, which keep it holding every widget; the order is its own
    /// (<see cref="BringToFront"/>, <see cref="SendToBack"/>).
    /// </summary>
    public IReadOnlyList<WidgetInstance> Widgets => _widgets;

    /// <summary>
    /// Put <paramref name="instance"/> last in the drawing order, as it is: the view's membership calls this, and the
    /// invariants' tests to build an arrangement that breaks them. Nothing else adds to one.
    /// </summary>
    internal void Place(WidgetInstance instance) => _widgets.Add(instance);

    /// <summary>
    /// [S-884] [S-889] Hold exactly <paramref name="placed"/>, in that order: an undo and a change taken back put an
    /// arrangement back whole (<see cref="ViewState.Arrange"/>).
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

    /// <summary>The placement of widget <paramref name="id"/> here, or null.</summary>
    public WidgetInstance? Find(string? id)
        => string.IsNullOrEmpty(id) ? null : _widgets.Find(w => string.Equals(w.Id, id, StringComparison.Ordinal));

    // [S-874] Which widget paints over which, and the two commands that change it. The order is the widget list:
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
