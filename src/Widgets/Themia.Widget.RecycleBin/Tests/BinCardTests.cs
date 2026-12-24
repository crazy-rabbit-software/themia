using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.RecycleBin.Tests;

/// <summary>[S-21694] [S-21695] The Recycle Bin's card at every size: which parts, where, how large.</summary>
public sealed class BinCardTests
{
    private const double Bar = 30;

    /// <summary>The sample day follows the calendar: its oldest is held to one date.</summary>
    private static readonly BinWords Full = BinFacts.Words(Locale.En, BinSample.State, BinSample.Items(), Themia.Sdk.Samples.SampleDay.Now) with { Oldest = "Oldest from Nov 12" };

    private static readonly BinWords Wide = Full with { Value = "1023", Unit = " MB", Count = "9,999 items", Least = "1.0", LeastUnit = " GB" };

    private static readonly BinWords Empty = BinFacts.Words(Locale.En, new RecycleBinState(0, 0), [], Themia.Sdk.Samples.SampleDay.Now);

    private static readonly BinWords Counting = BinFacts.Words(Locale.En, null, null, Themia.Sdk.Samples.SampleDay.Now);

    public static TheoryData<string> Bins => ["full", "wide", "empty", "counting", "unlisted"];

    private static BinWords Of(string bin) => bin switch
    {
        "full" => Full,
        "wide" => Wide,
        "empty" => Empty,
        "counting" => Counting,
        _ => Full with { Cause = "", Oldest = "", Rows = 0 },
    };

    /// <summary>About Segoe's own advances.</summary>
    private static double Ruler(string text, TypeStep step)
        => Math.Ceiling(text.Sum(c => char.IsDigit(c) ? 0.54 : c is '.' or ',' ? 0.22 : c is ' ' or 'i' or 'l' ? 0.26 : char.IsUpper(c) ? 0.66 : 0.5) * step.FontSize * (step.SemiBold ? 1.04 : 1));

    private static IReadOnlyList<BinPlace> Lay(double width, double height, BinWords words, bool bare = false)
        => BinCard.Lay(width, height, BinCard.Large(width, height) ? height - Bar : height, words, Ruler, bare);

    private static BinPart[] Parts(double width, double height, BinWords? words = null) => [.. Lay(width, height, words ?? Full).Select(p => p.Part)];

    private static BinPlace Part(double width, double height, BinPart part) => Lay(width, height, Full).Single(p => p.Part == part);

    [Fact]
    public void S21694_the_small_boxes_say_the_size_then_the_name_with_it()
    {
        Assert.Equal("1.2", Lay(20, 20, Full).Single().Text);
        Assert.Equal(["1.2", "GB"], Lay(20, 80, Full).Select(p => p.Text));
        Assert.Equal([BinPart.Figure], Parts(40, 20));

        var strip = Lay(80, 20, Full);
        Assert.Equal([BinPart.Mark, BinPart.Figure], strip.Select(p => p.Part));
        Assert.Equal("Bin", Lay(100, 20, Full)[0].Text);
        Assert.Equal((5d, 75d), (strip[0].Box.X, strip[1].Box.X + strip[1].Box.Width));

        Assert.Equal([BinPart.Name, BinPart.Figure], Parts(60, 60));
        Assert.Equal((12d, 28d), (Part(60, 60, BinPart.Name).Box.Y, Part(60, 60, BinPart.Figure).Box.Y));
        Assert.Equal(12, Part(60, 300, BinPart.Name).Box.Y);
    }

    [Fact]
    public void S21694_on_no_card_the_first_row_keeps_off_the_block()
    {
        double Off(bool bare)
        {
            var card = Lay(400, 400, Full, bare);
            return card.Single(p => p.Part == BinPart.Largest).Box.Y - card.Single(p => p.Part == BinPart.Line).Box.Y;
        }

        Assert.Equal(FamilySpace.S2, Off(bare: true) - Off(bare: false));
    }

    [Fact]
    public void S21694_the_lines_of_a_stack_begin_where_the_tiles_do_from_80_wide()
    {
        foreach (var words in new[] { Full, Wide, Empty })
        {
            foreach (var (width, height) in new[] { (80, 60), (80, 80), (90, 90), (80, 100), (110, 80), (110, 100), (130, 100) })
            {
                var card = Lay(width, height, words).Where(p => p.Part is BinPart.Name or BinPart.Figure or BinPart.Count && p.Side != BinSide.Right).ToList();
                Assert.All(card, p => Assert.Equal((BinSide.Left, card[0].Box.X), (p.Side, p.Box.X)));
                Assert.InRange(card[0].Box.X, FamilySpace.S1, FamilySpace.Inset);
            }

            Assert.All(Lay(60, 160, words), p => Assert.Equal(BinSide.Middle, p.Side));
        }
    }

