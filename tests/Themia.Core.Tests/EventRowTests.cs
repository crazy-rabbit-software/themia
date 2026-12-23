using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Xunit;
using static Themia.Core.Tests.ScheduleTests;

namespace Themia.Core.Tests;

/// <summary>[S-21870]..[S-21873] An event's row: its words, the lines of a list, and where its facts stand in every box.</summary>
public sealed class EventRowTests
{
    private static readonly EventScope Scope = new(Now, Zone, Locale.En, _ => null, e => e.SourceIndex == 1 ? "Home" : "Work");

    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * 0.52);

    private static EventRow Row(int index, EventScope? scope = null)
    {
        var at = scope ?? Scope;
        return EventRows.Of(Sample[index], at, NextMeetingRules.Pick(Sample, at.Now), index == 7 ? Sample[6] : null);
    }

    [Fact]
    public void S21870_the_next_event_says_how_long_until()
    {
        var row = Row(1);
        Assert.Equal((true, "in 18m", "45m", true, false), (row.Next, row.Soon, row.Length, row.Joins, row.Near));
        Assert.Equal(["Room 4.12 · Microsoft Teams", "Room 4.12"], row.Places);
        Assert.True(Row(1, Scope with { Now = At(10, 55) }).Near);
        Assert.Equal("Now, 25m left", Row(1, Scope with { Now = At(11, 20) }).Soon);
        Assert.False(Row(1, Scope with { Now = At(11, 46) }).Joins);
        Assert.False(Row(2).Next);
        Assert.Equal("Home calendar", Row(2).Calendar);
        Assert.Equal("(No title)", EventRows.Of(Sample[2] with { Subject = " " }, Scope).Name);
    }

    [Fact]
    public void S21870_a_declined_event_is_quiet_and_never_next()
    {
        CalendarEvent[] events = [Sample[1] with { Declined = true }];
        var row = EventRows.Of(events[0], Scope, NextMeetingRules.Pick(events, Now));
        Assert.Equal((false, true, false), (row.Next, row.Quiet, row.Joins));
        Assert.True(EventRowLayout.Of(row, 300, 40, 40, Wide).Of(EventPart.Name)!.Struck);
    }

    [Fact]
    public void S21871_the_lines_of_the_days_to_come()
    {
        var lines = EventRows.Lines(Sample, [new Birthday("Mia Chen", 12, 23, 1994), new Birthday("Jonas Weber", 12, 26, null)], Today, Today.AddDays(9), Scope, new EventListing(Gaps: true));
        Assert.Equal(
            ["Design review", "45m free", "Lunch", "30m free", "1:1", "1h 30m free", "Budget", "Mia Chen turns 32",
             "Tomorrow|Thu, Dec 24|3 events · 1h 15m", "Standup 2", "Northwind", "Release", "Sat, Dec 26||", "Mountains · until Sun", "Jonas Weber's birthday"],
            lines.Select(l => l.Kind == EventLineKind.Heading ? $"{l.Text}|{l.Unit}|{l.End}" : l.Row is { } row ? row.Until.Length > 0 ? $"{row.Name} · {row.Until}" : row.Name : l.Text));
        Assert.Equal("Northwind", lines.First(l => l.Row?.Name == "Release").Row!.Clash);
        Assert.Equal(10, lines.Count(l => l.IsItem));
    }

    [Fact]
    public void S21871_a_trip_stands_once_and_the_count_is_kept()
    {
        var from = Today.AddDays(4);
        Assert.Equal("Mountains", Assert.Single(EventRows.Lines(Sample, [], from, from.AddDays(3), Scope, new EventListing()), l => l.IsItem).Row!.Name);
        Assert.Equal(3, EventRows.Lines(Sample, [], Today, Today.AddDays(9), Scope, new EventListing(), most: 3).Count(l => l.IsItem));
        Assert.Empty(EventRows.Lines([], [], Today, Today.AddDays(9), Scope, new EventListing(TodayHeading: true)));
    }

    [Fact]
    public void S21872_a_row_of_40_says_the_end_and_where()
    {
        var fit = EventRowLayout.Of(Row(1), 300, 40, 40, Wide);
        Assert.Equal(new GraphBox(12, 2, 40, 20), fit.Of(EventPart.Start)!.Box);
        Assert.Equal(new GraphBox(12, 22, 40, 16), fit.Of(EventPart.End)!.Box);
        Assert.Equal(new GraphBox(56, 5, 2, 30), fit.Bar);
        Assert.Equal(66, fit.Of(EventPart.Name)!.Box.X);
        Assert.Equal("in 18m · Room 4.12", fit.Of(EventPart.Facts)!.Text);
        Assert.Equal(default, fit.Join);
    }

    [Fact]
    public void S21872_one_line_says_how_long_until_and_places_stand_in_one_column()
    {
        Assert.Equal("in 18m", EventRowLayout.Of(Row(1), 400, 30, 40, Wide).Of(EventPart.Length)!.Text);
        Assert.Equal("1h", EventRowLayout.Of(Row(2), 400, 30, 40, Wide).Of(EventPart.Length)!.Text);
        Assert.Single(new[] { Row(1), Row(2) }.Select(row => EventRowLayout.Of(row, 800, 40, 40, Wide, row.Joins).Of(EventPart.Place)!.Box.X).Distinct());
    }

    [Theory]
    [InlineData("11:00", "11:00–11:45")]
    [InlineData("11:00 AM", "11:00–11:45 AM")]
    public void S21872_a_narrow_columns_time_is_never_cut(string start, string range)
    {
        var row = Row(2) with { Start = start, Range = range };
        var said = new List<string>();
        for (var width = 40.0; width < EventRowLayout.TimesFrom; width++)
        {
            var fit = EventRowLayout.Of(row, width, 60, 40, Wide);
            if (fit.Of(EventPart.Start) is { } time)
            {
                Assert.True(Wide(time.Text, time.Step) <= time.Box.Width, $"{width}: {time.Text}");
            }

            said.Add(fit.Of(EventPart.Start)?.Text ?? string.Empty);
        }

        Assert.Equal([string.Empty, start, range], said.Distinct());
    }

    [Fact]
    public void S21872_an_entry_of_whole_days_says_so_and_takes_a_second_line_before_it_is_cut()
    {
        var row = EventRows.Of(new Birthday("Jonas Weber", 12, 26, null), Today.AddDays(3), Scope);
        foreach (var height in new[] { 30.0, 40, 60 })
        {
            Assert.Equal("all day", EventRowLayout.Of(row, 200, height, 60, Wide).Of(EventPart.Start)!.Text);
        }

        Assert.Equal(2, EventRowLayout.Of(row, 200, 40, 60, (text, _) => text.Length * 7).Of(EventPart.Name)!.Lines);
        Assert.Equal(1, EventRowLayout.Of(row, 200, 30, 60, (text, _) => text.Length * 7).Of(EventPart.Name)!.Lines);
        Assert.Equal(1, EventRowLayout.Of(row, 400, 40, 60, (text, _) => text.Length * 7).Of(EventPart.Name)!.Lines);
        Assert.Null(EventRowLayout.Of(row, 200, 20, 60, Wide).Of(EventPart.Start));
    }

    [Fact]
    public void S21872_the_last_day_of_a_trip_stands_whole_or_not_at_all()
    {
        var row = EventRows.Of(Sample[8] with { Subject = "Weekend in the mountains" }, Scope);
        double Real(string text, TypeStep step) => text.Length * step.FontSize * 0.45;
        string[] Said(double width, double height) => [.. EventRowLayout.Of(row, width, height, 60, Real).Texts.Where(t => t.Part != EventPart.Start).Select(t => t.Text).Order(StringComparer.Ordinal)];
        Assert.Equal(["Weekend in the mountains"], Said(200, 30));
        Assert.Equal(["Weekend in the mountains"], Said(200, 40));
        Assert.Equal(["Weekend in the mountains", "until Sun"], Said(280, 40));
        Assert.Equal(["Weekend in the mountains"], Said(280, 30));
        Assert.Equal(["Weekend in the mountains · until Sun"], Said(400, 30));
    }

    [Fact]
    public void S21872_the_overlap_names_the_other_or_its_start()
    {
        Assert.Equal("Overlaps Northwind", EventRowLayout.Of(Row(7), 300, 40, 40, Wide).Of(EventPart.Facts)!.Text);
        Assert.Equal("Overlaps 14:00", EventRowLayout.Of(Row(7) with { Clash = new string('x', 90), ClashStart = "14:00" }, 300, 40, 40, Wide).Of(EventPart.Facts)!.Text);
        Assert.Equal("overlaps", EventRowLayout.Of(Row(7), 400, 30, 40, Wide).Of(EventPart.Length)!.Text);
    }

    [Fact]
    public void S21872_in_every_box_nothing_overlaps_and_both_sides_are_12()
    {
        foreach (var row in new[] { Row(0), Row(1), Row(2), Row(7), EventRows.Of(Sample[8], Scope), EventRows.Of(new Birthday("Mia Chen", 12, 23, 1994), Today, Scope) })
        {
            foreach (var height in new[] { 20.0, 30, 40, 60, 70 }.Where(h => h > 20 || row.AllDay))
            {
                for (var width = 100.0; width <= 800; width += 10)
                {
                    foreach (var times in new[] { 40.0, 60 })
                    {
                        var fit = EventRowLayout.Of(row, width, height, times, Wide);
                        var boxes = fit.Texts.Select(t => t.Box).Append(fit.Bar).Append(fit.Join).Where(b => b.Width > 0).ToList();
                        var where = $"{row.Name} {width}x{height}";
                        Assert.All(boxes, b =>
                        {
                            Assert.True(b.X >= 12 && b.X + b.Width <= width - 12, where);
                            Assert.True(b.Y >= 0 && b.Y + b.Height <= height, where);
                            Assert.True(b.X == Math.Round(b.X) && b.Y == Math.Round(b.Y), where);
                        });
                        for (var i = 0; i < boxes.Count; i++)
                        {
                            for (var j = i + 1; j < boxes.Count; j++)
                            {
                                var (a, b) = (boxes[i], boxes[j]);
                                Assert.False(a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height, $"{where}: {a} over {b}");
                            }
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S21873_the_time_column_is_40_on_the_24_hour_clock_and_60_on_the_other()
    {
        Assert.Equal(40, EventRowLayout.TimeColumn(Locale.De, Wide));
        Assert.Equal(60, EventRowLayout.TimeColumn(Locale.En, (t, _) => t.Length * 7));
    }
}
