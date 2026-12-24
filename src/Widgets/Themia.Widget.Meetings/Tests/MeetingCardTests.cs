using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Xunit;

namespace Themia.Widget.Meetings.Tests;

/// <summary>
/// [S-21900]..[S-21906] The Meeting's card in every box, by its drawn texts: every 10 from 20 to 800 both ways, in every state, on both clocks. A
/// larger card says all a smaller one did, nothing but a name is ever cut, nothing overlaps, every length is whole.
/// </summary>
public sealed class MeetingCardTests
{
    private const double Eps = 0.001;

    private static readonly DateTimeOffset Today = new(2026, 12, 23, 0, 0, 0, TimeSpan.Zero);

    private static CalendarEvent At(string subject, double hour, double minutes, string? place = null, string? who = null, bool joins = false) => new()
    {
        Id = subject.Length > 0 ? subject : "untitled",
        Subject = subject,
        Start = Today.AddHours(hour),
        End = Today.AddHours(hour).AddMinutes(minutes),
        AccountId = "a",
        Location = place,
        Organizer = who,
        JoinUrl = joins ? "https://teams.microsoft.com/l/meetup-join/x" : null,
    };

    private static readonly CalendarEvent Review = At("Design review: new onboarding", 11, 45, "Room 4.12 · Microsoft Teams", "Ana Silva", joins: true);

    private static readonly CalendarEvent[] After =
    [
        At("Lunch with Lena", 12.5, 60, "Café am See"),
        At("1:1 with Sam", 14, 30, "Room 3.02", "Robin"),
        At("Budget check-in with Northwind", 16, 30, "Microsoft Teams", "Bea", joins: true),
        At("Standup", 33, 15),
        At("Status call", 38, 60),
        At("Planning", 58, 60),
    ];

    private static readonly string Long = "Design review of the new onboarding with the product, research and support teams, second round";

    private static readonly string[] States = ["next", "soon", "far", "running", "ending", "no link", "no organiser", "bare", "stale", "alone", "tomorrow", "later", "short name", "long name", "untitled", "overlap", "last"];