    [Fact]
    public void S21698_the_whole_card_lights_only_where_no_rows_stand_on_it()
    {
        bool Whole(double width, double height, BinWords words, bool bare = false) => BinCard.LightsWhole(Lay(width, height, words, bare));
        foreach (var bare in new[] { false, true })
        {
            Assert.All(new[] { (20, 20), (110, 100), (300, 60), (240, 120) }, s => Assert.True(Whole(s.Item1, s.Item2, Full, bare)));
            Assert.All(new[] { (300, 240), (610, 300), (800, 200) }, s => Assert.False(Whole(s.Item1, s.Item2, Full, bare)));
            Assert.True(Whole(300, 240, Empty, bare));
        }
    }

    [Fact]
    public void S21694_no_form_changes_with_the_figure()
    {
        var other = new List<string>();
        BinWords[] bins = [.. new[] { 1_288_490_189, 640L << 20, 1023L << 20, 5 << 20, 700, 99L << 30 }
            .Select(b => BinFacts.Words(Locale.En, new RecycleBinState(b % 9999, b), [], Themia.Sdk.Samples.SampleDay.Now))];
        for (var width = 20; width <= 800; width += 5)
        {
            for (var height = 20; height <= 300; height += 5)
            {
                var forms = bins.Select(b => string.Join(", ", Lay(width, height, b).Select(p => $"{p.Part} {p.Step.FontSize} {p.Step.SemiBold}"))).Distinct().ToList();
                if (forms.Count > 1)
                {
                    other.Add($"{width} x {height}: {string.Join(" | ", forms)}");
                }
            }
        }

        Assert.True(other.Count == 0, $"{other.Count}: {string.Join("; ", other.Take(12))}");
    }

    [Fact]
    public void S21694_a_figure_too_wide_for_its_box_is_never_cut()
    {
        Assert.Equal("1.0", Lay(20, 20, Wide).Single().Text);
        Assert.Equal(("1.0", " GB"), (Lay(40, 20, Wide).Single().Text, Lay(40, 20, Wide).Single().Unit));
        Assert.Equal(["1.0", "GB"], Lay(20, 80, Wide).Select(p => p.Text));
        Assert.Equal("…", Lay(40, 20, Counting).Single().Text);
    }

    [Fact]
    public void S21694_larger_text_leaves_the_least_box_its_glyph_whatever_the_figure()
    {
        static double Larger(string text, TypeStep step) => Math.Ceiling(Ruler(text, step) * 1.25);
        foreach (var words in new[] { Full, Wide })
        {
            foreach (var height in new[] { 20d, 80d })
            {
                var mark = BinCard.Lay(20, height, height, words, Larger, false).Single();
                Assert.Equal((BinPart.Mark, 4d, 12d), (mark.Part, mark.Box.X, mark.Box.Width));
            }

            Assert.Equal((4d, 8d), (BinCard.Lay(16, 16, 16, words, Larger, false).Single().Box.X, BinCard.Lay(16, 16, 16, words, Larger, false).Single().Box.Width));
            Assert.Equal(BinPart.Number, BinCard.Lay(30, 20, 20, words, Larger, false).Single().Part);
        }
    }

    [Fact]
    public void S21694_a_row_has_the_size_at_its_end_the_count_beside_or_under_the_name()
    {
        Assert.Equal([BinPart.Name, BinPart.Figure, BinPart.Count], Parts(300, 30));
        Assert.Equal((12d, 288d), (Part(300, 30, BinPart.Name).Box.X, Part(300, 30, BinPart.Figure).Box.X + Part(300, 30, BinPart.Figure).Box.Width));

        Assert.Equal((12d, 12d, FamilyType.Body), (Part(300, 60, BinPart.Name).Box.X, Part(300, 60, BinPart.Name).Box.Y, Part(300, 60, BinPart.Name).Step));
        Assert.Equal(32, Part(300, 60, BinPart.Count).Box.Y);
        Assert.Equal(FamilyType.Title, Part(300, 60, BinPart.Figure).Step);
        Assert.Equal(FamilyType.BodyStrong, Part(190, 60, BinPart.Figure).Step);
    }

    [Fact]
    public void S21694_a_tile_stands_on_the_inset_name_size_count()
    {
        Assert.Equal([BinPart.Name, BinPart.Figure, BinPart.Count], Parts(110, 100));
        Assert.Equal((12d, 28d, 60d), (Part(110, 100, BinPart.Name).Box.Y, Part(110, 100, BinPart.Figure).Box.Y, Part(110, 100, BinPart.Count).Box.Y));
        Assert.Equal((FamilyType.Title, FamilyType.Big28), (Part(110, 100, BinPart.Figure).Step, Part(130, 100, BinPart.Figure).Step));
    }

