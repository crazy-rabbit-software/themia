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
    /// [S-19300] The screen the layout was made on, its size in DIPs: what every display that shows it paints stretched over
    /// itself (<see cref="Geometry.GridGeometry.ViewScreen"/>). Null until a display shows the view with settled metrics
    /// ([S-19301], <see cref="Geometry.ViewScreens"/>).
    /// </summary>
    public Themia.Sdk.SizeDip? MadeOn { get; set; }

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
