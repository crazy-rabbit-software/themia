using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Sdk.Schedule;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21860]..[S-21867] What the loaded events say about the user's time, on a fixed day in a fixed zone.</summary>
public sealed class ScheduleTests
{
    internal static readonly DateOnly Today = new(2026, 12, 23);

    internal static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("test+1", TimeSpan.FromHours(1), "test+1", "test+1");

    internal static readonly DateTimeOffset Now = At(10, 42);

    internal static DateTimeOffset At(int hour, int minute = 0, int days = 0) => new(Today.AddDays(days).ToDateTime(new TimeOnly(hour, minute)), TimeSpan.FromHours(1));

    internal static CalendarEvent Timed(string name, DateTimeOffset start, int minutes, int source = 0) => new()
    {
        Id = name,
        Subject = name,
        Start = start,
        End = start.AddMinutes(minutes),
        SourceIndex = source,
    };

    /// <summary>The sample's Wednesday, and the Thursday whose last two overlap.</summary>
    internal static IReadOnlyList<CalendarEvent> Sample { get; } =
    [
        Timed("Standup", At(9), 15),
        Timed("Design review", At(11), 45) with { Location = "Room 4.12 · Microsoft Teams", Organizer = "Ana Silva", JoinUrl = "https://example.com/j" },
        Timed("Lunch", At(12, 30), 60, source: 1) with { Location = "Café am See" },
        Timed("1:1", At(14), 30),
        Timed("Budget", At(16), 30),
        Timed("Standup 2", At(9, 0, 1), 15),
        Timed("Northwind", At(14, 0, 1), 60),
        Timed("Release", At(14, 30, 1), 30, source: 1),
        CalendarEvent.AllDayEvent("trip", "Mountains", Today.AddDays(3), Today.AddDays(5)),
    ];

    [Fact]
    public void S21860_an_overlap_is_booked_once()
    {
        Assert.Equal(TimeSpan.FromMinutes(180), BusyTime.Booked(Sample, Today, Zone));
        Assert.Equal(TimeSpan.FromMinutes(75), BusyTime.Booked(Sample, Today.AddDays(1), Zone));
        Assert.Equal(TimeSpan.Zero, BusyTime.Booked(Sample, Today.AddDays(3), Zone));
    }

    [Fact]
    public void S21860_a_declined_event_and_one_without_length_book_nothing()
    {
        CalendarEvent[] events = [Timed("no", At(9), 60) with { Declined = true }, Timed("point", At(12), 0)];
        Assert.Equal(TimeSpan.Zero, BusyTime.Booked(events, Today, Zone));
    }

    [Fact]
    public void S21860_a_night_event_books_each_day_its_part()
    {
        CalendarEvent[] events = [Timed("train", At(21, 40), 600)];
        Assert.Equal(TimeSpan.FromMinutes(140), BusyTime.Booked(events, Today, Zone));
        Assert.Equal(TimeSpan.FromMinutes(460), BusyTime.Booked(events, Today.AddDays(1), Zone));
    }

    [Fact]
    public void S21860_the_calendars_parts_add_up_to_the_day()
    {
        foreach (var day in new[] { Today, Today.AddDays(1) })
        {
            Assert.Equal(BusyTime.Booked(Sample, day, Zone), BusyTime.BookedBySource(Sample, day, Zone).Aggregate(TimeSpan.Zero, (s, t) => s + t.Time));
        }

        Assert.Equal([(0, TimeSpan.FromMinutes(120)), (1, TimeSpan.FromMinutes(60))], BusyTime.BookedBySource(Sample, Today, Zone));
    }

    [Fact]
    public void S21861_gaps_stand_between_events_and_only_those_to_come()
    {
        Assert.Equal([45.0, 30, 90], BusyTime.Gaps(Sample, Today, Now, Zone).Select(g => g.Length.TotalMinutes));
        Assert.Equal([30.0, 90], BusyTime.Gaps(Sample, Today, At(12), Zone).Select(g => g.Length.TotalMinutes));
        Assert.Equal([285.0], BusyTime.Gaps(Sample, Today.AddDays(1), Now, Zone).Select(g => g.Length.TotalMinutes));
        Assert.Empty(BusyTime.Gaps([Timed("a", At(13), 30), Timed("b", At(13, 59), 30)], Today, Now, Zone));
    }