    [Fact]
    public void S21694_under_the_title_bar_the_block_is_60_and_never_says_the_name()
    {
        var card = Lay(200, 100, Full);
        Assert.Equal([BinPart.Figure, BinPart.Count, BinPart.Line], card.Select(p => p.Part));
        Assert.Equal((4d, 40d), (card[0].Box.Y, card[2].Box.Y));
        Assert.Equal("Lisbon offsite is half of it", card[2].Text);
        Assert.True(card.Max(p => p.Box.Y + p.Box.Height) <= BinCard.Block);
    }

    [Fact]
    public void S21694_without_a_title_bar_the_block_and_the_rows_stand_on_the_inset()
    {
        double Y(double room, BinPart part) => BinCard.Lay(300, 200, room, Full, Ruler).Single(p => p.Part == part).Box.Y;
        Assert.Equal(Y(170, BinPart.Figure) + 8, Y(200, BinPart.Figure));
        Assert.Equal((60d, 68d), (Y(170, BinPart.Largest), Y(200, BinPart.Largest)));
    }

    [Fact]
    public void S21695_rows_from_130_high_under_the_block()
    {
        Assert.DoesNotContain(BinPart.Largest, Parts(300, 129));
        var card = Lay(300, 130, Full);
        Assert.Equal("Lisbon offsite is half of it", card.Single(p => p.Part == BinPart.Line).Text);
        Assert.Equal(new GraphBox(0, 60, 300, 40), card.Single(p => p.Part == BinPart.Largest).Box);
        Assert.Equal(1, BinCard.Fit(40));
        Assert.Equal(2, BinCard.Fit(41));
        Assert.Equal((1, 2), (BinCard.Fit(50, bare: true), BinCard.Fit(51, bare: true)));
    }

    [Fact]
    public void S21695_on_no_card_the_two_columns_stand_one_block_apart()
    {
        double Between(bool bare)
        {
            var card = Lay(700, 400, Full, bare);
            var first = card.Single(p => p.Part == BinPart.Largest).Box;
            return card.Single(p => p.Part == BinPart.Last).Box.X - first.X - first.Width;
        }

        Assert.Equal((0d, 10d), (Between(false), Between(true)));
    }

    [Fact]
    public void S21692_the_oldest_stands_after_the_cause_where_both_fit_under_it_beside_the_rows_and_alone_without_one()
    {
        var both = Lay(400, 400, Full);
        Assert.Equal(["Lisbon offsite is half of it", "Oldest from Nov 12"], both.Where(p => p.Part is BinPart.Line or BinPart.Oldest).Select(p => p.Text));
        Assert.Equal(both.Single(p => p.Part == BinPart.Line).Box.Y, both.Single(p => p.Part == BinPart.Oldest).Box.Y);
        Assert.DoesNotContain(BinPart.Oldest, Parts(200, 400));

        var low = Lay(800, 200, Full);
        Assert.Equal(low.Single(p => p.Part == BinPart.Line).Box.Y + 16, low.Single(p => p.Part == BinPart.Oldest).Box.Y);
        Assert.Equal("Oldest from Nov 12", Lay(400, 400, Full with { Cause = Full.Oldest }).Single(p => p.Part == BinPart.Line).Text);
    }

    [Fact]
    public void S21695_two_columns_from_600_the_block_beside_them_from_760_in_a_low_card()
    {
        Assert.DoesNotContain(BinPart.Last, Parts(599, 400));
        var wide = Lay(600, 400, Full);
        Assert.Equal(new GraphBox(0, 90, 300, 280), wide.Single(p => p.Part == BinPart.Largest).Box);
        Assert.Equal(new GraphBox(300, 90, 300, 280), wide.Single(p => p.Part == BinPart.Last).Box);
        Assert.Equal((12d, 312d), (wide.Single(p => p.Part == BinPart.LargestHead).Box.X, wide.Single(p => p.Part == BinPart.LastHead).Box.X));

        var low = Lay(800, 200, Full);
        Assert.Equal(new GraphBox(240, 30, 280, 140), low.Single(p => p.Part == BinPart.Largest).Box);
        Assert.Equal(new GraphBox(520, 30, 280, 140), low.Single(p => p.Part == BinPart.Last).Box);

        // One item is one list.
        Assert.DoesNotContain(BinPart.Last, Parts(800, 400, Full with { Rows = 1 }));
    }

