using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-24640]..[S-24648] The month laid in both layouts, in every room from the least to 1000 by 800.</summary>
public sealed class MonthGridTests
{
    private static readonly DateOnly December = new(2026, 12, 1);

    /// <summary>Six weeks from Sunday, and four from Monday.</summary>
    private static readonly DateOnly August = new(2026, 8, 1), February = new(2027, 2, 1);

    private static DateTimeOffset At(DateOnly day, int hour) => new(day.ToDateTime(new TimeOnly(hour, 0)), TimeSpan.Zero);

    private static CalendarEvent Timed(string name, DateOnly day, int hour, int hours = 1, int calendar = 0, bool declined = false)
        => new() { Id = name + day, Subject = name, Start = At(day, hour), End = At(day, hour).AddHours(hours), SourceIndex = calendar, Declined = declined };

    private static CalendarEvent Whole(string name, DateOnly first, int days, int calendar = 0) => CalendarEvent.AllDayEvent(name, name, first, first.AddDays(days)) with { SourceIndex = calendar };

    private static DateOnly Day(int day) => new(2026, 12, day);

    private static MonthGrid Of(MonthLook look, double width, double height, IReadOnlyList<CalendarEvent>? events = null, DateOnly? month = null, double scale = 1, WeekStartDay start = WeekStartDay.Sunday, IReadOnlyList<Birthday>? birthdays = null)
        => MonthGrid.Of(look, new MonthFacts(month ?? December, start, events ?? [], birthdays ?? [], At(Day(16), 12), TimeZoneInfo.Utc,
            (item, _) => item.Event?.Subject ?? item.Birthday!.Name, (text, step) => text.Length * step.FontSize * 0.55), new GraphBox(0, 0, width, height), scale);

    private static MonthDay On(MonthGrid grid, int day) => grid.Days.Single(d => d.Date == Day(day));

    /// <summary>Every day with <paramref name="each"/> events of their own names, a trip over a week's end and another on two of its days.</summary>
    private static List<CalendarEvent> Full(DateOnly month, int each = 5)
        => [.. from d in Enumerable.Range(0, 31) from i in Enumerable.Range(0, each) select Timed($"Event {d} number {i}", month.AddDays(d), 8 + i, calendar: i % 4),
            Whole("Trip", month.AddDays(8), 6, 1), Whole("Closed", month.AddDays(9), 2, 2)];

    private static IEnumerable<(double Width, double Height)> Rooms()
        => from w in Enumerable.Range(12, 89) from h in Enumerable.Range(12, 69) where w % 3 == 0 && h % 3 == 0 select (w * 10.0, h * 10.0);

    public static TheoryData<MonthLook> Looks => [MonthLook.Numbers, MonthLook.Wall];

    private static bool Meet(GraphBox a, GraphBox b) => a.X + 0.01 < b.X + b.Width && b.X + 0.01 < a.X + a.Width && a.Y + 0.01 < b.Y + b.Height && b.Y + 0.01 < a.Y + a.Height;

    /// <summary>What a line keeps under its figures: a mark may stand there.</summary>
    private const double Descent = 4;

    private static bool Inside(GraphBox a, GraphBox room, double by = 0.01) => a.X >= room.X - by && a.Y >= room.Y - by && a.X + a.Width <= room.X + room.Width + by && a.Y + a.Height <= room.Y + room.Height + by;

