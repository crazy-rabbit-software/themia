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
    /// <summary>Half an em a character, a little more semibold; lines broken at spaces, a word wider than the line inside it.</summary>
    private static WordBox Measure(string words, TypeStep step, double width)
    {
        var letter = step.FontSize * (step.SemiBold ? 0.54 : 0.5);
        double Wide(string s) => Math.Ceiling(s.Length * letter);
        if (double.IsPositiveInfinity(width))
        {
            return new WordBox(Wide(words), 1, Wide(words), false);
        }

        var (lines, line, widest, broken) = (1, string.Empty, 0.0, false);
        foreach (var word in words.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (Wide(next) > width && line.Length > 0)
            {
                lines++;
                next = word;
            }

            broken |= Wide(word) > width;
            line = next;
            widest = Math.Max(widest, Wide(line));
        }

        return new WordBox(widest, lines, Wide(line), broken);
    }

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
                Assert.True(large.Of("lead")!.Step.FontSize >= small.Of("lead")!.Step.FontSize || large.Of("lead")!.Text.Length > small.Of("lead")!.Text.Length, $"{at}: leads at {large.Of("lead")!.Step.FontSize}, was {small.Of("lead")!.Step.FontSize}");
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
        Assert.Equal("20 Back at 14:00 | 14 Lunch, then the dentist. | 12 1 more", Said(At(300, 60)));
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

    [Fact]
    public void S16431_the_request_for_words_never_stands_past_a_title()
        => Walk("unset", (w, h) =>
        {
            var plan = TextArrangement.Arrange(Words(["Text", "Add your words"]) with { Unset = true }, w, h, Measure);
            Assert.InRange(plan.Of("lead")!.Step.FontSize, 12, 20);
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
            }, (at, small, large) => Assert.True(large.All("rest").Count() >= small.All("rest").Count() || large.Of("lead")!.Step.FontSize > small.Of("lead")!.Step.FontSize, at));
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
        new("It always seems impossible until it’s done.", "Tomorrow, Nelson Mandela", "Tomorrow, Mandela"),
        new("The only way to do great work is to love what you do.", "Friday, Steve Jobs", "Friday, Jobs"),
        new("Whether you think you can or you can’t, you’re right.", "Saturday, Henry Ford", "Saturday, Ford"),
    ];

    private static readonly QuoteWords[] Quotes =
    [
        new("“What we know is a drop, what we don’t know is an ocean.”", "“", "Isaac Newton", "Newton") { Next = ToCome },
        new("“Done is better than perfect.”", "“", "Sheryl Sandberg", "Sandberg") { Next = ToCome },
        new("“The best time to plant a tree was 20 years ago. The second best is now.”", "“", "Chinese Proverb", "Proverb") { Next = ToCome },
        new("“" + string.Join(' ', Enumerable.Repeat("It is a long way round and a short way home, and nobody who has walked it says otherwise.", 5)) + "”", "“", "Antoine de Saint-Exupéry", "Saint-Exupéry") { Next = ToCome },
        new("“Simplicity is the ultimate sophistication.”", "“", "Leonardo da Vinci", "Vinci") { Foot = "Next one at midnight" },
        new("“Well done is better than well said.”", "“", "", "") { Next = ToCome },
    ];

    [Fact]
    public void S21291_a_larger_box_never_sets_the_quote_smaller_nor_shows_fewer_to_come()
    {
        foreach (var quote in Quotes)
        {
            Walk(quote.Author, (w, h) => QuoteArrangement.Arrange(quote, w, h, Measure), (at, small, large) =>
            {
                Assert.True(large.All("next").Count() >= small.All("next").Count(), $"{at}: {large.All("next").Count()} to come, was {small.All("next").Count()}");
                if (small.Of("quote") is { } was)
                {
                    Assert.True(small.Of("author")?.Text != quote.Author || large.Of("author")?.Text == quote.Author, $"{at}: {large.Of("author")?.Text}, was {small.Of("author")?.Text}");
                    Assert.True(large.Of("quote") is { } now && (now.Step.FontSize >= was.Step.FontSize || (large.Of("author")?.Text.Length ?? 0) > (small.Of("author")?.Text.Length ?? 0)), $"{at}: the quote at {large.Of("quote")?.Step.FontSize}, was {was.Step.FontSize}");
                }
            });
        }
    }

    [Fact]
    public void S21291_a_quote_is_drawn_whole_or_not_at_all()
    {
        foreach (var quote in Quotes)
        {
            Walk(quote.Author, (w, h) =>
            {
                var plan = QuoteArrangement.Arrange(quote, w, h, Measure);
                Assert.True(plan.Of("quote") is null ? plan.Of("mark") is not null : plan.Of("mark") is null, $"{w}x{h}: neither the quote nor its mark, or both");
                foreach (var part in plan.Parts.Where(p => p.Role is "quote" or "next"))
                {
                    Assert.True(part.Text == quote.Quote || quote.Next.Any(n => n.Text == part.Text), $"{w}x{h}: {part.Text}");
                    var box = Measure(part.Text, part.Step, part.Width);
                    Assert.True(!box.Broken && box.Lines == part.Lines && part.Height == box.Lines * part.Step.LineHeight, $"{w}x{h}: {part.Text} in {part.Lines} lines, needs {box.Lines}");
                }

                return plan;
            });
        }
    }

    [Fact]
    public void S21291_a_quote_no_box_holds_leaves_its_mark_and_who_said_it()
    {
        Assert.Equal(["mark", "author"], QuoteArrangement.Arrange(Quotes[0], 200, 20, Measure).Parts.Select(p => p.Role));
        Assert.Equal("Isaac Newton", QuoteArrangement.Arrange(Quotes[0], 200, 20, Measure).Of("author")!.Text);
        Assert.Equal(["mark", "author"], QuoteArrangement.Arrange(Quotes[3], 200, 200, Measure).Parts.Select(p => p.Role));
    }

    [Fact]
    public void S21292_the_author_never_leaves_before_the_quote_s_last_words()
    {
        foreach (var quote in Quotes.Where(q => q.Author.Length > 0))
        {
            Walk(quote.Author, (w, h) =>
            {
                var plan = QuoteArrangement.Arrange(quote, w, h, Measure);
                Assert.True(plan.Of("quote") is null || plan.Of("author") is not null, $"{w}x{h}: a quote with nobody's name");
                Assert.True(plan.Of("author") is not null || plan.Parts.Single().Role == "mark");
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
                    var plan = QuoteArrangement.Arrange(words, w, h, Measure);
                    if (plan.Of("quote") is { } quote && plan.Of("author") is { } author && author.Y < quote.Bottom)
                    {
                        Assert.True(quote.X + Measure(quote.Text, quote.Step, quote.Width).Last + 12 <= author.X, $"{w}x{h}: {author.Text} on the quote's words");
                    }
                }
            }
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
                Assert.True(cut || (large.Of("title")?.Step.FontSize ?? 0) >= (small.Of("title")?.Step.FontSize ?? 0), $"{at}: {large.Of("title")?.Step.FontSize}, was {small.Of("title")?.Step.FontSize}");
                Assert.True(Facts(large) >= Facts(small), $"{at}: {Facts(large)} facts, was {Facts(small)}");
            });
        }
    }

    [Fact]
    public void S21300_three_cells_high_it_is_the_lists_bar_and_a_step_larger_from_the_fourth()
    {
        foreach (var w in Sides.Where(w => w > 40))
        {
            foreach (var h in Sides)
            {
                Assert.Equal(h == 30, HeaderArrangement.Arrange(Headers[0], w, h, Measure).Bar);
            }
        }

        // A display whose pixels round three cells to 29.6 or 30.4 draws the same bar.
        Assert.True(HeaderArrangement.Arrange(Headers[0], 300, 29.6, Measure).Bar);
        Assert.True(HeaderArrangement.Arrange(Headers[0], 300, 30.4, Measure).Bar);
        Assert.Equal(20, HeaderArrangement.Arrange(Headers[0], 300, 40, Measure).Of("title")!.Step.FontSize);
        Assert.Equal(28, HeaderArrangement.Arrange(Headers[0], 300, 100, Measure).Of("title")!.Step.FontSize);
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
        foreach (var quote in Quotes)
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
            // A glyph gives way to its name alone, and a name's step to its glyph's.
            Assert.True(large.Glyph!.Size >= small.Glyph!.Size || (small.Of("name") is null && large.Of("name") is not null), $"{at}: {large.Glyph.Size}, was {small.Glyph.Size}");
            if (small.Of("name") is { } was)
            {
                bool Whole(WordPart part) => Measure(name, part.Step, double.PositiveInfinity).Width <= part.Width;
                var now = large.Of("name");
                Assert.True(now is not null && (Whole(now) || !Whole(was)), $"{at}: its name went or is cut");
                Assert.True(now!.Step.FontSize >= was.Step.FontSize || large.Glyph.Size > small.Glyph.Size, $"{at}: its name shrank");
            }
        }, centred: true);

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

    [Theory]
    [InlineData(20, 20, 2)]
    [InlineData(40, 40, 4)]
    [InlineData(80, 20, 4)]
    [InlineData(80, 60, 8)]
    [InlineData(100, 30, 12)]
    [InlineData(300, 60, 12)]
    public void S21281_the_inset_left_and_right_is_one_table(double width, double height, double inset) => Assert.Equal(inset, WordRules.Side(width, height));
}