    [Fact]
    public void S21692_an_empty_bin_is_a_word_and_a_sentence_where_nothing_names_it()
    {
        Assert.Equal([BinPart.Number], Parts(20, 20, Empty));
        Assert.Equal(["Recycle Bin", "Empty"], Lay(300, 60, Empty).Select(p => p.Text));
        Assert.Equal(FamilyType.Body, Lay(300, 60, Empty)[1].Step);
        Assert.Equal(FamilyType.BodyStrong, Lay(110, 100, Empty)[1].Step);
        Assert.Equal((BinPart.Message, "Empty"), (Lay(300, 200, Empty).Single().Part, Lay(300, 200, Empty).Single().Text));

        // Without a title bar nothing names the bin: the panel says the whole sentence.
        Assert.Equal((BinPart.Message, string.Empty), (BinCard.Lay(300, 200, 200, Empty, Ruler).Single().Part, BinCard.Lay(300, 200, 200, Empty, Ruler).Single().Text));
        Assert.Equal("Counting…", Lay(300, 200, Counting).Single().Text);
    }

    [Theory]
    [MemberData(nameof(Bins))]
    public void S21694_every_part_stands_whole_on_whole_dips_over_no_other_with_equal_sides(string bin)
    {
        var words = Of(bin);
        double[] steps = [.. FamilyType.Sizes];
        for (var width = 20; width <= 800; width += 5)
        {
            for (var height = 20; height <= 800; height += 5)
            {
                foreach (var bare in new[] { false, true })
                {
                    var room = BinCard.Large(width, height) ? height - Bar : height;
                    var card = Lay(width, height, words, bare);
                    Assert.NotEmpty(card);
                    foreach (var (part, box, step) in card.Select(p => (p.Part, p.Box, p.Step)))
                    {
                        var at = $"{part} in {width} x {height}, bare {bare}: {box}";
                        Assert.True(box.X == Math.Floor(box.X) && box.Y == Math.Floor(box.Y) && box.Width == Math.Floor(box.Width) && box.Height == Math.Floor(box.Height), at);
                        Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= room, at);
                        if (part is not (BinPart.Largest or BinPart.Last or BinPart.Mark))
                        {
                            Assert.True(steps.Contains(step.FontSize), at);
                        }
                    }

                    for (var a = 0; a < card.Count; a++)
                    {
                        for (var b = a + 1; b < card.Count; b++)
                        {
                            Assert.False(Over(card[a].Box, card[b].Box), $"{card[a].Part} over {card[b].Part} in {width} x {height}");
                        }
                    }

                    // The first ink stands as far from its edge as the last does from the other, where a part stands at that end.
                    if (card.FirstOrDefault(p => p.Side == BinSide.Right) is { Text.Length: > 0 } end)
                    {
                        Assert.Equal(card.Min(p => p.Box.X), width - end.Box.X - end.Box.Width);
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Bins))]
    public void S21694_a_larger_card_never_says_less_nor_says_it_smaller(string bin)
    {
        var words = Of(bin);
        var less = new List<string>();
        for (var width = 20; width <= 800; width += 5)
        {
            for (var height = 20; height <= 800; height += 5)
            {
                var small = Lay(width, height, words);
                foreach (var (w, h) in new[] { (width + 5, height), (width, height + 5) })
                {
                    var large = Lay(w, h, words);
                    foreach (var place in small)
                    {
                        if (!Says(large, place, BinCard.Large(w, h)))
                        {
                            less.Add($"{place.Part} '{place.Text}' of {width} x {height} is gone or smaller in {w} x {h}: {string.Join(", ", large.Select(p => $"{p.Part} {p.Step.FontSize}"))}");
                        }
                    }
                }
            }
        }

        Assert.True(less.Count == 0, $"{less.Count}: {string.Join("; ", less.Take(12))}");
    }

    /// <summary>Whether <paramref name="card"/> says what <paramref name="place"/> does, at least as large.</summary>
    private static bool Says(IReadOnlyList<BinPlace> card, BinPlace place, bool barred)
    {
        bool Has(BinPart part, double size) => card.Any(p => p.Part == part && p.Step.FontSize >= size);
        var message = card.Any(p => p.Part == BinPart.Message);
        return message || place.Part switch
        {
            // The title bar says the name.
            BinPart.Name => barred || card.Any(p => p.Part == BinPart.Name && p.Text.Length >= place.Text.Length),
            BinPart.Mark => barred || Has(BinPart.Mark, 0) || Has(BinPart.Name, 0),
            BinPart.Number => Has(BinPart.Number, 0) || Has(BinPart.Figure, 0),
            BinPart.Unit => Has(BinPart.Unit, 0) || Has(BinPart.Figure, 0),
            _ => Has(place.Part, place.Step.FontSize),
        };
    }

    private static bool Over(GraphBox a, GraphBox b)
        => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
}
