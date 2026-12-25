using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Sdk.Schedule;
using Xunit;

namespace Themia.Widget.Meeting.Tests;

/// <summary>[S-22940] What the Next meeting says of its meeting, and nothing the event does not hold.</summary>
public sealed class MeetingWordsTests
{
    private static readonly DateTimeOffset Today = new(2026, 12, 23, 0, 0, 0, TimeSpan.Zero);

    internal static readonly CalendarEvent Review = new()
    {
        Id = "review",
        Subject = "Design review",
        Start = Today.AddHours(11),
        End = Today.AddHours(11).AddMinutes(45),
        AccountId = "a",
        Location = "Room 4.12 · Microsoft Teams",
        Organizer = "Ana Silva",
        JoinUrl = "https://teams.microsoft.com/l/meetup-join/x",
    };

    internal static MeetingSays Of(CalendarEvent meeting, double hour, MeetingConfig? config = null, Locale locale = Locale.En)
        => MeetingWords.Of(meeting, config ?? new MeetingConfig(), new EventScope(Today.AddHours(hour), TimeZoneInfo.Utc, locale, _ => null, _ => null));

    [Fact]
    public void S22940_a_coming_meeting_says_how_long_until_it_when_and_where()
    {
        var says = Of(Review, 10.7);
        Assert.Equal(("Design review", "in 18m", "18m", "11:00 AM"), (says.Name, says.Until, says.Brief, says.Start));
        Assert.Equal(["11:00–11:45 AM", "11:00 AM"], says.Times);
        Assert.Equal(["Room 4.12 · Microsoft Teams", "Room 4.12"], says.Places);
        Assert.True(says.Joins);
    }

    [Fact]
    public void S22940_one_under_way_says_what_is_left_and_one_on_a_later_day_names_it()
    {
        Assert.Equal(("25m left", "25m"), (Of(Review, 11 + (20 / 60d)).Until, Of(Review, 11 + (20 / 60d)).Brief));

        // Tomorrow is said by the time until it, a later day before its time.
        Assert.Equal(("Tomorrow", "11:00 AM"), (Of(Review, -10).Until, Of(Review, -10).Start));
        var later = Of(Review, -100);
        Assert.Equal("Wed, Dec 23, 11:00 AM", later.Start);
        Assert.Equal("Wed", later.Brief);
        Assert.StartsWith("Wed, Dec 23, 11:00", later.Times[0], StringComparison.Ordinal);
    }

    [Fact]
    public void S22940_what_the_event_does_not_hold_or_the_user_left_out_is_not_said()
    {
        Assert.Empty(Of(Review, 10, new MeetingConfig { HiddenDetails = [MeetingDetail.Place] }).Places);
        var bare = Of(Review with { Subject = " ", Location = null, JoinUrl = null }, 10);
        Assert.Equal(("No title", 0, false), (bare.Name.Trim('(', ')'), bare.Places.Count, bare.Joins));
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S22940_the_time_until_it_is_held_at_its_widest_so_nothing_moves_with_the_minutes(Locale locale)
    {
        foreach (var (from, to) in new[] { (1.5, 10.0), (10.05, 10.98), (11, 11.7) })
        {
            var held = new HashSet<string>();
            for (var hour = from; hour < to; hour += 1 / 60d)
            {
                var says = Of(Review, hour, locale: locale);
                held.Add(says.Held);
                Assert.True(says.Until.Length <= says.Held.Length, $"{says.Until} in {says.Held}");
            }

            Assert.Single(held);
        }
    }

    [Fact]
    public void S22940_join_is_near_from_five_minutes_before_the_start_to_the_end_and_never_without_a_link()
    {
        Assert.Equal((true, false), (MeetingWords.Joins(Review, Today.AddHours(10.7)), MeetingWords.Near(Review, Today.AddHours(10.7))));
        Assert.True(MeetingWords.Near(Review, Today.AddHours(10).AddMinutes(55)));
        Assert.True(MeetingWords.Near(Review, Today.AddHours(11.5)));
        Assert.Equal((false, false), (MeetingWords.Joins(Review, Review.End), MeetingWords.Near(Review, Review.End)));
        Assert.False(MeetingWords.Joins(Review with { JoinUrl = null }, Today.AddHours(10)));
    }
}
