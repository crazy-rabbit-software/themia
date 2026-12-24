using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-21280]..[S-21312] The four word faces (own text, quote, header, icon) over every box a card can be, 20 to 800 on both axes
/// in the grid's cells: every step the family's, every place a whole DIP, nothing over anything else or outside the box, left and
/// right alike, and a larger box never says less nor says it smaller.
/// </summary>
public class WordArrangementTests
{
    private static WordBox Measure(string words, TypeStep step, double width) => SegoeRuler.Measure(words, step, width);

    private static readonly int[] Sides = [.. Enumerable.Range(2, 79).Select(i => i * 10)];

    /// <summary>Every box: its plan sound by itself, and against the one a cell narrower and the one a cell lower.</summary>
    private static void Walk(string what, Func<double, double, WordPlan> plan, Action<string, WordPlan, WordPlan>? larger = null, bool centred = false)
    {
        var plans = new Dictionary<(int, int), WordPlan>();
        foreach (var w in Sides)
        {
            foreach (var h in Sides)
            {
                var here = plans[(w, h)] = plan(w, h);
                var at = $"{what} {w}x{h}";
                Sound(at, here, w, h, centred);
                if (larger is not null)
                {
                    if (plans.TryGetValue((w - 10, h), out var narrower))
                    {
                        larger($"{at} from {w - 10}x{h}", narrower, here);
                    }

                    if (plans.TryGetValue((w, h - 10), out var lower))
                    {
                        larger($"{at} from {w}x{h - 10}", lower, here);
                    }
                }
            }
        }
    }

    private static bool Wider(WordPart part) => part.Text.Split(' ').Any(w => SegoeRuler.Wide(w, part.Step) > part.Width);

    /// <summary>The words a plan says of <paramref name="whole"/> in its parts of a role, each by its number: what a larger box may not lose.</summary>
    private static IEnumerable<string> Words(WordPlan plan, string role, string whole)
        => plan.All(role).Where(p => p.Text == whole || (p.Text.EndsWith('…') && whole.StartsWith(p.Text[..^1], StringComparison.Ordinal)) || whole.StartsWith(p.Text + " ", StringComparison.Ordinal))
            .Take(1).SelectMany(p => Enumerable.Range(1, p.Text.Split(' ').Length).Select(i => $"{role} word {i}"));

    private static void Sound(string at, WordPlan plan, double w, double h, bool centred)
    {
        Assert.True(plan.Parts.Count > 0 || plan.Glyph is not null, $"{at}: nothing");
        var boxes = plan.Parts.Select(p => (p.X, p.Y, p.Right, p.Bottom, p.Role)).ToList();
        if (plan.Glyph is { } glyph)
        {
            Assert.Contains(glyph.Size, FamilyShape.Icons);
            boxes.Add((glyph.X, glyph.Y, glyph.Right, glyph.Bottom, "glyph"));
        }

        foreach (var part in plan.Parts)
        {
            Assert.Contains(part.Step.FontSize, FamilyType.Sizes);
            Assert.Equal(FamilyType.LineOf(part.Step.FontSize), part.Step.LineHeight);
            Assert.True(part.Text.Length > 0, $"{at}: an empty {part.Role}");

            // The texts as drawn: whole in their lines, or a first word wider than the box.
            var drawn = Measure(part.Text, part.Step, part.Width + 0.01);
            Assert.True(part.ByInk || drawn.Lines <= part.Lines || (part.Role is "lead" or "rest" or "title" or "fact" or "name" && Wider(part)), $"{at}: {part.Role} \"{part.Text}\" is cut in {part.Width}");
        }

        foreach (var (x, y, right, bottom, role) in boxes)
        {
            Assert.True(x == Math.Round(x) && y == Math.Round(y), $"{at}: {role} stands at {x},{y}");
            Assert.True(x >= 0 && right <= w + 0.01 && y >= 0 && bottom <= h + 0.01, $"{at}: {role} {x},{y} to {right},{bottom} leaves the box");
        }

        for (var i = 0; i < boxes.Count; i++)
        {
            for (var j = i + 1; j < boxes.Count; j++)
            {
                var (a, b) = (boxes[i], boxes[j]);

                // An author at the end of the quote's last line, or a count at the lead's, shares its box, never its letters.
                if ((a.Role, b.Role) == ("quote", "author") || ((a.Role, b.Role) == ("lead", "count") && plan.Parts[i].Lines > 1))
                {
                    continue;
                }

                Assert.False(a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom, $"{at}: {a.Role} over {b.Role}");
            }
        }

        if (!centred && plan.Rule is { } rule)
        {
            Assert.Equal(rule.X, w - rule.X - rule.Width);
        }
    }

    // ---- own text -------------------------------------------------------------------------------------

    private static readonly string[][] Texts =
    [
        ["Focus"],
        ["Back at 14:00", "Lunch, then the dentist."],
        ["Back at 14:00", "Lunch, then the dentist.", "Ask Sam for anything urgent."],
        ["The keys are in the drawer under the printer", "Water the plants", "Close the window in the kitchen before you go", "Post", "Bins on Tuesday", "Call the plumber"],
    ];

    private static TextWords Words(string[] lines, bool headline = true)
        => new(lines, n => $"{n} more") { Headline = headline };