    [Fact]
    public void S21861_free_until_the_next_start_and_not_while_one_runs()
    {
        Assert.Equal(At(11), BusyTime.FreeUntil(Sample, Now, Zone));
        Assert.Null(BusyTime.FreeUntil(Sample, At(11, 20), Zone));
        Assert.Null(BusyTime.FreeUntil(Sample, At(17), Zone));
        Assert.Equal(At(16, 30), BusyTime.DoneAt(Sample, Today, Zone));
        Assert.Null(BusyTime.DoneAt(Sample, Today.AddDays(2), Zone));
    }

    [Fact]
    public void S21862_what_is_left_counts_a_running_event_with_its_rest()
    {
        Assert.Equal(new TimeLeft(4, TimeSpan.FromMinutes(165)), BusyTime.Left(Sample, Today, Today, Now, Zone));
        Assert.Equal(new TimeLeft(4, TimeSpan.FromMinutes(145)), BusyTime.Left(Sample, Today, Today, At(11, 20), Zone));
        Assert.Equal(new TimeLeft(7, TimeSpan.FromMinutes(240)), BusyTime.Left(Sample, Today.AddDays(-3), Today.AddDays(3), Now, Zone));
        Assert.Equal(default, BusyTime.Left(Sample, Today.AddDays(-3), Today.AddDays(-1), Now, Zone));
        Assert.Equal("Standup 2", BusyTime.First(Sample, Today.AddDays(1), Zone)?.Subject);
    }

