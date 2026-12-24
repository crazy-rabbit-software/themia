using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>[S-21144]..[S-21149] What the screen-time card says in every box, and where.</summary>
public sealed class ScreenTimeArrangementTests
{
    private static ScreenTimeShown Shown(ScreenTimePeriod period = ScreenTimePeriod.Day, string? pinned = null, string? focus = null, string day = "2026-12-23")
        => Pictures(ScreenTimeShown.Of(FaceChecks.Sample(day), period, pinned, focus));

    private static ScreenTimeShown Pictures(ScreenTimeShown shown) => shown with { Apps = [.. shown.Apps.Select(a => a with { Path = $"C:\\Apps\\{a.Key}.exe" })] };

    /// <summary>The face in a card of this size, its title bar where one stands, with what the bar says.</summary>
    private static (ScreenTimeFace Face, double Height, HashSet<FaceSay> Says) Card(ScreenTimeShown shown, double width, double height, bool hidden = false, bool bare = false)
    {
        var bar = !hidden && HeadForms.Fit(width, height, HeadLayout.NaturalBand, 80, ScreenTimeArrangement.Least) == HeadForm.Bar;
        var body = height - (bar ? HeadLayout.NaturalBand : 0);
        var face = ScreenTimeArrangement.Arrange(shown, width, body, bar, bare, FaceChecks.Measure);
        var says = face.Texts.Select(t => t.Says).Concat(face.Fills.Select(f => f.Says)).ToHashSet();
        if (bar)
        {
            says.UnionWith([FaceSay.Subject, FaceSay.Period]);
        }

        // One line can say two things: the phrase of the period says what it is compared with.
        if (face.Texts.Any(t => t.Words == shown.Phrase))
        {
            says.UnionWith([FaceSay.Period, FaceSay.Compare]);
        }

        says.Remove(FaceSay.Label);
        return (face, body, says);
    }

    [Theory]
    [InlineData(ScreenTimePeriod.Day)]
    [InlineData(ScreenTimePeriod.Month)]
    public void S21154_no_chart_grows_past_what_it_says_and_what_follows_moves_up(ScreenTimePeriod period)
    {
        var shown = Shown(period);
        FaceChecks.Every((width, height) => Assert.All(
            Card(shown, width, height).Face.Charts,
            c => Assert.True(c.Height <= Math.Max(170, Math.Floor(0.36 * width)), $"{period} {width}x{height}: {c.Height}")));

        // 200 x 800: the apps right under the days; 800 x 800: the month right under the week.
        var tall = Card(Shown(), 200, 800).Face;
        Assert.Equal(tall.Charts[0].Y + tall.Charts[0].Height + 8 + 7, tall.Icons[0].Box.Y);
        var large = Card(Shown(), 800, 800).Face;
        Assert.Equal((2, 288d), (large.Charts.Count, large.Charts.Max(c => c.Height)));
        Assert.True(large.Charts.Max(c => c.Y + c.Height) < 520);
    }

    [Fact]
    public void S21153_apps_without_a_picture_start_with_their_names()
    {
        var bare = ScreenTimeShown.Of(FaceChecks.Sample(), ScreenTimePeriod.Day, null, null);
        var (with, without) = (Card(Shown(), 400, 400).Face, Card(bare, 400, 400).Face);
        double Name(ScreenTimeFace face) => face.Texts.Single(t => t.Words == "Microsoft Edge").Box.X;
        Assert.Empty(without.Icons);
        Assert.Equal((12d, 36d), (Name(without), Name(with)));

        // One picture is enough for all names to start alike.
        var one = bare with { Apps = [.. bare.Apps.Select((a, i) => i == 0 ? a with { Path = "C:\\Apps\\code.exe" } : a)] };
        var some = Card(one, 400, 400).Face;
        Assert.Equal((with.Icons.Count, 36d), (some.Icons.Count, Name(some)));
    }