    [Fact]
    public void S21282_the_first_line_s_step_follows_the_box_as_the_two_tables_say()
    {
        Assert.Equal([12, 14, 20, 28, 40, 68, 96], TextArrangement.HeightCaps.Select(c => c.Size));
        Assert.Equal([12, 20, 28, 40, 68, 96], TextArrangement.WidthCaps.Select(c => c.Size));
        Assert.Equal(20, TextArrangement.Cap(300, 60));
        Assert.Equal(28, TextArrangement.Cap(300, 130));
        Assert.Equal(40, TextArrangement.Cap(300, 200));
        Assert.Equal(68, TextArrangement.Cap(600, 400));
        foreach (var w in Sides)
        {
            foreach (var h in Sides)
            {
                Assert.Contains(TextArrangement.Cap(w, h), FamilyType.Sizes);
                Assert.True(TextArrangement.Cap(w + 10, h) >= TextArrangement.Cap(w, h) && TextArrangement.Cap(w, h + 10) >= TextArrangement.Cap(w, h));
            }
        }
    }

    [Fact]
    public void S21282_a_larger_box_never_leads_smaller_nor_says_a_line_less()
    {
        foreach (var lines in Texts)
        {
            Walk(lines[0], (w, h) => TextArrangement.Arrange(Words(lines), w, h, Measure), (at, small, large) =>
            {
                Assert.True(large.Of("lead")!.Step.FontSize >= small.Of("lead")!.Step.FontSize || large.Of("lead")!.Text.Length > small.Of("lead")!.Text.Length || !large.LeftOut || large.All("rest").Count() > small.All("rest").Count(), $"{at}: leads at {large.Of("lead")!.Step.FontSize}, was {small.Of("lead")!.Step.FontSize}");
                Assert.True(large.All("rest").Count() >= small.All("rest").Count(), $"{at}: {large.All("rest").Count()} lines after it, was {small.All("rest").Count()}");
            });
        }
    }

