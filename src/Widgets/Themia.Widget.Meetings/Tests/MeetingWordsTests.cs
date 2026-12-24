using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Sdk.Schedule;
using Xunit;

namespace Themia.Widget.Meetings.Tests;

/// <summary>[S-21910]..[S-21915] What a Meeting's card says of its meeting: when, what comes after it, the days round it, and nothing the event does not hold.</summary>
public sealed class MeetingWordsTests
{
    private static readonly DateTimeOffset Today = new(2026, 12, 23, 0, 0, 0, TimeSpan.Zero);

    private static CalendarEvent At(string subject, double hour, double minutes, string? place = null, string? who = null, bool joins = false) => new()
    {
        Id = subject,
        Subject = subject,
        Start = Today.AddHours(hour),
        End = Today.AddHours(hour).AddMinutes(minutes),
        AccountId = "a",
        Location = place,
        Organizer = who,
        JoinUrl = joins ? "https://teams.microsoft.com/l/meetup-join/x" : null,
    };

    private static readonly CalendarEvent Review = At("Design review", 11, 45, "Room 4.12 · Microsoft Teams", "Ana Silva", joins: true);

    private static readonly CalendarEvent[] Day =
    [
        At("Standup", 9, 15),
        Review,
        At("Lunch with Lena", 12.5, 60),
        At("1:1 with Sam", 14, 30),
        At("Budget", 16, 30, joins: true),
        At("Standup tomorrow", 33, 15),
        At("Status call", 38, 60),
    ];

    private static EventScope Scope(double hour, double minutes = 0) => new(Today.AddHours(hour).AddMinutes(minutes), TimeZoneInfo.Utc, Locale.En, _ => null, _ => null);

    private static MeetingSaid Of(CalendarEvent meeting, EventScope scope, CalendarEvent[]? events = null, MeetingConfig? config = null)
        => MeetingWords.Of(meeting, events ?? Day, config ?? new MeetingConfig(), scope, (40, 24), 34, MeetingWords.Then(meeting, events ?? Day, scope), stale: false);

    private static string[] Said(Themia.Sdk.Cards.FactRow row) => [.. row.Values.Select(v => v.Text)];

    [Fact]
    public void S21910_a_coming_meeting_says_how_long_until_it_its_place_who_with_and_what_comes_after()
    {
        var said = Of(Review, Scope(10, 42));
        Assert.Equal(("In 18m", "Design review", (40.0, 24.0), (double?)null), (said.When.Text, said.Name, said.Join, said.Run));
        Assert.Equal(["in 18m", "18m", "18′"], said.Short.Select(v => v.Text));
        Assert.Equal(said.Start, said.Spans[^1].Text);
        Assert.Equal(["Room 4.12 · Microsoft Teams", "Room 4.12"], said.Places);
        Assert.Equal(("With", "After"), (said.Who!.Name, said.After!.Name));
        Assert.Equal(["Ana Silva"], Said(said.Who));
        Assert.Equal(["45m free, then Lunch with Lena", $"45m free, then {ScheduleWords.Clock(Locale.En, Day[2].Start, TimeZoneInfo.Utc)}", "45m free"], Said(said.After));

        // Beside the meetings after it, which name Lunch themselves, the free time alone.
        Assert.Equal(["45m free"], Said(said.Free!));
    }

    [Fact]
    public void S21910_one_under_way_says_what_is_left_of_it_and_how_far_it_has_run()
    {
        var said = Of(Review, Scope(11, 15));
        Assert.Equal(("Now", "Now", 1 / 3.0), (said.When.Text, said.Start, said.Run!.Value));
        Assert.StartsWith("30m left · ends ", said.Spans[0].Text, StringComparison.Ordinal);
        Assert.Equal(["30m left", "30m", "30′"], said.Short.Select(v => v.Text));
    }

    [Fact]
    public void S21910_what_the_event_does_not_hold_or_the_user_left_out_is_not_said()
    {
        var lunch = Of(Day[2], Scope(12));
        Assert.Empty(lunch.Places);
        Assert.Null(lunch.Who);
        Assert.NotNull(lunch.After);
        Assert.Equal((0.0, 0.0), lunch.Join);

        var bare = Of(Review, Scope(10, 42), config: new MeetingConfig { HiddenDetails = [MeetingDetail.Place, MeetingDetail.Organizer] });
        Assert.Empty(bare.Places);
        Assert.Null(bare.Who);
    }