    public static TheoryData<ScreenTimePeriod, string?, string?> Faces() => new()
    {
        { ScreenTimePeriod.Day, null, null },
        { ScreenTimePeriod.Day, "2026-12-21", null },
        { ScreenTimePeriod.Day, "2026-12-01", null },
        { ScreenTimePeriod.Day, null, "code" },
        { ScreenTimePeriod.Week, null, null },
        { ScreenTimePeriod.Week, null, "edge" },
        { ScreenTimePeriod.Month, null, null },
    };

    [Theory]
    [MemberData(nameof(Faces))]
    public void S21144_every_box_is_whole_and_nothing_stands_over_another(ScreenTimePeriod period, string? pinned, string? focus)
    {
        var shown = Shown(period, pinned, focus);
        foreach (var hidden in new[] { false, true })
        {
            FaceChecks.Every((width, height) =>
            {
                var (face, body, says) = Card(shown, width, height, hidden);
                var at = $"{period} {pinned} {focus} {width}x{height}{(hidden ? " no bar" : string.Empty)}";
                Assert.True(says.Contains(FaceSay.Figure), $"{at}: no time");
                FaceChecks.Whole(face, width, body, at);
            });
        }
    }

    [Theory]
    [InlineData(ScreenTimePeriod.Day, "2026-12-23")]
    [InlineData(ScreenTimePeriod.Day, "2026-12-26")]
    [InlineData(ScreenTimePeriod.Week, "2026-12-23")]
    [InlineData(ScreenTimePeriod.Week, "2026-12-24")]
    public void S21144_a_larger_card_never_says_less_nor_smaller(ScreenTimePeriod period, string day)
    {
        var shown = Shown(period, day: day);
        var lengths = FaceChecks.Lengths;
        var cards = lengths.Select(w => lengths.Select(h => Card(shown, w, h)).ToList()).ToList();
        double Figure(int w, int h) => cards[w][h].Face.Texts.First(t => t.Says == FaceSay.Figure).Step.FontSize;
        var lost = new List<string>();
        for (var w = 0; w < lengths.Count; w++)
        {
            for (var h = 0; h < lengths.Count; h++)
            {
                foreach (var (w2, h2) in new[] { (w + 1, h), (w, h + 1) }.Where(p => p.Item1 < lengths.Count && p.Item2 < lengths.Count))
                {
                    var less = cards[w][h].Says.Except(cards[w2][h2].Says).ToList();

                    // The sum is said beside the bars it adds up, where both have room: the bars stand alone in a narrower card.
                    less.Remove(FaceSay.Sum);
                    if (less.Count > 0 || Figure(w2, h2) < Figure(w, h))
                    {
                        lost.Add($"{lengths[w]}x{lengths[h]} -> {lengths[w2]}x{lengths[h2]}: {string.Join(", ", less)} {Figure(w, h)} -> {Figure(w2, h2)}");
                    }
                }
            }
        }

        Assert.True(lost.Count == 0, string.Join(" | ", lost.Take(30)));
    }

    /// <summary>What a face says, how often and in which letters, and the parts it draws.</summary>
    private static string Form(ScreenTimeFace face)
        => string.Join(", ", face.Texts.GroupBy(t => (t.Says, t.Step.FontSize)).Select(g => $"{g.Count()} {g.Key.Says} {g.Key.FontSize}")
            .Concat(face.Fills.GroupBy(f => f.Says).Select(g => $"{g.Count()} bars {g.Key}"))
            .Concat(face.Charts.Select(c => $"chart {c.Width}x{c.Height}")).Append($"{face.Icons.Count} icons").Order(StringComparer.Ordinal));

