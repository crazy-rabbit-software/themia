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

    /// <summary>Every cell to 300, over it every fourth to 800 (<see cref="BoxSides"/>): the walk of one text skips three of four large sides, another text stands on them.</summary>
    private static readonly int[] Sides = BoxSides.Of(0);

    /// <summary>The boxes of <see cref="BoxSides"/>: a plan sound by itself, and against the next narrower and the next lower one walked.</summary>
    private static void Walk(string what, Func<double, double, WordPlan> plan, Action<string, WordPlan, WordPlan>? larger = null, bool centred = false)
    {
        var sides = BoxSides.Of(what);
        // The column a side narrower; under y, this one.
        var column = new WordPlan[sides.Length];
        for (var x = 0; x < sides.Length; x++)
        {
            for (var y = 0; y < sides.Length; y++)
            {
                var (w, h) = (sides[x], sides[y]);
                var here = plan(w, h);
                var at = $"{what} {w}x{h}";
                Sound(at, here, w, h, centred);
                if (x > 0)
                {
                    larger?.Invoke($"{at} from {sides[x - 1]}x{h}", column[y], here);
                }

                if (y > 0)
                {
                    larger?.Invoke($"{at} from {w}x{sides[y - 1]}", column[y - 1], here);
                }

                column[y] = here;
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
        Check.True(plan.Parts.Count > 0 || plan.Glyph is not null, $"{at}: nothing");
        var boxes = plan.Parts.Select(p => (p.X, p.Y, p.Right, p.Bottom, p.Role)).ToList();
        if (plan.Glyph is { } glyph)
        {
            Check.True(centred || FamilyShape.Icons.Contains(glyph.Size), $"{at}: a glyph of {glyph.Size}");
            boxes.Add((glyph.X, glyph.Y, glyph.Right, glyph.Bottom, "glyph"));
        }

        foreach (var part in plan.Parts)
        {
            Assert.Contains(part.Step.FontSize, FamilyType.Sizes);
            Assert.Equal(FamilyType.LineOf(part.Step.FontSize), part.Step.LineHeight);
            Check.True(part.Text.Length > 0, $"{at}: an empty {part.Role}");

            // The texts as drawn: whole in their lines, or a first word wider than the box.
            var drawn = Measure(part.Text, part.Step, part.Width + 0.01);
            Check.True(part.ByInk || drawn.Lines <= part.Lines || (part.Role is "words" or "title" or "fact" or "name" && Wider(part)), $"{at}: {part.Role} \"{part.Text}\" is cut in {part.Width}");
        }

        foreach (var (x, y, right, bottom, role) in boxes)
        {
            Check.True(x == Math.Round(x) && y == Math.Round(y), $"{at}: {role} stands at {x},{y}");
            Check.True(x >= 0 && right <= w + 0.01 && y >= 0 && bottom <= h + 0.01, $"{at}: {role} {x},{y} to {right},{bottom} leaves the box");
        }

        for (var i = 0; i < boxes.Count; i++)
        {
            for (var j = i + 1; j < boxes.Count; j++)
            {
                var (a, b) = (boxes[i], boxes[j]);

                Check.False(a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom, $"{at}: {a.Role} over {b.Role}");
            }
        }

        if (!centred && plan.Rule is { } rule)
        {
            Assert.Equal(rule.X, w - rule.X - rule.Width);
        }
    }

    // ---- words that fill their box: own text, a quote -------------------------------------------------

    private static readonly string[][] Texts =
    [
        ["Focus"],
        ["Lunch, then the dentist."],
        ["Lunch, then the dentist.", "Ask Sam for anything urgent."],
        ["Back at 14:00", "", "Lunch, then the dentist."],
        ["The keys are in the drawer under the printer", "Water the plants", "Close the window in the kitchen before you go", "Post", "Bins on Tuesday", "Call the plumber"],
        ["Donaudampfschifffahrt"],
    ];

    private static readonly string[] Quotes =
    [
        "“What we know is a drop, what we don’t know is an ocean.”",
        "“Done is better than perfect.”",
        "“" + string.Join(' ', Enumerable.Repeat("It is a long way round and a short way home, and nobody who has walked it says otherwise.", 5)) + "”",
    ];

    private static IEnumerable<FilledWords> Filled => [.. Texts.Select(t => new FilledWords(t)), .. Quotes.Select(q => new FilledWords([q]) { Mark = "“" })];

    [Fact]
    public void S21282_words_beside_a_title_bar_stay_in_the_body()
    {
        foreach (var words in Filled)
        {
            foreach (var (w, h) in Sides.Where(w => w >= 60).SelectMany(w => Sides.Where(h => h >= WordFill.Barred - 30).Select(h => (w, h))))
            {
                Sound($"{words.Lines[0]} over {w}x{h}", WordFill.Arrange(words, w, h, Measure, WordBar.Over), w, h, centred: false);
                Sound($"{words.Lines[0]} under {w}x{h}", WordFill.Arrange(words, w, h, Measure, WordBar.Under), w, h, centred: false);
            }
        }
    }

    [Fact]
    public void S21282_a_larger_box_never_sets_the_words_smaller()
    {
        foreach (var words in Filled)
        {
            Walk(words.Lines[0], (w, h) => WordFill.Arrange(words, w, h, Measure), (at, small, large) =>
                Check.True(small.LeftOut || small.Of("mark") is not null || (!large.LeftOut && large.Parts[0].Step.FontSize >= small.Parts[0].Step.FontSize), $"{at}: {large.Parts[0].Step.FontSize}, was {small.Parts[0].Step.FontSize}"));
        }
    }

    [Fact]
    public void S21282_the_words_stand_on_the_largest_step_that_holds_them_all_in_one_size()
    {
        foreach (var words in Filled)
        {
            Walk(words.Lines[0], (w, h) =>
            {
                var plan = WordFill.Arrange(words, w, h, Measure);
                Assert.Single(plan.Parts.Select(p => p.Step.FontSize).Distinct());
                Check.True(plan.LeftOut || plan.Parts.Select(p => p.Text).SequenceEqual(words.Lines.Where(l => l.Length > 0)), $"{w}x{h}: said otherwise");
                return plan;
            });
        }
    }

    [Fact]
    public void S21282_what_stands_at_the_sizes_people_use()
    {
        static string Said(WordPlan plan) => string.Join(" | ", plan.Parts.Select(p => $"{p.Step.FontSize} {p.Text}"));
        string Text(double w, double h, WordBar bar = WordBar.Over) => Said(WordFill.Arrange(new(Texts[2]), w, h, Measure, bar));

        Assert.Equal("20 Lunch, then the dentist. | 20 Ask Sam for anything urgent.", Text(300, 100));
        Assert.Equal("40 Lunch, then the dentist. | 40 Ask Sam for anything urgent.", Text(600, 370));

        // Three lines in a card 60 high, the first standing in for the title bar there is no room for.
        var low = WordFill.Arrange(new(["Back at 14:00", .. Texts[2]]) { Headed = true }, 300, 60, Measure);
        Assert.Equal(("12 Back at 14:00 | 12 Lunch, then the dentist. | 12 Ask Sam for anything urgent.", true, false), (Said(low), low.Parts[0].Step.SemiBold, low.Parts[1].Step.SemiBold));

        // One line alone may be as large as a readout; a quote never is.
        Assert.Equal("96 Focus", Said(WordFill.Arrange(new(["Focus"]), 460, 230, Measure)));
        Assert.Equal(40, WordFill.Arrange(new([Quotes[1]]) { Mark = "“" }, 800, 400, Measure).Parts[0].Step.FontSize);
    }

    [Fact]
    public void S21285_words_too_long_for_the_smallest_step_end_after_a_word_and_the_rest_is_in_the_tooltip()
    {
        var plan = WordFill.Arrange(new([Quotes[2]]) { Mark = "“" }, 200, 100, Measure);
        var said = Assert.Single(plan.Parts);
        Assert.Equal((12, true, true), ((int)said.Step.FontSize, plan.LeftOut, said.Text.EndsWith('…')));
        Assert.StartsWith(said.Text[..^1], Quotes[2], StringComparison.Ordinal);

        // Lines that stand whole before others that do not say that more follows.
        var list = WordFill.Arrange(new(Texts[4]), 140, 60, Measure);
        Assert.True(list.LeftOut);
        Assert.EndsWith("…", list.Parts[^1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void S21290_a_box_with_no_room_for_two_words_of_a_quote_says_its_mark()
    {
        var plan = WordFill.Arrange(new([Quotes[0]]) { Mark = "“" }, 20, 20, Measure);
        Assert.Equal(("mark", "“"), (plan.Parts.Single().Role, plan.Parts.Single().Text));
    }

    [Fact]
    public void S16431_the_request_for_words_is_never_larger_than_a_title()
        => Walk("unset", (w, h) =>
        {
            var plan = WordFill.Arrange(new(["Add your words"]) { Unset = true }, w, h, Measure);
            Assert.InRange(plan.Parts[0].Step.FontSize, 12, 20);
            return plan;
        });

    [Theory]
    [InlineData(ContentAlign.Center)]
    [InlineData(ContentAlign.Right)]
    public void S21284_another_alignment_keeps_every_part_in_the_box(ContentAlign align)
        => Walk($"{align}", (w, h) => WordFill.Arrange(new(Texts[2]) { Align = align }, w, h, Measure));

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
                Check.True(cut || Facts(large) > Facts(small) || (large.Of("title")?.Step.FontSize ?? 0) >= (small.Of("title")?.Step.FontSize ?? 0), $"{at}: {large.Of("title")?.Step.FontSize}, was {small.Of("title")?.Step.FontSize}");
                Check.True(Facts(large) >= Facts(small), $"{at}: {Facts(large)} facts, was {Facts(small)}");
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
                Check.True(plan.Glyph is not null || plan.Of("title") is not null, $"{header.Title} {w}x{h}: blank");
                return [.. Words(plan, "title", header.Title), .. plan.All("fact").SelectMany(f => f.Text.Split(" · ")).Where(f => f == header.Place), .. Words(plan, "fact", header.Caption)];
            });
        }
    }

    [Fact]
    public void S21300_three_cells_high_it_is_the_lists_bar_and_no_larger_until_the_sixth()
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
        Assert.Equal([14, 14, 28, 40, 68], new double[] { 40, 50, 60, 80, 130 }.Select(h => HeaderArrangement.Arrange(Headers[0], 300, h, Measure).Of("title")!.Step.FontSize));
    }

    [Fact]
    public void S21300_a_title_too_long_for_its_line_steps_down_then_wraps_before_it_is_cut()
    {
        var title = Headers[2].Title;
        var least = (int)Math.Ceiling(SegoeRuler.Wide(title, WordRules.Step(12, true)) / 10) * 10;
        foreach (var h in new[] { 20.0, 30 })
        {
            var line = HeaderArrangement.Arrange(new(title), least + 30, h, Measure).Of("title")!;
            Assert.Equal((title, 1), (line.Text, line.Lines));
        }

        Assert.Equal([(12, 2), (14, 2), (20, 2)], new[] { 40.0, 50, 80 }.Select(h => HeaderArrangement.Arrange(new(title), 300, h, Measure).Of("title")!).Select(t => ((int)t.Step.FontSize, t.Lines)));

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
                        Check.True(Whole(new(title, "", "Zürich")), $"{title} {w}x{h}: cut beside a place");
                        Check.True(Whole(new(title, "", "", "Next three days")), $"{title} {w}x{h}: cut beside a caption");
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
                    Check.True(HeaderArrangement.Arrange(header, w, h, Measure).Glyph is not null == w >= HeaderArrangement.Glyphed, $"{header.Title} {w}x{h}");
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
            Assert.Equal((14.0, true, false), (heading.Of("title")!.Step.FontSize, heading.Rule is null, heading.Bar));
        }
    }

    [Fact]
    public void S21301_one_fact_ends_the_line_where_it_stands_whole()
    {
        var plan = HeaderArrangement.Arrange(Headers[1], 300, 40, Measure);
        Assert.Equal("Zürich · Monday to Friday", plan.All("fact").Single().Text);
        Assert.Equal(300 - 12, plan.Of("fact")!.Right);
        Assert.Equal("Zürich", HeaderArrangement.Arrange(Headers[1], 110, 40, Measure).Of("fact")!.Text);
        Assert.Equal("Zürich · Monday to Friday", HeaderArrangement.Arrange(Headers[1], 300, 60, Measure).Of("fact")!.Text);
    }

    [Theory]
    [InlineData(ContentAlign.Center)]
    [InlineData(ContentAlign.Right)]
    public void S21304_another_alignment_keeps_every_part_in_the_box(ContentAlign align)
    {
        foreach (var header in Headers)
        {
            Walk($"{header.Title} {align}", (w, h) => HeaderArrangement.Arrange(header with { Align = align }, w, h, Measure));
        }
    }

    [Fact]
    public void S23701_the_title_is_typed_where_its_letters_stand_in_the_free_room_of_its_line()
    {
        static (WordPart Part, double X, double Width, ContentAlign Align) Of(HeaderWords words, ContentAlign align)
        {
            var part = HeaderArrangement.Arrange(words with { Align = align }, 300, 40, Measure).Of("title")!;
            var (x, width, typed) = part.Typed();
            return (part, x, width, typed);
        }

        var left = Of(new("My day"), ContentAlign.Left);
        Assert.Equal((left.Part.X, 300 - (2 * left.Part.X), ContentAlign.Left), (left.X, left.Width, left.Align));

        // In the middle as much on both sides, so its middle is the title's; at the end it grows from its end.
        var middle = Of(new("My day"), ContentAlign.Center);
        Assert.Equal((middle.Part.X + (middle.Part.Width / 2), ContentAlign.Center), (middle.X + (middle.Width / 2), middle.Align));
        Assert.True(middle.Width > 270);
        var end = Of(new("My day"), ContentAlign.Right);
        Assert.Equal((end.Part.Right, left.X, ContentAlign.Right), (end.X + end.Width, end.X, end.Align));

        // The glyph before it never moves: the middle's is typed on from its start, the end's in its own box.
        middle = Of(new("My day", "g"), ContentAlign.Center);
        Assert.Equal((middle.Part.X, ContentAlign.Left), (middle.X, middle.Align));
        Assert.True(middle.Width > middle.Part.Width + 50);
        end = Of(new("My day", "g"), ContentAlign.Right);
        Assert.Equal((end.Part.X, end.Part.Width), (end.X, end.Width));
    }

    [Theory]
    [InlineData(ContentAlign.Left)]
    [InlineData(ContentAlign.Center)]
    [InlineData(ContentAlign.Right)]
    public void S23701_the_box_it_is_typed_in_holds_the_title_and_covers_nothing_else(ContentAlign align)
    {
        foreach (var header in Headers)
        {
            foreach (var (w, h) in from w in Enumerable.Range(2, 60) from h in Enumerable.Range(2, 25) select (w * 10.0, h * 10.0))
            {
                var plan = HeaderArrangement.Arrange(header with { Align = align }, w, h, Measure);
                if (plan.Of("title") is not { } title)
                {
                    continue;
                }

                var (x, width, _) = title.Typed();
                var at = $"{header.Title} {align} {w}x{h}: {x}+{width}";
                Assert.True(x >= 0 && x + width <= w && x <= title.X && x + width >= title.Right, at);
                Assert.True(plan.Glyph is not { } glyph || glyph.Right <= x, at);
                Assert.True(plan.Of("fact") is not { } fact || fact.Y >= title.Bottom || fact.X >= x + width, at);
            }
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
            Check.True(large.Glyph!.Size >= small.Glyph!.Size, $"{at}: {large.Glyph.Size}, was {small.Glyph.Size}");
            if (small.Of("name") is { } was)
            {
                bool Whole(WordPart part) => Measure(name, part.Step, double.PositiveInfinity).Width <= part.Width;
                var now = large.Of("name");
                Check.True(now is not null && (Whole(now) || !Whole(was)), $"{at}: its name went or is cut");
                Assert.Equal(12, now!.Step.FontSize);
            }
        }, centred: true);

    [Fact]
    public void S21312_glyph_and_name_keep_the_inset()
        => Walk("icon inset", (w, h) =>
        {
            var plan = IconArrangement.Arrange("g", "Home", w, h, Measure);
            var least = WordRules.Sides(w)[^1];
            Check.True(plan.Of("name") is not { } name || (plan.Glyph!.X >= least && name.X + SegoeRuler.Wide(name.Text, name.Step) <= w - least + 1), $"{w}x{h}: {plan.Glyph!.X}");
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
                    Check.True(glyph.X >= 2 && glyph.Y >= 2 && glyph.Right <= (w / scale) - 1.5 && glyph.Bottom <= (h / scale) - 1.5, $"{w}x{h} at {scale}: {glyph}");
                }
            }
        }
    }

    [Fact]
    public void S21310_the_glyph_fills_its_box_but_for_the_inset()
    {
        double Alone(double w, double h) => IconArrangement.Arrange("g", "", w, h, Measure).Glyph!.Size;
        Assert.Equal((24, 44, 64, 106, 106, 206), (Alone(40, 40), Alone(60, 60), Alone(80, 80), Alone(130, 130), Alone(300, 130), Alone(230, 230)));

        // With its name under it, what that leaves.
        var named = IconArrangement.Arrange("g", "Home", 130, 130, Measure);
        Assert.Equal(130 - 12 - 8 - 16 - IconArrangement.Gap, named.Glyph!.Size);
        Assert.Equal(named.Glyph.Bottom + IconArrangement.Gap, named.Of("name")!.Y);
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
            Check.True(w - (2 * WordRules.Sides(w)[^1]) > room, $"{w}");
            room = w - (2 * WordRules.Sides(w)[^1]);
        }
    }
}
