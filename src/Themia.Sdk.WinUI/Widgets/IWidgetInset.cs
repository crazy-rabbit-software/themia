using Themia.Sdk.Bases;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20055] A view that says which padding it keeps inside its card, where that is not a list's
/// (<see cref="ContentInset.Rows"/>) or, for a view whose fill reaches the card's edges
/// (<see cref="IWidgetCorners"/>), not none: a transparent card takes it back (WR-127). Read whenever the card lays its view
/// out, so a style can switch it.
/// </summary>
public interface IWidgetInset
{
    ContentInset Inset { get; }
}
