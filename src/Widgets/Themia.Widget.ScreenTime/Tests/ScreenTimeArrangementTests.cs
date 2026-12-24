using Themia.App.Widgets;
using Themia.Core.Localization;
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
    public void S21154_a_chart_takes_the_room_left_to_the_foot_up_to_three_times_its_width(ScreenTimePeriod period)
    {
        var shown = Shown(period);
        FaceChecks.Every((width, height) => Assert.All(Card(shown, width, height).Face.Charts, c => Assert.True(c.Height <= 3 * c.Width, $"{period} {width}x{height}: {c}")));

        // The days end at the inset over the foot; with apps under them the last app does.
        foreach (var (width, height) in new[] { (300, 200), (400, 260), (640, 300), (800, 800) })
        {
            var (face, body, _) = Card(shown, width, height);
            Assert.Equal(body - 12, face.Charts.Max(c => c.Y + c.Height));
        }

        var apps = Card(Shown(), 200, 800);
        Assert.InRange(apps.Height - apps.Face.Texts.Max(t => t.Box.Y + t.Box.Height), 4, 12);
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
        => string.Join(", ", face.Texts.GroupBy(t => (t.Says, Size: FaceChecks.Size(t))).Select(g => $"{g.Count()} {g.Key.Says} {g.Key.Size}")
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
    public void S21144_every_bar_has_its_time_whole_or_short_or_none_has(int width, int height, string? words)
    {
        var face = Card(ScreenTimeShown.Of(new EvenDays((3 * 3600) + (12 * 60)), ScreenTimePeriod.Day, null, null), width, height).Face;
        var over = face.Texts.Where(t => t.Says == FaceSay.Label && t.Words is "3h" or "3h 12m").Select(t => t.Words).ToList();
        Assert.Equal(words is null ? [] : Enumerable.Repeat(words, 7), over);
    }

    /// <summary>The bars' labels as a rung: whole times 2, short ones 1, none 0.</summary>
    private static int Rung(ScreenTimeFace face)
        => face.Texts.Any(t => t.Says == FaceSay.Label && t.Words == ScreenTimeRules.Length((3 * 3600) + (12 * 60))) ? 2
            : face.Texts.Any(t => t.Says == FaceSay.Label && t.Words == ScreenTimeRules.ShortLength((3 * 3600) + (12 * 60))) ? 1 : 0;

    [Theory]
    [InlineData(ScreenTimePeriod.Day, false)]
    [InlineData(ScreenTimePeriod.Day, true)]
    [InlineData(ScreenTimePeriod.Week, false)]
    public void S21144_a_larger_card_never_has_shorter_times_over_its_bars(ScreenTimePeriod period, bool hidden)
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
    public void S21144_a_larger_card_never_names_fewer_days_nor_shorter(ScreenTimePeriod period, bool hidden)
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
        foreach (var (width, height, side) in new[] { (300, 60, 12d), (300, 130, 12), (300, 200, 12), (400, 300, 12), (600, 400, 12), (200, 30, 12), (100, 20, 4) })
        {
            var (face, _, _) = Card(shown, width, height);
            Assert.Equal((side, side), FaceChecks.Sides(face, width));
        }

        // Whole times that end a card keep the widest one inside it, so a shorter one ends up to 8 before.
        var (left, right) = FaceChecks.Sides(Card(shown, 800, 200).Face, 800);
        Assert.Equal(12, left);
        Assert.InRange(right, 12, 20);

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
        Assert.Equal(("Usually 4h 44m", FamilyType.Body, 30d, 40d), (usual.Words, usual.Step, usual.Box.X, usual.Box.Y));
        var sum = face.Texts.Single(t => t.Says == FaceSay.Sum);
        Assert.Equal(("23h 8m in 7 days", 68d), (sum.Words, sum.Box.Y));
        Assert.Equal((148d, 12d, 140d, 76d), (face.Charts[0].X, face.Charts[0].Y, face.Charts[0].Width, face.Charts[0].Height));
        Assert.Equal(7, face.Fills.Count);
    }

    [Theory]
    [InlineData(20, 20, "2h")]
    [InlineData(30, 20, "2h")]
    [InlineData(40, 20, "2h")]
    [InlineData(60, 20, "2h 7m")]
    [InlineData(80, 60, "2h 7m")]
    [InlineData(60, 60, "2h 7m")]
    public void S21144_the_smallest_cards_say_the_time(int width, int height, string words)
        => Assert.Equal(words, Card(Shown(), width, height).Face.Texts.Single(t => t.Says == FaceSay.Figure).Words);

    /// <summary>Never "1..." for 109 hours: the smallest card with its letters enlarged draws them at their own size, or at 9, before one is cut or touches the rim.</summary>
    [Theory]
    [InlineData(1, 109, "109")]
    [InlineData(1.05, 109, "109")]
    [InlineData(1.25, 109, "109")]
    [InlineData(2, 109, "109")]
    [InlineData(1.25, 11, "11")]
    [InlineData(1, 2, "2h")]
    [InlineData(1.25, 2, "2h")]
    public void S21144_the_smallest_card_cuts_no_time_when_its_letters_are_enlarged(double scale, int hours, string words)
    {
        var caption = FamilyType.StepsAt(scale).First(s => !s.SemiBold && Math.Abs(s.FontSize - (12 * scale)) < 0.01);
        var (said, step) = ScreenTimeArrangement.Smallest(ScreenTimeShown.Forms((hours * 3600) + 60), 20, caption, scale, (w, s) => FaceChecks.Measure(w, s));
        Assert.Equal(words, said);
        Assert.True(Math.Ceiling(FaceChecks.Measure(words, step)) <= 17, $"{words} at {step.FontSize}");
        Assert.True(hours == 109 ? step.FontSize == 9 : step.FontSize >= 11.99, $"{step.FontSize}");
    }

    /// <summary>A widget scale leaves the least card a narrower body, 19 at 105 % and 16 at 125 %, and "109" stood there as "1...": the figure is whole or the glyph is there.</summary>
    [Theory]
    [InlineData(20, 1)]
    [InlineData(20, 1.05)]
    [InlineData(20, 1.25)]
    [InlineData(20, 2)]
    [InlineData(30, 1)]
    [InlineData(30, 1.05)]
    [InlineData(30, 1.25)]
    public void S21144_the_least_card_says_its_time_whole_or_shows_the_glyph_at_every_widget_scale(double width, double scale)
    {
        var (w, h) = (width / scale, 20 / scale);
        foreach (var period in Enum.GetValues<ScreenTimePeriod>())
        {
            foreach (var minutes in new[] { 0, 3, 54, 127, 218, 600, 1440 })
            {
                var shown = ScreenTimeShown.Of(new EvenDays(minutes * 60), period, null, null);
                var face = ScreenTimeArrangement.Arrange(shown, w, h, false, false, FaceChecks.Measure);
                var what = $"{period} {minutes} at {width} x {scale}";
                if (face.Glyphs.Count > 0)
                {
                    var box = Assert.Single(face.Glyphs).Box;
                    Assert.Empty(face.Texts);
                    Assert.True(box.Width >= Math.Min(12, Math.Floor(w)) && box.X >= 0 && box.X + box.Width <= w && box.Y >= 0 && box.Y + box.Height <= h, what);
                    continue;
                }

                var said = Assert.Single(face.Texts);
                Assert.Contains(said.Words, shown.Figures);
                Assert.True(Math.Ceiling(FaceChecks.Measure(said.Words, said.Step)) <= w - 3 && said.Box.X >= 0 && said.Box.X + said.Box.Width <= w, $"{what}: {said.Words} at {said.Step.FontSize}");
                Assert.True(said.Step.FontSize is 9 or >= 12, $"{what}: {said.Step.FontSize}");
            }
        }

        // 109 hours with 1.5 free at each side: 20 wide at 9, in the body of 16 or 10 the glyph; 30 wide in the letters of every card.
        var month = ScreenTimeArrangement.Arrange(ScreenTimeShown.Of(new EvenDays(218 * 60), ScreenTimePeriod.Month, null, null), w, h, false, false, FaceChecks.Measure);
        double[] sizes = (width, scale) switch { (20, 1 or 1.05) => [9], (20, _) => [0], _ => [12] };
        Assert.Contains(month.Texts.Select(t => t.Step.FontSize).SingleOrDefault(), sizes);
    }

    [Fact]
    public void S21144_a_time_steps_down_to_its_rounded_hours_then_their_number()
    {
        Assert.Equal(["10h 47m", "11h", "11"], ScreenTimeShown.Forms((10 * 3600) + (47 * 60)));
        Assert.Equal(["47m", "47"], ScreenTimeShown.Forms(47 * 60));
        Assert.Equal(["0m", "0"], ScreenTimeShown.Forms(0));
    }

    [Fact]
    public void S21148_the_app_column_adds_up_to_the_total_its_last_line_the_rest()
    {
        var short_ = Card(Shown(), 640, 300).Face.Texts.Where(t => t.Says == FaceSay.App).ToList();
        Assert.Contains(short_, t => t.Words.EndsWith("more apps", StringComparison.Ordinal));
        var all = Card(Shown(), 640, 400).Face.Texts.Where(t => t.Says == FaceSay.App).ToList();
        Assert.DoesNotContain(all, t => t.Words.EndsWith("more apps", StringComparison.Ordinal));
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
    public void S21145_a_step_back_never_takes_the_steps_away_nor_moves_a_part()
    {
        var days = new[] { null, "2026-12-22", "2026-12-21", "2026-11-25" }.Select(pinned => ScreenTimeShown.Of(new EvenDays(7620), ScreenTimePeriod.Day, pinned, null)).ToList();
        foreach (var width in Enumerable.Range(18, 63).Select(i => i * 10))
        {
            Assert.Single(days.Select(d => ScreenTimeArrangement.Bar(d, width, 80, FaceChecks.Measure).Steps).Distinct());
        }

        // A period with the usual beside it in the title bar's place, or not, by the box alone.
        FaceChecks.Every((width, height) =>
        {
            var forms = days.Select(d => Form(Card(d, width, height).Face)).Distinct().ToList();
            Assert.True(forms.Count == 1, $"{width}x{height}: {string.Join(" / ", forms)}");
        });
    }

    [Theory]
    [InlineData("12m", ScreenTimePeriod.Day, "12m")]
    [InlineData("23h59m", ScreenTimePeriod.Day, "23h 59m")]
    [InlineData("168h", ScreenTimePeriod.Week, "168h")]
    public void S21144_the_preview_states_stand_as_the_sample_does(string state, ScreenTimePeriod period, string time)
    {
        var shown = ScreenTimeShown.Of(new SampleScreenTime(state, new LocalDay(new DateOnly(2026, 12, 23))), period, null, null);
        var sample = ScreenTimeShown.Of(FaceChecks.Sample(), period, null, null);
        Assert.StartsWith(time, shown.Figures[0], StringComparison.Ordinal);
        foreach (var (width, height) in new[] { (110, 100), (200, 100), (300, 130), (300, 200), (400, 300), (600, 400), (800, 200) })
        {
            Assert.Equal(Card(sample, width, height).Face.Charts, Card(shown, width, height).Face.Charts);
        }
    }

    /// <summary>How fully a card says each of its parts, the richer the higher.</summary>
    private static Dictionary<string, double> Parts(ScreenTimeShown shown, ScreenTimeFace face, HashSet<FaceSay> says)
    {
        var labels = face.Texts.Where(t => t.Says == FaceSay.Label).Select(t => t.Words).ToHashSet();
        var bars = shown.Days!.Bars;
        // None where the glyph stands in its place.
        var figure = face.Texts.FirstOrDefault(t => t.Says == FaceSay.Figure);
        bool Labelled(Func<ScreenTimeBar, string> of) => bars.Count <= 7 && bars.All(b => labels.Contains(of(b)));
        return new Dictionary<string, double>
        {
            ["times"] = Labelled(b => b.Time) ? 2 : Labelled(b => b.ShortTime) ? 1 : 0,
            ["names"] = bars.Count > 7 ? labels.Count(l => bars.Any(b => b.Date == l)) : Named(shown, face),
            ["time"] = figure is null ? 0 : shown.Figures.Count - shown.Figures.ToList().IndexOf(figure.Words),
            ["letters"] = figure?.Step.FontSize ?? 0,
            ["usual"] = says.Contains(FaceSay.Compare) ? 1 : 0,
            ["period"] = says.Contains(FaceSay.Period) ? 1 : 0,
            ["before"] = says.Contains(FaceSay.Before) ? 1 : 0,
            ["bars"] = says.Contains(FaceSay.Days) ? 1 : 0,
            ["month"] = says.Contains(FaceSay.Month) ? 1 : 0,
            ["name"] = says.Contains(FaceSay.Subject) ? 1 : 0,
            ["apps"] = shown.Apps.Count(a => face.Texts.Any(t => t.Says == FaceSay.App && t.Words == a.Name)),
        };
    }

    /// <summary>The one walk: every card of 20 to 800 each way against those a step smaller. The sum of the days alone may leave: a narrower card has it where the days are not.</summary>
    [Theory]
    [InlineData(ScreenTimePeriod.Day, false)]
    [InlineData(ScreenTimePeriod.Day, true)]
    [InlineData(ScreenTimePeriod.Week, false)]
    [InlineData(ScreenTimePeriod.Week, true)]
    [InlineData(ScreenTimePeriod.Month, false)]
    [InlineData(ScreenTimePeriod.Month, true)]
    public void S21144_a_larger_card_says_every_part_at_least_as_fully(ScreenTimePeriod period, bool hidden)
    {
        var shown = Shown(period);
        var cards = Enumerable.Range(2, 79).Select(w => Enumerable.Range(2, 79).Select(h =>
        {
            var (face, _, says) = Card(shown, w * 10, h * 10, hidden);
            if (hidden)
            {
                // Its title is what the user hid.
                says.Add(FaceSay.Subject);
            }

            return Parts(shown, face, says);
        }).ToList()).ToList();
        var lost = new Dictionary<string, List<string>>();
        for (var w = 0; w < 79; w++)
        {
            for (var h = 0; h < 79; h++)
            {
                foreach (var (w0, h0) in new[] { (w - 1, h), (w, h - 1) }.Where(p => p.Item1 >= 0 && p.Item2 >= 0))
                {
                    foreach (var (part, value) in cards[w][h].Where(p => p.Value < cards[w0][h0][p.Key]))
                    {
                        (lost.TryGetValue(part, out var at) ? at : lost[part] = []).Add($"{(w0 + 2) * 10}x{(h0 + 2) * 10}->{(w + 2) * 10}x{(h + 2) * 10}: {cards[w0][h0][part]}->{value}");
                    }
                }
            }
        }

        Assert.True(lost.Count == 0, string.Join(" || ", lost.Select(l => $"{l.Key} {l.Value.Count}: {string.Join(", ", l.Value.Take(8))}")));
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

    [Theory]
    [InlineData(60, 60, "Off")]
    [InlineData(100, 100, "Recorded while Themia runs")]
    [InlineData(110, 100, "Recorded while Themia runs")]
    [InlineData(200, 30, "Not recorded")]
    [InlineData(300, 60, "Recorded while Themia runs")]
    [InlineData(400, 60, "Recorded while Themia runs")]
    public void S21152_a_small_card_says_why_too_as_far_as_it_has_the_room(int width, int height, string why)
        => Assert.Contains(why, Card(ScreenTimeShown.Off(ScreenTimePeriod.Day), width, height).Face.Texts.Select(t => t.Words));

    [Fact]
    public void S21152_days_without_any_use_say_so_once_and_draw_no_bars()
    {
        var none = ScreenTimeShown.Of(new EvenDays(0), ScreenTimePeriod.Day, null, null);
        Assert.Equal((true, "Today"), (none.Steps, none.Period));
        FaceChecks.Every((width, height) =>
        {
            var (face, body, _) = Card(none, width, height);
            FaceChecks.Whole(face, width, body, $"empty {width}x{height}");
            Assert.Empty(face.Fills);
            Assert.True(face.Texts.Count(t => t.Says is FaceSay.Reason || t.Words == none.Reason) <= 1);
        });
        Assert.Equal(["0m", "No activity yet"], Card(none, 600, 260).Face.Texts.Select(t => t.Words));
        Assert.Equal("No activity in this period", ScreenTimeShown.Of(new EvenDays(0), ScreenTimePeriod.Week, null, null).Reason);
    }

    /// <summary>Which day or days nothing was used in, and that sentence: what a card says, every card that contains it says.</summary>
    [Theory]
    [InlineData(ScreenTimePeriod.Day, null, false)]
    [InlineData(ScreenTimePeriod.Day, "2026-12-21", false)]
    [InlineData(ScreenTimePeriod.Week, null, false)]
    [InlineData(ScreenTimePeriod.Month, null, true)]
    [InlineData(ScreenTimePeriod.Day, null, true)]
    public void S21152_without_any_use_a_larger_card_still_says_the_day_and_why(ScreenTimePeriod period, string? pinned, bool hidden)
    {
        var none = ScreenTimeShown.Of(new EvenDays(0), period, pinned, null);
        var lengths = FaceChecks.Lengths;
        var says = lengths.Select(w => lengths.Select(h =>
        {
            var (face, body, said) = Card(none, w, h, hidden);
            FaceChecks.Whole(face, w, body, $"{w}x{h}");
            return said.Where(s => s is FaceSay.Period or FaceSay.Reason || (s == FaceSay.Subject && !hidden)).ToHashSet();
        }).ToList()).ToList();
        var lost = new List<string>();
        for (var w = 0; w < lengths.Count; w++)
        {
            for (var h = 0; h < lengths.Count; h++)
            {
                foreach (var (w2, h2) in new[] { (w + 1, h), (w, h + 1) }.Where(p => p.Item1 < lengths.Count && p.Item2 < lengths.Count))
                {
                    lost.AddRange(says[w][h].Except(says[w2][h2]).Select(s => $"{lengths[w]}x{lengths[h]} -> {lengths[w2]}x{lengths[h2]}: {s}"));
                }
            }
        }

        Assert.True(lost.Count == 0, string.Join(" | ", lost.Take(30)));
    }

    [Theory]
    [InlineData(ScreenTimePeriod.Day, null, false)]
    [InlineData(ScreenTimePeriod.Day, "2026-12-21", false)]
    [InlineData(ScreenTimePeriod.Week, null, false)]
    [InlineData(ScreenTimePeriod.Month, null, true)]
    [InlineData(ScreenTimePeriod.Day, null, true)]
    public void S21152_without_any_use_these_cards_say_the_day_and_why(ScreenTimePeriod period, string? pinned, bool hidden)
    {
        var none = ScreenTimeShown.Of(new EvenDays(0), period, pinned, null);
        Assert.Contains(FaceSay.Period, Card(none, 160, 60, hidden).Says);
        foreach (var (w, h) in new[] { (600, 20), (110, 100), (240, 120), (300, 100), (120, 240), (300, 130) })
        {
            Assert.Superset(new HashSet<FaceSay> { FaceSay.Period, FaceSay.Reason }, Card(none, w, h, hidden).Says);
        }
    }
}

/// <summary>[S-21144] The card in a language with longer times and dates; the language is one for the whole process, so this runs alone.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class ScreenTimeLanguageTests
{
    [Theory]
    [InlineData(ScreenTimePeriod.Day)]
    [InlineData(ScreenTimePeriod.Week)]
    [InlineData(ScreenTimePeriod.Month)]
    public void S21144_in_german_no_word_is_cut_and_nothing_stands_over_another(ScreenTimePeriod period)
        => InGerman(() =>
        {
            var shown = ScreenTimeShown.Of(FaceChecks.Sample(), period, null, null);
            FaceChecks.Every((width, height) =>
            {
                var bar = HeadForms.Fit(width, height, HeadLayout.NaturalBand, 80, ScreenTimeArrangement.Least) == HeadForm.Bar;
                var body = height - (bar ? HeadLayout.NaturalBand : 0);
                FaceChecks.Whole(ScreenTimeArrangement.Arrange(shown, width, body, bar, false, FaceChecks.Measure), width, body, $"{period} {width}x{height}");
            });
        });

    /// <summary>The walks of the English cards: a larger one says every part at least as fully and sets its time no smaller.</summary>
    [Theory]
    [InlineData(Locale.De, ScreenTimePeriod.Day)]
    [InlineData(Locale.De, ScreenTimePeriod.Week)]
    [InlineData(Locale.De, ScreenTimePeriod.Month)]
    [InlineData(Locale.Pl, ScreenTimePeriod.Month)]
    [InlineData(Locale.Ru, ScreenTimePeriod.Day)]
    [InlineData(Locale.Ar, ScreenTimePeriod.Day)]
    [InlineData(Locale.Fa, ScreenTimePeriod.Month)]
    public void S21144_in_a_long_language_a_larger_card_never_says_less_nor_smaller(Locale locale, ScreenTimePeriod period)
        => In(locale, () =>
        {
            var walks = new ScreenTimeArrangementTests();
            foreach (var hidden in new[] { false, true })
            {
                walks.S21144_a_larger_card_says_every_part_at_least_as_fully(period, hidden);
                walks.S21152_without_any_use_a_larger_card_still_says_the_day_and_why(period, null, hidden);
            }

            walks.S21144_a_card_that_says_the_whole_time_says_it_in_every_larger_one(period);
        });

    [Theory]
    [InlineData(ScreenTimePeriod.Day)]
    [InlineData(ScreenTimePeriod.Week)]
    [InlineData(ScreenTimePeriod.Month)]
    public void S21144_in_german_a_cards_form_never_follows_the_time_it_shows(ScreenTimePeriod period)
        => InGerman(() =>
        {
            var some = ScreenTimeShown.Of(new EvenDays(4 * 60), period, null, null);
            var most = ScreenTimeShown.Of(new EvenDays(ScreenTimeRules.FullDay), period, null, null);
            FaceChecks.Every((width, height) => Assert.Equal(
                Sizes(ScreenTimeArrangement.Arrange(some, width, height, false, false, FaceChecks.Measure)),
                Sizes(ScreenTimeArrangement.Arrange(most, width, height, false, false, FaceChecks.Measure))));

            static string Sizes(ScreenTimeFace face) => string.Join(", ", face.Texts.Where(t => t.Says != FaceSay.Label).Select(t => $"{t.Says} {FaceChecks.Size(t)}"));
        });

    /// <summary>The line of a window's level is open where a day's time stands, the outer days' long ones too, which are moved inside the chart.</summary>
    [Theory]
    [InlineData(Locale.De)]
    [InlineData(Locale.Fa)]
    public void S21155_in_a_long_language_the_level_never_runs_through_a_time(Locale locale)
        => In(locale, () =>
        {
            var shown = ScreenTimeShown.Of(FaceChecks.Sample(), ScreenTimePeriod.Week, null, null);
            var crossed = new List<string>();
            foreach (var width in Enumerable.Range(30, 51).Select(i => i * 10))
            {
                foreach (var height in new[] { 210, 260, 290, 400 })
                {
                    var face = ScreenTimeArrangement.Arrange(shown, width, height, true, false, FaceChecks.Measure);
                    var times = face.Texts.Where(t => t.Says == FaceSay.Label && shown.Days!.Bars.Any(b => b.Time == t.Words || b.ShortTime == t.Words));
                    crossed.AddRange(from t in times from l in face.Lines.Where(l => l.Dashed)
                        where l.Y > t.Box.Y + 1 && l.Y < t.Box.Y + t.Box.Height - 1 && l.X < t.Box.X + t.Box.Width && l.X + l.Length > t.Box.X
                        select $"{width}x{height}: {t.Words}");
                }
            }

            Assert.True(crossed.Count == 0, string.Join(" | ", crossed.Take(12)));
        });

    private static void InGerman(Action check) => In(Locale.De, check);

    private static void In(Locale locale, Action check)
    {
        try
        {
            Strings.SetLocale(locale);
            check();
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }
}