    [Theory]
    [MemberData(nameof(Looks))]
    public void S24640_the_weeks_fill_the_room_and_every_day_has_the_same_cell(MonthLook look)
    {
        foreach (var (month, start, weeks) in new[] { (December, WeekStartDay.Sunday, 5), (August, WeekStartDay.Sunday, 6), (February, WeekStartDay.Monday, 4) })
        {
            foreach (var (width, height) in Rooms())
            {
                var grid = Of(look, width, height, month: month, start: start);
                Assert.Equal(weeks * 7, grid.Days.Count);
                Assert.Equal(7, grid.Letters.Count);
                var (first, last) = (grid.Days[0], grid.Days[^1]);
                Assert.InRange(grid.Days.Max(d => d.Cell.Width) - grid.Days.Min(d => d.Cell.Width), 0, 1);
                Assert.InRange(grid.Days.Max(d => d.Cell.Height) - grid.Days.Min(d => d.Cell.Height), 0, 1);
                Assert.True(first.Cell.Y <= FamilyType.Caption.LineHeight + 5 && last.Cell.Y + last.Cell.Height >= height - 9, $"{width} x {height}");
                Assert.All(grid.Days, d => Assert.True(Inside(d.Cell, new GraphBox(0, 0, width, height)), $"{width} x {height}: {d.Cell}"));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void S24640_a_full_month_stands_whole_with_nothing_on_anything_else(MonthLook look)
    {
        foreach (var month in new[] { December, August })
        {
            var events = Full(month);
            foreach (var (width, height) in Rooms())
            {
                var grid = Of(look, width, height, events, month, birthdays: [new Birthday("Ana", 12, 17, null)]);
                var at = $"{width} x {height}";
                foreach (var day in grid.Days)
                {
                    var marks = day.Dots.Select(d => d.Box).Concat(day.Names.Select(n => n.Box)).ToList();
                    Assert.All(marks, m => Assert.True(Inside(m, day.Cell, 1), $"{at} {day.Date}: {m} in {day.Cell}"));
                    Assert.All(marks, m => Assert.False(Meet(m, day.Number with { Height = day.Number.Height - Descent }), $"{at} {day.Date}: {m} on its number"));
                    Assert.True(marks.Zip(marks.Skip(1)).All(p => !Meet(p.First, p.Second)), $"{at} {day.Date}");
                    Assert.True(Inside(day.Disc, day.Cell, 1.5), $"{at} {day.Date}: {day.Disc} in {day.Cell}");
                    if (look == MonthLook.Wall)
                    {
                        Assert.All(marks, m => Assert.DoesNotContain(grid.Spans, s => Meet(m, s.Box)));
                    }
                }

                Assert.All(grid.Spans.Where(s => s.Look is MonthSpanLook.Named or MonthSpanLook.Slim), s => Assert.DoesNotContain(grid.Spans, o => o != s && Meet(o.Box, s.Box)));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void S24641_paging_changes_neither_the_type_nor_what_a_cell_says(MonthLook look)
    {
        foreach (var (width, height) in Rooms())
        {
            var (five, six, four) = (Of(look, width, height, Full(December)), Of(look, width, height, Full(August), August), Of(look, width, height, Full(February), February, start: WeekStartDay.Monday));
            Assert.Equal((five.Step, five.Weekdays, five.Tight), (six.Step, six.Weekdays, six.Tight));
            Assert.Equal((five.Step, five.Weekdays, five.Tight), (four.Step, four.Weekdays, four.Tight));
            Assert.Equal(five.Days.Any(d => d.Names.Count > 0), six.Days.Any(d => d.Names.Count > 0));
        }
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void S24641_a_larger_month_never_has_smaller_numbers_or_shorter_weekdays(MonthLook look)
    {
        foreach (var (width, height) in Rooms())
        {
            var grid = Of(look, width, height);
            foreach (var larger in new[] { Of(look, width + 30, height), Of(look, width, height + 30) })
            {
                Assert.True(larger.Step.FontSize >= grid.Step.FontSize && larger.Weekdays >= grid.Weekdays, $"{width} x {height}");
            }
        }
    }

    [Fact]
    public void S24641_lines_and_circles_stand_on_whole_pixels()
    {
        foreach (var scale in new[] { 1, 1.25, 1.5, 2 })
        {
            foreach (var look in new[] { MonthLook.Numbers, MonthLook.Wall })
            {
                var grid = Of(look, 463, 407, scale: scale);
                Assert.All(grid.Lines.Where(l => l.Width > l.Height), l => Assert.Equal(Math.Round(l.Y * scale), l.Y * scale, 6));
                Assert.All(grid.Days, d => Assert.Equal(Math.Round(d.Disc.X * scale), d.Disc.X * scale, 6));
                Assert.All(grid.Days, d => Assert.Equal(d.Disc.Width, d.Disc.Height));
            }
        }
    }

    // ---- the numbers -------------------------------------------------------------------------------------

    [Fact]
    public void S24642_a_day_has_one_dot_a_calendar_and_three_at_most()
    {
        var grid = Of(MonthLook.Numbers, 300, 260, [Timed("a", Day(3), 9), Timed("b", Day(3), 10), Timed("c", Day(3), 11, calendar: 1), Timed("no", Day(4), 9, declined: true),
            .. Enumerable.Range(0, 5).Select(c => Timed("m", Day(5), 9 + c, calendar: c))], birthdays: [new Birthday("Ana", 12, 3, null), new Birthday("Ben", 12, 5, null)]);

        Assert.Equal([2, 1, 1], On(grid, 3).Dots.Select(d => d.Stands));
        Assert.True(On(grid, 3).Dots[2].Item.IsBirthday);
        Assert.Empty(On(grid, 4).Dots);
        Assert.Equal([0, 1, 2], On(grid, 5).Dots.Select(d => d.Item.Event!.SourceIndex));
        Assert.All(grid.Days, d => Assert.Empty(d.Names));

        // They stand under the middle of the number.
        var (dots, disc) = (On(grid, 3).Dots, On(grid, 3).Disc);
        Assert.Equal(disc.X + (disc.Width / 2), (dots[0].Box.X + dots[^1].Box.X + dots[^1].Box.Width) / 2, 6);
    }

    [Fact]
    public void S24642_the_numbers_grow_twice_with_the_card_and_are_regular()
    {
        TypeStep Step(double width, double height) => Of(MonthLook.Numbers, width, height).Step;
        Assert.Equal((FamilyType.Caption.FontSize, FamilyType.Body.FontSize, FamilyType.Title.FontSize), (Step(200, 164).FontSize, Step(300, 264).FontSize, Step(770, 524).FontSize));
        Assert.All(new[] { Step(200, 164), Step(300, 264), Step(770, 524) }, s => Assert.False(s.SemiBold));
    }

    [Fact]
    public void S24643_a_trip_goes_on_over_a_weeks_end_and_ends_with_the_month()
    {
        // Thursday the 17th to Monday the 21st, and one from the 30th into January.
        var trip = Whole("Trip", Day(17), 5);
        var grid = Of(MonthLook.Numbers, 300, 260, [trip, Whole("New year", Day(30), 6)]);
        var (first, second) = (grid.Spans.First(s => s.Event == trip), grid.Spans.Last(s => s.Event == trip));
        Assert.Equal((Day(17), Day(19), true, false), (first.First, first.Last, first.Starts, first.Ends));
        Assert.Equal((Day(20), Day(21), false, true), (second.First, second.Last, second.Starts, second.Ends));

        // It reaches the week's end there and goes round the numbers where it begins and ends.
        Assert.Equal(On(grid, 17).Disc.X, first.Box.X);
        Assert.Equal(On(grid, 19).Cell.X + On(grid, 19).Cell.Width, first.Box.X + first.Box.Width, 6);
        Assert.Equal(On(grid, 20).Cell.X, second.Box.X);
        Assert.Equal(On(grid, 21).Disc.X + On(grid, 21).Disc.Width, second.Box.X + second.Box.Width, 6);

        var last = Assert.Single(grid.Spans, s => s.Event.Subject == "New year");
        Assert.Equal((Day(30), Day(31), true, false), (last.First, last.Last, last.Starts, last.Ends));
    }

    [Fact]
    public void S24643_two_trips_on_one_day_are_both_seen_and_a_third_is_its_dot()
    {
        var grid = Of(MonthLook.Numbers, 300, 260, [Whole("One", Day(7), 5), Whole("Two", Day(8), 2, 1), Whole("Three", Day(8), 2, 2), Timed("Standup", Day(9), 9)]);
        Assert.Equal([MonthSpanLook.Soft, MonthSpanLook.Outline], grid.Spans.Select(s => s.Look));
        Assert.Equal(["One", "Three"], grid.Spans.Select(s => s.Event.Subject));
        Assert.Equal([0, 1], On(grid, 9).Dots.Select(d => d.Item.Event!.SourceIndex));
        Assert.Empty(On(grid, 7).Dots);
    }

    [Fact]
    public void S24643_a_night_train_is_no_trip_and_a_day_and_a_half_is()
    {
        Assert.False(MonthGrid.IsTrip(Timed("train", Day(7), 22, hours: 9), TimeZoneInfo.Utc));
        Assert.True(MonthGrid.IsTrip(Timed("hike", Day(7), 8, hours: 36), TimeZoneInfo.Utc));
        Assert.False(MonthGrid.IsTrip(Whole("holiday", Day(7), 1), TimeZoneInfo.Utc));
        Assert.True(MonthGrid.IsTrip(Whole("trip", Day(7), 2), TimeZoneInfo.Utc));
        Assert.False(MonthGrid.IsTrip(Whole("trip", Day(7), 2) with { Declined = true }, TimeZoneInfo.Utc));
    }

    // ---- the wall calendar -------------------------------------------------------------------------------

    [Fact]
    public void S24645_the_grid_has_a_line_over_every_week_and_between_two_days_but_none_through_a_trip()
    {
        var plain = Of(MonthLook.Wall, 770, 524);
        Assert.Equal((5, 6), (plain.Lines.Count(l => l.Width > l.Height), plain.Lines.Count(l => l.Height > l.Width)));

        var trip = Of(MonthLook.Wall, 770, 524, [Whole("Trip", Day(14), 3), Timed("Standup", Day(15), 9)]);
        Assert.Equal(8, trip.Lines.Count(l => l.Height > l.Width));
        var bar = Assert.Single(trip.Spans).Box;
        Assert.All(trip.Lines, l => Assert.False(Meet(l, bar)));
    }

    [Fact]
    public void S24646_events_stand_by_name_where_a_cell_holds_them_and_as_marks_where_not()
    {
        var events = Full(December, 2);
        foreach (var (width, height, named) in new[] { (200.0, 164.0, false), (300, 264, false), (460, 364, true), (770, 524, true), (1000, 664, true) })
        {
            var grid = Of(MonthLook.Wall, width, height, events);
            Assert.Equal(named, On(grid, 3).Names.Count == 2);
            Assert.Equal(named ? 0 : 2, On(grid, 3).Dots.Count);
            Assert.All(grid.Spans, s => Assert.Equal(named ? MonthSpanLook.Named : MonthSpanLook.Slim, s.Look));
        }
    }

    [Fact]
    public void S24646_every_event_of_a_day_stands_or_is_counted()
    {
        for (var each = 0; each < 9; each++)
        {
            var events = Full(December, each);
            foreach (var (width, height) in new[] { (460.0, 364.0), (770, 524), (1000, 764) })
            {
                var grid = Of(MonthLook.Wall, width, height, events);
                foreach (var day in grid.Days.Where(d => d.Own))
                {
                    var bars = grid.Spans.Count(s => s.First <= day.Date && s.Last >= day.Date);
                    Assert.Equal(CalendarRules.DayItems(events, [], day.Date, TimeZoneInfo.Utc).Count, bars + day.Names.Count + day.Rest);
                }
            }
        }
    }

    [Fact]
    public void S24646_what_was_declined_gives_way_first_then_what_is_over_today_then_what_repeats()
    {
        // The 16th at noon, in cells of three lines.
        List<CalendarEvent> events = [.. Enumerable.Range(14, 5).Select(d => Timed("Standup", Day(d), 13)), Timed("Over", Day(16), 8), Timed("Never", Day(16), 14, declined: true), Timed("A", Day(16), 15), Timed("B", Day(16), 16)];
        string Names() => string.Join(" ", On(Of(MonthLook.Wall, 460, 364, events), 16).Names.Select(n => n.Text));
        Assert.Equal("Standup A B", Names());
        events.Add(Timed("C", Day(16), 17));
        Assert.Equal("A B C", Names());
        Assert.Equal(3, On(Of(MonthLook.Wall, 460, 364, events), 16).Rest);
    }

    [Fact]
    public void S24646_names_give_way_by_rank_in_the_days_order_and_take_a_second_line_only_where_all_stand()
    {
        Assert.Equal([(1, 1), (2, 1)], MonthLines.Kept([(1, 1), (1, 0), (2, 0)], 2));
        Assert.Equal([(0, 1), (1, 1), (2, 1)], MonthLines.Kept([(1, 1), (1, 0), (2, 0)], 3));
        Assert.Equal([(0, 1), (1, 1), (2, 2)], MonthLines.Kept([(1, 1), (1, 0), (2, 0)], 4));
        Assert.Equal([(1, 1)], MonthLines.Kept([(1, 3), (1, 0), (1, 1)], 1));
        Assert.Empty(MonthLines.Kept([(1, 0)], 0));
        Assert.Empty(MonthLines.Kept([], 3));
    }

    [Fact]
    public void S24646_what_repeats_is_the_same_name_at_the_same_time_on_most_of_the_weeks_days()
    {
        var events = Enumerable.Range(20, 4).Select(d => Timed("Standup", Day(d), 9))
            .Concat(Enumerable.Range(0, 4).Select(d => Timed("Review", Day(20 + d), 9 + d)))
            .Concat(Enumerable.Range(20, 3).Select(d => Timed("Gym", Day(d), 18)));
        Assert.Equal(["Standup"], MonthLines.Repeated(events, Day(20), TimeZoneInfo.Utc));
    }

    [Fact]
    public void S24647_a_trip_with_no_lane_left_is_a_dot_of_its_day()
    {
        // Cells of two lanes: with more trips than those, one lane is the days' dots.
        var grid = Of(MonthLook.Wall, 300, 264, [Whole("One", Day(7), 3), Whole("Two", Day(7), 3, 1), Whole("Three", Day(7), 3, 2), Whole("Four", Day(7), 3, 3)]);
        Assert.NotEmpty(grid.Spans);
        Assert.Equal(4, grid.Spans.Count + On(grid, 7).Dots.Count);
    }

    [Fact]
    public void S24648_a_neighbour_months_days_are_numbers_alone_but_for_names()
    {
        List<CalendarEvent> events = [Timed("Before", new DateOnly(2026, 11, 30), 9)];
        Assert.Empty(Of(MonthLook.Numbers, 300, 264, events).Days[1].Dots);
        Assert.Empty(Of(MonthLook.Wall, 300, 264, events).Days[1].Dots);
        Assert.True(Assert.Single(Of(MonthLook.Wall, 770, 524, events).Days[1].Names).Over);
        Assert.False(Of(MonthLook.Wall, 770, 524, events).Days[1].Own);
    }
}
