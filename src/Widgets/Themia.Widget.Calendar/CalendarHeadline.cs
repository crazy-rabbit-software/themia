using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-20826] What a calendar too small for its face says: an item, the event it is (null: a date) and the widest its value gets.</summary>
public sealed record CalendarHeadlineItem(Item Item, CalendarEvent? Event, ReadoutText? Widest);

/// <summary>
/// [S-20826] The calendars' headline, one item on the row base alone in its card: today's date for the month, the week, the
/// strip and the year; the next event for the day and the agenda, today's date where none comes. Pure.
/// </summary>
public static class CalendarHeadline
{
    /// <summary>[S-20826] Its parts: the lead, a name over a second text, the value it is about.</summary>
    public static ItemShape Shape { get; } = ItemShape.Device with { Bar = false, Even = false };

    /// <summary>[S-20826] The narrowest card an event's time, and an all-day event's word, still stands in; narrower, the date.</summary>
    public const double LeastTimeWidth = 30, LeastWordWidth = 60;

    /// <summary>[S-20826] A card lower than two lines of text takes the thin row: the second text beside the first.</summary>
    public const double ThinUnder = 44;

    /// <summary>[S-20826] A day: its number the value, its weekday the name, its month under it.</summary>
    public static CalendarHeadlineItem Date(Locale locale, DateOnly day) => new(
        new Item(
            "date",
            LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short),
            new ItemLead(Glyphs.Calendar, ColourRole.TextPrimary),
            LocaleFormat.MonthName(locale, day.Month, NameWidth.Wide),
            ItemEnd.Reading(LocaleFormat.Integer(locale, day.Day), string.Empty),
            Tooltip: LocaleFormat.Date(locale, day, DateStyle.Full)),
        null,
        new ReadoutText(LocaleFormat.Integer(locale, 30)));

    /// <summary>
    /// [S-20826] What the days <paramref name="days"/> (in order) have next at <paramref name="now"/>: the first timed event not
    /// over, else the first all-day one: its time (and the weekday, on another day than <paramref name="today"/>) over its name.
    /// </summary>
    public static CalendarHeadlineItem? Next(Locale locale, IEnumerable<(DateOnly Day, IReadOnlyList<DayItem> Items)> days, DateOnly today, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(days);
        (DateOnly Day, CalendarEvent Event)? whole = null;
        foreach (var (day, items) in days)
        {
            foreach (var ev in items.Select(i => i.Event).OfType<CalendarEvent>())
            {
                if (ev.AllDay)
                {
                    whole ??= (day, ev);
                    continue;
                }

                if (ev.End > now || ev.Start >= now)
                {
                    return Of(locale, day, ev, today);
                }
            }

            if (whole is { } held)
            {
                return Of(locale, held.Day, held.Event, today);
            }
        }

        return null;
    }

    private static CalendarHeadlineItem Of(Locale locale, DateOnly day, CalendarEvent ev, DateOnly today)
    {
        var name = string.IsNullOrWhiteSpace(ev.Subject) ? Str.Calendar_NoTitle.Text() : ev.Subject;
        var time = ev.AllDay ? Str.Calendar_AllDay.Text() : Formatting.Clock24(ev.Start);
        if (day != today)
        {
            time = $"{LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short)} {time}";
        }

        // The time leads: it is what a glance is for, and a name after it is cut without making it smaller.
        return new CalendarHeadlineItem(
            new Item(
                "event",
                time,
                new ItemLead(Glyphs.Calendar, ColourRole.TextPrimary),
                name,
                Tooltip: $"{LocaleFormat.Date(locale, day, DateStyle.WeekdayMonthDayShort)} · {time}{Environment.NewLine}{name}",
                Strong: true),
            ev,
            null);
    }

    /// <summary>
    /// [S-20827] <paramref name="item"/> on a sync that failed: the problem glyph leads it in place of the calendar's and its
    /// tooltip says the <paramref name="problems"/>, one a line; a mark of its own would stand over its few words.
    /// </summary>
    public static Item WithProblems(Item item, IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(problems);
        return problems.Count == 0 ? item : item with
        {
            Lead = new ItemLead(Glyphs.Warning, ColourRole.Caution),
            Tooltip = string.Join(Environment.NewLine, [item.Tooltip, .. problems]),
        };
    }

    /// <summary>[S-20826] The headline a card <paramref name="width"/> wide says: the event where its time can be read, else the date.</summary>
    public static CalendarHeadlineItem Fitting(CalendarHeadlineItem? next, CalendarHeadlineItem date, double width)
        => next is not null && width >= (next.Event is { AllDay: true } || next.Item.Title.Length > 5 ? LeastWordWidth : LeastTimeWidth) ? next : date;
}
