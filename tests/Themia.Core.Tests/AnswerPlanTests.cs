using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21180]..[S-21188] The weather group's one arrangement, walked box by box with a measure of its own (half an em a letter).</summary>
public sealed class AnswerPlanTests
{
    private static double Measure(AnswerText text, TypeStep step) => text.Runs.Sum(r => r.Text.Length * r.On(step).FontSize * 0.52);

    private static readonly AnswerSheet Full = new()
    {
        Dot = ["9°"],
        Tag = [AnswerText.Figure("9", " °C")],
        PairName = ["9°"],
        PairValue = ["Rain at 11"],
        PairKeepsName = true,
        Stack = [AnswerLine.Strong("9°") with { Picture = true }, AnswerLine.Caption("Rain"), AnswerLine.Caption("11 AM")],
        StackMore = [AnswerLine.Caption("Feels 8°")],
        Tile = [AnswerLine.Title("9 °C") with { Picture = true }, AnswerLine.Strong("Overcast"), AnswerLine.Caption("Rain 11 AM"), AnswerLine.Caption("Feels 8°")],
        TileFoot = 16,
        Answer = ["9 °C, overcast", "9°, overcast"],
        Line = ["Rain from 11 AM, feels 8°", "Rain from 11 AM", "Rain 11 AM"],
        Figure = AnswerText.Figure("13", " °C"),
        FigureLine = "Low 6°",
        Picture = true,
        Graph = true,
        Facts = columns => columns switch
        {
            1 => [[.. Rows(6)]],
            2 => [[.. Rows(5)], [.. Rows(6)]],
            _ => [[.. Rows(5)], [.. Rows(4)], [.. Rows(4)]],
        },
        FigureFacts = [new FactRow("Today", FactValue.Plain("13° 6°"))],
    };

    private static IEnumerable<FactRow> Rows(int count) => Enumerable.Range(1, count).Select(i => new FactRow("Fact " + i, FactValue.Plain("Value")));

    /// <summary>How much a plan says: its pieces, each fact for itself.</summary>
    private static int Said(AnswerPlan plan) => plan.Pieces.Sum(p => p.Part == AnswerPart.Facts ? p.Facts.Count : 1);

    private static AnswerPlan Lay(double width, double height, AnswerSheet? sheet = null, bool bare = false)
        => AnswerPlan.Lay(sheet ?? Full, new AnswerBox(width, height, AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? 30 : 0, bare), Measure);

    [Theory]
    [InlineData(20, 20, AnswerForm.Dot)]
    [InlineData(20, 400, AnswerForm.Dot)]
    [InlineData(40, 20, AnswerForm.Tag)]
    [InlineData(80, 20, AnswerForm.Pair)]
    [InlineData(300, 30, AnswerForm.Strip)]
    [InlineData(60, 60, AnswerForm.Stack)]
    [InlineData(100, 60, AnswerForm.TwoLines)]
    [InlineData(110, 100, AnswerForm.Tile)]
    [InlineData(300, 60, AnswerForm.Row)]
    [InlineData(200, 100, AnswerForm.Block)]
    [InlineData(160, 130, AnswerForm.Panel)]
    [InlineData(159, 130, AnswerForm.Tile)]
    [InlineData(800, 129, AnswerForm.Block)]
    public void S21181_the_box_alone_chooses_the_form(double width, double height, AnswerForm form) => Assert.Equal(form, AnswerPlan.FormOf(width, height));

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void S21181_every_piece_stands_on_whole_DIPs_inside_the_card_and_over_no_other(bool bare, bool stale)
    {
        var sheet = stale ? Full with { Stale = "From 8:12 AM" } : Full;
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var plan = Lay(width, height, sheet, bare);
                var body = height - (plan.Form == AnswerForm.Panel ? 30 : 0);
                foreach (var piece in plan.Pieces)
                {
                    var at = $"{width}x{height} {piece.Part} '{piece.Text}' {piece.X},{piece.Y} {piece.Width}x{piece.Height}";
                    Assert.True(piece.X == Math.Round(piece.X) && piece.Y == Math.Round(piece.Y), at);
                    Assert.True(piece.X >= 0 && piece.Y >= 0 && piece.Right <= width && piece.Bottom <= body, at);
                }

                for (var i = 0; i < plan.Pieces.Count; i++)
                {
                    foreach (var other in plan.Pieces.Skip(i + 1))
                    {
                        var piece = plan.Pieces[i];
                        var apart = piece.Right <= other.X || other.Right <= piece.X || piece.Bottom <= other.Y + 4 || other.Bottom <= piece.Y + 4;
                        Assert.True(apart, $"{width}x{height}: {piece.Part} '{piece.Text}' over {other.Part} '{other.Text}'");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21181_a_larger_box_of_a_form_never_says_less()
    {
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 790; height += 10)
            {
                var plan = Lay(width, height);
                var taller = Lay(width, height + 10);
                if (plan.Form == taller.Form)
                {
                    Assert.True(Said(taller) >= Said(plan), $"{width}x{height}: {Said(plan)} said, {Said(taller)} at {height + 10}");
                }
            }
        }
    }

    [Theory]
    [InlineData(30, false)]
    [InlineData(0, false)]
    [InlineData(30, true)]
    [InlineData(0, true)]
    public void S21181_a_box_that_contains_another_never_loses_the_figure_the_card_keeps(double bar, bool bare)
    {
        var sheet = new AnswerSheet
        {
            Dot = ["25"],
            Tag = ["25"],
            PairName = ["Air"],
            PairValue = ["Fair 25", "25"],
            Stack = [AnswerLine.Caption("Air"), AnswerLine.Strong("Fair") with { Else = ["25"] }, AnswerLine.Caption("25")],
            TwoLines = [AnswerLine.Caption("Air quality", "Air"), AnswerLine.Strong("Fair 25")],
            Tile = [AnswerLine.Caption("Air quality", "Air"), AnswerLine.Title("Fair"), AnswerLine.Caption("Until tomorrow", "Until Thu")],
            TileFoot = 16,
            Answer = ["Air is fair until tomorrow evening", "Air is fair"],
            AnswerElse = ["Fair"],
            Line = ["Then good, 14 EU index at the least", "Then good"],
            Figure = "25",
            FigureLine = "EU index",
            RowFigure = "25 EU index",
            RowMark = (80, 4),
            KeepsFigure = true,
            FigureFacts = [new FactRow("EU index", FactValue.Plain("25"))],
            Facts = Full.Facts,
            Graph = true,
        };
        bool Shows(int width, int height) => AnswerPlan.Lay(sheet, new AnswerBox(width, height, AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? bar : 0, bare), Measure)
            .Pieces.Any(p => p.Part == AnswerPart.TileFoot || p.Text?.Words.Contains("25", StringComparison.Ordinal) == true || p.Facts.Any(f => f.Values.Any(v => v.Text == "25")));

        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                if (Shows(width, height))
                {
                    Assert.True(width == 800 || Shows(width + 10, height), $"{width}x{height} shows it, {width + 10} wide not");
                    Assert.True(height == 800 || Shows(width, height + 10), $"{width}x{height} shows it, {height + 10} high not");
                }
            }
        }