    [Fact]
    public void S21863_only_the_later_of_two_says_the_overlap()
    {
        var overlap = Assert.Single(BusyTime.Overlaps(Sample));
        Assert.Equal(("Release", "Northwind"), (overlap.Later.Subject, overlap.Earlier.Subject));
        Assert.Empty(BusyTime.Overlaps([Timed("a", At(9), 60), Timed("b", At(10), 60)]));
        Assert.Empty(BusyTime.Overlaps([Timed("a", At(9), 60) with { Declined = true }, Timed("b", At(9, 30), 60)]));
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21864_a_length_is_the_apps_one_wording(Locale locale)
    {
        foreach (var minutes in new[] { 1, 45, 60, 90, 125, 2879 })
        {
            Assert.Equal(Formatting.Duration(locale, TimeSpan.FromMinutes(minutes)), ScheduleWords.Length(locale, TimeSpan.FromMinutes(minutes)));
        }

        Assert.Equal(Formatting.Duration(locale, TimeSpan.FromMinutes(1)), ScheduleWords.Length(locale, TimeSpan.Zero));
        Assert.Equal("2 days", ScheduleWords.Length(Locale.En, TimeSpan.FromDays(2)));
    }

    [Fact]
    public void S21864_a_range_names_the_half_of_the_day_once()
    {
        string Range(Locale locale, DateTimeOffset start, int minutes) => ScheduleWords.Range(locale, Timed("x", start, minutes), Zone);
        Assert.Equal("11:00–11:45 AM", Range(Locale.En, At(11), 45));
        Assert.Equal("11:30 AM–1:00 PM", Range(Locale.En, At(11, 30), 90));
        Assert.Equal("1:00 PM–2:00 PM", Range(Locale.En, At(13), 25 * 60));
        Assert.Equal("11:00 AM", Range(Locale.En, At(11), 0));
        Assert.Equal("11:00–11:45", Range(Locale.De, At(11), 45));
        Assert.Equal("오후 3:00–3:45", Range(Locale.Ko, At(15), 45));
        Assert.Equal("오전 11:30–오후 1:00", Range(Locale.Ko, At(11, 30), 90));
    }

    [Fact]
    public void S21864_when_an_event_is()
    {
        string When(DateTimeOffset start, int minutes = 30, DateTimeOffset? now = null) => ScheduleWords.When(Locale.En, Timed("x", start, minutes), now ?? Now, Zone);
        Assert.Equal("in 18m", When(At(11)));
        Assert.Equal("in 18m", When(At(11), now: Now.AddSeconds(30)));
        Assert.Equal("now", When(At(10, 30)));
        Assert.Equal("ended", When(At(9)));
        Assert.Equal("in 5h 18m", When(At(16)));
        Assert.Equal("Tomorrow", When(At(9, 0, 1)));
        Assert.Equal("in 40m", When(At(0, 10, 1), now: At(23, 30)));
        Assert.Equal("in 3 days", ScheduleWords.Day(Locale.En, Today.AddDays(3), Today));
        Assert.Equal(LocaleFormat.Relative(Locale.De, TimeSpan.FromDays(3)), ScheduleWords.Day(Locale.De, Today.AddDays(3), Today));
        Assert.Equal("in 6 weeks", ScheduleWords.Day(Locale.En, Today.AddDays(40), Today));
        Assert.Equal("Now, 25m left", ScheduleWords.NowLeft(Locale.En, Timed("x", At(11), 45), At(11, 20)));
    }

    [Fact]
    public void S21865_the_hours_widen_to_the_events_of_every_day_shown()
    {
        Assert.Equal(new DaySpan(8, 20), DaySpan.Of(Sample, [Today, Today.AddDays(1)], Zone));
        CalendarEvent[] events = [Timed("run", At(6, 30), 30), Timed("dinner", At(19, 30, 1), 110)];
        Assert.Equal(new DaySpan(4, 20), DaySpan.Of(events, [Today], Zone));
        Assert.Equal(new DaySpan(4, 24), DaySpan.Of(events, [Today, Today.AddDays(1)], Zone));
        Assert.Equal(new DaySpan(0, 24), DaySpan.Of([Timed("train", At(21, 40), 600)], [Today, Today.AddDays(1)], Zone));
        Assert.Equal(new DaySpan(7, 16), DaySpan.Of([], [Today], Zone, new DaySpan(7, 16)));
        Assert.Equal(DaySpan.Usual, DaySpan.Of([Timed("no", At(5), 30) with { Declined = true }], [Today], Zone));
    }

    [Fact]
    public void S21866_events_stand_at_their_place_and_never_over_the_ends()
    {
        var track = DayTrack.Of(Sample, Today, DaySpan.Usual, Now, Zone, e => e.SourceIndex == 1 ? "#ff9660" : null);
        Assert.Equal(5, track.Marks.Count);
        Assert.Equal([true, false, false, false, false], track.Marks.Select(m => m.Over));
        Assert.Equal((60, 14), DayTrack.Place(track.Marks[1], 240));
        Assert.Equal((90, 19), DayTrack.Place(track.Marks[2], 240));
        Assert.Equal(2.7 / 12, track.Now!.Value, 6);
        Assert.Null(DayTrack.Of(Sample, Today.AddDays(1), DaySpan.Usual, Now, Zone, _ => null).Now);
        Assert.Null(DayTrack.Of(Sample, Today, DaySpan.Usual, At(6), Zone, _ => null).Now);
        Assert.NotNull(DayTrack.Of(Sample, Today.AddDays(3), DaySpan.Usual, Now, Zone, _ => null).AllDay);
        for (var width = 20; width <= 800; width += 13)
        {
            Assert.All(track.Marks, m =>
            {
                var (x, wide) = DayTrack.Place(m, width);
                Assert.True(x >= 0 && wide >= DayTrack.LeastMark && x + wide <= width && x == Math.Round(x));
            });
        }
    }

    [Fact]
    public void S21867_the_hours_are_the_ends_and_even_steps_between()
    {
        string[] Of(int first, int end, double width) => [.. DayTrack.Hours(new DaySpan(first, end), width, 24, Locale.De).Select(h => h.Text)];
        Assert.Equal(["08", "12", "16", "20"], Of(8, 20, 200));
        Assert.Equal(["04", "08", "12", "16", "20", "24"], Of(4, 24, 200));
        Assert.Equal(["00", "08", "16", "24"], Of(0, 24, 200));
        Assert.Equal(["08", "20"], Of(8, 20, 70));
        Assert.Empty(Of(8, 20, 40));
    }
}
