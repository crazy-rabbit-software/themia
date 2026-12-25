namespace Themia.Core.Settings;

/// <summary>
/// [S-22970] A list's item dragged along it, live (owner, 2026-12-25: "reordering the views should also be instant, right now it only
/// swaps place when releasing"): the place it takes where it is held now, and how far each other item stands aside for it. The items
/// may differ in height (an opened card among closed ones). Pure: the page hands in the items' tops and heights as they stood
/// when the drag began.
/// </summary>
public sealed class ReorderDrag
{
    private readonly IReadOnlyList<(double Top, double Height)> _items;
    private readonly int _from;
    private readonly double _gap;

    /// <summary>The item at <paramref name="from"/> is held; <paramref name="gap"/> is the room between two items.</summary>
    public ReorderDrag(IReadOnlyList<(double Top, double Height)> items, int from, double gap)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfNegative(from);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(from, items.Count);
        _items = items;
        _from = from;
        _gap = gap;
    }

    /// <summary>
    /// The place taken by the held item moved by <paramref name="dy"/>: past every item whose middle its leading edge has crossed,
    /// so a neighbour gives way once it is half covered, whichever of the two is the taller.
    /// </summary>
    public int Target(double dy)
    {
        var (top, height) = _items[_from];
        var to = _from;
        while (to + 1 < _items.Count && top + dy + height > Middle(to + 1))
        {
            to++;
        }

        while (to <= _from && to > 0 && top + dy < Middle(to - 1))
        {
            to--;
        }

        return to;
    }

    /// <summary>How far the item at <paramref name="index"/> stands aside while the held one takes the place <paramref name="to"/>.</summary>
    public double Aside(int index, int to)
    {
        var room = _items[_from].Height + _gap;
        return index > _from && index <= to ? -room
            : index < _from && index >= to ? room
            : 0;
    }

    /// <summary>How far the held item is from where it was taken once it stands in the place <paramref name="to"/>.</summary>
    public double Settled(int to)
        => to > _from ? _items[to].Top + _items[to].Height - _items[_from].Top - _items[_from].Height : _items[to].Top - _items[_from].Top;

    private double Middle(int index) => _items[index].Top + (_items[index].Height / 2);
}