    public static TheoryData<string, string> Cases
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var state in States)
            {
                data.Add(state, "en");
                data.Add(state, "de");
            }

            return data;
        }
    }

    /// <summary>A text's width without the app: Segoe's letters to a twentieth of their size.</summary>
    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Sum(Letter) * step.FontSize * (step.SemiBold ? 1.04 : 1));

    private static double Letter(char letter) => letter switch
    {
        ' ' or '\'' or 'I' or '`' or 'i' or 'j' or 'l' or '|' or ',' or '.' or ':' or ';' or '′' or '·' => 0.26,
        '!' or '(' or ')' or 'f' or 'J' or 'r' or 't' => 0.34,
        '-' or '/' or '?' or 'L' or 'c' or 's' or 'x' or 'z' => 0.44,
        'E' or 'F' or 'a' or 'k' or 'v' or 'y' or '–' => 0.51,
        'D' or 'G' or 'H' or 'U' or 'N' or 'O' or 'Q' or 'w' => 0.72,
        '%' or '&' or 'm' or 'M' or '…' => 0.86,
        'W' or '@' => 0.95,
        'A' or 'B' or 'C' or 'K' or 'R' or 'V' or 'X' or 'b' or 'd' or 'g' or 'o' or 'p' or 'q' => 0.6,
        _ => 0.55,
    };

    /// <summary>The name a row keeps beside its parts, on the stronger step.</summary>
    private static readonly double HeldName = Wide(EventRowLayout.HeldName, FamilyType.BodyStrong);

    private sealed record Case(CalendarEvent Meeting, MeetingSaid Said, IReadOnlyList<EventLine> Then, Locale Locale);

    private static Case Of(string state, string code = "en")
    {
        var locale = code == "de" ? Locale.De : Locale.En;
        var meeting = state switch
        {
            "no link" => Review with { JoinUrl = null },
            "no organiser" => Review with { Organizer = null },
            "bare" => Review with { JoinUrl = null, Location = null, Organizer = null },
            "tomorrow" => Review with { Start = Review.Start.AddDays(1), End = Review.End.AddDays(1) },
            "later" => Review with { Start = Review.Start.AddDays(5), End = Review.End.AddDays(5) },
            "short name" => Review with { Subject = "Standup" },
            "long name" => Review with { Subject = Long },
            "untitled" => Review with { Subject = string.Empty },
            "last" => Review with { Start = Today.AddHours(20), End = Today.AddHours(20.5) },
            _ => Review,
        };
        CalendarEvent[] events = state switch
        {
            "alone" => [meeting],
            "overlap" => [meeting, At("Lunch with Lena", 11.5, 120, "Café am See"), .. After[1..]],
            _ => [meeting, .. After],
        };
        var now = state switch
        {
            "soon" => Today.AddHours(10).AddMinutes(57),
            "far" => Today.AddHours(9).AddMinutes(20),
            "running" => Today.AddHours(11).AddMinutes(20),
            "ending" => Today.AddHours(11).AddMinutes(43),
            "last" => Today.AddHours(19),
            _ => Today.AddHours(10).AddMinutes(42),
        };
        var scope = new EventScope(now, TimeZoneInfo.Utc, locale, _ => null, _ => null);
        var then = MeetingWords.Then(meeting, events, scope);
        return new Case(meeting, MeetingWords.Of(meeting, events, new MeetingConfig(), scope, code == "de" ? (72, 24) : (40, 24), 34, then, stale: state == "stale"), then, locale);
    }

    private static IEnumerable<double> Steps => Enumerable.Range(2, 79).Select(i => i * 10.0);

    /// <summary>How many letters of <paramref name="text"/> its lines show, folded at its words, the last line cut with an ellipsis.</summary>
    private static int Letters(MeetingText text)
    {
        var words = text.Text.Split(' ');
        var (at, lines) = (0, 1);
        var line = string.Empty;
        foreach (var word in words)
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (Wide(longer, text.Step) <= text.Box.Width)
            {
                line = longer;
                continue;
            }

            if (lines == text.Lines || line.Length == 0)
            {
                while (longer.Length > 0 && Wide(longer + "…", text.Step) > text.Box.Width)
                {
                    longer = longer[..^1];
                }

                return at + longer.Length;
            }

            at += line.Length + 1;
            lines++;
            line = word;
        }

        return text.Text.Length;
    }

    /// <summary>What a card draws: every text, after cutting, and the letters of its name.</summary>
    private static (HashSet<string> Facts, int Name, bool Held) Drawn(MeetingPlan plan, Case at, double width, List<string> cut)
    {
        var (said, zone) = (at.Said, TimeZoneInfo.Utc);
        var texts = new List<string>();
        void Text(MeetingText text, bool mayCut = false)
        {
            if (!text.Shown)
            {
                return;
            }

            var letters = Letters(text);
            if (letters < text.Text.Length && !mayCut)
            {
                cut.Add($"'{text.Text}' in {text.Box.Width}");
            }

            texts.Add(letters < text.Text.Length ? text.Text[..letters] + "…" : text.Text);
        }

        Text(plan.When);
        Text(plan.Span);
        Text(plan.Place, mayCut: said.Places.Count > 0 && plan.Place.Text == said.Places[^1]);
        Text(plan.Who, mayCut: true);
        Text(plan.After);
        if (plan.Short >= 0)
        {
            texts.Add(said.Short[plan.Short].Text);
        }

        foreach (var row in plan.Facts.Concat(plan.Days))
        {
            var column = plan.Facts.Contains(row) ? plan.FactsBox.Width : plan.DaysBox.Width;
            var boxes = FactRows.Of(row, column, Wide(row.Name, FamilyType.Caption), [.. row.Values.Select(v => Wide(v.Text, FamilyType.Body))]);
            var value = row.Values[boxes.Said].Text;
            if (Wide(value, FamilyType.Body) > boxes.Value.Width)
            {
                cut.Add($"'{value}' in a row");
            }

            texts.Add(value);
        }

        var facts = new HashSet<string>(StringComparer.Ordinal);
        void Says(string fact, params string[] ways)
        {
            if (ways.Any(way => way.Length > 0 && texts.Any(t => t.Contains(way, StringComparison.OrdinalIgnoreCase))))
            {
                facts.Add(fact);
            }
        }

        Says("when", [said.When.Text, .. said.Short.Select(v => v.Text)]);
        Says("start", ScheduleWords.Clock(at.Locale, at.Meeting.Start, zone), ScheduleWords.Range(at.Locale, at.Meeting, zone));
        Says("end", ScheduleWords.Clock(at.Locale, at.Meeting.End, zone));
        if (said.Run is not null)
        {
            facts.Remove("start");
            Says("left", [.. said.Short.Select(v => v.Text)]);
        }

        foreach (var part in said.Places.Take(1).SelectMany(p => p.Split(ScheduleWords.Dot)))
        {
            Says(part, part);
        }

        Says("who", said.Who?.Values[0].Text ?? string.Empty);
        Says("free", said.Free?.Values[^1].Text ?? string.Empty);
        foreach (var day in plan.Days)
        {
            facts.Add(day.Name);
        }

        foreach (var line in at.Then.Take(plan.ThenLines))
        {
            facts.Add("after: " + (line.Row?.Name ?? line.Text));
        }

        if (at.Then.FirstOrDefault(l => l.IsItem)?.Row is { } next && texts.Any(t => t.Contains(next.Name, StringComparison.Ordinal)))
        {
            facts.Add("after: " + next.Name);
        }

        void If(bool shown, string part)
        {
            if (shown)
            {
                facts.Add(part);
            }
        }

        If(plan.Join.Width > 0, "join");
        If(plan.Run.Width > 0, "run");
        If(plan.Track.Width > 0, "track");
        If(plan.ThenHead, "then's heading");
        // [S-21910] The mark of a failed sync takes its room from the name.
        var mark = plan.Stale.Width > 0 ? plan.Stale.Width + FamilySpace.S1 : 0;
        return (facts, plan.Name.Shown ? Letters(plan.Name) : 0, plan.Name.Box.Width + mark >= HeldName);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21900_a_larger_card_never_says_less_and_only_a_name_is_cut(string state, string code)
    {
        var at = Of(state, code);
        var cuts = new List<string>();
        var bad = new List<string>();
        var says = new Dictionary<(double, double), (HashSet<string> Facts, int Name, bool Held)>();
        foreach (var w in Steps)
        {
            foreach (var h in Steps)
            {
                cuts.Clear();
                says[(w, h)] = Drawn(MeetingCard.For(w, h, at.Said, Wide), at, w, cuts);
                bad.AddRange(cuts.Select(c => $"{w}x{h} cuts {c}"));
            }
        }

        foreach (var ((w, h), here) in says)
        {
            foreach (var next in new[] { (w + 10, h), (w, h + 10) })
            {
                if (!says.TryGetValue(next, out var there))
                {
                    continue;
                }

                var lost = here.Facts.Except(there.Facts).ToList();
                if (lost.Count > 0)
                {
                    bad.Add($"{w}x{h} to {next}: loses {string.Join(", ", lost)}");
                }

                // [S-21907] Another part may come beside a name that keeps its held measure, as in the event rows.
                if (there.Name < here.Name && !there.Held)
                {
                    bad.Add($"{w}x{h} to {next}: {here.Name} letters of the name, then {there.Name}");
                }
            }
        }

        Assert.True(bad.Count == 0, $"{bad.Count}: " + string.Join(Environment.NewLine, bad.Take(40)));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21900_every_part_stands_whole_in_the_card_on_whole_lengths_over_no_other(string state, string code)
    {
        var said = Of(state, code).Said;
        foreach (var w in Steps)
        {
            foreach (var h in Steps)
            {
                Whole(w, h, MeetingCard.For(w, h, said, Wide));
            }
        }
    }

    private static void Whole(double w, double h, MeetingPlan plan)
    {
        var boxes = plan.Boxes.ToArray();
        Assert.NotEmpty(boxes);
        foreach (var b in boxes.Append(plan.Item))
        {
            Assert.True(b.X >= 0 && b.Y >= 0 && b.X + b.Width <= w + Eps && b.Y + b.Height <= h + Eps, $"{w}x{h}: {b} leaves the card");
            Assert.True(new[] { b.X, b.Y, b.Width, b.Height }.All(v => Math.Abs(v - Math.Round(v)) < Eps), $"{w}x{h}: {b} is not whole");
        }

        for (var i = 0; i < boxes.Length; i++)
        {
            for (var j = i + 1; j < boxes.Length; j++)
            {
                var (a, b) = (boxes[i], boxes[j]);
                Assert.False(a.X < b.X + b.Width - Eps && b.X < a.X + a.Width - Eps && a.Y < b.Y + b.Height - Eps && b.Y < a.Y + a.Height - Eps, $"{w}x{h}: {a} over {b}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21900_the_figure_is_a_step_a_Title_at_most_and_never_smaller_on_a_larger_card(string state, string code)
    {
        var said = Of(state, code).Said;
        double Size(double w, double h)
        {
            var plan = MeetingCard.For(w, h, said, Wide);
            return plan.When.Shown ? plan.When.Step.FontSize : FamilyType.Caption.FontSize;
        }

        foreach (var w in Steps)
        {
            foreach (var h in Steps)
            {
                var size = Size(w, h);
                Assert.Contains(size, new[] { FamilyType.CaptionSize, FamilyType.BodySize, FamilyType.TitleSize });
                Assert.True(size <= Size(w + 10, h) && size <= Size(w, h + 10), $"{w}x{h}: {size}");
            }
        }
    }

    /// <summary>Which parts a card has, whatever they say.</summary>
    private static string Parts(MeetingPlan plan) => string.Join(' ', new (string Name, bool Shown)[]
    {
        ("when", plan.When.Shown || plan.Short >= 0), ("span", plan.Span.Shown), ("name", plan.Name.Shown), ("place", plan.Place.Shown), ("who", plan.Who.Shown),
        ("after", plan.After.Shown), ("join", plan.Join.Width > 0), ("track", plan.Track.Width > 0), ($"facts{plan.Facts.Count}", true), ($"then{plan.ThenLines}", true), ("head", plan.ThenHead),
    }.Where(p => p.Shown).Select(p => p.Name));

    [Theory]
    [InlineData("next", "soon")]
    [InlineData("next", "far")]
    [InlineData("running", "ending")]
    [InlineData("next", "short name")]
    [InlineData("next", "long name")]
    [InlineData("next", "untitled")]
    [InlineData("next", "stale")]
    public void S21900_no_part_follows_todays_minutes_the_length_of_the_name_or_a_failed_sync(string one, string other)
    {
        foreach (var code in new[] { "en", "de" })
        {
            var (a, b) = (Of(one, code).Said, Of(other, code).Said);
            // [S-21910] Under the natural width the words give way to the mark of a failed sync.
            foreach (var w in Steps.Where(w => other != "stale" || w >= 300))
            {
                foreach (var h in Steps)
                {
                    Assert.True(Parts(MeetingCard.For(w, h, a, Wide)) == Parts(MeetingCard.For(w, h, b, Wide)),
                        $"{code} {w}x{h}: {one} has {Parts(MeetingCard.For(w, h, a, Wide))}, {other} {Parts(MeetingCard.For(w, h, b, Wide))}");
                }
            }
        }
    }

    [Fact]
    public void S21907_the_natural_card_says_how_long_until_when_and_what_beside_join()
    {
        foreach (var code in new[] { "en", "de" })
        {
            foreach (var state in new[] { "next", "running", "later", "stale" })
            {
                var plan = MeetingCard.For(300, 60, Of(state, code).Said, Wide);
                Assert.Equal((12.0, 288.0), (plan.Name.Box.X, plan.When.Box.X + plan.When.Box.Width));
                Assert.Equal(plan.Name.Box.Y, plan.When.Box.Y);

                // The mark of a failed sync takes its room from the name ([S-21910]).
                Assert.True(state == "stale" || plan.Name.Box.Width >= HeldName, $"{code} {state}: the name has {plan.Name.Box.Width}");
                Assert.Equal(288, plan.Join.X + plan.Join.Width);
                Assert.True(plan.Span.Box.X + plan.Span.Box.Width <= plan.Join.X - FamilySpace.S2, $"{code} {state}");
                Assert.True(state != "next" || plan.Span.Text.EndsWith(ScheduleWords.Dot + "Room 4.12", StringComparison.Ordinal), plan.Span.Text);
                Assert.Equal(new GraphBox(0, 0, 300, 60), plan.Item);
            }
        }

        Assert.Equal(new GraphBox(248, 28, 40, 24), MeetingCard.For(300, 60, Of("next").Said, Wide).Join);
        Assert.Equal("In 18m", MeetingCard.For(300, 60, Of("next").Said, Wide).When.Text);
    }

    [Fact]
    public void S21904_without_a_link_the_texts_take_joins_room_and_an_organiser_missing_moves_the_rows_up()
    {
        Assert.Equal(288, MeetingCard.For(300, 80, Of("no link").Said, Wide).Name.Box is var name ? name.X + name.Width : 0);
        Assert.Equal(["Where", "After"], MeetingCard.For(300, 140, Of("no organiser").Said, Wide).Facts.Select(f => f.Name));
        Assert.Equal(["Where", "With", "After"], MeetingCard.For(300, 200, Of("next").Said, Wide).Facts.Select(f => f.Name));
    }

    [Theory]
    [InlineData(100, 20, true)]
    [InlineData(120, 30, true)]
    [InlineData(300, 30, false)]
    public void S21901_alone_on_its_line_how_long_is_left_is_told_from_how_long_until(double width, double height, bool alone)
    {
        Assert.Equal(alone, MeetingCard.For(width, height, Of("running").Said, Wide).Left);
        Assert.False(MeetingCard.For(width, height, Of("next").Said, Wide).Left);
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void S21910_after_a_failed_sync_every_card_from_60_by_30_has_the_mark_on_its_first_line_behind_the_name_or_the_last_text(string code)
    {
        foreach (var state in new[] { "next", "soon", "far", "running", "ending", "tomorrow", "later", "no link", "short name", "long name" })
        {
            var said = Of(state, code).Said with { Stale = true };
            foreach (var w in Enumerable.Range(20, 780).Select(i => (double)i).Append(1200))
            {
                foreach (var h in Steps)
                {
                    var plan = MeetingCard.For(w, h, said, Wide);
                    if (w % 10 == 0)
                    {
                        Whole(w, h, plan);
                    }

                    if (plan.Stale.Width == 0)
                    {
                        Assert.True(w < 60, $"{code} {state} {w}x{h}: no mark");
                        continue;
                    }

                    var at = $"{code} {state} {w}x{h}: {plan.Stale}";
                    Assert.True(plan.Stale.Width == FamilyShape.Icon && plan.Stale.Height == FamilyShape.Icon && plan.Stale.X >= 0 && plan.Stale.X + plan.Stale.Width <= w, at);
                    GraphBox[] texts = [plan.When.Box, plan.Span.Box, plan.Name.Box, plan.Short >= 0 ? plan.ShortBox : default];
                    var top = texts.Where(b => b.Width > 0).Min(b => b.Y);
                    var line = texts.Where(b => b.Width > 0 && b.Y < plan.Stale.Y + plan.Stale.Height && plan.Stale.Y < b.Y + b.Height).ToList();
                    Assert.True(line.Any(b => b.Y == top), $"{at} is not on the first line");

                    // Behind the name where that leads the line, else behind the last text of it.
                    var first = line.MinBy(b => b.X);
                    var lead = plan.Name.Shown && first == plan.Name.Box ? first : line.MaxBy(b => b.X + b.Width);
                    Assert.True(plan.Stale.X == lead.X + lead.Width + FamilySpace.S1, $"{at} behind {lead}");
                    Assert.True(line.Where(b => b.X > plan.Stale.X).Append(plan.Join.Y < plan.Stale.Y + plan.Stale.Height ? plan.Join : default)
                        .All(b => b.Width == 0 || b.X >= plan.Stale.X + plan.Stale.Width + FamilySpace.S1), $"{at} touches what follows, Join {plan.Join}");
                }
            }
        }
    }

    public static TheoryData<string> Codes => ["en", "de"];

    [Fact]
    public void S21903_a_long_name_has_the_cards_whole_width_beside_join()
    {
        var plan = MeetingCard.For(460, 300, Of("long name").Said, Wide);
        Assert.Equal((2, plan.Join.X - FamilySpace.S2), (plan.Name.Lines, plan.Name.Box.X + plan.Name.Box.Width));
    }

    [Fact]
    public void S21905_a_card_splits_only_where_the_right_half_holds_a_row_with_all_its_parts()
    {
        var said = Of("next").Said;
        var whole = EventRowLayout.Arrivals(EventRowLayout.TimeColumn(Strings.Current, Wide), Wide).Place + 1;
        foreach (var w in Steps.Where(w => w >= 300).Concat([900, 1000, 1100, 1200]))
        {
            foreach (var h in Steps)
            {
                var plan = MeetingCard.For(w, h, said, Wide);
                Assert.True(plan.Then.Width == 0 || plan.Then.Width >= Math.Min(w, whole), $"{w}x{h}: {plan.Then}");
            }
        }

        Assert.Equal(0, MeetingCard.For(800, 300, said, Wide).Then.X);
        Assert.True(MeetingCard.For(1200, 300, said, Wide).Then.X > 0);
    }

    [Fact]
    public void S21900_a_card_says_one_thing_once()
    {
        var at = Of("next");
        foreach (var plan in new[] { MeetingCard.For(400, 400, at.Said, Wide), MeetingCard.For(800, 400, at.Said, Wide) })
        {
            Assert.True(plan.ThenLines > 0);
            Assert.Equal("45m free", plan.Facts.Single(f => f.Name == "After").Values.Single().Text);
            Assert.DoesNotContain(plan.Days, d => d.Values.Any(v => v.Text.Contains("more", StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void S21904_the_item_ends_under_the_meetings_own_parts_where_others_follow()
    {
        var plan = MeetingCard.For(400, 400, Of("next").Said, Wide);
        Assert.Equal(plan.FactsBox.Y + plan.FactsBox.Height, plan.Item.Height);
        Assert.True(plan.Track.Y >= plan.Item.Height && plan.Then.Y >= plan.Track.Y + plan.Track.Height);
    }

    [Theory]
    [InlineData(20, 20, 2)]
    [InlineData(80, 20, 0)]
    public void S21901_the_smallest_cards_say_the_longest_way_that_fits(double w, double h, int at)
    {
        Assert.Equal(at, MeetingCard.For(w, h, Of("next").Said, Wide).Short);

        // Under way too: how long is left, never only a mark.
        Assert.True(MeetingCard.For(w, h, Of("running").Said, Wide).Short >= 0);
    }

    [Fact]
    public void S21913_while_the_first_answer_is_out_its_word_stands_quietly_wherever_it_fits()
    {
        var loading = MeetingWords.Waiting("Loading");
        foreach (var w in Steps)
        {
            foreach (var h in Steps)
            {
                var plan = MeetingCard.For(w, h, loading, Wide);
                Whole(w, h, plan);
                Assert.False(plan.When.Shown);
                Assert.Equal(plan.Place.Shown, plan.Icon.Width == 0);
                Assert.True(w < 60 || plan.Place.Shown, $"{w}x{h}");
            }
        }
    }

    [Fact]
    public void S21900_a_transparent_card_reaches_its_edges()
    {
        var plan = MeetingCard.For(300, 60, Of("next").Said, Wide, bare: true);
        Assert.Equal((0.0, 300.0), (plan.Name.Box.X, plan.Join.X + plan.Join.Width));

        var halves = MeetingCard.For(1200, 300, Of("next").Said, Wide, bare: true);
        Assert.True(halves.Then.X - (halves.Track.X + halves.Track.Width) >= 2 * FamilySpace.Inset, "the halves run into each other");
    }
}
