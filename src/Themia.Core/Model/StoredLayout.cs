namespace Themia.Core.Model;

/// <summary>
/// [S-19600] A layout of a view as the file holds it: the screen it was made on, if set, and a box for every widget of the
/// view in drawing order, each naming its widget by id. Read only to be bound to the view's widgets
/// (<see cref="ViewState"/>'s read); the live layout is a <see cref="ViewLayout"/>.
/// </summary>
internal sealed class StoredLayout
{
    /// <summary>[S-19300] The layout's made-on screen, or null (left out) until a display sets it.</summary>
    public Themia.Sdk.SizeDip? MadeOn { get; init; }

    /// <summary>A box for every widget of the view, in drawing order (the first drawn first).</summary>
    public List<StoredBox>? Boxes { get; init; } = [];

    public static StoredLayout Of(ViewLayout layout) => new()
    {
        MadeOn = layout.MadeOn,
        Boxes = [.. layout.Widgets.Select(w => new StoredBox { Id = w.Id, X = w.X, Y = w.Y, W = w.W, H = w.H })],
    };
}

/// <summary>[S-19600] One widget's box in a stored layout: its widget's id and its rect, fractions of the display ([S-01]).</summary>
internal sealed class StoredBox
{
    public string? Id { get; init; }

    public double X { get; init; }

    public double Y { get; init; }

    public double W { get; init; }

    public double H { get; init; }
}