    [Fact]
    public void S21910_one_on_another_day_is_named_by_its_day_and_never_by_a_bare_number()
    {
        var tomorrow = Of(Day[5], Scope(20));
        Assert.Equal(new Held("Tomorrow"), tomorrow.When);
        Assert.Equal(["Tomorrow", "Thu"], tomorrow.Short.Select(v => v.Text));

        var later = At("Retro", 24 * 3 + 15, 60);
        var said = Of(later, Scope(20), [later]);
        Assert.Equal("In 3 days", said.When.Text);
        Assert.Contains("Dec 26", said.Spans[0].Text, StringComparison.Ordinal);
        Assert.Null(said.After);
    }

    [Fact]
    public void S21914_the_free_time_after_it_is_said_from_half_an_hour_and_not_while_something_else_still_runs()
    {
        Assert.Equal(["nothing more today"], Said(Of(Day[4], Scope(15, 50)).After!));

        var close = At("Close", 12, 30);
        Assert.StartsWith("then Close", Said(Of(Review, Scope(10, 42), [Review, close]).After!)[0], StringComparison.Ordinal);

        // A block over it runs to 12:15: no 45 minutes are free.
        var block = At("Focus block", 10.5, 105);
        Assert.StartsWith("then Lunch", Said(Of(Review, Scope(10, 42), [block, Review, Day[2]]).After!)[0], StringComparison.Ordinal);
    }

    [Fact]
    public void S21915_today_says_when_it_is_done_and_the_heading_beside_it_how_many()
    {
        Assert.StartsWith("done at ", Said(Of(Review, Scope(10, 42)).Days.Single())[0], StringComparison.Ordinal);
        Assert.Empty(Of(Day[4], Scope(15, 50)).Days);
        Assert.Empty(Of(Day[5], Scope(20)).Days);
    }

    [Fact]
    public void S21900_the_words_that_run_say_the_widest_they_get()
    {
        // The same whatever the clock says, so no part of the card follows it.
        Assert.Equal(Of(Review, Scope(10, 42)).When.Widest, Of(Review, Scope(8, 1)).When.Widest);
        Assert.Equal("In 23h 59m", Of(Review, Scope(10, 42)).When.Widest);
        Assert.Equal(["in 23h 59m", "23h 59m", "59′"], Of(Review, Scope(10, 42)).ShortHeld);
        Assert.StartsWith("23h 59m left · ends ", Of(Review, Scope(11, 15)).Spans[0].Widest, StringComparison.Ordinal);
    }

    [Fact]
    public void S21911_then_holds_the_meetings_after_it_with_the_later_days_under_their_headings()
    {
        var scope = Scope(10, 42);
        var then = MeetingWords.Then(Review, Day, scope);
        Assert.Equal(["Lunch with Lena", "1:1 with Sam", "Budget", "Tomorrow", "Standup tomorrow", "Status call"], then.Select(l => l.Row?.Name ?? l.Text));
        Assert.Equal("3 more today", MeetingWords.MoreToday(then, scope));
        Assert.Empty(MeetingWords.Then(Day[6], Day, scope));
    }

    [Fact]
    public void S21912_only_whole_rows_stand_and_a_day_is_never_named_over_nothing()
    {
        var then = MeetingWords.Then(Review, Day, Scope(10, 42)).Select(l => l.IsItem).ToList();
        Assert.Equal(0, MeetingWords.Whole(then, 29, 30));
        Assert.Equal(1, MeetingWords.Whole(then, 59, 30));
        Assert.Equal(3, MeetingWords.Whole(then, 149, 30));
        Assert.Equal(5, MeetingWords.Whole(then, 150, 30));
        Assert.Equal(6, MeetingWords.Whole(then, 1000, 30));
    }

    [Fact]
    public void S21910_join_is_near_from_five_minutes_before_the_start_to_the_end_and_never_without_a_link()
    {
        Assert.Equal((true, false), (MeetingWords.Joins(Review, Today.AddHours(10.7)), MeetingWords.Near(Review, Today.AddHours(10.7))));
        Assert.True(MeetingWords.Near(Review, Today.AddHours(10).AddMinutes(55)));
        Assert.True(MeetingWords.Near(Review, Today.AddHours(11.5)));
        Assert.Equal((false, false), (MeetingWords.Joins(Review, Review.End), MeetingWords.Near(Review, Review.End)));
        Assert.False(MeetingWords.Joins(Day[2], Today.AddHours(10)));
    }
}
