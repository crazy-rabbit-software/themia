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

    /// <summary>The view's widgets as this layout places them, in drawing order (the first drawn first).</summary>
    public List<WidgetInstance> Widgets { get; set; } = [];

    /// <summary>The placement of widget <paramref name="id"/> in this layout, or null.</summary>
    public WidgetInstance? Find(string? id)
        => string.IsNullOrEmpty(id) ? null : Widgets.Find(w => string.Equals(w.Id, id, StringComparison.Ordinal));
}
