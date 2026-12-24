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

    // ---- a larger card never says less, and nothing but a name is cut ([S-21880]) -------------------------------------------

    private const string Review = "Design review: new onboarding";

    /// <summary>A day and a week as full as a real one, the names as long; the widths near the drawn ones.</summary>
    private static readonly CalendarEvent[] Full =
    [
        Timed("Brunch with Jonas", 20, 11, 0, 90), Timed("Standup", 21, 9, 0, 15, "Microsoft Teams"), Timed("Sprint planning", 21, 10, 0, 60), Timed("Climbing", 21, 18, 30, 90),
        Timed("Standup", 22, 9, 0, 15), Timed("Design crit", 22, 13, 30, 60), Timed("Yoga", 22, 18, 0, 60),
        Timed("Standup", 23, 9, 0, 15), Timed(Review, 23, 11, 0, 45, "Room 4.12 · Microsoft Teams", join: true) with { Organizer = "Ana Silva" }, Timed("Lunch with Lena", 23, 12, 30, 60, "Café am See"),
        Timed("1:1 with Sam", 23, 14, 0, 30, "Room 3.02"), Timed("Budget check-in with Northwind", 23, 16, 0, 30, "Microsoft Teams", join: true), Timed("Standup", 24, 9, 0, 15),
        Timed("Northwind status call", 24, 14, 0, 60, join: true), Timed("Release check", 24, 14, 30, 30), Timed("Vendor demo", 24, 16, 0, 30) with { Declined = true },
        Timed("Standup", 25, 9, 0, 15), Timed("Retro", 25, 15, 0, 60), CalendarEvent.AllDayEvent("trip", "Weekend in the mountains", new DateOnly(2026, 12, 26), new DateOnly(2026, 12, 28)),
    ];

    private static double Near(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * (step.SemiBold ? 0.495 : 0.475));

    private static BoardFacts Real(IReadOnlyList<CalendarEvent>? events = null, DateTimeOffset? now = null, Locale locale = Locale.En, bool born = true)
        => new(events ?? Full, born ? Born : [], new EventScope(now ?? At(23, 10, 42), Zone, locale, _ => "#4F6BED", _ => "Work"), Near);

    private static readonly double[] Wides = [20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 130, 140, 160, 180, 200, 220, 240, 260, 280, 300, 320, 340, 360, 380, 400, 440, 480, 520, 560, 600, 640, 680, 700, 740, 760, 780, 800, 900, 960];
    private static readonly double[] Highs = [20, 30, 40, 50, 60, 80, 90, 100, 120, 140, 160, 180, 200, 220, 240, 260, 280, 300, 340, 380, 400, 420, 440, 460, 500, 540, 580, 620, 660, 700, 750, 800];

    /// <summary>A whole card as the view stacks it: its title bar where <see cref="CalendarForms"/> says so, the board under it. What it says as facts, and every text that is cut.</summary>
    private static (HashSet<string> Said, List<string> Cut) Card(CalendarKindConfig config, BoardFacts facts, DateOnly day, double width, double height, bool marked)
    {
        var title = Near(config is CalendarDayConfig ? "Wed, Dec 30" : "Dec 27 – Jan 2", FamilyType.BodyStrong);
        var headed = CalendarForms.Of(config, width, height, title, marked).Form == CalendarForm.Headed;
        var figure = Near(ScheduleWords.ToCome(facts.Locale, new TimeSpan(23, 45, 0)), FamilyType.Caption);
        var figured = headed && CalendarForms.Figured(width, title, figure, marked);
        var body = height - (headed ? 30 : 0);
        var (mark, end, top) = marked && !headed ? BoardSheet.MarkIn(width, body) : default;
        facts = facts with { Marked = marked && !headed && end <= 0 && top <= 0 };
        var parts = config is CalendarDayConfig
            ? DayBoard.Of(facts, day, width - end, body - top, headed ? double.PositiveInfinity : CalendarForms.Reach(config, title, marked, width))
            : WeekBoard.Of(facts, Sunday, hours: config is CalendarWeekConfig { Style: WeekStyle.Hours }, width - end, body - top, figured);

        HashSet<string> said = [];
        List<string> cut = [];
        if (marked && (headed || mark.Width > 0))
        {
            said.Add("mark");
        }

        if (figured && config is CalendarWeekConfig)
        {
            said.Add("figure");
        }

        void Text(string text, double wide, TypeStep step, IReadOnlyList<EventPiece> pieces, int lines, bool named, bool folds = true)
        {
            var needs = lines == 1 ? pieces.Sum(p => Near(p.Text, step with { SemiBold = p.Strong })) : lines == 2 ? BoardWords.OnTwoLines(text, step, Near) - 1 : 0;
            var whole = needs <= wide && !text.EndsWith('…');
            if (!whole && !named)
            {
                cut.Add($"'{text}' {needs} in {wide}");
            }

            foreach (var item in facts.Events.Select(e => e.Subject).Append("Mia Chen turns 32").Distinct())
            {
                if (text.StartsWith(item, StringComparison.Ordinal) || (text.EndsWith('…') && text.Length > 4 && item.StartsWith(text[..^1], StringComparison.Ordinal)))
                {
                    said.Add("named " + item);
                    // In a row of one line or two a name over the held measure gives Join its room ([S-21872]).
                    if (whole && folds && item == Review)
                    {
                        said.Add("whole " + item);
                    }
                }
            }

            var soon = ScheduleWords.When(facts.Locale, Full.First(e => e.Subject == Review), facts.Scope.Now, Zone);
            foreach (var (fact, word) in new[] { ("soon", soon), ("room", "Room 4.12"), ("who", "Ana Silva"), ("left", " left"), ("free until", "11:00"), ("done at", "one at"), ("gap", "45m free"), ("figure", "to come"), ("today", "Today") })
            {
                if (text.Contains(word, StringComparison.Ordinal) && (fact != "free until" || text.StartsWith("Free", StringComparison.Ordinal)))
                {
                    said.Add(fact);
                }
            }
        }

        var hours = 0;
        var tracks = parts.OfType<BoardTrack>().Any();
        var columns = !tracks && parts.OfType<BoardDay>().Any();
        foreach (var part in parts)
        {
            switch (part)
            {
                case BoardText text:
                    Text(text.Text, text.Box.Width, text.Step, text.Pieces, text.Lines, text.Opens is not null && !text.Pieces[0].Text.StartsWith("in ", StringComparison.Ordinal));
                    hours += (tracks || columns) && System.Text.RegularExpressions.Regex.IsMatch(text.Text, @"^(\d+h( \d+m)?|\d+m|free|all day)$") ? 1 : 0;
                    if (text.Text == "23" && text.Pieces[0].Strong)
                    {
                        said.Add("today");
                    }

                    break;

                case BoardRow row:
                    var fit = EventRowLayout.Of(row.Row, row.Box.Width, row.Box.Height, facts.Times, Near, row.Joins, folds: row.Folds);
                    foreach (var text in fit.Texts)
                    {
                        Text(text.Text, text.Box.Width, text.Step, text.Pieces, text.Lines, text.Part == EventPart.Name, folds: row.Folds && row.Box.Height >= EventRowLayout.Regular);
                    }

                    if (fit.Join.Width > 0 && row.Row.Next)
                    {
                        said.Add("join");
                    }

                    break;

                case BoardJoin:
                    said.Add("join");
                    break;
            }
        }

        if (config is CalendarWeekConfig)
        {
            var days = Math.Max(parts.OfType<BoardDay>().Count(), parts.OfType<BoardTrack>().Count());
            said.UnionWith(days >= 7 ? ["seven days"] : []);
            // A column of the hours without blocks is a free day by itself: it has no word for it.
            said.UnionWith(hours >= 1 || columns ? ["hours"] : []);
            said.UnionWith(hours >= 5 || columns ? ["every day's hours"] : []);
        }

        return (said, cut);
    }

    public static TheoryData<string, string> Walks()
    {
        var walks = new TheoryData<string, string>();
        foreach (var kind in new[] { "day", "tracks", "hours" })
        {
            foreach (var state in new[] { "sample", "other day", "empty", "done", "running", "stale", "german" })
            {
                walks.Add(kind, state);
            }
        }

        return walks;
    }

    [Theory]
    [MemberData(nameof(Walks))]
    public void S21880_a_card_says_all_that_every_smaller_one_inside_it_says_and_cuts_only_names(string kind, string state)
    {
        CalendarKindConfig config = kind == "day" ? new CalendarDayConfig() : new CalendarWeekConfig { Style = kind == "hours" ? WeekStyle.Hours : WeekStyle.Tracks };
        var facts = state switch
        {
            "empty" => Real([], born: false),
            "done" => Real(now: At(23, 19)),
            "running" => Real(now: At(23, 11, 20)),
            "german" => Real(locale: Locale.De),
            _ => Real(),
        };
        var day = state == "other day" ? Today.AddDays(3) : Today;
        var cards = new Dictionary<(double W, double H), HashSet<string>>();
        var failures = new List<string>();
        foreach (var width in Wides)
        {
            foreach (var height in Highs)
            {
                var (said, cut) = Card(config, facts, day, width, height, marked: state == "stale");
                cards[(width, height)] = said;
                failures.AddRange(cut.Select(c => $"cut at {width} x {height}: {c}"));
            }
        }

        // A loss once, at its smallest card, with the smallest card that says it.
        foreach (var fact in cards.Values.SelectMany(s => s).Distinct().Order(StringComparer.Ordinal))
        {
            if (kind == "hours" && (fact == "left" || fact.StartsWith("named ", StringComparison.Ordinal)))
            {
                // [S-21893] The hours are another picture than the tracks of the smaller cards: they count the names under their last line, and
                // neither what the user declined nor how many are left is theirs.
                continue;
            }

            var sayers = cards.Where(c => c.Value.Contains(fact)).Select(c => c.Key).OrderBy(c => c.W * c.H).ToList();
            var losers = cards.Keys.Where(c => !cards[c].Contains(fact) && sayers.Any(s => s.W <= c.W && s.H <= c.H)).ToList();
            failures.AddRange(losers.GroupBy(c => c.H).Select(g => $"'{fact}' missing at {string.Join(',', g.Select(c => c.W))} x {g.Key}: said at {sayers.First(s => s.W <= g.First().W && s.H <= g.Key)}"));
        }

        Assert.True(failures.Count == 0, $"{failures.Count}:\n" + string.Join("\n", failures.Take(120)));
    }

    [Fact]
    public void S20827_a_time_of_the_12_hour_clock_stands_clear_of_the_mark()
    {
        // As wide as "11:00 AM" is: 61 on the strong Body.
        var facts = Real() with { Marked = true, Wide = (text, step) => text.StartsWith("11:00", StringComparison.Ordinal) ? Math.Ceiling(step.FontSize * 61 / 14) : Near(text, step) };
        for (var width = 100.0; width < 180; width++)
        {
            var time = AgendaBoard.Of(facts, facts.Lines(Today, Today.AddDays(7), new EventListing()), width, 100).OfType<BoardText>().First();
            Assert.StartsWith("11:00", time.Pieces[0].Text, StringComparison.Ordinal);
            Assert.True(time.Box.X + facts.Wide(time.Pieces[0].Text, time.Step) + 4 <= BoardSheet.Mark(width).X, $"{width}: {time.Step.FontSize}");
        }
    }

    [Theory]
    [InlineData("day")]
    [InlineData("tracks")]
    [InlineData("hours")]
    [InlineData("agenda")]
    public void S20827_nothing_meets_the_mark_of_a_failed_sync(string kind)
    {
        CalendarKindConfig config = kind switch { "day" => new CalendarDayConfig(), "agenda" => new CalendarAgendaConfig(), _ => new CalendarWeekConfig { Style = kind == "hours" ? WeekStyle.Hours : WeekStyle.Tracks } };
        var failures = new List<string>();
        foreach (var facts in new[] { Real(), Real(now: At(23, 11, 20)), Real([], born: false), Real(now: At(23, 19)), Real(locale: Locale.De) }.Select(f => f with { Marked = true }))
        {
            foreach (var width in Wides)
            {
                // A card without its title bar, by its setting or its size; every one but the two smallest has the mark.
                foreach (var height in Highs.Where(h => !(kind == "agenda" && AgendaBoard.Lists(width, h))))
                {
                    var (mark, end, top) = BoardSheet.MarkIn(width, height);
                    if (mark.Width <= 0)
                    {
                        Assert.True(width <= 50 && height < 40, $"{width}x{height} has no mark");
                        continue;
                    }

                    Assert.True(mark.X >= 0 && mark.X + mark.Width <= width && mark.Y >= 0 && mark.Y + mark.Height <= height, $"{width}x{height}: {mark}");
                    var laid = facts with { Marked = end <= 0 && top <= 0 };
                    var parts = kind switch
                    {
                        "day" => DayBoard.Of(laid, Today, width - end, height - top, double.PositiveInfinity),
                        "agenda" => AgendaBoard.Of(laid, laid.Lines(Today, Today.AddDays(7), new EventListing()), width - end, height - top),
                        _ => WeekBoard.Of(laid, Sunday, hours: kind == "hours", width - end, height - top, figured: false),
                    };
                    bool Meets(double x, double y, double wide, double high) => x < mark.X + mark.Width && x + wide > mark.X && y + top < mark.Y + mark.Height && y + top + high > mark.Y;
                    void Drawn(IReadOnlyList<EventPiece> pieces, TypeStep step, GraphBox box, int lines, double align, double x, double y)
                    {
                        var wide = lines > 1 ? box.Width : Math.Min(box.Width, pieces.Sum(p => Near(p.Text, step with { SemiBold = p.Strong })));
                        if (wide > 0 && Meets(x + box.X + ((box.Width - wide) * align), y + box.Y, wide, box.Height))
                        {
                            failures.Add($"{width}x{height}: {string.Concat(pieces.Select(p => p.Text))}");
                        }
                    }

                    foreach (var part in parts)
                    {
                        if (part is BoardText text)
                        {
                            Drawn(text.Pieces, text.Step, text.Box, text.Lines, text.Align switch { BoardAlign.End => 1, BoardAlign.Centre => 0.5, _ => 0 }, 0, 0);
                        }
                        else if (part is BoardRow row)
                        {
                            var fit = EventRowLayout.Of(row.Row, row.Box.Width, row.Box.Height, facts.Times, Near, row.Joins, folds: row.Folds);
                            foreach (var t in fit.Texts)
                            {
                                Drawn(t.Pieces, t.Step, t.Box, t.Lines, t.AtEnd ? 1 : 0, row.Box.X, row.Box.Y);
                            }

                            if (fit.Join.Width > 0 && Meets(row.Box.X + fit.Join.X, row.Box.Y + fit.Join.Y, fit.Join.Width, fit.Join.Height))
                            {
                                failures.Add($"{width}x{height}: Join");
                            }
                        }
                        else if (part is not BoardDay && Meets(part.Box.X, part.Box.Y, part.Box.Width, part.Box.Height))
                        {
                            failures.Add($"{width}x{height}: {part.GetType().Name} {part.Box}");
                        }
                    }
                }
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count}:\n" + string.Join("\n", failures.Distinct().Take(60)));
    }

    [Theory]
    [InlineData("day")]
    [InlineData("hours")]
    public void S21886_the_line_of_now_runs_through_no_letters(string kind)
    {
        var failures = new List<string>();
        var lines = 0;
        foreach (var minute in Enumerable.Range(0, 24).Select(i => i * 5))
        {
            var facts = Real(now: At(23, 10 + (minute / 60), minute % 60));
            foreach (var width in Wides.Where(w => w >= 260))
            {
                foreach (var height in Highs.Where(h => h >= 260))
                {
                    var parts = kind == "day"
                        ? DayBoard.Of(facts, Today, width, height, double.PositiveInfinity)
                        : WeekBoard.Of(facts, Sunday, hours: true, width, height, figured: true);
                    foreach (var now in parts.OfType<BoardFill>().Where(f => f is { Paint: BoardPaint.Role, Role: ColourRole.TextPrimary, Box.Height: 2 }))
                    {
                        lines++;
                        failures.AddRange(parts.OfType<BoardText>().Where(t =>
                        {
                            var air = Math.Floor((t.Step.LineHeight - t.Step.FontSize) / 2);
                            var said = t.Lines > 1 ? t.Box.Width : Math.Min(t.Box.Width, t.Pieces.Sum(p => Near(p.Text, t.Step with { SemiBold = p.Strong })));
                            var from = t.Align == BoardAlign.End ? t.Box.X + t.Box.Width - said : t.Box.X;
                            return now.Box.X < from + said && now.Box.X + now.Box.Width > from && now.Box.Y < t.Box.Y + t.Box.Height - air && now.Box.Y + 2 > t.Box.Y + air;
                        }).Select(t => $"{width}x{height} {minute}: {t.Pieces[0].Text}"));
                    }
                }
            }
        }

        Assert.True(lines > 0);
        Assert.True(failures.Count == 0, $"{failures.Count}:\n" + string.Join("\n", failures.Take(40)));
    }

    [Fact]
    public void S21895_the_smallest_agenda_says_whole_that_an_event_runs()
    {
        foreach (var facts in new[] { Real(now: At(23, 11, 20)), Real(now: At(23, 11, 20), locale: Locale.De) })
        {
            foreach (var width in new[] { 20.0, 30, 40 })
            {
                var said = Assert.Single(AgendaBoard.Of(facts, facts.Lines(Today, Today.AddDays(7), new EventListing()), width, 20).OfType<BoardText>());

                Assert.True(said.Pieces.Sum(p => Near(p.Text, said.Step with { SemiBold = p.Strong })) <= width, $"{width}: {said.Pieces[0].Text}");
            }
        }
    }

    [Theory]
    [InlineData(0.8)]
    [InlineData(1.05)]
    [InlineData(1.25)]
    public void S21895_a_countdown_is_whole_in_20_by_20_at_every_widget_scale(double scale)
    {
        var size = 20 / scale;
        foreach (var locale in new[] { Locale.En, Locale.De, Locale.Hi })
        {
            foreach (var minute in Enumerable.Range(0, 24 * 12).Select(i => i * 5))
            {
                var facts = Real(now: At(23, minute / 60, minute % 60), locale: locale);
                if (facts.Next is null)
                {
                    continue;
                }

                var parts = AgendaBoard.Of(facts, facts.Lines(Today, Today.AddDays(7), new EventListing()), size, size);
                if (parts.OfType<BoardText>().SingleOrDefault() is not { } said)
                {
                    // Not even the least step holds it: the event's colour, in the middle.
                    Assert.Equal(size / 2, Assert.Single(parts.OfType<BoardFill>()).Box.X + 1);
                    Assert.NotEqual(Locale.En, locale);
                    continue;
                }

                Assert.True(said.Step == FamilyType.Caption || said.Step == BoardWords.Least, $"{size}: {said.Text} in {said.Step.FontSize}");
                Assert.True(said.Pieces.Sum(p => Near(p.Text, said.Step with { SemiBold = p.Strong || said.Step.SemiBold })) <= size, $"{size}: {said.Text}");
                Assert.Contains(said.Text, c => !char.IsDigit(c));
            }
        }
    }

    [Theory]
    [InlineData(0.8)]
    [InlineData(1.05)]
    [InlineData(1.25)]
    public void S21890_the_weeks_figure_keeps_its_unit_in_20_by_20_at_every_widget_scale(double scale)
    {
        var size = 20 / scale;
        var said = Assert.Single(WeekBoard.Of(Real([Timed("Workshop", 24, 8, 0, 720, "Room 4.12")]), Sunday, hours: false, size, size, figured: false).OfType<BoardText>());

        Assert.Equal("12h", said.Text);
        Assert.True(Near(said.Text, said.Step with { SemiBold = true }) <= size);
    }

    [Theory]
    [InlineData(770, 398)]
    [InlineData(770, 430)]
    [InlineData(900, 568)]
    public void S21893_a_whole_days_name_folds_where_the_day_has_nothing_booked(double width, double height)
    {
        var parts = WeekBoard.Of(Real(now: At(23, 10, 42)), Sunday, hours: true, width, height, figured: false);
        var name = Assert.Single(parts.OfType<BoardText>(), t => t.Text == "Weekend in the mountains");

        Assert.Equal(2, name.Lines);
        Assert.True(Near(name.Text, name.Step) * 1.15 <= 2 * name.Box.Width, $"{name.Box.Width} wide");
        Assert.DoesNotContain(parts.OfType<BoardText>(), t => t != name && t.Box.X < name.Box.X + name.Box.Width && t.Box.X + t.Box.Width > name.Box.X
            && t.Box.Y < name.Box.Y + name.Box.Height && t.Box.Y + t.Box.Height > name.Box.Y);
    }

    [Fact]
    public void S21892_the_mark_of_now_runs_into_no_letters()
    {
        var failures = new List<string>();
        foreach (var hour in Enumerable.Range(8, 12))
        {
            var facts = Real(now: At(23, hour, 20));
            foreach (var width in Wides.Where(w => w >= 100))
            {
                foreach (var height in Highs.Where(h => h >= 100))
                {
                    var parts = WeekBoard.Of(facts, Sunday, hours: false, width, height, figured: false);
                    foreach (var track in parts.OfType<BoardTrack>().Where(t => t.Track.Now is not null))
                    {
                        var x = track.Box.X + (track.Track.Now!.Value * track.Box.Width);
                        var (top, foot) = (track.Box.Y, track.Box.Y + track.Mark + (2 * track.Over));
                        failures.AddRange(parts.OfType<BoardText>().Where(t =>
                        {
                            var air = (t.Step.LineHeight - t.Step.FontSize) / 2;
                            var said = t.Lines > 1 ? t.Box.Width : Math.Min(t.Box.Width, t.Pieces.Sum(p => Near(p.Text, t.Step with { SemiBold = p.Strong })));
                            var from = t.Box.X + ((t.Box.Width - said) * (t.Align switch { BoardAlign.End => 1, BoardAlign.Centre => 0.5, _ => 0 }));
                            return x + 1 > from && x - 1 < from + said && top < t.Box.Y + t.Box.Height - air && foot > t.Box.Y + air;
                        }).Select(t => $"{width}x{height} {hour}: {t.Pieces[0].Text}"));
                    }
                }
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count}:\n" + string.Join("\n", failures.Take(40)));
    }

    [Fact]
    public void S21895_a_card_that_says_when_or_who_says_it_in_every_larger_one()
    {
        var failures = new List<string>();
        foreach (var (now, marked) in new[] { (At(23, 10, 42), false), (At(23, 11, 10), false), (At(23, 8, 5), false), (At(23, 10, 42), true), (At(23, 11, 10), true) })
        {
            var facts = Real(now: now);
            var until = ScheduleWords.When(facts.Locale, facts.Next!, facts.Scope.Now, facts.Scope.Zone);
            var said = new Dictionary<(double, double), (bool Until, bool Name)>();
            foreach (var width in Enumerable.Range(4, 14).Select(i => i * 10.0))
            {
                foreach (var height in Enumerable.Range(2, 23).Select(i => i * 10.0))
                {
                    var (_, end, top) = marked ? BoardSheet.MarkIn(width, height) : default;
                    var texts = AgendaBoard.Of(facts with { Marked = marked && end <= 0 && top <= 0 }, facts.Lines(Today, Today.AddDays(7), new EventListing()), width - end, height - top).OfType<BoardText>().ToList();
                    said[(width, height)] = (texts.Any(t => t.Text.Contains(until, StringComparison.Ordinal)), texts.Any(t => t.Opens == facts.Next));
                    failures.AddRange(texts.Where(t => t.Box.Y < 0 || t.Box.Y + t.Box.Height > height - top).Select(t => $"{width}x{height}: {t.Text} outside"));
                    foreach (var before in new[] { (width - 10, height), (width, height - 10) })
                    {
                        if (said.TryGetValue(before, out var less) && ((less.Until && !said[(width, height)].Until) || (less.Name && !said[(width, height)].Name)))
                        {
                            failures.Add($"{(marked ? "stale " : "")}{width}x{height} says less than {before}: {string.Join(" | ", texts.Select(t => t.Text))}");
                        }
                    }
                }
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count}:\n" + string.Join("\n", failures.Take(40)));
    }

    [Fact]
    public void S21895_the_agendas_own_row_takes_a_second_line_for_the_name()
        => Assert.All(new[] { 180.0, 200, 240 }, width => Assert.True(Assert.Single(AgendaBoard.Of(Real(), Real().Lines(Today, Today.AddDays(7), new EventListing()), width, 60).OfType<BoardRow>()).Folds));

    [Fact]
    public void S21881_a_line_20_high_is_a_caption_in_every_board()
    {
        foreach (var width in new[] { 120.0, 200, 600 })
        {
            Assert.All(DayBoard.Of(Real(), Today, width, 20, double.PositiveInfinity).Concat(WeekBoard.Of(Real(), Sunday, hours: false, width, 20, figured: false)).OfType<BoardText>(),
                t => Assert.Equal(FamilyType.Caption.FontSize, t.Step.FontSize));
        }
    }

    [Fact]
    public void S21892_the_mark_of_now_never_meets_todays_pill()
    {
        var failures = new List<string>();
        foreach (var width in Wides.Where(w => w >= 100))
        {
            foreach (var height in Highs.Where(h => h >= 100))
            {
                var parts = WeekBoard.Of(Real(), Sunday, hours: false, width, height, figured: false);
                foreach (var pill in parts.OfType<BoardFill>().Where(f => f.Role == ColourRole.Accent && f.Paint == BoardPaint.Role))
                {
                    failures.AddRange(parts.OfType<BoardTrack>().Where(t => t.Track.Now is not null && t.Box.X < pill.Box.X + pill.Box.Width
                        && t.Box.Y < pill.Box.Y + pill.Box.Height && t.Box.Y + t.Box.Height > pill.Box.Y).Select(t => $"{width}x{height}: {t.Box} on {pill.Box}"));
                }
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count}:\n" + string.Join("\n", failures.Take(40)));
    }

    [Theory]
    [InlineData(400)]
    [InlineData(800)]
    [InlineData(1000)]
    public void S21882_a_day_with_nothing_to_come_has_its_track_over_the_whole_width(double width)
    {
        var track = DayBoard.Of(Real([], born: false), Today, width, 460, double.PositiveInfinity).OfType<BoardTrack>().First();

        Assert.Equal(width - (2 * BoardSheet.Side), track.Box.Width);
    }

    [Theory]
    [InlineData("day")]
    [InlineData("tracks")]
    [InlineData("agenda")]
    public void S20827_a_low_transparent_board_draws_nothing_past_its_card(string kind)
    {
        var failures = new List<string>();
        foreach (var facts in new[] { Real(), Real([], born: false), Real(locale: Locale.De) })
        {
            foreach (var width in Wides.Where(w => w >= 100))
            {
                for (var height = 30.0; height <= 140; height += 2)
                {
                    var (over, foot) = BoardSheet.Over(height);
                    var tall = height + over + foot;
                    if (kind == "agenda" && AgendaBoard.Lists(width, height))
                    {
                        continue;
                    }

                    var parts = kind switch
                    {
                        "day" => DayBoard.Of(facts, Today, width, tall, double.PositiveInfinity),
                        "agenda" => AgendaBoard.Of(facts, facts.Lines(Today, Today.AddDays(7), new EventListing()), width, tall),
                        _ => WeekBoard.Of(facts, Sunday, hours: false, width, tall, figured: false),
                    };
                    
                    // The letters, not the empty part of their line.
                    failures.AddRange(parts.OfType<BoardText>().Where(p => ((p.Step.LineHeight - p.Step.FontSize) / 2) is var air && (p.Box.Y + air < over || p.Box.Y + p.Box.Height - air - over > height)).Select(p => $"{width}x{height}: {p.Box}"));
                }
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count}:\n" + string.Join("\n", failures.Take(60)));
    }

    [Fact]
    public void S21883_a_title_bar_never_cuts_its_date_nor_costs_the_search_for_its_figure()
    {
        foreach (var width in Wides)
        {
            Assert.False(CalendarForms.Of(new CalendarWeekConfig(), width, 400, 95, marked: true).Form == CalendarForm.Headed && width < 95 + 24 + 20, $"{width}");
            Assert.True(!CalendarForms.Figured(width, 95, 95, false) || CalendarForms.Of(new CalendarWeekConfig(), width, 400, 95).Search, $"{width}");
        }

        Assert.True(CalendarForms.Figured(300, 85, 95, false));
    }

    [Fact]
    public void S21885_another_day_counts_what_it_has_and_has_no_next_event()
    {
        // Saturday has the trip alone; Monday's first event is not the next one, which is today's.
        var facts = Real([.. Full, Timed("Standup", 28, 9, 0, 15)]);
        Assert.Contains("1 event", Texts(Day(300, 400, facts, Today.AddDays(3))));
        Assert.DoesNotContain("No events", Texts(Day(300, 400, facts, Today.AddDays(3))));
        var rows = Day(700, 400, facts, Today.AddDays(3)).OfType<BoardRow>().ToList();
        Assert.Contains(rows, r => r.Row.Name == "Standup");
        Assert.DoesNotContain(rows, r => r.Row.Next || r.Row.Soon.Length > 0);
        Assert.All(rows, r => Assert.Equal(700, r.Box.Width)); // without a field the rows have the whole card
        Assert.Equal("No events", Texts(Day(300, 400, Real([], born: false), Today.AddDays(3)))[0]);
    }

    [Fact]
    public void S21886_the_field_says_of_the_next_event_what_its_block_has_no_room_for()
    {
        var parts = Day(300, 310, Real());
        Assert.Contains("in 18m · Room 4.12 · Ana Silva", Texts(parts));
        Assert.Single(parts.OfType<BoardJoin>());
        Assert.Contains(parts.OfType<BoardText>(), t => t.Text == Review && Near(Review, FamilyType.BodyStrong) <= t.Box.Width);

        // On a block of the least height the letters stand on its middle.
        var block = parts.OfType<BoardFill>().First(f => f.Opens?.Subject == "1:1 with Sam" && f.Paint == BoardPaint.Role);
        Assert.Equal(16, block.Box.Height);
        Assert.Equal(block.Box.Y - 3, parts.OfType<BoardText>().First(t => t.Text == "1:1 with Sam").Box.Y);
    }

    [Fact]
    public void S21892_a_day_listed_under_the_week_has_no_names_under_its_track()
    {
        for (var height = 400; height <= 1100; height += 20)
        {
            var parts = Tracks(500, height, Real());
            var listed = parts.OfType<BoardRow>().Where(r => r.Row.Event is not null && !(r.Box.Height == 30 && r.Row.Next)).Select(r => r.Row.Event!.Id).ToHashSet();
            Assert.DoesNotContain(parts.OfType<BoardText>(), t => t.Opens is { } e && listed.Contains(e.Id));
        }

        Assert.Contains(Tracks(500, 1100, Real()).OfType<BoardRow>(), r => r.Row.Name == "Retro");
    }

    [Fact]
    public void S21893_the_hours_say_the_next_event_and_each_days_hours()
    {
        var parts = WeekBoard.Of(Real(), Sunday, hours: true, 770, 400, figured: true);
        Assert.Contains(parts.OfType<BoardRow>(), r => r.Row is { Next: true, Soon: "in 18m" });
        Assert.Contains("2h 45m", Texts(WeekBoard.Of(Real([.. Full.Where(e => e.Subject != "Standup")]), Sunday, hours: true, 770, 400, figured: true)));
        Assert.Contains("all day", Texts(WeekBoard.Of(Real(), Sunday, hours: false, 300, 200, figured: true)));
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
        => Assert.Equal((1, 6, 6, 6), (DayBoard.DaysAhead(300, 280), DayBoard.DaysAhead(640, 200), DayBoard.DaysAhead(200, 400), DayBoard.DaysAhead(300, 800)));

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
        var parts = WeekBoard.Of(Facts(), Sunday, hours: false, 300, 200, figured: true);
        var tracks = parts.OfType<BoardTrack>().ToList();
        Assert.Equal(7, tracks.Count);
        Assert.Single(tracks.Select(t => (t.Box.X, t.Box.Width, t.Track.Span)).Distinct());
        Assert.Equal(["1h 15m", "1h 15m"], Texts(parts).Where(t => t is "1h 15m"));
        Assert.Single(parts.OfType<BoardRow>()); // the next event, the last line
    }

    [Fact]
    public void S21892_a_day_too_full_leaves_out_what_is_there_every_day_and_counts_it()
    {
        var texts = Texts(Tracks(230, 480));
        Assert.Contains("Design review", texts);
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

    // ---- the agenda's list ([S-21898]) ----------------------------------------------------------------------------

    private static AgendaLines Listed(BoardFacts? facts = null, int most = 40, bool gaps = true) => AgendaLines.Of(facts ?? Facts(), Today.AddDays(13), most, gaps);

    private static ItemLay Laid(AgendaLines list, ItemDensity density, double width, double height, int first = 0)
        => ItemLayout.Grouped(ItemDensities.Style(density), list.Items, width, height, WidgetGround.Card, new ItemShape(false, true, true, false, false, Action: true) { Flow = ItemFlow.One }, ItemGrid.Default(), first);

    [Fact]
    public void S21898_the_agenda_lists_today_without_a_heading_and_every_later_day_under_its_own()
    {
        var list = Listed();
        Assert.Null(list.Items[0].Heading);
        for (var i = 1; i < list.Items.Count; i++)
        {
            Assert.Equal(list.Days[i] != list.Days[i - 1], list.Items[i].Heading is not null);
        }

        Assert.Equal(list.Items.Count, list.Items.Select(i => i.Id).Distinct().Count());
        Assert.All(list.Items, i => Assert.NotNull(i.Event));
        Assert.Contains(list.Items, i => i.After == "45m free");
        Assert.DoesNotContain(Listed(gaps: false).Items, i => i.After.Length > 0);
    }

    [Theory]
    [InlineData(ItemDensity.Compact, 30)]
    [InlineData(ItemDensity.Dense, 40)]
    [InlineData(ItemDensity.Regular, 60)]
    public void S21898_every_item_has_its_sizes_height_headings_30_and_free_time_20_in_one_column(ItemDensity density, double row)
    {
        var lay = Laid(Listed(), density, 900, 4000);
        Assert.All(lay.Boxes, b => Assert.Equal((0, 900, row), (b.X, b.Width, b.Height)));
        Assert.Contains(lay.Between, l => l is { Kind: ItemStackKind.Heading, Height: 30 });
        Assert.Contains(lay.Between, l => l is { Kind: ItemStackKind.Quiet, Height: 20 });
    }

    [Fact]
    public void S21898_with_nothing_left_today_the_list_says_until_when()
    {
        Assert.Equal("Nothing until Thu, Dec 24", Listed(Facts(now: At(23, 23), born: false)).Items[0].Heading?.Text);
        Assert.Empty(Listed(Facts([], born: false)).Items);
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
