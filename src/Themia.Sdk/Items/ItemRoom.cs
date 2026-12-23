using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-18676] Where the status mark's room comes from in the top end item of each arrangement that is no row (WR-54: the face stays
/// whole, the mark over no part; a row takes it between its texts and its end, <c>ItemView.Room</c>). A table's widest flexible
/// column (the bar, else the title) gives it just before the end, which stays where every row's is (WR-21). A column's or a grid
/// cell's centred title moves away from the mark as far as it must while it stays whole; where it cannot, the mark stands before
/// the title instead. Pure.
/// </summary>
public static class ItemRoom
{
    /// <summary>
    /// [S-18676] A table row's <paramref name="columns"/> with <paramref name="room"/> taken from its widest flexible column (the bar
    /// or the title) before the last one: that column narrower, those between it and the last moved back by as much, the lead and the
    /// last where they were; a title that is the last itself ends that much sooner. Without such a column, as they were.
    /// </summary>
    public static IReadOnlyList<ItemColumn> Table(IReadOnlyList<ItemColumn> columns, double room)
    {
        ArgumentNullException.ThrowIfNull(columns);
        room = double.IsFinite(room) ? Math.Max(0, room) : 0;
        if (room <= 0)
        {
            return columns;
        }

        var end = columns.Count - 1;
        if (end >= 0 && ItemTable.IsName(new ItemField(columns[end].Part, columns[end].Cell)))
        {
            return [.. columns.Take(end), columns[end] with { Width = Math.Max(0, columns[end].Width - room) }];
        }

        var flex = Enumerable.Range(0, end).Where(i => columns[i].Part is ItemPart.Bar or ItemPart.Title)
            .OrderByDescending(i => columns[i].Width).DefaultIfEmpty(-1).First();
        if (flex < 0)
        {
            return columns;
        }

        var give = Math.Min(room, columns[flex].Width);
        var laid = new ItemColumn[columns.Count];
        for (var i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            laid[i] = i == flex ? column with { Width = column.Width - give }
                : i > flex && i < end ? column with { X = column.X - give }
                : column;
        }

        return laid;
    }

    /// <summary>
    /// [S-18676] How far a centred title moves back from the mark at the card's top end: its item <paramref name="width"/> wide,
    /// <paramref name="reach"/> of it shown (a last column cut by the card's edge shows less), its title's box
    /// <paramref name="box"/> wide and its words <paramref name="words"/> (<paramref name="reach"/> is from the item's left to the
    /// card's end: less than its width where the card cuts it, more where the card runs on past it). 0 where it clears the mark's <paramref name="room"/>
    /// (and the card's inset) as it stands; null where it would have to be cut to clear it: the mark stands before it.
    /// </summary>
    public static double? Title(double width, double reach, double box, double words, double room)
    {
        room = double.IsFinite(room) ? Math.Max(0, room) : 0;
        if (room <= 0 || !double.IsFinite(width) || width <= 0)
        {
            return 0;
        }

        // The mark stands at the card's end: the item's left to there is its reach (a cell narrower than the card has room past it).
        var shown = double.IsFinite(reach) ? Math.Max(0, reach) : width;
        var right = (width + words) / 2;
        var over = right - (shown - FamilySpace.Inset - room);
        if (over <= 0)
        {
            return 0;
        }

        // Moved back by `over`, centred in a box 2 × over narrower: whole while its words still fit that box.
        return words <= box - (2 * over) ? Math.Ceiling(over) : null;
    }
}
