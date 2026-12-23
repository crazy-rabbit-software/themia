namespace Themia.Widget.Calendar;

/// <summary>
/// [S-20231] What the head's back and forward can do now (each drawn disabled where it has nowhere to step). Whether the arrows
/// stand there at all is never asked of the pages: how many there are follows the card's size, and a part never comes or
/// goes with that (WR-18). Pure.
/// </summary>
/// <param name="Back">There is somewhere to step back to.</param>
/// <param name="Forward">There is somewhere to step forward to.</param>
public readonly record struct CalendarPaging(bool Back, bool Forward)
{
    /// <summary>A period: there is always one before it and one after it.</summary>
    public static CalendarPaging Periods { get; } = new(true, true);

    /// <summary>A list's page <paramref name="page"/> (from 0) of <paramref name="pages"/>: the agenda's, or a search's finds.</summary>
    public static CalendarPaging Pages(int page, int pages) => new(page > 0, page < pages - 1);
}