    [Fact]
    public void S21285_a_line_is_whole_or_counted()
    {
        foreach (var lines in Texts)
        {
            Walk(lines[0], (w, h) =>
            {
                var plan = TextArrangement.Arrange(Words(lines), w, h, Measure);
                Assert.All(plan.All("rest"), p => Assert.Contains(p.Text, lines));
                var left = lines.Length - 1 - plan.All("rest").Count();
                var lead = plan.Of("lead")!;
                Assert.Equal(left > 0 || lead.Text != lines[0] || Measure(lead.Text, lead.Step, lead.Width).Broken, plan.LeftOut);
                Assert.True(plan.Of("count") is not { } end || end.Y >= lead.Bottom || lead.X + Measure(lead.Text, lead.Step, lead.Width).Last + 12 <= end.X, $"{w}x{h}: the count on the lead's words");
                Assert.True(plan.Of("count") is not { } count || count.Text == $"{left} more", $"{w}x{h}: {plan.Of("count")?.Text}, {left} left");
                return plan;
            });
        }
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void S21285_a_narrow_box_never_splits_a_word(bool headline, bool bare)
    {
        foreach (var lines in Texts)
        {
            Walk(lines[0], (w, h) =>
            {
                var plan = TextArrangement.Arrange(Words(lines, headline) with { Bare = bare }, w, h, Measure);
                Assert.All(plan.All("rest"), p => Assert.True(w >= 100 || !Measure(p.Text, p.Step, p.Width).Broken, $"{w}x{h}: {p.Text}"));
                return plan;
            }, (at, small, large) => Assert.True(large.All("rest").Count() >= small.All("rest").Count() || large.Of("lead")!.Step.FontSize > small.Of("lead")!.Step.FontSize, at));
        }
    }

    [Fact]
    public void S21283_what_stands_at_the_sizes_people_use()
    {
        WordPlan At(double w, double h) => TextArrangement.Arrange(Words(Texts[2]), w, h, Measure);
        static string Said(WordPlan plan) => string.Join(" | ", plan.Parts.Select(p => $"{p.Step.FontSize} {p.Text}"));

        Assert.Equal("12 B", Said(At(20, 20)));
        Assert.Equal("12 Back", Said(At(40, 20)));
        Assert.Equal("14 Back at 14:00 | 12 Lunch, then the dentist. | 12 1 more", Said(At(340, 30)));
        Assert.Equal("14 Back at 14:00 | 12 Lunch, then the dentist. | 12 Ask Sam for anything urgent.", Said(At(300, 60)));
        Assert.Equal("28 Back at 14:00 | 14 Lunch, then the dentist. | 14 Ask Sam for anything urgent.", Said(At(300, 130)));
        Assert.Equal("40 Back at 14:00 | 20 Lunch, then the dentist. | 20 Ask Sam for anything urgent.", Said(At(400, 200)));
        Assert.Equal("68 Back at 14:00 | 28 Lunch, then the dentist. | 28 Ask Sam for anything urgent.", Said(At(600, 400)));
    }

    [Fact]
    public void S21289_the_block_begins_at_the_top_and_stands_in_the_middle_of_a_small_box()
    {
        foreach (var headline in new[] { true, false })
        {
            foreach (var lines in Texts)
            {
                Walk(lines[0], (w, h) =>
                {
                    var plan = TextArrangement.Arrange(Words(lines, headline), w, h, Measure);
                    var (top, foot) = (plan.Parts.Min(p => p.Y), h - plan.Parts.Max(p => p.Bottom));
                    Assert.True(w >= 100 && h >= 100 ? top == (h < 120 ? 8 : 12) : Math.Abs(top - foot) <= 4, $"{w}x{h}: {top} over it, {foot} under it");
                    return plan;
                });
            }
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void S21286_a_larger_box_says_every_word_of_a_smaller_one(bool headline, bool bare)
    {
        foreach (var lines in Texts)
        {
            BoxWalk.Contain($"{lines[0]}, headline {headline}, bare {bare}", (w, h) =>
            {
                var plan = TextArrangement.Arrange(Words(lines, headline) with { Bare = bare }, w, h, Measure);
                return [.. Words(plan, "lead", lines[0]), .. plan.All("rest").Select(p => p.Text)];
            });
        }
    }

    [Fact]
    public void S21285_from_100_by_50_what_is_left_out_is_counted_unless_the_first_line_fills_the_box()
    {
        foreach (var lines in Texts)
        {
            foreach (var w in Sides.Where(w => w >= 100))
            {
                foreach (var h in Sides.Where(h => h >= 50))
                {
                    var plan = TextArrangement.Arrange(Words(lines), w, h, Measure);
                    var lead = plan.Of("lead")!;
                    Assert.True(plan.Of("count") is not null || plan.All("rest").Count() == lines.Length - 1 || lead.Text != lines[0] || lead.Bottom + 16 > h - 6, $"{lines[0]} {w}x{h}: {lines.Length - 1 - plan.All("rest").Count()} left out, nothing says so");
                }
            }
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S21284_a_narrow_box_never_draws_a_part_of_a_word_on_a_line_of_its_own(bool headline)
    {
        foreach (var first in new[] { "Birthday party", "Appointment at 9", "At the appointment", "Donaudampfschifffahrt" })
        {
            Walk(first, (w, h) =>
            {
                var plan = TextArrangement.Arrange(Words([first, "Bring the cake"], headline), w, h, Measure);
                var lead = plan.Of("lead")!;
                Assert.True(w >= 100 || lead.Lines == 1 || !Measure(lead.Text, lead.Step, lead.Width).Broken, $"{first} {w}x{h}: a word broken over two lines");

                // The engine cuts a word only where the smaller inset does not hold it either.
                var longest = first.Split(' ').Max(word => SegoeRuler.Wide(word, WordRules.Step(12, true)));
                Assert.True(WordRules.Stands(lead, Measure) || lead.X == WordRules.Sides(w)[^1], $"{first} {w}x{h}: cut with room beside it");
                Assert.True(WordRules.Stands(lead, Measure) || Math.Ceiling(longest) > w - (2 * WordRules.Sides(w)[^1]), $"{first} {w}x{h}: {lead.Text} is cut in {lead.Width}");
                return plan;
            });
        }

        Assert.Equal(("Birthday party", 2), (TextArrangement.Arrange(Words(["Birthday party"]), 60, 60, Measure).Of("lead")!.Text, TextArrangement.Arrange(Words(["Birthday party"]), 60, 60, Measure).Of("lead")!.Lines));
        Assert.Equal("Back at 14:00", TextArrangement.Arrange(Words(Texts[2]), 80, 20, Measure).Of("lead")!.Text);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S21285_a_larger_box_never_loses_the_count_of_what_it_leaves_out(bool headline)
    {
        foreach (var lines in Texts)
        {
            Walk(lines[0], (w, h) => TextArrangement.Arrange(Words(lines, headline), w, h, Measure), (at, small, large) =>
                Assert.True(small.Of("count") is null || large.Of("count") is not null || large.All("rest").Count() == lines.Length - 1 || large.All("rest").Count() > small.All("rest").Count(), $"{at}: the count went"));
        }

        // A tall narrow card says what it leaves out: no line's room stays bare for a count it does not draw.
        Assert.Equal("1 more", TextArrangement.Arrange(Words(Texts[2]), 80, 100, Measure).Of("count")!.Text);
        Assert.Equal("2 more", TextArrangement.Arrange(Words(Texts[2]), 100, 60, Measure).Of("count")!.Text);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S21285_a_box_shows_every_whole_line_it_has_room_for(bool strong)
    {
        foreach (var lines in Texts)
        {
            foreach (var w in new[] { 200.0, 300, 400 })
            {
                var shown = 0;
                for (var h = 30.0; h <= 300; h += 10)
                {
                    var plan = TextArrangement.Arrange(Words(lines) with { Strong = strong }, w, h, Measure);
                    var rest = plan.All("rest").ToList();
                    Assert.True(rest.Count >= shown, $"{lines[0]} {w}x{h}: {rest.Count} lines, was {shown} in a lower box");
                    shown = rest.Count;
                    var lead = plan.Of("lead")!;
                    if (rest.Count == lines.Length - 1 || lead.Text != lines[0] || rest.Any(r => r.Y < lead.Bottom))
                    {
                        continue;
                    }

                    // The next line as it would stand under the ones shown, with the count of those after it beside it or under it.
                    var step = rest.Count > 0 ? rest[0].Step : WordRules.Step(12, false);
                    var top = h < 70 ? 4 : h < 100 ? 6 : h < 120 ? 8 : 12;
                    var foot = h - top;
                    var words = rest.Append(lead).Max(p => p.Bottom) - lead.Y;
                    var next = Measure(lines[rest.Count + 1], step, w - 24);
                    var left = lines.Length - 2 - rest.Count;
                    var beside = next.Lines == 1 && next.Width + 12 + Measure($"{left} more", WordRules.Step(12, false), double.PositiveInfinity).Width <= w - 26;
                    var tall = words + (rest.Count == 0 ? TextArrangement.Gap(lead.Step.FontSize) : 0) + (next.Lines * step.LineHeight) + (left > 0 && !beside ? 16 : 0);
                    Assert.True(top + tall > foot, $"{lines[0]} {w}x{h}: \"{lines[rest.Count + 1]}\" has its room and is left out");
                }
            }
        }
    }

    [Fact]
    public void S16431_the_request_for_words_never_stands_past_a_title_and_is_never_counted()
        => Walk("unset", (w, h) =>
        {
            var plan = TextArrangement.Arrange(Words(["Text", "Add your words"]) with { Unset = true }, w, h, Measure);
            Assert.InRange(plan.Of("lead")!.Step.FontSize, 12, 20);
            Assert.Null(plan.Of("count"));
            Assert.True(w < 120 || plan.Parts.Any(p => p.Text == "Add your words"), $"{w}x{h}: {plan.Of("lead")!.Text}");
            return plan;
        });

    [Fact]
    public void S21287_without_a_headline_every_line_is_alike()
    {
        foreach (var lines in Texts)
        {
            Walk(lines[0], (w, h) =>
            {
                var plan = TextArrangement.Arrange(Words(lines, headline: false), w, h, Measure);
                Assert.Single(plan.Parts.Where(p => p.Role != "count").Select(p => (p.Step, p.Tone)).Distinct());
                return plan;
            }, (at, small, large) => Assert.True(large.All("rest").Count() > small.All("rest").Count()
                || (large.All("rest").Count() == small.All("rest").Count() && (large.Of("lead")!.Step.FontSize >= small.Of("lead")!.Step.FontSize || large.Of("lead")!.Text.Length > small.Of("lead")!.Text.Length)), at));
        }
    }

    [Theory]
    [InlineData(ContentAlign.Center)]
    [InlineData(ContentAlign.Right)]
    public void S21284_another_alignment_keeps_every_part_in_the_box(ContentAlign align)
        => Walk($"{align}", (w, h) => TextArrangement.Arrange(Words(Texts[2]) with { Align = align }, w, h, Measure));

    // ---- the quote ------------------------------------------------------------------------------------

    private static readonly QuoteNext[] ToCome =
    [
        new("It always seems impossible until it’s done.", "Tomorrow, Nelson Mandela", "Tomorrow, Mandela", "Tomorrow"),
        new("The only way to do great work is to love what you do.", "Friday, Steve Jobs", "Friday, Jobs", "Friday"),
        new("Whether you think you can or you can’t, you’re right.", "Saturday, Henry Ford", "Saturday, Ford", "Saturday"),
    ];

    private static string Sixty { get; } = string.Join(' ', Enumerable.Repeat("The day begins slowly here and the road is long, so take what you need and leave", 4)) + ".";

    private static readonly QuoteWords[] Quotes =
    [
        new("“What we know is a drop, what we don’t know is an ocean.”", "“", "Isaac Newton", "Newton") { Next = ToCome },
        new("“Done is better than perfect.”", "“", "Sheryl Sandberg", "Sandberg") { Next = ToCome },
        new("“The best time to plant a tree was 20 years ago. The second best is now.”", "“", "Chinese Proverb", "Proverb") { Next = ToCome },
        new("“" + string.Join(' ', Enumerable.Repeat("It is a long way round and a short way home, and nobody who has walked it says otherwise.", 5)) + "”", "“", "Antoine de Saint-Exupéry", "Saint-Exupéry") { Next = ToCome },
        new("“Simplicity is the ultimate sophistication.”", "“", "Leonardo da Vinci", "Vinci") { Foot = "Next one at midnight" },
        new("“Well done is better than well said.”", "“", "", "") { Next = ToCome },
        new("“" + Sixty + "”", "“", "Isaac Newton", "Newton") { Next = ToCome },
        new("“" + Sixty + "”", "“", "", "") { Next = ToCome },
        new("“The first hour of the day decides the other ones, so give it to the work you would otherwise put off until late in the evening.”", "“", "Chinese Proverb", "Proverb") { Next = ToCome },
        new("“The first hour of the day decides the other ones, so give it to the work you would otherwise put off until late in the evening.”", "“", "", "") { Next = ToCome },
        new("“What we know is a drop, what we don’t know is an ocean.”", "“", "Alexandria Montgomery-Featherstonehaughs", "Montgomery-Featherstonehaughs") { Next = [new("Whether you think you can or you can’t, you’re right.", "Tomorrow, Alexandria Montgomery-Featherstonehaughs", "Tomorrow, Montgomery-Featherstonehaughs", "Tomorrow")] },
    ];

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(QuoteWords, double, double), WordPlan> Plans = new();

    /// <summary>A quote's plan in a box, asked of the rule once for all the walks over it.</summary>
    private static WordPlan Planned(QuoteWords quote, double w, double h) => Plans.GetOrAdd((quote, w, h), at => QuoteArrangement.Arrange(at.Item1, at.Item2, at.Item3, Measure));

    [Fact]
    public void S21291_a_larger_box_never_sets_the_quote_smaller_nor_shows_fewer_to_come()
    {
        foreach (var quote in Quotes)
        {
            Walk(quote.Author, (w, h) => Planned(quote, w, h), (at, small, large) =>
            {
                Assert.True(large.All("next").Count() >= small.All("next").Count(), $"{at}: {large.All("next").Count()} to come, was {small.All("next").Count()}");
                if (small.Of("quote") is { } was)
                {
                    Assert.True(small.Of("author")?.Text != quote.Author || large.Of("author")?.Text == quote.Author || (was.Text != quote.Quote && large.Of("quote")?.Text == quote.Quote), $"{at}: {large.Of("author")?.Text}, was {small.Of("author")?.Text}");
                    Assert.True(large.Of("quote") is { } now && (now.Step.FontSize >= was.Step.FontSize || (now.Text == quote.Quote && was.Text != quote.Quote) || (large.Of("author")?.Text.Length ?? 0) > (small.Of("author")?.Text.Length ?? 0)), $"{at}: the quote at {large.Of("quote")?.Step.FontSize}, was {was.Step.FontSize}");
                }
            });
        }
    }

    [Fact]
    public void S21291_a_quote_is_whole_or_as_many_whole_lines_as_stand_ended_at_a_word()
    {
        foreach (var quote in Quotes)
        {
            Walk(quote.Quote[..12] + quote.Author, (w, h) =>
            {
                var plan = Planned(quote, w, h);
                Assert.True(plan.Of("quote") is null ? plan.Of("mark") is not null : plan.Of("mark") is null, $"{w}x{h}: neither the quote nor its mark, or both");
                foreach (var part in plan.Parts.Where(p => p.Role is "quote" or "next"))
                {
                    var whole = part.Text == quote.Quote || quote.Next.Any(n => n.Text == part.Text);
                    Assert.True(whole || (part.Role == "quote" && part.Step.FontSize == 12 && part.Text.EndsWith('…') && quote.Quote.StartsWith(part.Text[..^1], StringComparison.Ordinal)
                        && !char.IsLetter(quote.Quote[part.Text.Length - 1]) && part.Text.Contains(' ')), $"{w}x{h}: {part.Text}");
                    var box = Measure(part.Text, part.Step, part.Width);
                    Assert.True(!box.Broken && box.Lines == part.Lines && part.Height == box.Lines * part.Step.LineHeight, $"{w}x{h}: {part.Text} in {part.Lines} lines, needs {box.Lines}");
                }

                return plan;
            });
        }
    }

    [Fact]
    public void S21291_a_larger_box_says_every_word_of_a_smaller_one()
    {
        foreach (var quote in Quotes.SkipLast(1))
        {
            BoxWalk.Contain(quote.Quote[..12] + quote.Author, (w, h) =>
            {
                var plan = Planned(quote, w, h);
                IEnumerable<string> named = plan.Of("author") is { } author && author.Text.EndsWith(quote.Surname, StringComparison.Ordinal) ? ["the name"] : [];
                return [.. Words(plan, "quote", quote.Quote), .. named, .. plan.All("next").Select(p => p.Text), .. plan.All("foot").Select(p => p.Text)];
            });
        }
    }

    [Fact]
    public void S21291_a_quote_too_long_for_its_box_says_its_first_lines_over_its_author()
    {
        var card = QuoteArrangement.Arrange(Quotes[6], 300, 130, Measure);
        Assert.Equal((12, 5, "Isaac Newton"), ((int)card.Of("quote")!.Step.FontSize, card.Of("quote")!.Lines, card.Of("author")!.Text));
        Assert.True(card.LeftOut);
        var strip = QuoteArrangement.Arrange(Quotes[6], 300, 20, Measure);
        Assert.Equal(["quote", "author"], strip.Parts.Select(p => p.Role));
        Assert.StartsWith("“The day begins", strip.Of("quote")!.Text, StringComparison.Ordinal);

        // The mark alone, or with a name, only where not a line of it stands.
        Assert.Equal("quote", QuoteArrangement.Arrange(Quotes[5], 100, 20, Measure).Parts.Single().Role);
        Assert.Equal(["mark", "author"], QuoteArrangement.Arrange(Quotes[0], 100, 20, Measure).Parts.Select(p => p.Role));
        Assert.Equal("Isaac Newton", QuoteArrangement.Arrange(Quotes[0], 110, 20, Measure).Of("author")!.Text);
    }

    [Fact]
    public void S21292_the_author_never_leaves_before_the_quote_s_last_words()
    {
        foreach (var quote in Quotes.Where(q => q.Author.Length > 0))
        {
            Walk(quote.Author, (w, h) =>
            {
                var plan = Planned(quote, w, h);

                // Whole by the full name or the surname, or, wider than the box, not at all.
                var fits = SegoeRuler.Wide(quote.Surname, FamilyType.Caption) <= w - (w < 100 ? 8 : w < 200 ? 16 : 24);
                Assert.True(plan.Of("author") is { } author ? author.Text == quote.Author || author.Text == quote.Surname : !fits || plan.Parts[0].Role == "mark", $"{w}x{h}: {plan.Of("author")?.Text}");
                return plan;
            });
        }
    }

    [Fact]
    public void S21294_a_quote_to_come_says_its_day_whole_and_its_author_whole_or_not_at_all()
    {
        foreach (var quote in Quotes)
        {
            Walk(quote.Author, (w, h) =>
            {
                var plan = Planned(quote, w, h);
                Assert.All(plan.All("when"), p => Assert.Contains(quote.Next, n => p.Text == n.Line || p.Text == n.Short || p.Text == n.When));
                return plan;
            });
        }
    }

    [Fact]
    public void S21292_an_author_at_the_end_of_the_last_line_stands_clear_of_its_words()
    {
        foreach (var w in Sides)
        {
            foreach (var h in Sides)
            {
                foreach (var words in Quotes)
                {
                    var plan = Planned(words, w, h);
                    if (plan.Of("quote") is { } quote && plan.Of("author") is { } author && author.Y < quote.Bottom)
                    {
                        Assert.True(quote.X + Measure(quote.Text, quote.Step, quote.Width).Last + 12 <= author.X, $"{w}x{h}: {author.Text} on the quote's words");
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(ContentAlign.Left)]
    [InlineData(ContentAlign.Center)]
    [InlineData(ContentAlign.Right)]
    public void S21292_the_author_stands_on_the_quote_s_own_side_in_every_box(ContentAlign align)
    {
        foreach (var words in Quotes.Take(4))
        {
            Walk($"{words.Author} {align}", (w, h) =>
            {
                var plan = QuoteArrangement.Arrange(words with { Align = align }, w, h, Measure);
                if (plan.Of("quote") is { } quote && plan.Of("author") is { } author)
                {
                    // Under the quote at its alignment, or right after its last word: never pinned to the other side.
                    var follows = Math.Ceiling(Measure(quote.Text, quote.Step, quote.Width).Last) + 12;
                    Assert.True(author.Y >= quote.Bottom ? author.Align == align : author.X == quote.X + follows, $"{w}x{h}: {author.X}, the words end at {quote.X + follows - 12}");
                }

                return plan;
            });
        }
    }

    [Fact]
    public void S21291_what_stands_at_the_sizes_people_use()
    {
        (double Size, double By, int Next) At(double w, double h)
        {
            var plan = QuoteArrangement.Arrange(Quotes[0], w, h, Measure);
            return (plan.Of("quote")!.Step.FontSize, plan.Of("author")!.Step.FontSize, plan.All("next").Count());
        }

        Assert.Equal((14, 12, 0), At(200, 100));
        Assert.Equal((20, 12, 0), At(300, 130));
        Assert.Equal((20, 12, 1), At(330, 200));
        Assert.Equal((28, 14, 3), At(400, 300));
        Assert.Equal((40, 14, 3), At(600, 400));
        Assert.Equal((28, 14, 3), At(800, 200));
        Assert.Equal("mark", QuoteArrangement.Arrange(Quotes[0], 20, 20, Measure).Parts.Single().Role);
        Assert.Equal(["mark", "author"], QuoteArrangement.Arrange(Quotes[0], 80, 20, Measure).Parts.Select(p => p.Role));
    }

    [Fact]
    public void S21294_with_the_ones_to_come_off_the_foot_says_when_it_turns()
    {
        Assert.Null(QuoteArrangement.Arrange(Quotes[4], 300, 190, Measure).Of("foot"));
        var plan = QuoteArrangement.Arrange(Quotes[4], 300, 200, Measure);
        Assert.Equal("Next one at midnight", plan.Of("foot")!.Text);
        Assert.Equal((plan.Of("author") ?? plan.Of("quote"))!.Bottom + 8, plan.Of("foot")!.Y);
        Assert.Null(plan.Rule);
    }

    [Fact]
    public void S21291_the_lines_of_a_large_quote_are_about_as_long_as_one_another()
    {
        var plan = QuoteArrangement.Arrange(Quotes[0], 300, 130, Measure);
        var quote = plan.Of("quote")!;
        Assert.Equal(quote.Lines, Measure(quote.Text, quote.Step, quote.Width).Lines);
        Assert.True(Measure(quote.Text, quote.Step, quote.Width - 1).Lines > quote.Lines);
    }

    // ---- the header -----------------------------------------------------------------------------------

    private static readonly HeaderWords[] Headers =
    [
        new("My day"),
        new("My day", "g", "Zürich", "Monday to Friday"),
        new("The weather where the family lives, this week and next", "g", "Zürich", "Refreshed every fifteen minutes"),
        new("Weather", "", "Zürich"),
    ];

    [Fact]
    public void S21300_a_larger_box_never_sets_the_title_smaller_nor_says_less_beside_it()
    {
        foreach (var header in Headers)
        {
            static int Facts(WordPlan plan) => plan.All("fact").Sum(f => f.Text.Contains('·') ? 2 : 1);
            Walk(header.Title, (w, h) => HeaderArrangement.Arrange(header, w, h, Measure), (at, small, large) =>
            {
                var cut = small.Of("title") is { } was && Measure(was.Text, was.Step, was.Width) is { Broken: true } or { Lines: > 1 };
                Assert.True(cut || Facts(large) > Facts(small) || (large.Of("title")?.Step.FontSize ?? 0) >= (small.Of("title")?.Step.FontSize ?? 0), $"{at}: {large.Of("title")?.Step.FontSize}, was {small.Of("title")?.Step.FontSize}");
                Assert.True(Facts(large) >= Facts(small), $"{at}: {Facts(large)} facts, was {Facts(small)}");
            });
        }
    }

    [Fact]
    public void S21300_a_larger_box_says_every_word_of_a_smaller_one()
    {
        foreach (var header in Headers)
        {
            BoxWalk.Contain(header.Title, (w, h) =>
            {
                var plan = HeaderArrangement.Arrange(header, w, h, Measure);
                Assert.True(plan.Glyph is not null || plan.Of("title") is not null, $"{header.Title} {w}x{h}: blank");
                return [.. Words(plan, "title", header.Title), .. plan.All("fact").SelectMany(f => f.Text.Split(" · ")).Where(f => f == header.Place), .. Words(plan, "fact", header.Caption)];
            });
        }
    }

    [Fact]
    public void S21300_three_cells_high_it_is_the_lists_bar_and_a_step_larger_from_the_fourth()
    {
        foreach (var h in Sides)
        {
            foreach (var w in Sides)
            {
                // The lists' bar shrinks a title's type in a narrow box: from 100 wide alone, and for a title whole at its size.
                Assert.Equal(h == 30 && w >= 100, HeaderArrangement.Arrange(Headers[0], w, h, Measure).Bar);
            }
        }

        var narrow = HeaderArrangement.Arrange(Headers[0], 60, 30, Measure);
        Assert.Equal(("My day", 12), (narrow.Of("title")!.Text, (int)narrow.Of("title")!.Step.FontSize));
        Assert.Equal(29, narrow.Rule!.Value.Y);

        // A display whose pixels round three cells to 29.6 or 30.4 draws the same bar.
        Assert.True(HeaderArrangement.Arrange(Headers[0], 300, 29.6, Measure).Bar);
        Assert.True(HeaderArrangement.Arrange(Headers[0], 300, 30.4, Measure).Bar);
        Assert.Equal(20, HeaderArrangement.Arrange(Headers[0], 300, 40, Measure).Of("title")!.Step.FontSize);
        Assert.Equal(28, HeaderArrangement.Arrange(Headers[0], 300, 100, Measure).Of("title")!.Step.FontSize);
    }

    [Fact]
    public void S21300_a_title_too_long_for_its_line_steps_down_then_wraps_before_it_is_cut()
    {
        var title = Headers[2].Title;
        var least = (int)Math.Ceiling(SegoeRuler.Wide(title, WordRules.Step(12, true)) / 10) * 10;
        foreach (var h in new[] { 20.0, 30, 40, 50 })
        {
            var line = HeaderArrangement.Arrange(new(title), least + 30, h, Measure).Of("title")!;
            Assert.Equal((title, 12, 1), (line.Text, (int)line.Step.FontSize, line.Lines));
        }

        foreach (var h in new[] { 40.0, 50, 60, 80 })
        {
            var wrapped = HeaderArrangement.Arrange(new(title), 300, h, Measure).Of("title")!;
            Assert.Equal((title, 12, 2), (wrapped.Text, (int)wrapped.Step.FontSize, wrapped.Lines));
        }

        // Whole but for the side: the smaller inset, at every height alike.
        Assert.All(new[] { 20.0, 30, 40, 60, 100, 400 }, h => Assert.Equal(("Weather", 4), (HeaderArrangement.Arrange(new("Weather"), 60, h, Measure).Of("title")!.Text, HeaderArrangement.Arrange(new("Weather"), 60, h, Measure).Of("title")!.X)));
    }

    [Fact]
    public void S21300_a_place_or_a_caption_never_costs_the_title_a_letter()
    {
        foreach (var title in new[] { "Weather", "My day", "The weather where the family lives" })
        {
            foreach (var w in Sides)
            {
                foreach (var h in Sides)
                {
                    bool Whole(HeaderWords words) => HeaderArrangement.Arrange(words, w, h, Measure).Of("title") is { } part && part.Text == title && WordRules.Stands(part, Measure);
                    if (Whole(new(title)))
                    {
                        Assert.True(Whole(new(title, "", "Zürich")), $"{title} {w}x{h}: cut beside a place");
                        Assert.True(Whole(new(title, "", "", "Next three days")), $"{title} {w}x{h}: cut beside a caption");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21302_the_glyph_follows_the_width_alone()
    {
        foreach (var header in Headers.Where(h => h.Glyph.Length > 0))
        {
            foreach (var w in Sides.Where(w => w >= 60))
            {
                foreach (var h in Sides)
                {
                    Assert.True(HeaderArrangement.Arrange(header, w, h, Measure).Glyph is not null == w >= HeaderArrangement.Glyphed, $"{header.Title} {w}x{h}");
                }
            }
        }
    }

    [Theory]
    [InlineData(1.05)]
    [InlineData(1.1)]
    [InlineData(1.25)]
    [InlineData(0.95)]
    [InlineData(0.9)]
    public void S21300_a_step_of_the_scale_keeps_the_bar_a_bar_and_the_heading_a_heading(double scale)
    {
        var bar = HeaderArrangement.Arrange(Headers[0], 390 / scale, 30 / scale, Measure);
        Assert.Equal(14, bar.Of("title")!.Step.FontSize);
        Assert.InRange(bar.Rule!.Value.Y, (30 / scale) - 2, (30 / scale) - 1);
        if (scale <= 1.1)
        {
            var heading = HeaderArrangement.Arrange(Headers[0], 390 / scale, 40 / scale, Measure);
            Assert.Equal((20.0, true, false), (heading.Of("title")!.Step.FontSize, heading.Rule is null, heading.Bar));
        }
    }

    [Fact]
    public void S21301_a_caption_wraps_under_the_title_where_the_box_has_the_room()
    {
        var facts = HeaderArrangement.Arrange(Headers[1], 100, 120, Measure).All("fact").ToList();
        Assert.Equal(["Zürich", "Monday to Friday"], facts.Select(f => f.Text));
        Assert.Equal(2, facts[1].Lines);
    }

    [Fact]
    public void S21301_one_fact_ends_the_line_where_it_stands_whole()
    {
        var plan = HeaderArrangement.Arrange(Headers[1], 300, 40, Measure);
        Assert.Equal("Zürich", plan.All("fact").Single().Text);
        Assert.Equal(300 - 12, plan.Of("fact")!.Right);
        Assert.Null(HeaderArrangement.Arrange(Headers[1], 110, 40, Measure).Of("fact"));
        Assert.Equal("Zürich · Monday to Friday", HeaderArrangement.Arrange(Headers[1], 300, 60, Measure).Of("fact")!.Text);
    }

    [Theory]
    [InlineData(ContentAlign.Center)]
    [InlineData(ContentAlign.Right)]
    public void S21295_S21304_another_alignment_keeps_every_part_in_the_box(ContentAlign align)
    {
        foreach (var quote in new[] { Quotes[0], Quotes[4], Quotes[6] })
        {
            Walk($"{quote.Author} {align}", (w, h) => QuoteArrangement.Arrange(quote with { Align = align }, w, h, Measure));
        }

        foreach (var header in Headers)
        {
            Walk($"{header.Title} {align}", (w, h) => HeaderArrangement.Arrange(header with { Align = align }, w, h, Measure));
        }
    }

    // ---- the icon -------------------------------------------------------------------------------------

    [Theory]
    [InlineData("")]
    [InlineData("Home")]
    [InlineData("Invoices")]
    [InlineData("Everything from last year")]
    public void S21310_a_larger_box_never_draws_the_glyph_nor_its_name_smaller(string name)
        => Walk($"icon '{name}'", (w, h) => IconArrangement.Arrange("g", name, w, h, Measure), (at, small, large) =>
        {
            Assert.True(large.Glyph!.Size >= small.Glyph!.Size, $"{at}: {large.Glyph.Size}, was {small.Glyph.Size}");
            if (small.Of("name") is { } was)
            {
                bool Whole(WordPart part) => Measure(name, part.Step, double.PositiveInfinity).Width <= part.Width;
                var now = large.Of("name");
                Assert.True(now is not null && (Whole(now) || !Whole(was)), $"{at}: its name went or is cut");
                Assert.Equal(12, now!.Step.FontSize);
            }
        }, centred: true);

    [Fact]
    public void S21312_glyph_and_name_keep_the_inset()
        => Walk("icon inset", (w, h) =>
        {
            var plan = IconArrangement.Arrange("g", "Home", w, h, Measure);
            var least = WordRules.Sides(w)[^1];
            Assert.True(plan.Of("name") is not { } name || (plan.Glyph!.X >= least && name.X + SegoeRuler.Wide(name.Text, name.Step) <= w - least + 1), $"{w}x{h}: {plan.Glyph!.X}");
            return plan;
        }, centred: true);

    [Theory]
    [InlineData(1.05)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2)]
    public void S21310_a_scaled_card_keeps_the_glyph_off_its_edges(double scale)
    {
        foreach (var (w, h) in new[] { (20.0, 20.0), (40, 20), (60, 20), (20, 40), (100, 20) })
        {
            foreach (var plan in new[] { IconArrangement.Arrange("g", "", w / scale, h / scale, Measure), IconArrangement.Arrange("g", "Home", w / scale, h / scale, Measure), HeaderArrangement.Arrange(Headers[2], w / scale, h / scale, Measure) })
            {
                if (plan.Glyph is { } glyph)
                {
                    Assert.True(glyph.X >= 2 && glyph.Y >= 2 && glyph.Right <= (w / scale) - 1.5 && glyph.Bottom <= (h / scale) - 1.5, $"{w}x{h} at {scale}: {glyph}");
                }
            }
        }
    }

    [Fact]
    public void S21310_the_glyph_stops_growing_at_48()
    {
        Assert.Equal(16, IconArrangement.Arrange("g", "", 40, 40, Measure).Glyph!.Size);
        Assert.Equal(32, IconArrangement.Arrange("g", "", 60, 60, Measure).Glyph!.Size);
        Assert.Equal(48, IconArrangement.Arrange("g", "", 80, 80, Measure).Glyph!.Size);
        Assert.Equal(48, IconArrangement.Arrange("g", "", 800, 800, Measure).Glyph!.Size);
        Assert.Equal(32, IconArrangement.Arrange("g", "Home", 80, 80, Measure).Glyph!.Size);
        Assert.Equal(48, IconArrangement.Arrange("g", "Home", 200, 200, Measure).Glyph!.Size);
    }

    // ---- what they share ------------------------------------------------------------------------------

    [Fact]
    public void S21281_a_cut_ends_after_a_whole_word_and_keeps_its_lines()
    {
        var step = WordRules.Step(12, false);
        const string text = "What we know is a drop, what we don’t know is an ocean.";
        for (var width = 40; width < 400; width += 7)
        {
            var cut = WordRules.Cut(text, step, width, 1, Measure);
            Assert.True(cut == text || (cut.EndsWith('…') && text.StartsWith(cut[..^1], StringComparison.Ordinal) && !char.IsLetter(text[cut.Length - 1])), cut);
            Assert.True(cut == text || !cut.Contains(' ') || Measure(cut, step, width).Lines == 1, cut);
        }
    }

    [Fact]
    public void S21281_the_inset_is_the_width_s_and_never_leaves_a_wider_box_less_room()
    {
        Assert.Equal([2, 4, 4, 8, 8, 12, 12], new double[] { 20, 30, 40, 50, 90, 100, 300 }.Select(WordRules.Side));
        var room = 0.0;
        foreach (var w in Sides)
        {
            Assert.True(w - (2 * WordRules.Sides(w)[^1]) > room, $"{w}");
            room = w - (2 * WordRules.Sides(w)[^1]);
        }
    }
}
