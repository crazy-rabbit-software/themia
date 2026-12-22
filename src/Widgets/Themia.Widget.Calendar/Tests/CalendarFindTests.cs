using Themia.Core.Office;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-20232] What the calendar's head search finds, and in which order.</summary>
public sealed class CalendarFindTests
{
    private static readonly DateOnly Today = new(2026, 12, 16);
    private static readonly DateOnly First = new(2026, 11, 30);
    private static readonly DateOnly Last = new(2027, 1, 10);

    private static CalendarEvent At(string subject, DateOnly day, int hour = 9, string? place = null, int hours = 1) => new()
    {
        Id = $"{subject}-{day}-{hour}",
        Subject = subject,
        Location = place,
        Start = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 0)), TimeSpan.Zero),
        End = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 0)), TimeSpan.Zero).AddHours(hours),
    };

    private static IReadOnlyList<(DateOnly Day, DayItem Item)> Find(string query, IReadOnlyList<CalendarEvent> events, params Birthday[] birthdays)
        => CalendarFind.Of(query, events, birthdays, First, Last, Today, TimeZoneInfo.Utc);

    [Fact]
    public void S20232_every_word_is_found_in_the_subject_or_the_place()
    {
        CalendarEvent[] events = [At("Design review", Today, place: "Room 4"), At("Design lunch", Today, 12, "Café"), At("Standup", Today)];
        Assert.Equal(["Design review", "Design lunch"], Find("design", events).Select(f => f.Item.Event!.Subject));
        Assert.Equal(["Design review"], Find("ROOM des", events).Select(f => f.Item.Event!.Subject));
        Assert.Empty(Find("budget", events));
        Assert.Empty(Find("  ", events));
    }

    [Fact]
    public void S20232_the_nearest_stand_first_today_on_then_the_days_gone_by_latest_first()
    {
        CalendarEvent[] events = [At("Sync", Today.AddDays(-9)), At("Sync", Today.AddDays(5)), At("Sync", Today.AddDays(-1)), At("Sync", Today, 16), At("Sync", Today, 9)];
        Assert.Equal(
            [(Today, 9), (Today, 16), (Today.AddDays(5), 9), (Today.AddDays(-1), 9), (Today.AddDays(-9), 9)],
            Find("sync", events).Select(f => (f.Day, f.Item.Event!.Start.Hour)));
    }

    [Fact]
    public void S20232_an_event_over_several_days_is_found_once_on_its_day_nearest_today()
    {
        CalendarEvent Trip(int from, int to) => CalendarEvent.AllDayEvent($"trip{from}", "Trip", Today.AddDays(from), Today.AddDays(to));
        Assert.Equal(Today, Assert.Single(Find("trip", [Trip(-2, 3)])).Day);
        Assert.Equal(Today.AddDays(4), Assert.Single(Find("trip", [Trip(4, 8)])).Day);
        Assert.Equal(Today.AddDays(-4), Assert.Single(Find("trip", [Trip(-6, -3)])).Day);
    }

    [Fact]
    public void S20232_only_the_days_on_screen_are_searched_and_a_birthday_by_its_name_leads_its_day()
    {
        CalendarEvent[] events = [At("Dinner with Ana", new DateOnly(2027, 1, 3)), At("Ana", Last.AddDays(1)), At("Ana", First.AddDays(-1))];
        var found = Find("ana", events, new Birthday("Ana Ruiz", 1, 3, 1990), new Birthday("Ana Lee", 6, 3, null));
        Assert.Equal(["Ana Ruiz", null], found.Select(f => f.Item.Birthday?.Name));
        Assert.All(found, f => Assert.Equal(new DateOnly(2027, 1, 3), f.Day));
    }
}