        Assert.All(new[] { (160, 160), (240, 160), (200, 100), (120, 90), (120, 240), (160, 60) }, box => Assert.True(Shows(box.Item1, box.Item2), $"{box}"));
    }

    /// <summary>A line that says something of the one over it, in the widths of a stack: the pair is whole, or neither stands.</summary>
    [Theory]
    [InlineData("Poor", true)]
    [InlineData("Hazardous", true)]
    [InlineData("Unhealthy for groups", false)]
    public void S21181_a_line_never_stands_without_the_one_it_refers_to(string band, bool stands)
    {
        AnswerSheet Card(params AnswerLine[] end) => new()
        {
            Answer = ["Air is poor"],
            Line = [],
            Stack = [AnswerLine.Caption("Air"), AnswerLine.Strong("130")],
            StackMore = [AnswerLine.Caption(band), .. end.Select(l => l with { Refers = true })],
        };
        foreach (var stale in new[] { null, "From 8:12 AM" })
        {
            for (var height = 60; height <= 200; height += 10)
            {
                var words = AnswerPlan.Lay(Card(AnswerLine.Caption("Until"), AnswerLine.Caption("tonight")) with { Stale = stale }, new AnswerBox(60, height, 0), Measure)
                    .Pieces.Where(p => p.Text is not null).ToList();
                bool Has(string word) => words.Any(p => p.Text!.Words == word);
                Assert.True(Has("Until") == Has("tonight") && (!Has("Until") || Has(band)), $"60x{height}: {string.Join(" / ", words.Select(w => w.Text!.Words))}");
                Assert.All(words.Where(w => w.Text!.Words == band), w => Assert.True(w.Step.FontSize >= AnswerType.Least.FontSize && w.Right <= 60));
                Assert.Equal(stands && height >= 130, Has(band));
            }
        }

        Assert.Contains(AnswerPlan.Lay(Card(AnswerLine.Caption("Until"), AnswerLine.Caption("tonight")), new AnswerBox(60, 160, 0), Measure).Pieces, p => p.Text?.Words == (stands ? "tonight" : "130"));
    }

    /// <summary>What a wider card has as its rows a narrow one says in lines, each from where a panel as high has that row, its line of marks counted.</summary>
    [Fact]
    public void S21181_a_narrow_card_says_a_row_from_where_a_panel_as_high_has_it()
    {
        foreach (var marks in new[] { 0, 12 })
        {
            var sheet = Air("Friday", "Fair") with
            {
                MarkLine = marks,
                Rowed = [AnswerLine.Caption("Pollen") with { Row = 1 }, AnswerLine.Caption("UV") with { Row = 2 }],
            };
            for (var height = 100; height <= 500; height += 2)
            {
                var rows = Lay(300, height, sheet).Pieces.SelectMany(p => p.Facts).Count();
                foreach (var width in new[] { 60, 120 })
                {
                    var words = Lay(width, height, sheet).Pieces.Select(p => p.Text?.Words).ToList();
                    Assert.True(words.Contains("Pollen") == rows >= 1 && words.Contains("UV") == rows >= 2, $"{marks} {width}x{height}, {rows} rows: {string.Join(" / ", words)}");
                }
            }
        }
    }

    [Fact]
    public void S21181_lines_that_refer_go_down_to_the_legible_floor_together()
    {
        var sheet = Air("Friday", "Fair") with
        {
            Stack = [AnswerLine.Caption("Air"), AnswerLine.Strong("25"), AnswerLine.Caption("Fair")],
            StackMore = [AnswerLine.Caption("Through") with { Refers = true }, AnswerLine.Caption("Saturday") with { Refers = true }],
        };

        // Eight letters are 50 on Caption and 37 on the floor.
        Assert.Equal(ScaleFloor.Text, Lay(60, 160, sheet).Pieces.Single(p => p.Text?.Words == "Saturday").Step.FontSize);
        Assert.Equal(AnswerType.Caption, Lay(80, 160, sheet).Pieces.Single(p => p.Text?.Words == "Saturday").Step);
        Assert.DoesNotContain(Lay(44, 160, sheet).Pieces, p => p.Text?.Words is "Through" or "Saturday");
    }

    [Fact]
    public void S21182_a_rows_figure_that_names_itself_has_no_second_name_and_leaves_the_line_the_whole_width()
    {
        var sheet = Air("Friday", "Fair") with { RowMark = default, MarkLine = 0 };
        var wide = Enumerable.Range(16, 65).Select(w => w * 10).Where(w => Lay(w, 60, sheet).Pieces.Any(p => p.Text?.Words == "25 EU index")).ToList();
        Assert.NotEmpty(wide);
        Assert.All(wide, w => Assert.DoesNotContain(Lay(w, 60, sheet).Pieces, p => p.Text?.Words == "EU index"));

        var least = Lay(wide[0], 60, sheet).Pieces;
        Assert.True(least.Any(p => p.Text?.Words == "Risky on Friday evening"), string.Join(" / ", least.Select(p => p.Text?.Words)));
    }

    [Fact]
    public void S21186_an_old_reading_says_so_in_every_form_that_says_more_than_its_figure()
    {
        foreach (var (name, (sheet, _, _, _)) in Walked)
        {
            for (var width = 80; width <= 800; width += 10)
            {
                for (var height = 20; height <= 300; height += 10)
                {
                    var plan = AnswerPlan.Lay(sheet with { Stale = "From 8:12 AM" }, new AnswerBox(width, height, 0), Measure);
                    Assert.True(plan.Pieces.Count(p => p.Part == AnswerPart.Stale) == 1, $"{name} {width}x{height}");
                }
            }

            Assert.Contains(AnswerPlan.Lay(sheet with { Stale = "From 8:12 AM" }, new AnswerBox(60, 160, 0), Measure).Pieces, p => p.Part == AnswerPart.Stale);
        }
    }

    /// <summary>No larger step costs a word: a sentence is on Title only where that holds the wording Strong has room for, and it is never said shorter in a wider box.</summary>
    [Fact]
    public void S21182_words_and_units_outrank_the_step()
    {
        AnswerText[] ladder = ["9 °C, mainly clear", "9 °C, clear", "9°, clear"];
        var sheet = Full with { Answer = ladder, Figure = null, Facts = _ => [], FigureFacts = [], Graph = false };
        var last = ladder.Length - 1;
        var steps = new HashSet<double>();
        for (var width = 160; width <= 400; width++)
        {
            foreach (var plan in new[] { Lay(width, 130, sheet), Lay(width, 110, sheet), AnswerPlan.Block(sheet, new AnswerBox(width, 300), Measure) })
            {
                var said = plan.Pieces.Single(p => p.Text is { } text && ladder.Contains(text));
                var room = width - said.X - CardForms.Side(false);
                Assert.Equal(AnswerType.Fit(ladder, room, [AnswerType.Strong], Measure)?.Text, said.Text);
                Assert.Equal(AnswerType.Room(said.Text!, AnswerType.Title, Measure) <= room, said.Step == AnswerType.Title);
                steps.Add(said.Step.FontSize);
            }

            var at = Array.IndexOf(ladder, Lay(width, 130, sheet).Pieces.Single(p => p.Text is { } text && ladder.Contains(text)).Text);
            Assert.True(width == 200 || at <= last, $"{width}: {ladder[at]} after {ladder[last]}");
            last = at;
        }

        Assert.Equal(2, steps.Count);
    }

    [Fact]
    public void S21184_a_graph_with_no_height_to_show_stays_right_under_the_words()
    {
        var sheet = Full with { GraphLeast = 44, GraphMost = 44 };
        foreach (var (width, height) in new[] { (110, 300), (300, 200), (400, 300), (800, 600) })
        {
            var pieces = Lay(width, height, sheet).Pieces;
            var graph = pieces.Single(p => p.Part == AnswerPart.Graph);
            Assert.Equal(44, graph.Height);
            Assert.InRange(graph.Y - pieces.Where(p => p != graph).Max(p => p.Bottom), 0, FamilySpace.S2);
        }
    }

    [Fact]
    public void S21186_an_old_reading_with_no_room_for_its_glyph_is_quiet()
    {
        foreach (var (width, says) in new[] { (20, "25"), (40, "25"), (80, "Hazardous 25") })
        {
            AnswerPiece Only(string? stale) => Assert.Single(Lay(width, 20, Air("Friday", "Hazardous") with { Stale = stale }).Pieces);
            Assert.Equal((says, ColourRole.TextPrimary), (Only(null).Text!.Words, Only(null).Role));
            Assert.Equal((says, ColourRole.TextSecondary), (Only("From 8:12 AM").Text!.Words, Only("From 8:12 AM").Role));
        }

        // Beside its glyph and the card's name it is as quiet.
        var beside = Lay(140, 20, Air("Friday", "Hazardous") with { Stale = "From 8:12 AM" }).Pieces;
        Assert.Contains(beside, p => p.Part == AnswerPart.Stale);
        Assert.All(beside.Where(p => p.Text is not null), p => Assert.Equal(ColourRole.TextSecondary, p.Role));
    }

    [Fact]
    public void S21181_a_row_that_goes_on_goes_with_the_lines_it_goes_on_from()
    {
        AnswerSheet Card(string until) => new()
        {
            Answer = ["Air is poor"],
            Line = [],
            Stack = [AnswerLine.Caption("Air"), AnswerLine.Strong("25"), AnswerLine.Caption("Poor")],
            StackMore = [AnswerLine.Caption(until) with { Refers = true }, AnswerLine.Caption("Then") with { Refers = true, Row = 1, Continues = true }],
        };
        bool Says(string until) => Lay(60, 300, Card(until)).Pieces.Any(p => p.Text?.Words == "Then");
        Assert.True(Says("Friday"));
        Assert.False(Says("Until the day after"));
    }

    [Fact]
    public void S21181_a_stack_gives_up_margin_only_for_a_word_that_needs_it()
    {
        AnswerPlan Card(string word) => Lay(60, 100, new AnswerSheet { Answer = ["Air"], Line = [], Stack = [AnswerLine.Caption("Air"), AnswerLine.Strong("25"), AnswerLine.Caption(word)] });

        // Nine letters are 42 on the floor, ten 47: only those ask for more than 44.
        Assert.All(Card("Hazardous").Pieces, p => Assert.Equal(8, p.X));
        Assert.All(Card("Hazardous!").Pieces, p => Assert.Equal(4, p.X));
        Assert.Contains(Card("Hazardous!").Pieces, p => p.Text?.Words == "Hazardous!");
        Assert.All(Card("Far too long for it").Pieces, p => Assert.Equal(8, p.X));

        // A word over the reading never goes under Caption: seven letters ask for 44, in a card 52 wide the smaller inset leaves just that.
        var over = Lay(52, 100, new AnswerSheet { Answer = ["Rain in 15m"], Line = [], Stack = [AnswerLine.Caption("Rain in"), AnswerLine.Strong("15m")] }).Pieces;
        Assert.Equal([("Rain in", 4), ("15m", 4)], over.Select(p => (p.Text!.Words, (int)p.X)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21182_a_strip_keeps_the_name_a_pair_says(bool stale)
    {
        foreach (var band in Bands)
        {
            foreach (var bare in new[] { false, true })
            {
                var named = false;
                for (var width = 80; width <= 800; width += 2)
                {
                    var words = Lay(width, 20, Air("Friday", band) with { Stale = stale ? "From 8:12 AM" : null }, bare).Pieces.Select(p => p.Text?.Words).OfType<string>().ToList();
                    var says = words.SelectMany(w => w.Split(' ')).Contains("air", StringComparer.OrdinalIgnoreCase);
                    Assert.True(says || !named, $"{band} {width}: {string.Join(" / ", words)}");
                    named = says;
                }
            }
        }
    }

    [Theory]
    [InlineData(16, 16, 8)]
    [InlineData(20, 20, 12)]
    [InlineData(20, 60, 12)]
    [InlineData(24, 24, 16)]
    [InlineData(36, 36, 16)]
    public void S21181_a_picture_alone_keeps_the_inset_from_every_edge(double width, double height, double size)
    {
        foreach (var bare in new[] { false, true })
        {
            var piece = Assert.Single(Lay(width, height, new AnswerSheet { Answer = ["Full moon"], Line = [], Picture = true }, bare).Pieces);
            Assert.Equal((AnswerPart.Picture, size, size), (piece.Part, piece.Width, piece.Height));
            Assert.True(piece.X >= 4 && piece.Y >= 4 && piece.Right <= width - 4 && piece.Bottom <= height - 4, $"{piece}");
        }
    }

    [Fact]
    public void S21180_every_text_stands_on_a_step_of_the_family_or_between_its_least_and_the_floor()
    {
        double[] steps = [AnswerType.Title.FontSize, AnswerType.Strong.FontSize, AnswerType.Caption.FontSize];
        foreach (var sheet in Walked.Values.Select(w => w.Sheet).Append(Full).Append(Air("Friday", "Fair")))
        {
            foreach (var stale in new[] { null, "From 8:12 AM" })
            {
                for (var width = 20; width <= 800; width += 10)
                {
                    foreach (var height in new[] { 20, 30, 40, 60, 80, 100, 160, 300 })
                    {
                        Assert.All(Lay(width, height, sheet with { Stale = stale }).Pieces.Where(p => p.Text is not null), p => Assert.True(
                            steps.Contains(p.Step.FontSize) || (p.Step.FontSize >= ScaleFloor.Text && p.Step.FontSize < AnswerType.Caption.FontSize),
                            $"{width}x{height}: '{p.Text}' at {p.Step.FontSize}"));
                    }
                }
            }
        }
    }

    [Fact]
    public void S21182_the_two_sides_of_a_line_are_one_size()
    {
        foreach (var sheet in Walked.Values.Select(w => w.Sheet).Append(Full).Append(Full with { QuietFigure = true }).Append(Air("Friday", "Hazardous")))
        {
            CardWalk.Level(sheet);
        }

        // A sentence with no room on Title beside its figure takes that with it to Strong.
        var night = Full with { Picture = false, Answer = ["Sunrise in 9h 12m"], AnswerElse = [], Line = ["8h 27m of daylight"], Figure = "8:11 AM", FigureLine = "Set 4:38 PM" };
        var day = Lay(300, 160, night with { Answer = ["Set in 5h"] }).Pieces;
        Assert.Equal((20, 20), (day[0].Step.FontSize, day.Single(p => p.Text?.Words == "8:11 AM").Step.FontSize));
        var narrow = Lay(300, 160, night).Pieces;
        Assert.Equal((14, 14), (narrow[0].Step.FontSize, narrow.Single(p => p.Text?.Words == "8:11 AM").Step.FontSize));
    }

    [Fact]
    public void S21182_a_sentence_steps_down_in_a_larger_box_only_for_the_figure_that_comes_beside_its_whole_words()
    {
        var sheets = Walked.ToDictionary(w => w.Key, w => w.Value.Sheet);
        foreach (var good in new[] { true, false })
        {
            sheets["air " + good] = Air("Friday", "Fair", good);
        }

        var smaller = new List<string>();
        foreach (var (name, fresh) in sheets)
        {
            foreach (var sheet in new[] { fresh, fresh with { Stale = "From 8:12 AM" } })
            {
                // Under a title bar the sentence is another one, without its subject.
                foreach (var (bar, from) in new[] { (0.0, 100), (30.0, 130) })
                {
                    (double Size, bool Figured, int Said) Sentence(int width, int height)
                    {
                        var pieces = AnswerPlan.Lay(sheet, new AnswerBox(width, height, bar), Measure).Pieces;
                        var first = pieces.First(p => p.Part == AnswerPart.Text);
                        return (first.Step.FontSize, pieces.Any(p => p.Text?.Words == sheet.Figure?.Words), first.Text!.Words.Length);
                    }

                    bool Down((double Size, bool Figured, int Said) from, (double Size, bool Figured, int Said) to) => to.Size < from.Size && !(to.Figured && !from.Figured && to.Said >= from.Said);
                    for (var height = from; height <= 300; height += 10)
                    {
                        for (var width = 160; width < 800; width += 10)
                        {
                            var (here, wider, higher) = (Sentence(width, height), Sentence(width + 10, height), Sentence(width, height + 10));
                            if (Down(here, wider) || Down(here, higher))
                            {
                                smaller.Add($"{name} bar {bar}{(sheet.Stale is null ? "" : " stale")} {width}x{height}: {here}, wider {wider}, higher {higher}");
                            }
                        }
                    }
                }
            }
        }

        Assert.True(smaller.Count == 0, $"{smaller.Count}: " + string.Join("\n", smaller.Take(15)));
    }

    [Fact]
    public void S21181_a_card_of_one_line_too_low_for_its_text_is_written_smaller_never_cut()
    {
        foreach (var (name, (sheet, _, _, _)) in Walked)
        {
            for (var height = 14; height < 56; height++)
            {
                for (var width = 40; width <= 800; width += 20)
                {
                    var lines = AnswerPlan.Lay(sheet, new AnswerBox(width, height, 0), Measure).Pieces.Where(p => p.Part == AnswerPart.Text).ToList();
                    Assert.True(width < 160 || lines.Count > 0, $"{name} {width}x{height}");
                    Assert.All(lines, p => Assert.True(p.Y >= 0 && p.Bottom <= height && p.Step.FontSize >= AnswerType.Least.FontSize, $"{name} {width}x{height}: '{p.Text}' {p.Y}..{p.Bottom}"));
                }
            }
        }
    }

    private static readonly string[] Days = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];

    private static readonly string[] Bands = ["Good", "Fair", "Moderate", "Poor", "Very poor", "Hazardous"];

    /// <summary>A sheet with every part the air card has, on a day and in a band; each wording holds its room for every other day and band.</summary>
    private static AnswerSheet Air(string day, string band, bool good = true, bool hours = true)
    {
        AnswerText Say(Func<string, string, string> words) => ((AnswerText)words(day, band)).Holding([.. Days.SelectMany(d => Bands.Select(b => words(d, b))).Distinct(StringComparer.Ordinal).Select(w => (AnswerText)w)]);
        var ends = new[] { Say((d, _) => $"Until {d} evening"), Say((d, _) => $"Until {d}"), Say((d, _) => $"Until {d[..3]}") };
        return new AnswerSheet
        {
            Dot = ["25"],
            Tag = [Say((_, b) => b + " 25"), "25"],
            PairName = ["Air"],
            PairValue = [Say((_, b) => b + " 25"), "25"],
            PairValueFirst = true,
            Stack = [AnswerLine.Caption("Air"), AnswerLine.Strong("25"), AnswerLine.Caption(Say((_, b) => b))],
            StackMore = [AnswerLine.Caption("Until"), AnswerLine.Caption(Say((d, _) => d), Say((d, _) => d[..3]))],
            TwoLines = [AnswerLine.Caption("Air quality", "Air"), AnswerLine.Strong("25"), AnswerLine.Caption(Say((_, b) => b))],
            Tile = [AnswerLine.Caption("Air quality", "Air"), AnswerLine.Title(Say((_, b) => b)) with { Else = ["25"] }, AnswerLine.Caption(ends)],
            TileFoot = 16,
            Answer = [Say((d, b) => $"Air is {b.ToLowerInvariant()} until {d}")],
            AnswerElse = [Say((_, b) => b)],
            BarAnswer = [Say((d, b) => $"{b} until {d}")],
            NarrowAnswer = [Say((_, b) => "Air is " + b.ToLowerInvariant()), Say((_, b) => b + " air")],
            Line = [Say((d, _) => $"Risky on {d} evening"), "Then risky"],
            NarrowLine = good ? [Say((d, _) => $"Risky on {d} evening"), Say((d, _) => $"Risky on {d}"), Say((d, _) => $"Risky on {d[..3]}")] : ends,
            Figure = "25",
            FigureLine = "EU index",
            RowFigure = new AnswerText(new AnswerRun("25"), new AnswerRun(" EU index", ColourRole.TextSecondary, false, AnswerType.Caption)),
            RowMark = (80, 12),
            MarkLine = 12,
            KeepsFigure = true,
            FigureFacts = [new FactRow("EU index", FactValue.Plain("25"))],
            Facts = columns => columns == 1 ? [[.. Rows(6)]] : [[.. Rows(3)], [.. Rows(3)]],
            Graph = hours,
        };
    }

    public static TheoryData<string, bool, bool, bool, double> Airs
    {
        get
        {
            var airs = new TheoryData<string, bool, bool, bool, double>();
            foreach (var bar in new[] { 30.0, 0 })
            {
                foreach (var stale in new[] { false, true })
                {
                    airs.Add("Fair", true, true, stale, bar);
                    airs.Add("Hazardous", true, true, stale, bar);
                    airs.Add("Hazardous", false, true, stale, bar);
                    airs.Add("Fair", true, false, stale, bar);
                }
            }

            return airs;
        }
    }

    [Theory]
    [MemberData(nameof(Airs))]
    public void S21181_a_card_with_every_part_never_loses_one_as_it_grows(string band, bool good, bool hours, bool stale, double bar)
    {
        var sheet = Air("Friday", band, good, hours) with { Stale = stale ? "From 8:12 AM" : null };
        var parts = new Dictionary<(int Width, int Height), (Dictionary<string, int> Has, string Said)>();
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var barred = AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? bar : 0;
                var plan = AnswerPlan.Lay(sheet, new AnswerBox(width, height, barred), Measure);
                var facts = plan.Pieces.SelectMany(p => p.Facts).ToList();
                List<string> words = [.. plan.Pieces.Where(p => p.Text is not null).Select(p => p.Text!.Words), .. facts.Select(f => $"{f.Name} {f.Values[0].Text}")];
                int Says(string part) => words.Any(w => w.Contains(part, StringComparison.OrdinalIgnoreCase)) ? 1 : 0;
                int Draws(params AnswerPart[] any) => plan.Pieces.Any(p => any.Contains(p.Part)) ? 1 : 0;
                parts[(width, height)] = (new()
                {
                    // In a pair the band and its index stand before the name.
                    ["subject"] = barred > 0 || (plan.Form == AnswerForm.Pair && Says(band) > 0) || words.Any(w => w.StartsWith("Air", StringComparison.Ordinal) || w.EndsWith(" air", StringComparison.Ordinal)) ? 1 : 0,
                    ["band"] = Says(band),
                    ["end"] = Says("Fri"),
                    ["what follows"] = Says("Risky"),
                    ["figure"] = Math.Max(Says("25"), Draws(AnswerPart.TileFoot)),
                    ["figure's name"] = Says("EU index"),
                    ["marks"] = Draws(AnswerPart.MarkLine, AnswerPart.RowMark, AnswerPart.TileFoot),
                    ["graph"] = Draws(AnswerPart.Graph),
                    ["age"] = !stale || barred > 0 ? 1 : Draws(AnswerPart.Stale),
                    ["rows"] = facts.Count(f => f.Name != "EU index"),
                }, string.Join(" / ", words));
            }
        }

        var lost = new List<string>();
        foreach (var (box, (had, said)) in parts)
        {
            foreach (var larger in new[] { (box.Width + 10, box.Height), (box.Width, box.Height + 10) }.Where(parts.ContainsKey))
            {
                lost.AddRange(had.Where(h => parts[larger].Has[h.Key] < h.Value).Select(h => $"{box.Width}x{box.Height} ({said}) to {larger.Item1}x{larger.Item2} ({parts[larger].Said}): {h.Key}"));
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count}: " + string.Join("\n", lost.Take(12)));
    }

    [Theory]
    [InlineData(false, 30)]
    [InlineData(false, 0)]
    [InlineData(true, 30)]
    [InlineData(true, 0)]
    public void S21182_no_word_is_said_shorter_in_a_box_that_contains_one_where_it_stood_whole(bool stale, double bar)
    {
        string[] whole = ["Friday", "evening", "EU index"];
        var lost = new List<string>();
        foreach (var good in new[] { true, false })
        {
            var sheet = Air("Friday", "Fair", good) with { Stale = stale ? "From 8:12 AM" : null };
            List<string> Words(int width, int height) => [.. AnswerPlan.Lay(sheet, new AnswerBox(width, height, AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? bar : 0), Measure)
                .Pieces.SelectMany(p => p.Facts.Select(f => f.Name).Append(p.Text?.Words ?? string.Empty))];
            for (var width = 100; width < 800; width += 10)
            {
                for (var height = 20; height < 300; height += 10)
                {
                    var here = Words(width, height);
                    foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10) })
                    {
                        var there = Words(w, h);
                        lost.AddRange(whole.Where(word => here.Any(s => s.Contains(word, StringComparison.Ordinal)) && !there.Any(s => s.Contains(word, StringComparison.Ordinal)))
                            .Select(word => $"{good} {width}x{height} ({string.Join(" / ", here)}) to {w}x{h} ({string.Join(" / ", there)}): {word}"));
                    }
                }
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count}: " + string.Join("\n", lost.Take(12)));
    }

    [Fact]
    public void S21182_a_card_has_one_form_on_every_day_and_in_every_band()
    {
        foreach (var (day, band) in new[] { ("Wednesday", "Fair"), ("Friday", "Hazardous") })
        {
            var (one, other) = (Air("Friday", "Fair"), Air(day, band));
            string Told(AnswerSheet sheet, AnswerBox box, string on, string of) => string.Join(" / ", AnswerPlan.Lay(sheet, box, Measure).Pieces.Select(p => $"{p.Part} {p.Y} {p.Step.FontSize} {p.Text?.Words}"
                .Replace(on, "DAY", StringComparison.Ordinal).Replace(on[..3], "SHORT", StringComparison.Ordinal).Replace(of, "BAND", StringComparison.OrdinalIgnoreCase)));
            foreach (var bar in new[] { 30, 0 })
            {
                foreach (var stale in new[] { null, "From 8:12 AM" })
                {
                    for (var width = 20; width <= 800; width += 10)
                    {
                        for (var height = 20; height <= 800; height += 10)
                        {
                            var box = new AnswerBox(width, height, AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? bar : 0);
                            Assert.Equal(Told(one with { Stale = stale }, box, "Friday", "Fair"), Told(other with { Stale = stale }, box, day, band));
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S21182_a_text_holds_its_room_for_what_could_stand_in_a_part_of_it()
    {
        var text = AnswerText.Marked("Rain on Friday, 8°", "Friday").HoldingFor("Friday", "Wednesday", "Sunday").HoldingFor("8°", "-88°").HoldingFor("Monday", "Tuesday");
        Assert.Equal(["Rain on Wednesday, 8°", "Rain on Sunday, 8°", "Rain on Friday, -88°", "Rain on Wednesday, -88°", "Rain on Sunday, -88°"], text.Held.Select(h => h.Words));
        Assert.Equal("Rain on Friday, 8°", text.Words);
        Assert.Equal(Math.Ceiling(Measure("Rain on Wednesday, -88°", AnswerType.Caption)), AnswerType.Room(text, AnswerType.Caption, Measure));

        var wide = Math.Ceiling(Measure("Rain on Wednesday, -88°", AnswerType.Caption));
        Assert.Null(AnswerType.Fit([text], wide - 1, [AnswerType.Caption], Measure));
        Assert.Equal(Math.Ceiling(Measure(text, AnswerType.Caption)), AnswerType.Fit([text], wide, [AnswerType.Caption], Measure)?.Width);

        var both = ((AnswerText)"Fri").HoldingFor("Fri", "Wed").Then(((AnswerText)" 8°").HoldingFor("8°", "-88°"));
        Assert.Equal(["Fri -88°", "Wed 8°", "Wed -88°"], both.Held.Select(h => h.Words));

        var sheet = (Full with { Line = ["Until Friday"], LineOver = _ => ["Until Friday"] }).Holding(t => t.HoldingFor("Friday", "Wednesday"));
        Assert.All(new[] { sheet.Line[0], sheet.LineOver!([])[0] }, line => Assert.Equal("Until Wednesday", Assert.Single(line.Held).Words));
    }

    [Fact]
    public void S21181_a_wider_strip_keeps_the_line_and_a_block_the_figures_name()
    {
        AnswerSheet Card(string line, string end) => new()
        {
            Answer = ["Air is good until 11 AM"],
            AnswerElse = ["Good"],
            NarrowAnswer = ["Air is good", "Good air"],
            Line = [line],
            NarrowLine = [end],
            Figure = "12",
            FigureLines = ["EU index"],
            RowFigure = new AnswerText(new AnswerRun("12"), new AnswerRun(" EU index", ColourRole.TextSecondary, false, AnswerType.Caption)),
            KeepsFigure = true,
            RowMark = (80, 8),
        };

        // The usual line is shorter than the one that says the end: the whole sentence waits until it stands beside it.
        var strip = Enumerable.Range(160, 440).Select(w => Said(Card("Then fair", "Fair from 11 AM"), w, 20).Contains("Then fair") || Said(Card("Then fair", "Fair from 11 AM"), w, 20).Contains("Fair from 11 AM")).ToList();
        Assert.True(strip.IndexOf(true) >= 0 && strip.Skip(strip.IndexOf(true)).All(s => s), $"from {160 + strip.IndexOf(true)}, not at {160 + strip.LastIndexOf(false)}");

        for (var width = 160; width <= 600; width++)
        {
            var card = Card("Fair in the late evening", "Fair this evening");
            bool Named(int height) => Said(card, width, height).Any(w => w.Contains("EU index", StringComparison.Ordinal));
            Assert.True(!Named(90) || Named(100), $"{width}: {string.Join(" / ", Said(card, width, 90))}, higher {string.Join(" / ", Said(card, width, 100))}");
        }

        static List<string> Said(AnswerSheet sheet, int width, int height)
            => [.. AnswerPlan.Lay(sheet, new AnswerBox(width, height, 0), Measure).Pieces.Where(p => p.Text is not null).Select(p => p.Text!.Words)];
    }

    [Fact]
    public void S21182_the_marks_stand_before_the_graph()
    {
        bool Has(double width, double height, AnswerPart part, double bar = 0) => AnswerPlan.Lay(Air("Friday", "Fair"), new AnswerBox(width, height, bar), Measure).Pieces.Any(p => p.Part == part);
        foreach (var (height, bar, graph) in new[] { (100, 0, false), (120, 0, false), (130, 0, true), (130, 30, false), (150, 30, false), (160, 30, true) })
        {
            Assert.True(Has(300, height, AnswerPart.MarkLine, bar));
            Assert.Equal(graph, Has(300, height, AnswerPart.Graph, bar));
        }
    }

    [Fact]
    public void S21181_a_tiles_small_graph_follows_its_words()
    {
        var tile = Lay(120, 240, Air("Friday", "Fair", hours: false)).Pieces;
        var foot = tile.Single(p => p.Part == AnswerPart.TileFoot);
        Assert.Equal(tile.Where(p => p.Part == AnswerPart.Text).Max(p => p.Bottom) + 8, foot.Y);
        Assert.Equal(240, Lay(120, 240, Air("Friday", "Fair", hours: false) with { TileFootEdge = true }).Pieces.Single(p => p.Part == AnswerPart.TileFoot).Bottom);
    }

    [Fact]
    public void S21181_a_box_60_high_holds_three_lines()
        => Assert.Equal(["Air quality", "25", "Hazardous"], Lay(110, 60, Air("Friday", "Hazardous")).Pieces.Select(p => p.Text!.Words));

    /// <summary>The sheets the walk below draws: each part a kind may have, and what of it is looked for in the words.</summary>
    private static Dictionary<string, (AnswerSheet Sheet, string? End, string? Figure, string? Line)> Walked => new()
    {
        ["weather"] = (Full with { AnswerElse = ["9°"], QuietFigure = true, Figure = "High 13°", FigureLine = "Low 6°", StripFigure = "13° 6°", Rowed = [AnswerLine.Caption("13° 6°")] }, null, "13°", "ain"),
        ["figure over its line"] = (Full with { AnswerElse = ["9°"], NarrowLine = ["13 °C, rain"], Line = ["Rain from 11 AM", "Rain"] }, null, null, "ain"),
        ["picture first"] = (Full with { AnswerElse = ["9°"], Dot = [], PairPicture = true, BarAnswer = ["Overcast"], Tile = [AnswerLine.Title("9 °C") with { Picture = true }, AnswerLine.Caption("Rain")], TileFoot = 0 }, null, null, "ain"),
        ["mark in a row"] = (Full with { AnswerElse = ["9°"], Picture = false, Rowed = [AnswerLine.Caption("High 13°")], Stack = [AnswerLine.Strong("9°"), AnswerLine.Caption("Rain")], Tile = [AnswerLine.Title("9 °C"), AnswerLine.Caption("Rain")], RowMark = (40, 14), RowLine = ["Rain, 13 °C until noon", "Rain, 13 °C"], NarrowLine = ["Rain, 13 °C"] }, null, "13", "ain"),
        ["kept"] = (Kept with
        {
            Dot = ["72"],
            Tag = ["72"],
            PairName = ["Air"],
            PairValue = ["72"],
            Stack = [AnswerLine.Strong("Poor"), AnswerLine.Caption("72")],
            Tile = [AnswerLine.Title("Poor"), AnswerLine.Caption("Until tonight", "Until 9 PM")],
            TileFoot = 16,
            Facts = Full.Facts,
            FigureFacts = [new FactRow("EU index", FactValue.Plain("72"))],
        }, "ntil", "72", null),
        ["two wordings, no figure"] = (Full with { Figure = null, FigureLine = null, FigureFacts = [], AnswerElse = ["9°"] }, null, null, "ain"),
    };

    public static TheoryData<string, double, bool, bool> Walks
    {
        get
        {
            var walks = new TheoryData<string, double, bool, bool>();
            foreach (var name in Walked.Keys)
            {
                foreach (var bar in new[] { 0.0, 30 })
                {
                    walks.Add(name, bar, false, false);
                    walks.Add(name, bar, true, false);
                    walks.Add(name, bar, false, true);
                }
            }

            return walks;
        }
    }

    [Theory]
    [MemberData(nameof(Walks))]
    public void S21181_a_box_that_grows_in_either_direction_never_loses_a_part(string name, double bar, bool bare, bool stale)
    {
        const int Step = 10;
        var (sheet, end, figure, line) = Walked[name];
        sheet = stale ? sheet with { Stale = "From 8:12 AM" } : sheet;
        var lost = new List<string>();
        var parts = new Dictionary<(int, int), Dictionary<string, int>>();
        for (var width = 20; width <= 800; width += Step)
        {
            for (var height = 20; height <= 800; height += Step)
            {
                parts[(width, height)] = Parts(width, height);
            }
        }

        foreach (var ((width, height), had) in parts)
        {
            foreach (var larger in new[] { (width + Step, height), (width, height + Step) })
            {
                if (parts.TryGetValue(larger, out var has))
                {
                    lost.AddRange(had.Where(h => has[h.Key] < h.Value).Select(h => $"{width}x{height} to {larger.Item1}x{larger.Item2}: {h.Key} {h.Value} to {has[h.Key]}"));
                }
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count}: " + string.Join("\n", lost.Take(12)));

        Dictionary<string, int> Parts(int width, int height)
        {
            var form = AnswerPlan.FormOf(width, height);
            var barred = form == AnswerForm.Panel ? bar : 0;
            var plan = AnswerPlan.Lay(sheet, new AnswerBox(width, height, barred, bare), Measure);
            var facts = plan.Pieces.Where(p => p.Part == AnswerPart.Facts).SelectMany(p => p.Facts).ToList();
            bool Says(string? words) => words is not null && (plan.Pieces.Any(p => p.Text?.Words.Contains(words, StringComparison.Ordinal) == true)
                || facts.Any(f => f.Values.Any(v => v.Text.Contains(words, StringComparison.Ordinal))));
            int One(bool stands) => stands ? 1 : 0;

            // A box that holds one reading says that; its words are the sentence.
            return new()
            {
                ["sentence"] = One(plan.Pieces.Any(p => p.Text is not null) || sheet.Dot.Count == 0),
                ["its end"] = One(Says(end)),

                // The day's course says a quiet high and low.
                ["figure"] = One((Says(figure) || (sheet.QuietFigure && plan.Pieces.Any(p => p.Part == AnswerPart.Graph)) || (sheet.KeepsFigure && plan.Pieces.Any(p => p.Part == AnswerPart.TileFoot)))),
                ["line"] = One(Says(line)),
                ["picture"] = One(!stale && form > AnswerForm.Pair && plan.Pieces.Any(p => p.Part == AnswerPart.Picture)),
                ["mark"] = One(barred > 0 || plan.Pieces.Any(p => p.Part == AnswerPart.Stale)) * One(stale),
                ["rows"] = facts.Count(f => !sheet.FigureFacts.Contains(f)),
            };
        }
    }

    [Fact]
    public void S21182_one_width_gives_a_row_and_a_block_their_figure_and_under_it_the_line_says_it()
    {
        var sheet = Full with { NarrowLine = ["13 °C, rain"] };
        bool Figure(double width, double height) => Lay(width, height, sheet).Pieces.Any(p => p.Text == Full.Figure);
        foreach (var height in new[] { 60, 100 })
        {
            Assert.False(Figure(259, height));
            Assert.True(Figure(400, height));
        }

        Assert.All(new[] { (240, 60), (160, 60), (240, 100), (240, 130) }, box => Assert.Contains(Lay(box.Item1, box.Item2, sheet with { FigureFacts = [] }).Pieces, p => p.Text?.Words == "13 °C, rain"));
    }

    [Fact]
    public void S21186_an_old_reading_keeps_its_figure_in_a_row_with_its_age_under_it()
    {
        foreach (var sheet in new[] { Full, Kept })
        {
            var figure = sheet.RowFigure ?? sheet.Figure;
            var plan = Lay(400, 60, sheet with { Stale = "From 8:12 AM" });
            var shown = plan.Pieces.Single(p => figure!.Quiet().Equals(p.Text));
            Assert.Equal(ColourRole.TextSecondary, shown.Role);
            Assert.True(plan.Pieces.Single(p => p.Text?.Words == "From 8:12 AM").Y > shown.Y);
            Assert.True(plan.Pieces.Single(p => p.Part == AnswerPart.Stale).Right < shown.X);
        }
    }

    [Fact]
    public void S21182_the_figures_line_goes_for_a_line_there_is_never_for_none()
    {
        var plan = Lay(300, 160, Kept with { Answer = ["Air is poor"], LineOver = _ => [], Graph = false });
        Assert.Contains(plan.Pieces, p => p.Text?.Words == "EU index");
    }

    [Fact]
    public void S21182_the_figures_line_is_said_shorter_before_the_line_beside_it_and_never_again_in_a_wider_card()
    {
        AnswerText[] wordings = ["to the new moon", "to new"];
        foreach (var sheet in new[] { Full with { FigureLines = wordings }, Kept with { RowFigure = null, RowMark = default, FigureLines = wordings } })
        {
            foreach (var height in new[] { 60, 90, 100, 120, 130, 200, 400 })
            {
                var (longest, seen) = (0, new HashSet<int>());
                for (var width = 160; width <= 800; width += 10)
                {
                    var words = Lay(width, height, sheet).Pieces.Select(p => p.Text?.Words).ToList();
                    var shown = words.Contains("to the new moon") ? 2 : words.Contains("to new") ? 1 : 0;
                    Assert.True(shown >= longest, $"{width}x{height}: {shown} after {longest}");
                    Assert.True(shown < 2 || words.Contains(sheet.Line[0].Words) || words.Contains(sheet.NarrowLine?[0].Words), $"{width}x{height}: {string.Join(" / ", words)}");
                    longest = shown;
                    seen.Add(shown);
                }

                Assert.Equal(2, longest);
            }
        }
    }

    [Fact]
    public void S21182_the_picture_is_small_in_a_narrow_card()
    {
        Assert.All(new[] { 30, 60, 100, 130 }, height => Assert.Equal(16, Lay(160, height).Pieces.Single(p => p.Part == AnswerPart.Picture).Width));
        Assert.All(new[] { 60, 100, 130 }, height => Assert.Equal(32, Lay(200, height).Pieces.Single(p => p.Part == AnswerPart.Picture).Width));
    }

    [Fact]
    public void S21182_the_longest_wording_at_Title_then_the_longest_at_Strong_then_the_last_resort()
    {
        var sheet = new AnswerSheet { Answer = ["Air is unhealthy until Friday", "Air is unhealthy"], AnswerElse = ["Unhealthy"], Line = ["Then fair"] };

        (string? Words, double Size) At(double width)
        {
            var piece = AnswerPlan.Lay(sheet, new AnswerBox(width, 130, 30), Measure).Pieces.First(p => p.Part == AnswerPart.Text);
            return (piece.Text!.Words, piece.Step.FontSize);
        }

        Assert.Equal(("Air is unhealthy until Friday", 20), At(400));
        Assert.Equal(("Air is unhealthy", 20), At(220));

        var narrow = sheet with { Answer = ["Unhealthy for sensitive groups until Friday", "Unhealthy for sensitive groups"] };
        AnswerPiece Said(AnswerSheet of, double width) => AnswerPlan.Lay(of, new AnswerBox(width, 130, 30), Measure).Pieces.First(p => p.Part == AnswerPart.Text);

        // 30 letters are 312 at Title and 219 at Strong: the full sentence at Strong stands before the bare word, which is no larger.
        Assert.Equal(("Unhealthy for sensitive groups", 14), (Said(narrow, 250).Text!.Words, Said(narrow, 250).Step.FontSize));
        Assert.Equal(("Unhealthy", 14), (Said(narrow, 200).Text!.Words, Said(narrow, 200).Step.FontSize));
        Assert.Equal(("Unhealthy for sensitive groups", 12), (Said(narrow with { AnswerElse = [] }, 214).Text!.Words, Said(narrow with { AnswerElse = [] }, 214).Step.FontSize));
    }

    [Fact]
    public void S21182_the_last_resort_stands_in_the_strip_the_row_and_a_small_forms_line()
    {
        var sheet = new AnswerSheet
        {
            Answer = ["Unhealthy for sensitive groups"],
            AnswerElse = ["Sensitive"],
            Line = ["Then fair"],
            Stack = [AnswerLine.Strong("Unhealthy") with { Else = ["72"] }],
        };

        Assert.Contains(Lay(180, 30, sheet).Pieces, p => p.Text?.Words == "Sensitive");
        Assert.Contains(Lay(180, 60, sheet).Pieces, p => p.Text?.Words == "Sensitive");
        Assert.Equal("72", Lay(60, 60, sheet).Pieces[0].Text!.Words);
        Assert.Equal("Unhealthy", Lay(90, 60, sheet).Pieces[0].Text!.Words);
    }

    [Fact]
    public void S21182_the_figure_goes_before_the_sentence_is_let_go()
    {
        var sheet = Full with { Picture = false, Answer = ["Unhealthy for sensitive groups"], FigureLine = null };
        Assert.Contains(Lay(400, 300, sheet).Pieces, p => p.Text == Full.Figure);
        var narrow = Lay(260, 300, sheet);
        Assert.DoesNotContain(narrow.Pieces, p => p.Text == Full.Figure);
        Assert.Equal("Unhealthy for sensitive groups", narrow.Pieces[0].Text!.Words);
    }

    [Fact]
    public void S21185_rows_stand_between_the_answer_and_the_graph_and_leave_it_its_least()
    {
        for (var height = 130; height <= 800; height += 10)
        {
            var plan = Lay(300, height);
            var graph = Assert.Single(plan.Pieces, p => p.Part == AnswerPart.Graph);
            var rows = plan.Pieces.SingleOrDefault(p => p.Part == AnswerPart.Facts);
            Assert.Equal(Math.Clamp((height - 86 - 74) / 30, 0, 6), rows?.Facts.Count ?? 0);
            Assert.True(graph.Height >= 44 && (rows is null || graph.Height >= AnswerPlan.GraphLeast), $"{height}: {graph.Height}");
            Assert.Equal((0, 300, height - 30), (graph.X, graph.Width, graph.Bottom));
            Assert.True(rows is null || (rows.Y == 56 && rows.Bottom <= graph.Y && rows.X == 0 && rows.Right == 300 && rows.Height == rows.Facts.Count * CardForms.Row));
        }
    }

    [Fact]
    public void S21184_the_graph_follows_the_rows_and_takes_the_room_to_the_foot()
    {
        foreach (var bar in new[] { 30, 0 })
        {
            for (var width = 160; width <= 800; width += 10)
            {
                for (var height = 100; height <= 800; height += 10)
                {
                    var plan = AnswerPlan.Lay(Full, new AnswerBox(width, height, height < 130 ? 0 : bar), Measure);
                    var graph = Assert.Single(plan.Pieces, p => p.Part == AnswerPart.Graph);
                    var over = plan.Pieces.Where(p => p.Part == AnswerPart.Facts).Select(p => p.Bottom).Append(AnswerPlan.BlockBand).Max();
                    Assert.True(graph.Y == over, $"{width}x{height}: the graph at {graph.Y}, the rows end at {over}");
                    Assert.True(graph.Bottom == height - (height < 130 ? 0 : bar), $"{width}x{height}: {graph.Height} high");
                }
            }
        }
    }

    [Theory]
    [InlineData(20, 80)]
    [InlineData(30, 400)]
    [InlineData(30, 30)]
    public void S21181_a_lone_figure_stands_in_the_middle_of_its_box(double width, double height)
    {
        var figure = Assert.Single(Lay(width, height).Pieces);
        Assert.InRange(figure.Y + (figure.Height / 2), (height / 2) - 1, (height / 2) + 1);
        Assert.InRange(figure.X + (figure.Width / 2), (width / 2) - 1, (width / 2) + 1);
    }

    [Theory]
    [InlineData(559, 1)]
    [InlineData(560, 2)]
    [InlineData(759, 2)]
    [InlineData(760, 3)]
    public void S21185_facts_stand_in_columns_that_end_on_the_inset(double width, int columns)
    {
        // The shared rows keep their own 12 at each side, so on a card the columns meet; on none 24 stand between them.
        foreach (var bare in new[] { false, true })
        {
            var facts = Lay(width, 400, bare: bare).Pieces.Where(p => p.Part == AnswerPart.Facts).ToList();
            Assert.Equal(columns, facts.Count);
            Assert.Equal((0, width), (facts[0].X, facts[^1].Right));
            for (var i = 1; i < facts.Count; i++)
            {
                Assert.Equal(bare ? 24 : 0, facts[i].X - facts[i - 1].Right);
            }
        }
    }

    [Fact]
    public void S21185_two_groups_of_facts_share_the_width_of_three_columns()
    {
        var two = Full with { Facts = _ => [[.. Rows(3)], [.. Rows(5)]] };
        var facts = Lay(800, 400, two).Pieces.Where(p => p.Part == AnswerPart.Facts).ToList();
        Assert.Equal([(0.0, 400.0), (400.0, 800.0)], facts.Select(f => (f.X, f.Right)));

        var one = Full with { Facts = _ => [[.. Rows(3)]] };
        Assert.Equal((0, 800), Lay(800, 400, one).Pieces.Where(p => p.Part == AnswerPart.Facts).Select(f => (f.X, f.Right)).Single());
    }

    [Fact]
    public void S21185_a_panel_too_narrow_for_the_figure_has_it_as_its_first_row()
    {
        Assert.Equal("Today", Lay(200, 300).Pieces.First(p => p.Part == AnswerPart.Facts).Facts[0].Name);
        Assert.Equal("Fact 1", Lay(300, 300).Pieces.First(p => p.Part == AnswerPart.Facts).Facts[0].Name);
    }

    [Fact]
    public void S21186_an_old_reading_is_marked_once_where_no_bar_says_it()
    {
        var old = Full with { Stale = "From 8:12 AM" };
        int Marks(double width, double height) => Lay(width, height, old).Pieces.Count(p => p.Part == AnswerPart.Stale);

        Assert.Equal(0, Marks(300, 200));
        Assert.Equal(1, Marks(200, 100));
        Assert.Equal(1, Marks(110, 100));
        Assert.Equal(1, Marks(300, 60));
        Assert.Equal(0, Marks(40, 20));
        Assert.Equal(1, Marks(60, 60));
        Assert.Equal(1, Marks(300, 30));

        var row = Lay(300, 60, old).Pieces;
        Assert.Contains(row, p => p.Text?.Words == "From 8:12 AM");
        Assert.Contains(row, p => Full.Figure!.Quiet().Equals(p.Text) && p.Role == ColourRole.TextSecondary);
        Assert.DoesNotContain(Lay(110, 100, old).Pieces, p => p.Part == AnswerPart.Picture);

        var hidden = AnswerPlan.Lay(old, new AnswerBox(300, 200), Measure);
        Assert.Single(hidden.Pieces, p => p.Part == AnswerPart.Stale);
    }

    private static readonly AnswerSheet Kept = new()
    {
        Answer = ["Air is poor until tonight"],
        AnswerElse = ["Poor"],
        NarrowAnswer = ["Air is poor"],
        NarrowLine = ["Until tonight"],
        Line = ["Birch pollen high"],
        Figure = "72",
        FigureLine = "EU index",
        RowFigure = "72 EU index",
        RowMark = (80, 4),
        KeepsFigure = true,
        Graph = true,
    };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21182_the_end_of_the_sentence_never_goes_while_the_figure_stays(bool bar)
    {
        var shortened = 0;
        for (var width = 160; width <= 800; width += 5)
        {
            foreach (var height in new[] { 60, 100, 130, 200, 400 })
            {
                var words = AnswerPlan.Lay(Kept, new AnswerBox(width, height, bar && height >= 130 ? 30 : 0), Measure).Pieces.Where(p => p.Text is not null).Select(p => p.Text!.Words).ToList();
                if (words.Any(w => w is "72" or "72 EU index"))
                {
                    Assert.True(words.Any(w => w.Contains("ntil tonight", StringComparison.Ordinal)), $"{width}x{height}: {string.Join(" / ", words)}");
                    shortened += words.Contains("Until tonight") ? 1 : 0;
                }

                // With no bar the short form names its subject wherever that fits.
                Assert.True(words.Any(w => w.StartsWith("Air is poor", StringComparison.Ordinal)) || (bar && height >= 130), $"{width}x{height}: {string.Join(" / ", words)}");
            }
        }

        Assert.True(shortened > 10);
    }

    [Fact]
    public void S21185_the_line_is_asked_with_the_rows_that_stand_under_it()
    {
        var asked = new List<string>();
        var sheet = Full with
        {
            LineOver = rows =>
            {
                asked = [.. rows.Select(r => r.Name)];
                return [asked.Contains("Fact 2") ? "Then dry" : "Fact 2 said"];
            },
        };
        for (var height = 130; height <= 500; height += 10)
        {
            var plan = Lay(300, height, sheet);
            var shown = plan.Pieces.Where(p => p.Part == AnswerPart.Facts).Take(1).SelectMany(p => p.Facts).Select(f => f.Name).ToList();
            Assert.Equal(shown, asked);
            Assert.Contains(plan.Pieces, p => p.Text?.Words == (shown.Contains("Fact 2") ? "Then dry" : "Fact 2 said"));
        }

        Assert.Contains(Lay(300, 100, sheet).Pieces, p => p.Text?.Words == "Rain from 11 AM, feels 8°" || p.Text?.Words == "Rain from 11 AM");
    }

    [Fact]
    public void S21181_a_strip_writes_the_figure_bare_only_where_nothing_else_fits()
    {
        string? At(double width) => Lay(width, 30, Kept).Pieces.Select(p => p.Text!.Words).SingleOrDefault(w => w.StartsWith("72", StringComparison.Ordinal));

        Assert.Equal("72", At(250));
        Assert.Equal("72 EU index", At(600));
        for (var width = 160; width < 800; width += 5)
        {
            Assert.True(At(width) != "72 EU index" || At(width + 5) == "72 EU index", $"{width}");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21186_the_mark_of_an_old_reading_never_moves_the_figure(bool keeps)
    {
        var fresh = Full with { AnswerElse = ["9°"], KeepsFigure = keeps };
        var old = fresh with { Stale = "From 8:12 AM" };
        var seen = 0;
        for (var width = 160; width <= 800; width += 10)
        {
            for (var height = 100; height <= 300; height += 10)
            {
                var box = new AnswerBox(width, height);
                AnswerPiece? Figure(AnswerSheet sheet) => AnswerPlan.Lay(sheet, box, Measure).Pieces.SingleOrDefault(p => p.Text?.Words == Full.Figure!.Words);
                if (Figure(fresh) is { } was)
                {
                    seen++;
                    // At the same end of the same line, as large as the sentence that gave its room to the mark.
                    var now = Figure(old)!;
                    Assert.Equal((ColourRole.TextSecondary, was.Text!.Quiet(), was.Right), (now.Role, now.Text!, now.Right));
                    Assert.Equal(was.Y + (was.Step.LineHeight * 0.8), now.Y + (now.Step.LineHeight * 0.8), 1.0);
                    Assert.True(now.Step == was.Step || now.Step == AnswerPlan.Lay(old, box, Measure).Pieces.First(p => p.Part == AnswerPart.Text).Step);
                }
            }
        }

        Assert.True(seen > 100);
    }

    [Fact]
    public void S21187_nothing_held_says_what_the_card_is_about_and_why_and_nothing_else()
    {
        string[] said = ["Air quality", "Air", "No network", "Offline", "--"];
        var nothing = AnswerSheet.Nothing(["Air quality", "Air"], ["No network", "Offline"]);
        foreach (var bar in new[] { 30, 0 })
        {
            for (var width = 20; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    var barred = AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? bar : 0;
                    var words = AnswerPlan.Lay(nothing, new AnswerBox(width, height, barred), Measure).Pieces.Select(p => p.Part == AnswerPart.Text ? p.Text!.Words : "?").ToList();
                    Assert.All(words, w => Assert.Contains(w, said));
                    var small = width < 60 || (width < 80 && height < 56);
                    Assert.True(small || barred > 0 || words.Any(w => w.StartsWith("Air", StringComparison.Ordinal)), $"{width}x{height}: {string.Join(" / ", words)}");
                    Assert.True(width < 100 || words.Any(w => w is "No network" or "Offline"), $"{width}x{height}: {string.Join(" / ", words)}");
                    Assert.Equal(barred > 0 || small, words.Contains("--"));
                }
            }
        }
    }

    [Fact]
    public void S21183_labels_keep_the_inset_and_one_too_near_is_left_out()
    {
        AnswerLabel[] labels = [new(0, "Now", Now: true), new(40, "11 AM"), new(150, "Noon"), new(300, "Sunset", AnswerAnchor.End, Held: true)];
        var laid = AnswerAxis.Lay(labels, 300, Measure);
        Assert.Equal(["Now", "Noon", "Sunset"], laid.Select(l => l.Label.Text));
        Assert.Equal((12, 288), (laid[0].Left, laid[^1].Right));
        for (var i = 1; i < laid.Count; i++)
        {
            Assert.True(laid[i].Left - laid[i - 1].Right >= AnswerAxis.Gap);
        }

        Assert.Equal(21, AnswerAxis.Band);
    }

    [Fact]
    public void S21180_a_part_is_marked_where_the_language_put_it()
    {
        var text = AnswerText.Marked("Gefühlt 8°, Regen ab 11:00", "Regen ab 11:00");
        Assert.Equal("Gefühlt 8°, Regen ab 11:00", text.Words);
        Assert.Equal([null, ColourRole.TextPrimary], text.Runs.Select(r => r.Role));
        Assert.Equal("Dry", AnswerText.Marked("Dry", "Rain").Words);
        Assert.Equal(AnswerText.Figure("2.6", " mm"), AnswerText.Figure("2.6", " mm"));
    }

    [Fact]
    public void S21186_an_old_reading_names_its_time_by_the_language()
        => Assert.StartsWith("From 8:12", AnswerSay.From(Locale.En, new TimeOnly(8, 12)), StringComparison.Ordinal);

    [Theory]
    [InlineData("118")]
    [InlineData("-12°")]
    public void S21181_a_reading_too_wide_for_the_dot_goes_down_to_the_legible_floor(string reading)
    {
        // The widths Segoe UI Variable has at 600: a figure 0.56 em, a minus 0.4, a degree 0.38.
        static double Real(AnswerText text, TypeStep step) => text.Words.Sum(c => c == '-' ? 0.4 : c == '°' ? 0.38 : 0.56) * step.FontSize;
        AnswerPiece Only(double width) => Assert.Single(AnswerPlan.Lay(Full with { Dot = [reading] }, new AnswerBox(width, 20, 0, false), Real).Pieces);

        var small = Only(20);
        Assert.Equal(ScaleFloor.Text, small.Step.FontSize);
        Assert.True(small.X >= 1 && small.Right <= 19, $"{small.X} to {small.Right}");
        Assert.Equal(AnswerType.CaptionStrong, Only(30).Step);
    }

    [Theory]
    [InlineData(300, 60, HeadPlace.Hidden)]
    [InlineData(300, 30, HeadPlace.Hidden)]
    [InlineData(300, 160, HeadPlace.Hidden)]
    [InlineData(300, 160, HeadPlace.Top)]
    public void S21188_the_message_stands_in_the_middle_of_its_body(double width, double height, HeadPlace place)
    {
        var body = HeadLayout.Body(new WidgetArea(width, height), place: place);
        var top = HeadLayout.MessageTop(lifted: false);
        Assert.Equal(body.Height / 2, top + ((body.Height - top) / 2));
        Assert.Equal(FamilySpace.Inset, HeadLayout.MessageTop(lifted: true));
    }
}
