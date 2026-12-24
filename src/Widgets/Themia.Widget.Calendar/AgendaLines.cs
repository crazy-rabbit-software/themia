using System.Globalization;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Schedule;
using Themia.Widget.Calendar.Boards;

namespace Themia.Widget.Calendar;

/// <summary>
/// [S-21898] A list of events for the item list: every event and birthday an item (<see cref="Item.Event"/>), a day's heading over its first
/// (<see cref="Item.Heading"/>), today's free time a quiet line under the event before it (<see cref="Item.After"/>). The agenda's own, and what a
/// search found in any calendar. Pure.
/// </summary>
/// <param name="Items">The items, in order.</param>
/// <param name="Days">The day each is listed under, item for item.</param>
public sealed record AgendaLines(IReadOnlyList<Item> Items, IReadOnlyList<DateOnly> Days)
{
    /// <summary>[S-21898] From how high the list says the free time between today's events.</summary>
    public const double FreeFrom = 360;

    /// <summary>The agenda from today to <paramref name="last"/>, at most <paramref name="most"/> entries; <paramref name="gaps"/>: with the free time of today.</summary>
    public static AgendaLines Of(BoardFacts facts, DateOnly last, int most, bool gaps)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var lines = EventRows.Lines(facts.Events, facts.Birthdays, facts.Today, last, facts.Scope, new EventListing(Gaps: gaps), most).ToList();
        if (lines is [{ Kind: EventLineKind.Heading } first, ..] && first.Day > facts.Today)
        {
            // Nothing left today: the list says until when.
            var date = LocaleFormat.Date(facts.Locale, first.Day, DateStyle.WeekdayMonthDayShort);
            lines[0] = first with { Text = CalendarStr.Calendar_NothingUntil.Format(facts.Locale, ("day", date)), Unit = string.Empty };
        }

        return From(lines, facts.Today);
    }

    /// <summary>[S-20232] What a search found, each day under its heading, in the order found.</summary>
    public static AgendaLines Found(BoardFacts facts, IReadOnlyList<(DateOnly Day, DayItem Item)> found)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(found);
        var lines = new List<EventLine>();
        foreach (var (day, item) in found)
        {
            if (lines.Count == 0 || lines[^1].Day != day)
            {
                lines.Add(EventRows.Heading(facts.Events, day, facts.Scope));
            }

            lines.Add(item.Event is { } e
                ? new EventLine(e.AllDay ? EventLineKind.AllDay : EventLineKind.Event, day, Row: EventRows.Of(e, facts.Scope, facts.Next, shownFrom: day))
                : new EventLine(EventLineKind.AllDay, day, Row: EventRows.Of(item.Birthday!, day, facts.Scope)));
        }

        return From(EventRows.Led(lines), facts.Today);
    }

    private static AgendaLines From(IReadOnlyList<EventLine> lines, DateOnly today)
    {
        var items = new List<Item>();
        var days = new List<DateOnly>();
        var taken = new HashSet<string>(StringComparer.Ordinal);
        ItemHeading? heading = null;
        foreach (var line in lines)
        {
            switch (line.Kind)
            {
                case EventLineKind.Heading:
                    heading = new ItemHeading(line.Text, line.Unit, line.End, line.Day == today);
                    break;

                case EventLineKind.Free:
                    if (items.Count > 0 && days[^1] == line.Day)
                    {
                        items[^1] = items[^1] with { After = line.Text };
                    }

                    break;

                default:
                    var row = line.Row!;
                    items.Add(new Item(Id(line.Day, row, taken), row.Name) { Event = row, Heading = heading });
                    days.Add(line.Day);
                    heading = null;
                    break;
            }
        }

        return new AgendaLines(items, days);
    }

    /// <summary>An item's id, the same after a refresh: the cursor and the menu follow it.</summary>
    private static string Id(DateOnly day, EventRow row, HashSet<string> taken)
    {
        var key = day.ToString("O", CultureInfo.InvariantCulture);
        var start = row.Event is { } e ? string.Join('|', key, e.AccountId, e.CalendarId, e.Id, e.Start.UtcTicks.ToString(CultureInfo.InvariantCulture)) : $"{key}|birthday|{row.Name}";
        var id = start;
        for (var i = 2; !taken.Add(id); i++)
        {
            id = $"{start}|{i.ToString(CultureInfo.InvariantCulture)}";
        }

        return id;
    }

    /// <summary>
    /// [S-21898] Where back (-1) and forward (1) go from item <paramref name="top"/> at the card's top: forward to the next day's first item, back to
    /// this day's first, from there to the day's before it; -1 for nowhere.
    /// </summary>
    public int Step(int top, int direction)
    {
        if (top < 0 || top >= Items.Count)
        {
            return -1;
        }

        if (direction > 0)
        {
            // By their order, not their dates: a search lists the past days after the coming ones.
            return Enumerable.Range(top, Items.Count - top).FirstOrDefault(i => Days[i] != Days[top], -1);
        }

        var own = Start(top);
        return own < top ? own : top == 0 ? -1 : Start(top - 1);
    }

    /// <summary>The first item of the day item <paramref name="index"/> stands under.</summary>
    private int Start(int index)
    {
        while (index > 0 && Days[index - 1] == Days[index])
        {
            index--;
        }

        return index;
    }

    /// <summary>[S-3622] The first item on <paramref name="day"/> or after it; -1 where every one is before it.</summary>
    public int First(DateOnly day) => Days.Select((on, i) => on >= day ? i : -1).FirstOrDefault(i => i >= 0, -1);
}
