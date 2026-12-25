using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Widget.Calendar.Boards;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-23340]..[S-23344] The day calendar: the lists' rows with a column of times, lanes, gaps and the line of now.</summary>
public sealed class DayTimelineTests
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("day", TimeSpan.FromHours(1), "day", "day");
    private static readonly DateOnly Today = new(2026, 12, 23);

    private static DateTimeOffset At(double hour, int day = 23) => new DateTimeOffset(2026, 12, day, 0, 0, 0, TimeSpan.FromHours(1)).AddHours(hour);

    private static CalendarEvent Timed(string name, double from, double to, int day = 23, bool join = false, bool declined = false) => new()
    {
        Id = $"{name}-{from}", AccountId = "a", Subject = name, Start = At(from, day), End = At(to, day), Location = "Room 4", Declined = declined,
        JoinUrl = join ? "https://meet.example.com/x" : null,
    };

    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * 0.52);

    private static BoardFacts Facts(double now, params CalendarEvent[] events)
        => new(events, [new Birthday("Mia Chen", 12, 23, 1994)], new EventScope(At(now), Zone, Locale.En, _ => "#4F6BED", _ => "Work"), Wide);

    private static readonly CalendarEvent[] Day = [Timed("Lunch", 12.5, 13.5), Timed("Standup", 9, 9.25), Timed("Review", 11, 12, join: true), Timed("Vendor", 15, 16, declined: true)];

    [Fact]
    public void S23340_the_whole_days_first_then_every_event_as_it_begins_and_no_declined_one()
    {
        var day = DayTimeline.Of(Facts(10.5, Day), Today);
        Assert.Equal(["Mia Chen turns 32", "Standup", "Review", "Lunch"], day.Lines.Items.Select(i => i.Title));
        Assert.All(day.Lines.Items, i => Assert.NotNull(i.Event!.Track));
        Assert.Equal(2, day.Next);
        Assert.Empty(DayTimeline.Of(Facts(10.5) with { Birthdays = [] }, Today).Lines.Items);
        Assert.Equal("Review", DayTimeline.Only(Facts(10.5, Day), Today).Next!.Subject);
    }

    [Fact]
    public void S23341_the_line_of_now_stands_over_what_comes_next_while_nothing_runs()
    {
        string[] Lines(double now) => [.. DayTimeline.Of(Facts(now, Day), Today).Lines.Items.Select(i => i.Now)];
        Assert.Equal(["", "", "10:30 AM", ""], Lines(10.5));
        Assert.Equal(["", "8:00 AM", "", ""], Lines(8));
        Assert.Equal(["", "", "", ""], Lines(11.5)); // the review runs: the mark is on its bar
        Assert.Equal(["", "", "", ""], Lines(20));
        Assert.All(DayTimeline.Of(Facts(10.5, Timed("Trip", 9, 10, day: 24)), Today.AddDays(1)).Lines.Items, i => Assert.Empty(i.Now));

        var running = DayTimeline.Of(Facts(11.5, Day), Today);
        Assert.Equal([null, null, 0.5, null], running.Lines.Items.Select(i => i.Event!.Track!.Now));
        Assert.Equal(2, running.Next);
        Assert.Equal(-1, DayTimeline.Of(Facts(20, Day), Today).Next);
    }

    [Fact]
    public void S23341_a_longer_gap_is_said_and_the_one_now_is_in_is_the_line_of_now()
    {
        Assert.Equal(["", "", "30m free", ""], DayTimeline.Of(Facts(10.5, Day), Today).Lines.Items.Select(i => i.After));
        Assert.Equal(["", "1h 45m free", "30m free", ""], DayTimeline.Of(Facts(8, Day), Today).Lines.Items.Select(i => i.After));
    }

    [Fact]
    public void S23342_what_overlaps_stands_in_lanes_and_a_longer_events_bar_goes_on_beside_the_next()
    {
        var tracks = DayTimeline.Of(Facts(8, Timed("Long", 9, 12), Timed("Short", 10, 10.5), Timed("Late", 11, 13), Timed("After", 13, 14)) with { Birthdays = [] }, Today).Lines.Items.Select(i => i.Event!.Track!).ToList();
        Assert.Equal([0, 1, 1, 0], tracks.Select(t => t.Lane));
        Assert.Equal([true, false, false, false], tracks.Select(t => t.GoesOn));
        Assert.Equal(new EventBeside(0, "#4F6BED", false, 1, true), Assert.Single(tracks[1].Beside!));
        Assert.Equal(new EventBeside(0, "#4F6BED", false, 0.5, false), Assert.Single(tracks[2].Beside!)); // it ends in the middle of the late one
        Assert.Empty(tracks[3].Beside!);
    }

    [Fact]
    public void S23342_a_row_keeps_the_lists_height_and_type_and_no_part_stands_on_another()
    {
        foreach (var now in new[] { 8, 10.5, 11.5, 20 })
        {
            var rows = DayTimeline.Of(Facts(now, [.. Day, Timed("A very long review of everything there is", 11.25, 14, join: true), Timed("Third", 11.5, 12)]), Today).Lines.Items.Select(i => i.Event!).ToList();
            for (var width = 100; width <= 700; width += 20)
            {
                foreach (var row in rows)
                {
                    var entry = EventEntryLayout.Of(row, width, EventEntryLayout.Tall, Locale.En, Wide);
                    var plain = EventEntryLayout.Of(row with { Track = null }, width, EventEntryLayout.Tall, Locale.En, Wide);
                    Assert.Equal(plain.Name.Step, entry.Name.Step);
                    Assert.Equal((plain.Bar.Box.Width, FamilyType.Caption), (entry.Bar.Box.Width, entry.When?.Step ?? FamilyType.Caption));
                    Assert.Empty(plain.Times);
                    Assert.Null(plain.Join);

                    var name = entry.Name.Box;
                    Assert.True(name.Width >= 24, $"{width}: {name}");
                    foreach (var time in entry.Times)
                    {
                        Assert.True(Wide(time.Text, time.Step) <= time.Box.Width && time.Box.X >= EventEntryLayout.Side(width), $"{width}: {time.Text}");
                        Assert.True(time.Box.X + time.Box.Width < entry.Bar.Box.X - FamilySpace.S1);
                    }

                    Assert.All(entry.Beside.Append(entry.Bar), b => Assert.True(b.Box.X + b.Box.Width < name.X && b.Box.Y >= 0 && b.Box.Y + b.Box.Height <= EventEntryLayout.Tall));
                    Assert.True(entry.Join is not { } join || (name.X + name.Width < join.X && join.X + join.Width <= width - EventEntryLayout.Side(width)));
                }
            }
        }
    }

    [Fact]
    public void S23342_the_times_say_the_half_of_the_day_only_where_the_name_keeps_its_room_and_a_whole_day_always_says_it_is_one()
    {
        var rows = DayTimeline.Of(Facts(8, Day), Today).Lines.Items.Select(i => i.Event!).ToList();
        string[] Said(int index, double width)
        {
            var entry = EventEntryLayout.Of(rows[index], width, EventEntryLayout.Tall, Locale.En, Wide);
            return [.. entry.Times.Select(t => t.Text), entry.When?.Text ?? string.Empty];
        }

        Assert.Equal(["9:00 AM", "9:15 AM", "15m · Room 4"], Said(1, 300));
        Assert.Equal(["9:00", "9:15", "15m"], Said(1, 150));
        Assert.Equal(["9:00 AM"], Said(1, 110));
        foreach (var width in new[] { 100.0, 150, 300 })
        {
            Assert.Contains("all day", Said(0, width));
        }
    }
}
