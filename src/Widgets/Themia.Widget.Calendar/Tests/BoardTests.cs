using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Widget.Calendar.Boards;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-21880]..[S-21896] The boards of the day, the week and the small agenda: what they say and that it stands clear in every box.</summary>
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
        Timed("Design review", 23, 11, 0, 45, "Room 4.12; Microsoft Teams", join: true), Timed("Lunch with Mia", 23, 12, 30, 60, "Corner Cafe"),
        Timed("One on one", 23, 14, 0, 30), Timed("Budget draft", 23, 16, 0, 30), Timed("Standup", 24, 9, 15, 15),
        Timed("Call with the printer", 24, 14, 0, 60), Timed("Release check", 24, 14, 30, 30), Timed("Retro", 25, 15, 0, 60),
        CalendarEvent.AllDayEvent("trip", "Weekend in the mountains", new DateOnly(2026, 12, 26), new DateOnly(2026, 12, 28)),
    ];

    private static readonly Birthday[] Born = [new("Mia Chen", 12, 23, 1994)];

    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * 0.52);

    private static BoardFacts Facts(IReadOnlyList<CalendarEvent>? events = null, DateTimeOffset? now = null, bool born = true)
        => new(events ?? Week, born ? Born : [], new EventScope(now ?? At(23, 10, 42), Zone, Locale.En, _ => "#4F6BED", _ => "Work"), Wide);

    private static IReadOnlyList<BoardPart> Day(double width, double height, BoardFacts? facts = null, DateOnly? day = null) => DayBoard.Of(facts ?? Facts(), day ?? Today, width, height);

    private static IReadOnlyList<BoardPart> Tracks(double width, double height, BoardFacts? facts = null) => WeekBoard.Of(facts ?? Facts(), Sunday, hours: false, width, height);

    private static IReadOnlyList<BoardPart> Hours(double width, double height, BoardFacts? facts = null) => WeekBoard.Of(facts ?? Facts(), Sunday, hours: true, width, height);

    private static IReadOnlyList<BoardPart> Agenda(double width, double height, BoardFacts? facts = null)
    {
        var from = facts ?? Facts();
        return AgendaBoard.Of(from, EventRows.Lines(from.Events, from.Birthdays, Today, Today.AddDays(13), from.Scope, new EventListing()), width, height);
    }

    private static string[] Texts(IEnumerable<BoardPart> parts) => [.. parts.OfType<BoardText>().Select(t => t.Text)];

    // ---- every box -------------------------------------------------------------------------------------------

    private static readonly BoardFacts[] States =
    [
        Facts(), Facts([], born: false), Facts(now: At(23, 19)), Facts(now: At(23, 11, 20)), Facts([.. Week, Timed("Night train", 23, 22, 30, 200), Timed("Early flight", 23, 5, 10, 90)]),
        Facts([.. Enumerable.Range(0, 14).Select(i => Timed($"Appointment number {i} with a long name", 23, 8 + (i / 2), i % 2 * 30, 25))]),
    ];

    [Theory]
    [InlineData("day")]
    [InlineData("tracks")]
    [InlineData("hours")]
    [InlineData("agenda")]
    public void S21880_every_part_stands_in_its_card_on_whole_dips_and_no_text_over_another(string kind)
    {
        var failures = new List<string>();
        foreach (var facts in States)
        {
            foreach (var (width, height) in Boxes())
            {
                if (kind == "agenda" && AgendaBoard.Lists(width, height))
                {
                    continue;
                }

                var parts = kind switch { "day" => Day(width, height, facts), "tracks" => Tracks(width, height, facts), "hours" => Hours(width, height, facts), _ => Agenda(width, height, facts) };
                if (parts.Count == 0)
                {
                    failures.Add($"{width} x {height}: nothing");
                }

                foreach (var part in parts)
                {
                    var b = part.Box;
                    if (b.X < 0 || b.Y < 0 || b.X + b.Width > width || b.Y + b.Height > height || b.X != Math.Round(b.X) || b.Y != Math.Round(b.Y))
                    {
                        failures.Add($"{width} x {height}: {Name(part)} at {b}");
                    }
                }

                var solid = parts.Where(p => p is BoardText or BoardTrack or BoardRow).ToList();
                for (var i = 0; i < solid.Count; i++)
                {
                    for (var j = i + 1; j < solid.Count; j++)
                    {
                        if (Over(Ink(solid[i]), Ink(solid[j])))
                        {
                            failures.Add($"{width} x {height}: {Name(solid[i])} {solid[i].Box} on {Name(solid[j])} {solid[j].Box}");
                        }
                    }
                }
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count}:\n" + string.Join("\n", failures.Where((_, i) => i % Math.Max(1, failures.Count / 40) == 0)));
    }

    private static IEnumerable<(double Width, double Height)> Boxes()
    {
        double[] sides = [20, 30, 40, 60, 80, 100, 120, 160, 180, 200, 230, 260, 300, 340, 380, 440, 500, 560, 640, 700, 760, 800];
        return sides.SelectMany(w => sides.Select(h => (w, h)));
    }

    private static string Name(BoardPart part) => part switch { BoardText t => $"'{t.Text}'", BoardRow r => $"row '{r.Row.Name}'", _ => part.GetType().Name };

    /// <summary>Where a part's ink is: a text's own width at its end of the box; a line's own room over and under its letters may meet.</summary>
    private static GraphBox Ink(BoardPart part)
    {
        if (part is BoardTrack { Track.Now: null } still)
        {
            // Its box has the room of a mark of now over and under the events.
            return still.Box with { Y = still.Box.Y + DayTrack.NowOver, Height = still.Box.Height - (2 * DayTrack.NowOver) };
        }

        if (part is not BoardText { Lines: 1 } text)
        {
            return part.Box;
        }

        var wide = Math.Min(text.Box.Width, text.Pieces.Sum(p => Wide(p.Text, text.Step)));
        var x = text.Align switch { BoardAlign.End => text.Box.X + text.Box.Width - wide, BoardAlign.Centre => text.Box.X + ((text.Box.Width - wide) / 2), _ => text.Box.X };
        return text.Box with { X = x, Width = wide };
    }

    private static bool Over(GraphBox a, GraphBox b)
        => a.X + a.Width > b.X + 1 && b.X + b.Width > a.X + 1 && a.Y + a.Height > b.Y + 4 && b.Y + b.Height > a.Y + 4;

    [Theory]
    [InlineData("day")]
    [InlineData("tracks")]
    [InlineData("agenda")]
    public void S21880_a_larger_card_never_says_less(string kind)
    {
        // How much stands: the events by name (of the week the days that name theirs: how many fit a line is its width's, "+2" says the rest), and
        // the marks of the days.
        (int Names, int Tracks) Said(double width, double height)
        {
            var parts = kind switch { "day" => Day(width, height), "tracks" => Tracks(width, height), _ => Agenda(width, height) };
            if (kind == "tracks")
            {
                var named = parts.OfType<BoardText>().Where(t => t.Opens is not null).ToList();
                return (parts.OfType<BoardDay>().Count(d => named.Any(t => t.Box.Y >= d.Box.Y && t.Box.Y < d.Box.Y + d.Box.Height)), parts.OfType<BoardTrack>().Count());
            }

            var names = parts.OfType<BoardText>().Where(t => t.Opens is not null).Select(t => t.Opens!.Id).Concat(parts.OfType<BoardRow>().Select(r => r.Row.Event?.Id ?? r.Row.Name)).Distinct().Count();
            return (names, parts.OfType<BoardTrack>().Count() + (parts.OfType<BoardFill>().Any(f => f.Opens is not null) ? 1 : 0));
        }

        double[] sides = [20, 30, 40, 60, 80, 100, 120, 160, 180, 200, 240, 260, 300, 340, 400, 500, 600, 700, 760, 800];
        var failures = new List<string>();
        for (var i = 0; i + 1 < sides.Length; i++)
        {
            foreach (var other in sides)
            {
                foreach (var (small, large) in new[] { ((sides[i], other), (sides[i + 1], other)), ((other, sides[i]), (other, sides[i + 1])) })
                {
                    if (kind == "agenda" && (AgendaBoard.Lists(small.Item1, small.Item2) || AgendaBoard.Lists(large.Item1, large.Item2)))
                    {
                        continue;
                    }

                    var (a, b) = (Said(small.Item1, small.Item2), Said(large.Item1, large.Item2));
                    if (b.Names < a.Names || (a.Tracks > 0 && b.Tracks == 0))
                    {
                        failures.Add($"{small} says {a}, {large} says {b}");
                    }
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    // ---- the day ([S-21884]..[S-21887]) -------------------------------------------------------------------------

    [Fact]
    public void S21885_the_day_says_what_is_left_and_until_when_it_is_free()
    {
        Assert.Contains("4 left today", Texts(Day(300, 310)));
        Assert.Contains("Free until 11:00 AM, done at 4:30 PM", Texts(Day(300, 310)));
        Assert.Contains("Done for today", Texts(Day(300, 310, Facts(now: At(23, 19)))));
        Assert.Contains("Tomorrow from 9:15 AM", Texts(Day(300, 310, Facts(now: At(23, 19)))));
        Assert.Contains("Nothing today", Texts(Day(300, 310, Facts([], born: false))));
        Assert.Contains("3 events", Texts(Day(300, 310, day: Today.AddDays(1))));
        Assert.Equal(["4"], Texts(Day(20, 20)));
        Assert.Equal(["4 left"], Texts(Day(44, 20)));
        Assert.Equal(["4 left today"], Texts(Day(80, 20)));
        Assert.Equal("2h 45m to come", string.Concat(DayBoard.Figure(Facts(), Today).Select(p => p.Text)));
        Assert.Empty(DayBoard.Figure(Facts(now: At(23, 19)), Today));
    }

    [Fact]
    public void S21886_a_block_is_as_high_as_its_time_and_never_under_one_line()
    {
        var parts = Day(300, 310);
        var blocks = parts.OfType<BoardFill>().Where(f => f.Opens is not null).ToList();
        Assert.Equal(5, blocks.Count);
        Assert.All(blocks, b => Assert.True(b.Box.Height >= DayBoard.LeastBlock));
        for (var i = 1; i < blocks.Count; i++)
        {
            Assert.True(blocks[i].Box.Y >= blocks[i - 1].Box.Y + DayBoard.LeastBlock);
        }

        // 09:15 to 16:30: the hours from 9 to 17, the last block's foot over the panel's.
        var bars = parts.OfType<BoardFill>().Where(f => f.Paint == BoardPaint.Calendar).ToList();
        Assert.True(bars[2].Box.Height > bars[1].Box.Height && bars[1].Box.Height > bars[3].Box.Height);
        Assert.Contains("45m free", Texts(Day(300, 600)));
    }

    [Fact]
    public void S21886_an_event_from_the_night_before_does_not_pull_the_field_to_midnight()
    {
        CalendarEvent[] events = [Timed("Night shift", 22, 22, 0, 480), Timed("Review", 23, 11, 0, 60)];
        Assert.Equal((11, 12), BoardHours.Of(events, [Today], Zone));
        Assert.Equal((0, 6), BoardHours.Of(events[..1], [Today], Zone));
        Assert.Equal((0, 1), BoardHours.Of([], [Today], Zone));
    }

    [Fact]
    public void S21886_blocks_that_start_together_stand_a_line_apart_and_over_the_foot()
    {
        var blocks = BoardHours.Place([(0, 100), (0, 20), (90, 100)], 16, 100);
        Assert.Equal([0, 16, 84], blocks.Select(b => b.Top));
        Assert.All(blocks, b => Assert.True(b.Top + b.Height <= 100));
    }

    [Fact]
    public void S21887_a_wide_day_and_a_tall_narrow_one_load_the_week_the_others_tomorrow()
        => Assert.Equal((1, 6, 6, 6), (DayBoard.DaysAhead(300, 340), DayBoard.DaysAhead(560, 200), DayBoard.DaysAhead(200, 400), DayBoard.DaysAhead(300, 800)));

    // ---- the week ([S-21890]..[S-21894]) ------------------------------------------------------------------------

    [Fact]
    public void S21891_the_week_says_the_time_to_come_and_its_first_overlap()
    {
        string Said(BoardFacts facts, bool overlap) => string.Concat(WeekBoard.Figure(facts, Sunday, overlap).Select(p => p.Text));
        Assert.Equal("5h to come", Said(Facts(), false));
        Assert.Equal("Overlap Thu 2:30 PM · 5h to come", Said(Facts(), true));
        Assert.Equal("5h to come", Said(Facts([.. Week.Where(e => e.Subject != "Release check")]), true));
        Assert.Equal("Nothing this week", Said(Facts([]), true));
        Assert.Equal(["5h"], Texts(Tracks(20, 20)));
        Assert.Equal(["5h"], Texts(Tracks(40, 20)));
        Assert.Equal(["5h to come"], Texts(Tracks(80, 20)));
    }

    [Fact]
    public void S21890_the_week_is_seven_tracks_over_the_same_hours()
    {
        var parts = Tracks(300, 200);
        var tracks = parts.OfType<BoardTrack>().ToList();
        Assert.Equal(7, tracks.Count);
        Assert.Single(tracks.Select(t => (t.Box.X, t.Box.Width, t.Track.Span)).Distinct());
        Assert.Equal(["1h 15m", "1h 15m"], Texts(parts).Where(t => t is "1h 15m"));
        Assert.Single(parts.OfType<BoardRow>()); // the next event, the last line
    }

    [Fact]
    public void S21892_a_day_too_full_leaves_out_what_is_there_every_day_and_counts_it()
    {
        var texts = Texts(Tracks(460, 400));
        Assert.Contains("11:00 AM Design review", texts);
        Assert.Contains(texts, t => t.StartsWith('+'));
    }

    [Fact]
    public void S21893_the_hours_are_drawn_from_770_by_300_and_are_tracks_in_a_smaller_card()
    {
        Assert.Empty(Hours(770, 400).OfType<BoardTrack>());
        Assert.Equal(7, Hours(760, 400).OfType<BoardTrack>().Count());
        Assert.Equal(7, Hours(770, 260).OfType<BoardTrack>().Count());

        // Today is wider than a day gone by.
        var days = Hours(770, 400).OfType<BoardDay>().ToList();
        Assert.True(days[3].Box.Width > 1.7 * days[0].Box.Width);
    }

    [Fact]
    public void S21891_a_week_says_its_month_once()
    {
        Assert.Equal("Dec 20 – 26", BoardWords.Span(Sunday, Sunday.AddDays(6), Locale.En));
        Assert.Equal("Dec 27 – Jan 2", BoardWords.Span(Sunday.AddDays(7), Sunday.AddDays(13), Locale.En));
        foreach (var locale in Enum.GetValues<Locale>())
        {
            Assert.NotEmpty(BoardWords.Span(Sunday, Sunday.AddDays(6), locale));
        }
    }

    // ---- the agenda's small forms ([S-21895], [S-21896]) ------------------------------------------------------------

    [Fact]
    public void S21895_the_small_agenda_says_how_long_until_the_next_event()
    {
        Assert.Equal(["18′"], Texts(Agenda(20, 20)));
        Assert.Equal(["in 18m"], Texts(Agenda(80, 20)));
        Assert.Equal(["in 18m"], Texts(Agenda(60, 60))); // "11:00 AM" does not stand whole
        Assert.Equal(["11:00 AM", "in 18m"], Texts(Agenda(80, 60)));
        Assert.Equal(["Design review", "in 18m"], Texts(Agenda(200, 30)));
        Assert.Equal("Design review", Assert.Single(Agenda(200, 60).OfType<BoardRow>()).Row.Name);
        Assert.Equal(["Nothing coming up"], Texts(Agenda(160, 60, Facts([], born: false))));
        Assert.Equal(["0"], Texts(Agenda(20, 20, Facts([], born: false))));
        Assert.Equal("4 left · 2h 45m", string.Concat(AgendaBoard.Figure(Facts()).Select(p => p.Text)));
    }
}
