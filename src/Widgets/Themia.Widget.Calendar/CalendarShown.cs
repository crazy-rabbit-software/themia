using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>
/// [S-20839] Which events a calendar's small card says: the next ones, of those its rows or hours show from a new card's height up,
/// so an event a card shows is still there when it grows. By the card, the events and the clock alone. Pure.
/// </summary>
public static class CalendarShown
{
    /// <summary>
    /// The events <paramref name="config"/>'s kind has for its cells in a card of <paramref name="width"/> by
    /// <paramref name="height"/>, the first to be said first: those of its lowest list, the next before what lasts the day, then what a
    /// taller or wider one lists too. <paramref name="days"/>: the strip's chosen one.
    /// </summary>
    public static IReadOnlyList<EventWords> Words(CalendarKindConfig config, double width, double height, IReadOnlyList<(DateOnly Day, IReadOnlyList<DayItem> Items)> days, DateOnly today, DateTimeOffset now, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(days);
        var coming = EventCells.Coming(locale, days, today, now);
        var words = coming.ToDictionary(w => (w.Day, w.Item));
        var least = Listed(config, 0, 0, days, now).ToHashSet();
        var kept = coming.Where(w => least.Contains((w.Day, w.Item)))
            .Concat(Listed(config, width, height, days, now).Where(i => !least.Contains(i) && words.ContainsKey(i)).Select(i => words[i]))
            .ToList();
        return kept.Count > 0 ? kept : [.. coming.Take(1)];
    }

    /// <summary>
    /// The cells of a room of <paramref name="width"/> by <paramref name="height"/>: as many of <paramref name="words"/> as it holds,
    /// from the first, in the order of the day. <paramref name="measured"/>: their widths as drawn; how many stand never hangs on it.
    /// </summary>
    public static IReadOnlyList<(EventWords Words, EventPlace Place)> Cells(double width, double height, IReadOnlyList<EventWords> words, Func<EventWords, EventEms>? measured = null)
    {
        ArgumentNullException.ThrowIfNull(words);
        measured ??= EventEms.Of;
        var held = EventCells.Plan(width, height, [.. words.Select(measured)]).Count;
        var said = words.Take(held)
            .OrderBy(w => w.Day)
            .ThenBy(w => w.Item.Event is { AllDay: false } ? 0 : 1)
            .ThenBy(w => w.Item.Event?.Start ?? DateTimeOffset.MinValue)
            .ToList();
        return [.. EventCells.Plan(width, height, [.. said.Select(measured)]).Select(p => (said[p.Index], p))];
    }

    /// <summary>[S-20933] The columns of <paramref name="config"/>'s rows in a list <paramref name="width"/> wide.</summary>
    public static int Columns(CalendarKindConfig config, double width) => CalendarForms.Boarded(config) ? 1 : EventCells.Columns(width);

    /// <summary>The events the strip's rows show in the card, or in the lowest one that has them.</summary>
    public static IEnumerable<(DateOnly Day, DayItem Item)> Listed(CalendarKindConfig config, double width, double height, IReadOnlyList<(DateOnly Day, IReadOnlyList<DayItem> Items)> days, DateTimeOffset now)
    {
        var body = Math.Max(height, CalendarForms.Full(config)) - (config.Head.Place == HeadPlace.Hidden ? 0 : HeadLayout.NaturalBand);
        var row = ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default());
        var held = (int)Math.Floor((body - CalendarSizing.WeekRowsOver + LayoutMath.Tolerance) / row) * Columns(config, width);
        return days.SelectMany(d => EventCells.Rows(d.Items, held, always: false, now).Take(held).Select(i => (d.Day, i)));
    }
}
