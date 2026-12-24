using System.Globalization;
using Themia.Core.Localization;
using Themia.Core.Office;

namespace Themia.Widget.Calendar;

/// <summary>[S-21830] Something that lasts whole days: a trip, a holiday, a birthday. <paramref name="Last"/> is its last day, itself included.</summary>
public readonly record struct ComingItem(DayItem Item, DateOnly First, DateOnly Last)
{
    public int Days => Last.DayNumber - First.DayNumber + 1;
}

/// <summary>[S-21830] What a year's card says of its days: the one thing it leads with, what comes after it, and what is over, the latest first.</summary>
public sealed record ComingDays(ComingItem? Next, IReadOnlyList<ComingItem> After, IReadOnlyList<ComingItem> Earlier);

/// <summary>
/// [S-21830] [S-21831] The all-day events and birthdays round today, for the calendars that look further than their days, and how far off each
/// is. An event the user declined is none of them. Pure, against a day it is given.
/// </summary>
public static class ComingRules
{
    /// <summary>[S-21832] How many days ahead what comes is looked for.</summary>
    public const int Ahead = 120;

    /// <summary>[S-21831] From so many days back what is over is counted in months.</summary>
    public const int MonthsFrom = 30;

    /// <summary>
    /// [S-21830] What <paramref name="events"/> and <paramref name="birthdays"/> hold: the lead is an event of today or one that has begun (the one
    /// that began last), else the first to come, an event before a birthday on the same day and the longer before the shorter. A birthday of
    /// today is today's, not one to come.
    /// </summary>
    public static ComingDays Of(IEnumerable<CalendarEvent> events, IEnumerable<Birthday> birthdays, DateOnly today, int ahead = Ahead)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(birthdays);
        var until = today.AddDays(ahead);
        var whole = events.Where(e => e.AllDay && !e.Declined)
            .Select(e => new ComingItem(new DayItem(e, null), e.FirstDay, e.EndDay.AddDays(-1)))
            .ToList();
        var born = birthdays.Select(b => (Birthday: b, On: BirthdayRules.Next(b, today.AddDays(1))))
            .Where(b => b.On is { } on && on <= until)
            .Select(b => new ComingItem(new DayItem(null, b.Birthday), b.On!.Value, b.On.Value));

        var running = Ordered(whole.Where(i => i.First <= today && i.Last >= today)).OrderByDescending(i => i.First);
        var coming = Ordered(whole.Where(i => i.First > today && i.First <= until).Concat(born));
        IReadOnlyList<ComingItem> all = [.. running, .. coming];
        return new ComingDays(
            all.Count > 0 ? all[0] : null,
            [.. all.Skip(1)],
            [.. Ordered(whole.Where(i => i.Last < today)).OrderByDescending(i => i.Last)]);
    }

    private static IEnumerable<ComingItem> Ordered(IEnumerable<ComingItem> items) => items
        .OrderBy(i => i.First)
        .ThenBy(i => i.Item.IsBirthday)
        .ThenByDescending(i => i.Days)
        .ThenBy(i => i.Item.Event?.Subject ?? i.Item.Birthday?.Name, StringComparer.Ordinal)
        .ThenBy(i => i.Item.Event?.Id, StringComparer.Ordinal);

    /// <summary>[S-21831] How long ago <paramref name="item"/> ended: "11 days ago", "3 months ago".</summary>
    public static string Ago(Locale locale, ComingItem item, DateOnly today)
    {
        var gone = Math.Max(1, today.DayNumber - item.Last.DayNumber);
        return gone < MonthsFrom
            ? LocaleFormat.Relative(locale, RelativeUnit.Day, -gone)
            : LocaleFormat.Relative(locale, RelativeUnit.Month, -(long)Math.Max(1, Math.Round(gone / 30.4)));
    }

    /// <summary>[S-21831] A phrase at the head of a card, its first letter a capital: "In 3 days".</summary>
    public static string Headline(string said) => string.IsNullOrEmpty(said) ? string.Empty : char.ToUpperInvariant(said[0]) + said[1..];

    /// <summary>[S-21831] Its days: "Dec 26", "Dec 26 – 27" where the language writes the month first, else both dates whole.</summary>
    public static string Dates(Locale locale, ComingItem item) => Span(locale, item.First, item.Last);

    /// <summary>[S-21831] The days from <paramref name="from"/> to <paramref name="until"/>, the month said once where the language allows it.</summary>
    public static string Span(Locale locale, DateOnly from, DateOnly until)
    {
        var first = LocaleFormat.Date(locale, from, DateStyle.MonthDayShort);
        if (until <= from)
        {
            return first;
        }

        var last = LocaleFormat.Date(locale, until, DateStyle.MonthDayShort);
        var day = LocaleFormat.Digits(locale, until.Day.ToString(CultureInfo.InvariantCulture));
        var month = (from.Year, from.Month) == (until.Year, until.Month);
        var shorter = month && last.EndsWith(day, StringComparison.Ordinal) && first.Length > 0 && !char.IsDigit(first[0]);
        return Strings.Format(locale, Str.WidgetsA_Calendar_Range, ("from", first), ("to", shorter ? day : last));
    }

    /// <summary>
    /// [S-21832] The days to load for a calendar that shows <paramref name="first"/> to <paramref name="last"/> and says what comes for
    /// <paramref name="ahead"/> days: both, while today is on view or no further ahead than that; paged further away, its own days alone.
    /// </summary>
    public static (DateOnly First, DateOnly Last) Loads(DateOnly first, DateOnly last, DateOnly today, int ahead)
    {
        var until = today.AddDays(ahead);
        return first > until || last < today
            ? (first, last)
            : (first < today ? first : today, last > until ? last : until);
    }
}
