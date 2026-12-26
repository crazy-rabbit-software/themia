using Themia.Sdk.Items;

namespace Themia.Sdk.Kit;

/// <summary>[S-24593] A side of what is selected.</summary>
public enum MenuSide
{
    Under,
    Over,
    Right,
    Left,
}

/// <summary>
/// [S-24592] Where the bar of a text selection stands: never over what is selected. Over the selection's first line, else under its last, else
/// beside it; inside the room its display gives, and not under the pointer, whose next click is the text's. Pure.
/// </summary>
public static class SelectionBarPlace
{
    /// <summary>The air between the selection and the bar.</summary>
    public const double Gap = FamilySpace.S2;

    /// <summary>What of the pointer the bar keeps clear of, each way.</summary>
    private const double Pointer = FamilySpace.S1;

    /// <summary>
    /// The bar's top left, or null where no side of <paramref name="selection"/> has room for it: then there is none, the right-click menu has
    /// every command. All in one space; <paramref name="pointer"/>: where the pointer is, if it selected.
    /// </summary>
    public static (double X, double Y)? Of(GraphBox selection, double width, double height, GraphBox room, (double X, double Y)? pointer = null)
    {
        double Along(double middle, double wide, double from, double span) => Math.Clamp(middle - (wide / 2), from, Math.Max(from, from + span - wide));
        var x = Along(selection.X + (selection.Width / 2), width, room.X, room.Width);
        var y = Along(selection.Y + (selection.Height / 2), height, room.Y, room.Height);
        (double X, double Y)[] sides =
        [
            (x, selection.Y - Gap - height),
            (x, selection.Y + selection.Height + Gap),
            (selection.X + selection.Width + Gap, y),
            (selection.X - Gap - width, y),
        ];
        var fits = sides.Where(at => at.X >= room.X && at.Y >= room.Y && at.X + width <= room.X + room.Width && at.Y + height <= room.Y + room.Height).ToList();
        foreach (var at in fits)
        {
            if (pointer is not { } p || p.X < at.X - Pointer || p.X > at.X + width + Pointer || p.Y < at.Y - Pointer || p.Y > at.Y + height + Pointer)
            {
                return at;
            }
        }

        return fits.Count > 0 ? fits[0] : null;
    }

    /// <summary>
    /// [S-24593] The side of <paramref name="selection"/> a menu with a bar and a list of <paramref name="rows"/> lines opens on, clear of it. Windows
    /// drops the list from the bar where it has room there and else puts it over it, so over the selection the menu is clear only where the
    /// list cannot drop. The menu's size is not known before it is open: every side is taken only where it surely fits.
    /// </summary>
    public static MenuSide MenuOf(GraphBox selection, int rows, GraphBox room)
    {
        const double Bar = 52, Wide = 320;
        const double RowLeast = 28, RowMost = 38;
        var (over, under) = (selection.Y - room.Y, room.Y + room.Height - selection.Y - selection.Height);
        var most = Bar + (rows * RowMost);
        return under >= most ? MenuSide.Under
            : over >= most && under + selection.Height < rows * RowLeast ? MenuSide.Over
            : room.X + room.Width - selection.X - selection.Width >= Wide ? MenuSide.Right
            : selection.X - room.X >= Wide ? MenuSide.Left
            : MenuSide.Under;
    }

    /// <summary>What of <paramref name="selection"/> is in sight in <paramref name="view"/>; null: nothing, it is scrolled away.</summary>
    public static GraphBox? InSight(GraphBox selection, GraphBox view)
    {
        var (left, top) = (Math.Max(selection.X, view.X), Math.Max(selection.Y, view.Y));
        var (right, bottom) = (Math.Min(selection.X + selection.Width, view.X + view.Width), Math.Min(selection.Y + selection.Height, view.Y + view.Height));
        return right > left && bottom > top ? new GraphBox(left, top, right - left, bottom - top) : null;
    }
}