    /// <summary>A day of 4m, 3h 12m and 23h 59m are one card: its parts, their letters and the labels in its bars go by the box alone.</summary>
    [Theory]
    [InlineData(ScreenTimePeriod.Day, null, false)]
    [InlineData(ScreenTimePeriod.Day, "code", false)]
    [InlineData(ScreenTimePeriod.Week, null, true)]
    [InlineData(ScreenTimePeriod.Month, null, false)]
    public void S21144_a_cards_form_never_follows_the_time_it_shows(ScreenTimePeriod period, string? focus, bool hidden)
    {
        var all = new long[] { 4 * 60, (3 * 3600) + (12 * 60), ScreenTimeRules.FullDay }
            .Select(seconds => Pictures(ScreenTimeShown.Of(new EvenDays(seconds), period, null, focus))).ToList();
        Assert.Equal(period switch { ScreenTimePeriod.Day => "23h 59m", ScreenTimePeriod.Week => "167h 59m", _ => "719h 59m" }, all[0].Longest!.Figures[0]);
        var wrong = new List<string>();
        foreach (var width in Enumerable.Range(10, 101).Select(i => i * 2).Concat([49, 59, 99, 109, 119, 179, 199, 300, 400, 560, 800]))
        {
            foreach (var height in FaceChecks.Lengths)
            {
                var forms = all.Select(shown =>
                {
                    var (face, body, _) = Card(shown, width, height, hidden);
                    if (Record.Exception(() => FaceChecks.Whole(face, width, body, $"{shown.Figures[0]} {width}x{height}")) is { } fault)
                    {
                        wrong.Add(fault.Message.ReplaceLineEndings(" "));
                    }

                    return Form(face);
                }).Distinct().ToList();
                if (forms.Count > 1)
                {
                    wrong.Add($"{width}x{height}: {string.Join(" / ", forms)}");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join(" | ", wrong.Take(12))}");
    }

    [Theory]
    [InlineData(200, 300, null)]
    [InlineData(300, 300, "3h")]
    [InlineData(400, 300, "3h 12m")]
    [InlineData(600, 260, "3h 12m")]
    [InlineData(600, 400, "3h 12m")]
    [InlineData(700, 200, "3h 12m")]
    [InlineData(800, 400, "3h 12m")]
    public void S21143_every_bar_has_its_time_whole_or_short_or_none_has(int width, int height, string? words)
    {
        var face = Card(ScreenTimeShown.Of(new EvenDays((3 * 3600) + (12 * 60)), ScreenTimePeriod.Day, null, null), width, height).Face;
        var over = face.Texts.Where(t => t.Says == FaceSay.Label && t.Words is "3h" or "3h 12m").Select(t => t.Words).ToList();
        Assert.Equal(words is null ? [] : Enumerable.Repeat(words, 7), over);
    }

    /// <summary>The bars' labels as a rung: whole times 2, short ones 1, none 0.</summary>
    private static int Rung(ScreenTimeFace face)
        => face.Texts.Any(t => t is { Says: FaceSay.Label, Words: "3h 12m" }) ? 2 : face.Texts.Any(t => t is { Says: FaceSay.Label, Words: "3h" }) ? 1 : 0;

    [Theory]
    [InlineData(ScreenTimePeriod.Day, false)]
    [InlineData(ScreenTimePeriod.Day, true)]
    [InlineData(ScreenTimePeriod.Week, false)]
    public void S21143_a_larger_card_never_has_shorter_times_over_its_bars(ScreenTimePeriod period, bool hidden)
    {
        var shown = ScreenTimeShown.Of(new EvenDays((3 * 3600) + (12 * 60)), period, null, null);
        var lengths = Enumerable.Range(20, 61).Select(i => i * 10).Concat(FaceChecks.Lengths.Where(l => l > 200)).Distinct().Order().ToList();
        var rungs = lengths.Select(w => lengths.Select(h => Rung(Card(shown, w, h, hidden).Face)).ToList()).ToList();
        var lost = new List<string>();
        for (var w = 0; w < lengths.Count; w++)
        {
            for (var h = 0; h < lengths.Count; h++)
            {
                if ((w > 0 && rungs[w][h] < rungs[w - 1][h]) || (h > 0 && rungs[w][h] < rungs[w][h - 1]))
                {
                    lost.Add($"{lengths[w]}x{lengths[h]}: {rungs[w][h]}");
                }
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count}: {string.Join(" | ", lost.Take(30))}");
        Assert.Equal([0, 1, 2], rungs.SelectMany(r => r).Distinct().Order());
    }

    /// <summary>The days' names as a rung: all in full 3, all short 2, the outer ones 1, none 0.</summary>
    private static int Named(ScreenTimeShown shown, ScreenTimeFace face)
    {
        var labels = face.Texts.Where(t => t.Says == FaceSay.Label).Select(t => t.Words).ToHashSet();
        var bars = shown.Days!.Bars;
        return bars.All(b => labels.Contains(b.Day)) ? 3 : bars.All(b => labels.Contains(b.Initial)) ? 2 : bars.Any(b => labels.Contains(b.Day)) ? 1 : 0;
    }

    [Theory]
    [InlineData(ScreenTimePeriod.Day, false)]
    [InlineData(ScreenTimePeriod.Day, true)]
    [InlineData(ScreenTimePeriod.Week, false)]
    [InlineData(ScreenTimePeriod.Week, true)]
    public void S21143_a_larger_card_never_names_fewer_days_nor_shorter(ScreenTimePeriod period, bool hidden)
    {
        var shown = ScreenTimeShown.Of(new EvenDays((3 * 3600) + (12 * 60)), period, null, null);
        var lengths = Enumerable.Range(10, 71).Select(i => i * 10).Concat(FaceChecks.Lengths.Where(l => l > 100)).Distinct().Order().ToList();
        var rungs = lengths.Select(w => lengths.Select(h => Named(shown, Card(shown, w, h, hidden).Face)).ToList()).ToList();
        var lost = new List<string>();
        for (var w = 0; w < lengths.Count; w++)
        {
            for (var h = 0; h < lengths.Count; h++)
            {
                if ((w > 0 && rungs[w][h] < rungs[w - 1][h]) || (h > 0 && rungs[w][h] < rungs[w][h - 1]))
                {
                    lost.Add($"{lengths[w]}x{lengths[h]}: {rungs[w][h]}");
                }
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count}: {string.Join(" | ", lost.Take(30))}");
        Assert.Contains(3, rungs.SelectMany(r => r));
    }

    [Theory]
    [InlineData(ScreenTimePeriod.Day)]
    [InlineData(ScreenTimePeriod.Week)]
    [InlineData(ScreenTimePeriod.Month)]
    public void S21144_a_card_that_says_the_whole_time_says_it_in_every_larger_one(ScreenTimePeriod period)
    {
        var shown = ScreenTimeShown.Of(new EvenDays((3 * 3600) + (12 * 60)), period, null, null);
        var lengths = FaceChecks.Lengths.Where(l => l <= 260).ToList();
        bool Says(int w, int h) => Card(shown, w, h).Face.Texts.Any(t => t.Words == shown.Figures[0]);
        var lost = lengths.SelectMany(w => lengths.Select(h => (w, h))).Where(c => Says(c.w, c.h))
            .SelectMany(c => lengths.Where(l => l > c.w).Take(1).Select(w => (w, c.h)).Concat(lengths.Where(l => l > c.h).Take(1).Select(h => (c.w, h))))
            .Where(c => !Says(c.Item1, c.Item2)).Distinct().Select(c => $"{c.Item1}x{c.Item2}").ToList();
        Assert.True(lost.Count == 0, string.Join(" | ", lost.Take(30)));
    }

    [Fact]
    public void S21144_the_left_padding_is_the_right_ones()
    {
        var shown = Shown();
        foreach (var (width, height, side) in new[] { (300, 60, 12d), (300, 130, 12), (300, 200, 12), (400, 300, 12), (600, 400, 12), (800, 200, 12), (200, 30, 12), (100, 20, 4) })
        {
            var (face, _, _) = Card(shown, width, height);
            Assert.Equal((side, side), FaceChecks.Sides(face, width));
        }

        // On a transparent card there is none.
        Assert.Equal((0d, 0d), FaceChecks.Sides(Card(shown, 300, 200, bare: true).Face, 300));
    }

    [Fact]
    public void S21145_the_natural_card_stands_as_drawn()
    {
        var face = Card(Shown(), ScreenTimeArrangement.Natural.Width, ScreenTimeArrangement.Natural.Height).Face;
        var figure = face.Texts.Single(t => t.Says == FaceSay.Figure);
        Assert.Equal(("2h 7m", FamilyType.Big28, 12d, 4d), (figure.Words, figure.Step, figure.Box.X, figure.Box.Y));
        var usual = face.Texts.Single(t => t.Says == FaceSay.Compare);
        Assert.Equal(("Usually 4h 44m", FamilyType.Body, 40d), (usual.Words, usual.Step, usual.Box.Y));
        var sum = face.Texts.Single(t => t.Says == FaceSay.Sum);
        Assert.Equal(("23h 8m in 7 days", 68d), (sum.Words, sum.Box.Y));
        Assert.Equal((148d, 12d, 140d, 76d), (face.Charts[0].X, face.Charts[0].Y, face.Charts[0].Width, face.Charts[0].Height));
        Assert.Equal(7, face.Fills.Count);
    }

    [Theory]
    [InlineData(20, 20, "2")]
    [InlineData(30, 20, "2h")]
    [InlineData(40, 20, "2h")]
    [InlineData(60, 20, "2h 7m")]
    [InlineData(80, 60, "2h 7m")]
    [InlineData(60, 60, "2h 7m")]
    public void S21144_the_smallest_cards_say_the_time(int width, int height, string words)
        => Assert.Equal(words, Card(Shown(), width, height).Face.Texts.Single(t => t.Says == FaceSay.Figure).Words);

    [Fact]
    public void S21144_a_time_steps_down_to_its_hours_then_their_number()
    {
        Assert.Equal(["10h 47m", "10h", "10"], ScreenTimeShown.Forms((10 * 3600) + (47 * 60)));
        Assert.Equal(["47m", "47"], ScreenTimeShown.Forms(47 * 60));
        Assert.Equal(["0m", "0"], ScreenTimeShown.Forms(0));
    }

    [Fact]
    public void S21148_the_app_column_adds_up_to_the_total_its_last_line_the_rest()
    {
        var short_ = Card(Shown(), 640, 300).Face.Texts.Where(t => t.Says == FaceSay.App).ToList();
        Assert.Contains(short_, t => t.Words == "Other");
        var all = Card(Shown(), 640, 400).Face.Texts.Where(t => t.Says == FaceSay.App).ToList();
        Assert.DoesNotContain(all, t => t.Words == "Other");
    }

    [Fact]
    public void S21145_the_bars_end_drops_the_steps_before_the_day_and_an_apps_name_before_its_icon()
    {
        var day = Shown();
        Assert.Equal(("Today", true), Said(ScreenTimeArrangement.Bar(day, 300, 80, FaceChecks.Measure)));
        Assert.Equal(("Today", false), Said(ScreenTimeArrangement.Bar(day, 180, 90, FaceChecks.Measure)));
        Assert.Equal(("7 days", false), Said(ScreenTimeArrangement.Bar(Shown(ScreenTimePeriod.Week), 300, 80, FaceChecks.Measure)));

        var app = Shown(focus: "code");
        var wide = ScreenTimeArrangement.Bar(app, 300, 80, FaceChecks.Measure);
        Assert.Equal(("Visual Studio Code", "code", false), (wide.Words, wide.App!.Key, wide.Steps));
        var narrow = ScreenTimeArrangement.Bar(app, 180, 80, FaceChecks.Measure);
        Assert.Equal((null, "code"), (narrow.Words, narrow.App!.Key));

        static (string?, bool) Said(ScreenTimeBarEnd end) => (end.Words, end.Steps);
    }

    [Fact]
    public void S21152_with_nothing_recorded_the_card_says_why_without_steps_or_bars()
    {
        var off = ScreenTimeShown.Off(ScreenTimePeriod.Day);
        foreach (var width in FaceChecks.Lengths)
        {
            foreach (var height in FaceChecks.Lengths)
            {
                var (face, body, _) = Card(off, width, height);
                FaceChecks.Whole(face, width, body, $"off {width}x{height}");
                Assert.Empty(face.Fills);
            }
        }

        var natural = Card(off, 300, 130).Face;
        Assert.Equal(["--", "Recorded while Themia runs"], natural.Texts.Select(t => t.Words));
        Assert.Equal(ColourRole.TextTertiary, natural.Texts[0].Role);
        Assert.False(ScreenTimeArrangement.Bar(off, 300, 80, FaceChecks.Measure).Steps);
    }
}
