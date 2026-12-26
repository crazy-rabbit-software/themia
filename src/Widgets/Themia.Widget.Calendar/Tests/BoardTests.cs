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

/// <summary>[S-22900]..[S-22923] The boards of the week, the week strip and the agenda: what they draw, and that it stands clear in every box.</summary>
public sealed class BoardTests
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("board", TimeSpan.FromHours(1), "board", "board");
    private static readonly DateOnly Today = new(2026, 12, 23);
    private static readonly DateOnly Sunday = new(2026, 12, 20);

    private static DateTimeOffset At(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(1));

    private static CalendarEvent Timed(string name, int day, int hour, int minute, int length, string? place = null, bool join = false) => new()
    {
        Id = $"{name}-{day}-{hour}",
        AccountId = "a",
        CalendarId = "c",
        Subject = name,
        Start = At(day, hour, minute),
        End = At(day, hour, minute).AddMinutes(length),
        Location = place,
        JoinUrl = join ? "https://meet.example.com/x" : null,
    };

    private static readonly CalendarEvent[] Week =
    [
        Timed("Planning", 21, 10, 0, 60), Timed("Standup", 21, 9, 15, 15), Timed("Standup", 22, 9, 15, 15), Timed("Standup", 23, 9, 15, 15),
        Timed("Design review", 23, 11, 0, 45, "Room 4.12 · Microsoft Teams", join: true), Timed("Lunch with Mia", 23, 12, 30, 60, "Corner Cafe"),
        Timed("One on one", 23, 14, 0, 30), Timed("Budget draft", 23, 16, 0, 30), Timed("Standup", 24, 9, 15, 15),
        Timed("Call with the printer", 24, 14, 0, 60), Timed("Release check", 24, 14, 30, 30), Timed("Retro", 25, 15, 0, 60),
        CalendarEvent.AllDayEvent("trip", "Weekend in the mountains", new DateOnly(2026, 12, 26), new DateOnly(2026, 12, 28)),
    ];

    /// <summary>More that lasts whole days than a week has rows for.</summary>
    private static readonly CalendarEvent[] Busy =
    [
        CalendarEvent.AllDayEvent("away", "Lena away", new DateOnly(2026, 12, 18), new DateOnly(2026, 12, 26)),
        CalendarEvent.AllDayEvent("fair", "Trade fair", new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 23)),
        CalendarEvent.AllDayEvent("close", "Quarter close", new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 25)),
        CalendarEvent.AllDayEvent("bins", "Bins", new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 25)),
    ];

    private static readonly Birthday[] Born = [new("Mia Chen", 12, 23, 1994)];

    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * 0.52);

    private static BoardFacts Facts(IReadOnlyList<CalendarEvent>? events = null, DateTimeOffset? now = null, bool born = true)
        => new(events ?? Week, born ? Born : [], new EventScope(now ?? At(23, 10, 42), Zone, Locale.En, _ => "#4F6BED", _ => "Work"), Wide);

    private static GraphBox Room(double width, double height) => new(12, 12, width, height);

    private static IReadOnlyList<BoardPart> Blocks(double width, double height, BoardFacts? facts = null) => WeekBoard.Of(facts ?? Facts(), WeekBoard.Shown(Sunday, AlarmDays.Every), names: false, DayHours.Default, Room(width, height));

    private static IReadOnlyList<BoardPart> Names(double width, double height, BoardFacts? facts = null, DayHours? hours = null, int days = AlarmDays.Every) => WeekBoard.Of(facts ?? Facts(), WeekBoard.Shown(Sunday, days), names: true, hours ?? DayHours.Default, Room(width, height));

    private static IReadOnlyList<BoardPart> Strip(double width, double height, BoardFacts? facts = null) => WeekBoard.Strip(facts ?? Facts(), Sunday, Room(width, height));

    private static string[] Texts(IEnumerable<BoardPart> parts) => [.. parts.OfType<BoardText>().Select(t => t.Text)];

    // ---- every box -------------------------------------------------------------------------------------------

    private static readonly BoardFacts[] States =
    [
        Facts(), Facts([], born: false), Facts(now: At(23, 19)), Facts(now: At(23, 11, 20)), Facts([.. Week, Timed("Night train", 23, 22, 30, 200), Timed("Early flight", 23, 5, 10, 90)]),
        Facts([.. Week, .. Busy]),
        Facts([.. Enumerable.Range(0, 14).Select(i => Timed($"Appointment number {i} with a long name", 23, 8 + (i / 2), i % 2 * 30, 25, join: i % 3 == 0))]),
    ];

    [Theory]
    [InlineData("blocks")]
    [InlineData("names")]
    [InlineData("strip")]
    public void S22920_every_part_stands_in_its_room_on_whole_dips_and_no_text_over_another(string kind)
    {
        var failures = new List<string>();
        double[] sides = [20, 36, 60, 80, 120, 160, 180, 230, 276, 340, 440, 560, 700, 800];
        foreach (var facts in States)
        {
            foreach (var (width, height) in sides.SelectMany(w => sides.Select(h => (w, h))))
            {
                var parts = kind switch
                {
                    "blocks" => Blocks(width, height, facts),
                    "names" => Names(width, height, facts),
                    _ => Strip(width, height, facts),
                };
                if (parts.Count == 0)
                {
                    failures.Add($"{width} x {height}: nothing");
                }

                foreach (var part in parts)
                {
                    // A day's own room and the line of now reach half a gap past their column.
                    var b = part.Box;
                    var past = part is BoardFill { Role: ColourRole.TextPrimary } or BoardDay or BoardText { Align: BoardAlign.Centre } ? 6 : 1;
                    if (b.X < 12 - past || b.Y < 11 || b.X + b.Width > 12 + width + past || b.Y + b.Height > 13 + height || b.X != Math.Round(b.X) || b.Y != Math.Round(b.Y))
                    {
                        failures.Add($"{width} x {height}: {Name(part)} at {b}");
                    }
                }

                var solid = parts.Where(p => p is BoardText or BoardJoin).ToList();
                for (var i = 0; i < solid.Count; i++)
                {
                    for (var j = i + 1; j < solid.Count; j++)
                    {
                        if (Over(Ink(solid[i], facts), Ink(solid[j], facts)))
                        {
                            failures.Add($"{width} x {height}: {Name(solid[i])} {solid[i].Box} on {Name(solid[j])} {solid[j].Box}");
                        }
                    }
                }
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count}:\n" + string.Join("\n", failures.Where((_, i) => i % Math.Max(1, failures.Count / 40) == 0)));
    }

    private static string Name(BoardPart part) => part is BoardText t ? $"'{t.Text}'" : part.GetType().Name;

    /// <summary>A text's own width at its place in the box, without the line's room over and under its letters.</summary>
    private static GraphBox Ink(BoardPart part, BoardFacts facts)
    {
        if (part is not BoardText t)
        {
            return part.Box;
        }

        var wide = Math.Min(t.Box.Width, facts.Wide(t.Text, t.Step));
        var x = t.Align switch { BoardAlign.End => t.Box.X + t.Box.Width - wide, BoardAlign.Centre => t.Box.X + ((t.Box.Width - wide) / 2), _ => t.Box.X };
        return new GraphBox(x, t.Box.Y + 3, wide, Math.Max(1, t.Box.Height - 6));
    }

    private static bool Over(GraphBox a, GraphBox b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    // ---- the day ---------------------------------------------------------------------------------------------

    [Fact]
    public void S22911_events_that_overlap_stand_in_lanes_and_the_next_one_has_the_whole_height_again()
    {
        Assert.Equal([(0, 2), (1, 2), (0, 2), (0, 1)], BoardLanes.Of([(0, 4), (2, 6), (4, 6), (6, 8)]));
        Assert.Empty(BoardLanes.Of([]));
    }

    [Fact]
    public void S22913_the_title_bar_says_what_is_left_of_the_day()
    {
        Assert.Equal("4 left", DayTimeline.Phrase(Facts(), Today));
        Assert.Equal("Done", DayTimeline.Phrase(Facts(now: At(23, 19)), Today));
        Assert.Equal("Free", DayTimeline.Phrase(Facts([]), Today));
        Assert.Equal("3 events", DayTimeline.Phrase(Facts(), Today.AddDays(1)));
    }

    // ---- the week --------------------------------------------------------------------------------------------

    [Fact]
    public void S22920_the_week_is_a_block_an_event_and_writes_only_the_days_letters()
    {
        foreach (var (width, height) in new[] { (276.0, 176.0), (900, 600) })
        {
            var parts = Blocks(width, height);
            Assert.Equal(["S", "M", "T", "W", "T", "F", "S"], Texts(parts));
            Assert.Equal(Week.Length, parts.OfType<BoardFill>().Count(f => f.Opens is not null));
            Assert.Equal(7, parts.OfType<BoardDay>().Count());
        }

        Assert.Empty(Texts(Blocks(60, 20)));
    }

    [Fact]
    public void S22921_the_week_with_names_is_the_week_of_blocks_where_names_have_no_room()
    {
        Assert.Contains("Design review", Texts(Names(746, 376)));
        Assert.Contains("Weekend in the mountains", Texts(Names(746, 376)));
        Assert.Equal(Blocks(276, 176).Select(p => (p.GetType(), p.Box)), Names(276, 176).Select(p => (p.GetType(), p.Box)));
    }

    [Fact]
    public void S22921_every_event_of_the_week_has_its_start_and_its_name()
    {
        foreach (var (width, height) in new[] { (746.0, 376.0), (1000, 600) })
        {
            var parts = Names(width, height).OfType<BoardText>().ToList();
            foreach (var item in Week.Where(e => !e.AllDay))
            {
                var said = parts.Where(t => ReferenceEquals(t.Opens, item)).Select(t => t.Text).ToList();
                Assert.Equal([ScheduleWords.Clock(Locale.En, item.Start, Zone), item.Subject], said);
            }
        }

        // Low, a day with more than it can say over two lines says both on one.
        Assert.Contains("11:00 Design review", Texts(Names(746, 160)));
        Assert.Contains("Design review", Texts(Names(500, 330))); // narrow, without the hours at the left
    }

    [Fact]
    public void S24282_what_lasts_whole_days_is_one_bar_over_its_days_in_two_rows_at_the_most()
    {
        var days = WeekBoard.Shown(Sunday, AlarmDays.Every);
        var one = WholeDays.Of(Week, days, Zone);
        Assert.Equal((1, 6, 6), (one.Rows, one.Bars.Single().First, one.Bars.Single().Last)); // Saturday, and on into the next week
        Assert.Equal(0, WholeDays.Of([.. Week.Where(e => !e.AllDay)], days, Zone).Rows);

        // Lena away through the week, the fair under her; the Thursday has two more, told as one.
        var busy = WholeDays.Of(Busy, days, Zone);
        Assert.Equal([("away", 0, 5, 0), ("fair", 1, 2, 1)], busy.Bars.Select(b => (b.Event.Id, b.First, b.Last, b.Row)));
        Assert.Equal((4, 2), (busy.More.Single().Day, busy.More.Single().Events.Count));

        // An event whose row a fuller day needs is told on each of its days, never cut in two.
        var long2 = CalendarEvent.AllDayEvent("course", "Course", new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 25));
        var told = WholeDays.Of([Busy[0], long2, Busy[3]], days, Zone);
        Assert.Single(told.Bars);
        Assert.Equal([(1, 1), (2, 1), (3, 1), (4, 2)], told.More.Select(m => (m.Day, m.Events.Count)));

        // Of days that are not beside each other the shown ones are joined; a declined one has no row.
        Assert.Equal((0, 2), WholeDays.Of([Busy[0]], WeekBoard.Shown(Sunday, AlarmDays.Bit(DayOfWeek.Monday) | AlarmDays.Bit(DayOfWeek.Wednesday) | AlarmDays.Bit(DayOfWeek.Friday)), Zone).Bars.Select(b => (b.First, b.Last)).Single());
        Assert.Equal(0, WholeDays.Of([Busy[0] with { Declined = true }], days, Zone).Rows);
    }

    [Fact]
    public void S24282_the_hours_begin_right_under_the_rows_and_without_any_under_the_days_heads()
    {
        double Hours(CalendarEvent[] events) => Names(746, 376, Facts(events)).OfType<BoardText>().First(t => t.Text == "8 AM").Box.Y;
        CalendarEvent[] timed = [.. Week.Where(e => !e.AllDay)];
        Assert.Equal(20, Hours([.. timed, Busy[0]]) - Hours(timed));
        Assert.Equal(36, Hours([.. timed, .. Busy]) - Hours(timed));

        // As blocks a thin line over the hours, where a whole day filled its column.
        var line = Blocks(276, 176, Facts(Week)).OfType<BoardFill>().Single(f => f.Opens is { AllDay: true });
        Assert.Equal((12, 3), (line.Box.Y, line.Box.Height));

        // What the rows leave out is told: the pointer on it names the events.
        Assert.Equal(["Quarter close", "Bins"], Names(746, 376, Facts([.. timed, .. Busy])).OfType<BoardMore>().Single().Events.Select(e => e.Subject));
    }

    [Fact]
    public void S22925_the_week_shows_the_hours_set_and_what_is_outside_them_stands_at_their_edge()
    {
        string[] Said(DayHours hours) => [.. Names(746, 376, hours: hours).OfType<BoardText>().Where(t => t.Box.X == 12).Select(t => t.Text)];
        Assert.Equal(("8 AM", "12 AM"), (Said(DayHours.Default)[0], Said(DayHours.Default)[^1]));
        Assert.Equal(("6 AM", "6 PM"), (Said(Day(6, 18))[0], Said(Day(6, 18))[^1]));

        CalendarEvent[] own = [Timed("Early run", 23, 5, 30, 60), Timed("Lunch", 23, 12, 0, 60), Timed("Night train", 23, 23, 0, 170)];
        var parts = Names(746, 376, Facts(own, born: false), Day(8, 18)).OfType<BoardText>().Where(t => t.Opens is not null).ToList();
        Assert.Equal(["5:30 AM", "Early run", "12:00 PM", "Lunch", "11:00 PM", "Night train"], parts.Select(t => t.Text)); // the train once, not in the next day's morning
        Assert.True(parts[0].Box.Y < parts[2].Box.Y && parts[2].Box.Y < parts[4].Box.Y);
    }

    [Fact]
    public void S22928_the_week_stands_on_a_grid_of_days_and_hours_that_no_word_is_crossed_by()
    {
        static List<GraphBox> Lines(IReadOnlyList<BoardPart> parts) => [.. parts.OfType<BoardFill>().Where(f => f.Role == ColourRole.Track).Select(f => f.Box)];
        var parts = Names(746, 376);
        var lines = Lines(parts);
        var days = parts.OfType<BoardDay>().ToList();
        Assert.Single(days.Select(d => d.Box.Width).Distinct()); // [S-22921] today is as wide as the others
        Assert.Equal(7, lines.Count(l => l.Width == 1)); // before each day, the hours at the left of the first
        Assert.All(lines.Where(l => l.Width == 1), l => Assert.DoesNotContain(days, d => l.X >= d.Box.X && l.X < d.Box.X + d.Box.Width));

        // A line for every hour said but the day's end, which is the card's edge.
        var said = parts.OfType<BoardText>().Where(t => t.Box.X == 12).ToList();
        Assert.Equal(said.Count - 1, lines.Where(l => l.Height == 1).Select(l => l.Y).Distinct().Count());
        foreach (var words in parts.OfType<BoardText>().Where(t => t.Opens is CalendarEvent { AllDay: false }))
        {
            Assert.DoesNotContain(lines, l => l.Height == 1 && l.X < words.Box.X + words.Box.Width && l.X + l.Width > words.Box.X && l.Y > words.Box.Y + 2 && l.Y < words.Box.Y + words.Box.Height - 2);
        }

        // The blocks have it between their days alone, and a small card has none.
        Assert.Equal(6, Lines(Blocks(276, 176)).Count(l => l.Width == 1));
        Assert.Empty(Lines(Blocks(100, 60)));
    }

    [Fact]
    public void S22926_the_week_shows_the_days_chosen_and_fewer_have_their_names_in_a_smaller_card()
    {
        var work = Names(746, 376, days: AlarmDays.Weekdays);
        Assert.Equal([21, 22, 23, 24, 25], work.OfType<BoardDay>().Select(d => d.Day.Day));
        Assert.DoesNotContain("Weekend in the mountains", Texts(work));
        Assert.Contains("11:00 Design review", Texts(Names(276, 176, days: AlarmDays.Bit(DayOfWeek.Tuesday) | AlarmDays.Bit(DayOfWeek.Wednesday) | AlarmDays.Bit(DayOfWeek.Thursday))));

        // The title bar counts and says those days alone.
        var one = WeekBoard.Shown(Sunday, AlarmDays.Bit(DayOfWeek.Friday));
        Assert.Equal("1h", WeekBoard.Phrase(WeekBoard.Of(Facts(), one), Sunday));
        Assert.Equal("Dec 25", BoardWords.Days(one[0], one[^1], Locale.En));
    }

    /// <summary>Full hours, 24 the day's own midnight.</summary>
    private static DayHours Day(int from, int to) => new(new TimeOnly(from, 0), new TimeOnly(to % 24, 0));

    [Fact]
    public void S24012_a_day_is_an_hour_long_at_the_least_and_the_end_set_takes_the_other_along()
    {
        Assert.Equal(Day(21, 22), Day(8, 20).Starting(new TimeOnly(21, 0)));
        Assert.Equal(Day(4, 5), Day(8, 20).Ending(new TimeOnly(5, 0)));

        // Midnight is the day's own at either end: the whole day is set, and nothing goes past it.
        Assert.Equal((0, 24), (Day(8, 24).Starting(TimeOnly.MinValue).From, Day(8, 20).Ending(TimeOnly.MinValue).To));
        Assert.Equal(Day(23, 24), Day(8, 20).Starting(new TimeOnly(23, 59)));
        Assert.Equal(Day(0, 1), Day(8, 20).Ending(new TimeOnly(0, 10)));

        // Quarters of an hour, the nearest one; the last minutes of the day are its end.
        Assert.Equal((8.5, 24), (Day(6, 20).Starting(new TimeOnly(8, 33)).From, Day(6, 20).Ending(new TimeOnly(23, 59)).To));
        for (var minute = 0; minute < 24 * 60; minute++)
        {
            var time = TimeOnly.MinValue.AddMinutes(minute);
            Assert.True(Day(8, 18).Starting(time).Valid && Day(8, 18).Ending(time).Valid);
        }

        Assert.False(Day(8, 8).Valid || Day(20, 6).Valid || new DayHours(new TimeOnly(8, 10), new TimeOnly(18, 0)).Valid || new DayHours(new TimeOnly(8, 0), new TimeOnly(8, 45)).Valid);
        Assert.False(new DayHours(TimeOnly.MaxValue, TimeOnly.MinValue).Valid);
    }

    [Theory]
    [InlineData("08:30", "17:15", "9 AM")]
    [InlineData("00:00", "00:00", "12 AM")]
    [InlineData("08:15", "09:15", "9 AM")]
    [InlineData("23:00", "00:00", "11 PM")]
    [InlineData("08:15", "17:00", "9 AM")]
    public void S24012_the_scale_says_full_hours_apart_and_in_the_room_whatever_the_day(string starts, string ends, string first)
    {
        DayHours hours = new(TimeOnly.Parse(starts, System.Globalization.CultureInfo.InvariantCulture), TimeOnly.Parse(ends, System.Globalization.CultureInfo.InvariantCulture));
        Assert.True(hours.Valid);
        foreach (var height in new[] { 160, 230, 376, 900 })
        {
            var said = Names(746, height, hours: hours).OfType<BoardText>().Where(t => t.Box.X == 12).ToList();
            Assert.Equal(first, said[0].Text);
            Assert.All(said.Zip(said.Skip(1)), p => Assert.True(p.Second.Box.Y >= p.First.Box.Y + p.First.Box.Height, $"{p.First.Text} and {p.Second.Text} at {height}"));
            Assert.All(said, t => Assert.True(t.Box.Y + t.Box.Height <= 12 + height + 0.01, t.Text));
        }
    }

    [Fact]
    public void S22922_the_strip_is_a_column_a_day_the_busiest_as_high_as_the_room()
    {
        var parts = Strip(276, 76);
        Assert.Equal(["S", "M", "T", "W", "T", "F", "S"], Texts(parts));
        var fills = parts.OfType<BoardFill>().ToList();

        // The Wednesday has the most: 2h 45m.
        var most = fills.MaxBy(f => f.Box.Height)!;
        Assert.Equal(12, most.Box.Y);
        Assert.Contains(parts.OfType<BoardDay>(), d => d.Day == Today && d.Box.X == most.Box.X);
    }

    [Theory]
    [InlineData(20, 20)]
    [InlineData(60, 160)]
    [InlineData(276, 76)]
    public void S22924_a_week_with_nothing_in_it_is_a_dash_a_day_and_never_a_blank_card(double width, double height)
    {
        foreach (var parts in new[] { Strip(width, height, Facts([], born: false)), Blocks(width, height, Facts([], born: false)) })
        {
            var dashes = parts.OfType<BoardFill>().ToList();
            Assert.Equal(7, dashes.Count);
            Assert.Single(dashes.Select(d => d.Box.Y).Distinct());
        }
    }

    [Fact]
    public void S22923_the_title_bar_says_how_long_is_still_to_come_and_the_strips_how_long_is_booked()
    {
        Assert.Equal("5h", WeekBoard.Phrase(Facts(), Sunday));
        Assert.Equal("6h 45m", WeekBoard.Booked(Facts(), Sunday));
        Assert.Equal("Done", WeekBoard.Phrase(Facts(now: At(26, 23)), Sunday));
        Assert.Equal("Free", WeekBoard.Phrase(Facts([]), Sunday));
        Assert.Equal("Free", WeekBoard.Booked(Facts([]), Sunday));
    }

    // ---- the agenda ------------------------------------------------------------------------------------------

    [Fact]
    public void S22901_the_small_agenda_and_the_title_bar_say_how_long_until_the_next_event()
    {
        IReadOnlyList<BoardPart> Agenda(double width, double height, BoardFacts? facts = null) => AgendaBoard.Of(facts ?? Facts(), width, height);
        Assert.Equal(["18′"], Texts(Agenda(20, 20)));
        Assert.Equal(["in 18m"], Texts(Agenda(80, 20)));
        Assert.Equal(["in 18m"], Texts(Agenda(60, 60))); // "11:00 AM" does not stand whole
        Assert.Equal(["11:00 AM", "in 18m"], Texts(Agenda(80, 60)));
        Assert.Equal(["Design review", "in 18m"], Texts(Agenda(200, 30)));
        Assert.Equal(["0"], Texts(Agenda(20, 20, Facts([], born: false))));
        Assert.Equal("in 18m", AgendaBoard.Phrase(Facts()));
        Assert.Equal("25m left", AgendaBoard.Phrase(Facts(now: At(23, 11, 20))));
        Assert.Equal(string.Empty, AgendaBoard.Phrase(Facts([])));
        Assert.True(AgendaBoard.Lists(100, 50) && !AgendaBoard.Lists(99, 50) && !AgendaBoard.Lists(100, 49));
    }

    private static AgendaLines Listed(BoardFacts? facts = null, int most = 40, bool titled = true) => AgendaLines.Of(facts ?? Facts(), Today.AddDays(13), most, titled);

    [Fact]
    public void S21898_the_agenda_lists_every_day_under_its_heading_and_the_first_ones_in_the_title_bar()
    {
        var list = Listed();
        Assert.Null(list.Items[0].Heading);
        for (var i = 1; i < list.Items.Count; i++)
        {
            Assert.Equal(list.Days[i] != list.Days[i - 1], list.Items[i].Heading is not null);
        }

        // [S-24326] "Tomorrow" has its date beside it; a later day is its date already.
        var headings = list.Items.Select((item, i) => (item.Heading, Day: list.Days[i])).Where(h => h.Heading is not null).ToList();
        Assert.All(headings, h => Assert.Equal(h.Day == Today.AddDays(1), h.Heading!.Unit.Length > 0));

        Assert.Equal(list.Items.Count, list.Items.Select(i => i.Id).Distinct().Count());
        Assert.All(list.Items, i => Assert.NotNull(i.Event));
        Assert.Empty(Listed(Facts([], born: false)).Items);

        // With nothing left today it starts with a later day: the title bar says which, without one the list does.
        var evening = Facts(now: At(23, 23), born: false);
        Assert.Null(Listed(evening).Items[0].Heading);
        Assert.Equal("Tomorrow", Listed(evening, titled: false).Items[0].Heading?.Text);
    }

    [Fact]
    public void S22900_an_event_is_its_name_over_its_time_and_place_the_same_in_every_width()
    {
        var facts = Facts();
        EventEntry Of(double width, double height = 50) => EventEntryLayout.Of(EventRows.Of(Week[4], facts.Scope), width, height, Locale.En, Wide);
        foreach (var width in new[] { 276.0, 300, 900 })
        {
            Assert.Equal(("Design review", "11:00 AM · Room 4.12 · Microsoft Teams"), (Said(Of(width).Name), Said(Of(width).When!)));
            Assert.Equal(Of(300).Name.Box.Y, Of(width).Name.Box.Y);
        }

        // Narrow, whole wordings give way; low, the second line does.
        Assert.Equal("11:00 AM", Said(Of(120).When!));
        Assert.Null(Of(300, 30).When);

        static string Said(EventText text) => string.Concat(text.Pieces.Select(p => p.Text));
    }

    [Fact]
    public void S21898_back_and_forward_turn_the_list_by_its_days_and_back_to_its_start()
    {
        var list = Listed();
        var starts = Enumerable.Range(0, list.Days.Count).Where(i => i == 0 || list.Days[i] != list.Days[i - 1]).ToList();
        Assert.True(starts.Count > 2);

        List<int> on = [0];
        while (list.Step(on[^1], 1) is >= 0 and var next)
        {
            Assert.True(next > on[^1]);
            on.Add(next);
        }

        Assert.Equal(starts, on);
        on.Reverse();
        Assert.Equal(on[1..], on[..^1].Select(i => list.Step(i, -1)));
        Assert.Equal(-1, list.Step(0, -1));

        // From the middle of a day back is its own first.
        Assert.Equal(0, list.Step(1, -1));
        Assert.Equal(-1, list.Step(-1, 1));
    }

    [Fact]
    public void S21898_a_selected_day_is_the_first_item_on_or_after_it()
    {
        var list = Listed();
        Assert.Equal(0, list.First(Today.AddDays(-4)));
        Assert.Equal(new DateOnly(2026, 12, 24), list.Days[list.First(new DateOnly(2026, 12, 24))]);
        Assert.Equal(-1, list.First(Today.AddDays(60)));
    }

    [Fact]
    public void S20232_finds_stand_under_their_days_in_the_order_found()
    {
        (DateOnly, DayItem)[] found = [(Today, new DayItem(Week[3], null)), (new DateOnly(2026, 12, 24), new DayItem(Week[8], null)), (new DateOnly(2026, 12, 21), new DayItem(Week[1], null))];
        var list = AgendaLines.Found(Facts(), found);
        Assert.Equal([23, 24, 21], list.Days.Select(d => d.Day));
        Assert.All(list.Items, i => Assert.NotNull(i.Heading));

        // Back and forward go through them in that order too, the past day after the coming ones.
        Assert.Equal([1, 2, -1], Enumerable.Range(0, 3).Select(i => list.Step(i, 1)));
        Assert.Equal([-1, 0, 1], Enumerable.Range(0, 3).Select(i => list.Step(i, -1)));
    }
}
