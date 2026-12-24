using Themia.Core.Widgets;
using Themia.Sdk.Faces;
using Themia.Sdk.Kit;
using Xunit;
using ClockFace = Themia.Sdk.Faces.ClockFace;

namespace Themia.Core.Tests;

/// <summary>[S-21473] [S-21474] The clock's faces over every size from 20 to 800: nothing cut, nothing over another, no larger card with a smaller time.</summary>
public sealed class ClockPlanTests
{
    private static readonly string[] Day = ["It's twelve o'clock", "It's twenty-five past eleven", "It's quarter to one", "It's twenty to eleven", "It's half past two"];

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> Ems = new();

    /// <summary>Segoe UI Variable's own widths, near enough: the table of <see cref="HeroFit"/> is the widest of them over every weight. As on the screen, a space at a text's end counts nothing.</summary>
    internal static double Wide(string text, TypeStep step) => Math.Ceiling(0.95 * Ems.GetOrAdd(text.TrimEnd(), HeroFit.Ems) * step.FontSize);

    private static ClockSays Says(bool twelve, bool seconds, bool city) => new(
        "10", "42", seconds ? "18" : null, twelve ? "AM" : null, twelve ? "PM" : null, "88",
        city ? new ClockCity("Tokyo", ["tomorrow, 8h ahead", "tomorrow"]) : null,
        new ClockWords("It's twenty to eleven", Day, 1));

    public static TheoryData<string, bool, bool, bool, bool> Every
    {
        get
        {
            var all = new TheoryData<string, bool, bool, bool, bool>();
            foreach (var look in new[] { "digital", "analog", "words", "flip" })
            {
                for (var i = 0; i < 16; i++)
                {
                    all.Add(look, (i & 1) > 0, (i & 2) > 0, (i & 4) > 0, (i & 8) > 0);
                }
            }

            return all;
        }
    }

    private static ClockPlan Lay(string look, ClockSays says, double width, double height, bool bare) => look switch
    {
        "analog" => ClockFace.Analog(says, width, height, bare, Wide),
        "words" => ClockFace.Words(says, width, height, bare, Wide),
        "flip" => ClockFace.Flip(says, width, height, bare, Wide),
        _ => ClockFace.Digital(says, width, height, bare, Wide),
    };

    internal static string? Fault(ClockPlan plan, double width, double height, bool bare)
    {
        List<(string Name, double X, double Y, double W, double H)> boxes = [];
        foreach (var line in plan.Lines)
        {
            if (line.Held > line.Width + 0.01)
            {
                return $"{line.Part} is {line.Held} wide in {line.Width}";
            }

            if (!Whole(line.X, line.Y, line.Width, line.TextTop))
            {
                return $"{line.Part} off the whole DIP";
            }

            foreach (var run in line.Runs)
            {
                var size = FamilyType.BaseOf(run.Step);
                if (bare && size == Math.Floor(size) && size >= 12)
                {
                    continue;
                }

                if (!FamilyType.Sizes.Contains(size) || size > 136)
                {
                    return $"{line.Part} on {size}";
                }
            }

            boxes.Add((line.Part, FaceRules.Begin(line.X, line.Width, line.Held, line.Place), line.Y, line.Held, line.Height));
        }

        if (plan.Dial is { } dial)
        {
            if (!Whole(dial.X, dial.Y, dial.Side))
            {
                return "the dial off the whole DIP";
            }

            boxes.Add(("dial", dial.X, dial.Y, dial.Side, dial.Side));
        }

        foreach (var leaf in plan.Leaves)
        {
            if (!Whole(leaf.X, leaf.Y, leaf.Width, leaf.Height))
            {
                return "a leaf off the whole DIP";
            }

            boxes.Add(("leaf" + boxes.Count, leaf.X, leaf.Y, leaf.Width, leaf.Height));
        }

        if (boxes.Count == 0)
        {
            return "blank";
        }

        for (var i = 0; i < boxes.Count; i++)
        {
            var a = boxes[i];
            if (a.X < 0 || a.Y < 0 || a.X + a.W > width || a.Y + a.H > height)
            {
                return $"{a.Name} out of the card ({a.X},{a.Y},{a.W},{a.H})";
            }

            for (var j = 0; j < i; j++)
            {
                var b = boxes[j];
                if (a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H)
                {
                    return $"{a.Name} over {b.Name}";
                }
            }
        }

        return null;
    }

    private static bool Whole(params double[] values) => values.All(v => v == Math.Round(v));

    /// <summary>What a card says beside the time itself: AM or PM, the seconds, the city, the day there, how far ahead.</summary>
    private static int Parts(ClockPlan plan, ClockSays says)
    {
        var text = string.Concat(plan.Lines.SelectMany(l => l.Runs).Select(r => r.Text));
        var parts = 0;
        void Has(bool said, int flag) => parts |= said ? flag : 0;
        if (plan.Look == ClockShown.Dial)
        {
            Has(text.Contains("10:42", StringComparison.Ordinal), 32);
            Has(says.Meridiem is not null && text.Contains("AM", StringComparison.Ordinal), 1);
        }

        if (plan.Look is ClockShown.Figures or ClockShown.Leaves)
        {
            Has(says.Meridiem is not null && text.Contains("AM", StringComparison.Ordinal), 1);
            Has(plan.Seconds, 2);
        }

        Has(text.Contains("Tokyo", StringComparison.Ordinal), 4);
        Has(text.Contains("tomorrow", StringComparison.Ordinal), 8);
        Has(text.Contains("ahead", StringComparison.Ordinal), 16);
        return parts;
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void S21473_every_part_stands_whole_and_a_larger_card_never_draws_the_time_smaller_nor_says_less(string look, bool twelve, bool seconds, bool city, bool bare)
    {
        var says = Says(twelve, seconds, city);
        var plans = new ClockPlan[79, 79];
        List<string> wrong = [];
        for (var x = 0; x < 79; x++)
        {
            for (var y = 0; y < 79; y++)
            {
                var (width, height) = (20 + (10 * x), 20 + (10 * y));
                plans[x, y] = Lay(look, says, width, height, bare);
                if (Fault(plans[x, y], width, height, bare) is { } fault)
                {
                    wrong.Add($"{width}x{height}: {fault}");
                }
            }
        }

        void Compare(int x, int y, ClockPlan was, ClockPlan now)
        {
            // A dial's side, a sentence's step and a figure's are no one measure: a size is held against its own kind's. A time fitted to its box gives way to a fact that joins.
            var smaller = was.Look == now.Look && now.Size < was.Size && !(bare && Parts(was, says) != Parts(now, says));
            var less = Parts(was, says) & ~Parts(now, says);

            // A dial and a sentence tell what the figures of a card too small for them told; leaves are figures.
            less &= was.Look == now.Look || now.Look == ClockShown.Leaves ? ~0 : ~3;
            if (smaller || less != 0)
            {
                wrong.Add($"{20 + (10 * x)}x{20 + (10 * y)}: {(smaller ? $"{now.Size} after {was.Size}" : $"less by {less}")}");
            }
        }

        for (var x = 0; x < 79; x++)
        {
            for (var y = 0; y < 79; y++)
            {
                if (x > 0)
                {
                    Compare(x, y, plans[x - 1, y], plans[x, y]);
                }

                if (y > 0)
                {
                    Compare(x, y, plans[x, y - 1], plans[x, y]);
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("; ", wrong.Take(14)));
    }

    [Theory]
    [InlineData(260, 80, 68)]
    [InlineData(200, 100, 40)]
    [InlineData(110, 100, 40)]
    [InlineData(60, 60, 14)]
    [InlineData(400, 300, 96)]
    [InlineData(600, 400, 136)]
    [InlineData(800, 200, 136)]
    [InlineData(200, 400, 136)]
    [InlineData(800, 800, 136)]
    public void S21473_the_designs_own_boxes_have_their_step(double width, double height, double step)
        => Assert.Equal(step, Lay("digital", Says(true, false, false), width, height, false).Size);

    [Fact]
    public void S21478_a_dial_alone_stands_in_the_cards_middle()
    {
        List<string> wrong = [];
        for (var width = 20; width <= 800; width += 2)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var plan = Lay("analog", Says(true, false, false), width, height, false);
                if (plan.Dial is { } dial && plan.Lines.Count == 0 && Math.Abs((2 * dial.X) + dial.Side - width) > 1)
                {
                    wrong.Add($"{width}x{height}: {dial.X} + {dial.Side}");
                }
            }
        }

        Assert.True(wrong.Count == 0, string.Join("; ", wrong.Take(14)));
    }

    [Theory]
    [InlineData("digital")]
    [InlineData("analog")]
    public void S21474_a_name_that_is_whole_in_a_card_is_whole_in_every_larger_one(string look)
    {
        var says = Says(true, false, true) with { City = new ClockCity("Kiritimati", ["tomorrow, 13h ahead", "tomorrow"]) };
        var whole = new bool[79, 79];
        List<string> wrong = [];
        for (var x = 0; x < 79; x++)
        {
            for (var y = 0; y < 79; y++)
            {
                var line = Lay(look, says, 20 + (10 * x), 20 + (10 * y), false).Lines.FirstOrDefault(l => l.Part == "city");
                whole[x, y] = line is not null && line.Held >= Wide("Kiritimati", line.Runs[0].Step);
                if (!whole[x, y] && ((x > 0 && whole[x - 1, y]) || (y > 0 && whole[x, y - 1])))
                {
                    wrong.Add($"{20 + (10 * x)}x{20 + (10 * y)}");
                }
            }
        }

        Assert.True(wrong.Count == 0, string.Join("; ", wrong.Take(14)));
    }

    [Fact]
    public void S21474_a_citys_row_has_the_name_at_the_left_inset_and_the_time_at_the_right()
    {
        for (var width = 100; width <= 800; width += 10)
        {
            foreach (var height in new[] { 20.0, 30, 40 })
            {
                var lines = Lay("digital", Says(true, false, true), width, height, false).Lines;
                if (lines.Count == 2 && lines[0].Y < lines[1].Y + lines[1].Height && lines[1].Y < lines[0].Y + lines[0].Height)
                {
                    var side = lines[1].Step.FontSize < 14 ? 4 : 12;
                    Assert.Equal((side, FacePlace.Start), (lines[0].X, lines[0].Place));
                    Assert.Equal((width - side, FacePlace.End), (lines[1].X + lines[1].Width, lines[1].Place));
                }
                else
                {
                    Assert.True(height == 40 || lines.Count > 2, $"{width}x{height}: no row");
                }
            }
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void S21473_a_dial_has_the_time_wherever_there_is_room_and_never_loses_it_again(bool twelve, bool city)
    {
        var says = Says(twelve, false, city);
        ClockPlan At(double w, double h) => Lay("analog", says, w, h, false);
        static bool Told(ClockPlan plan) => plan.Lines.Any(l => l.Part == "time");
        BoxWalk.Contain("the dial", (w, h) => At(w, h) is { Look: ClockShown.Dial } plan && Told(plan) ? ["the time in figures"] : []);
        foreach (var (w, h) in new[] { (180, 60), (180, 80), (200, 120), (240, 160), (300, 200), (400, 400), (800, 800), (120, 240), (150, 300) })
        {
            Assert.True(Told(At(w, h)), $"{w}x{h}");
        }

        foreach (var side in new[] { 400, 800 })
        {
            var plan = At(side, side);
            Assert.True(plan.Lines[0].Y > plan.Dial!.Value.Y + plan.Dial.Value.Side, $"{side}: beside");
        }

        for (var w = 20; w <= 800; w += 10)
        {
            for (var h = 20; h <= 800; h += 10)
            {
                if (At(w, h) is { Dial: { } dial } plan && Told(plan))
                {
                    Assert.True(dial.Side >= 48, $"{w}x{h}: {dial.Side}");
                    foreach (var before in new[] { At(Math.Max(20, w - 10), h), At(w, Math.Max(20, h - 10)) }.Where(Told))
                    {
                        Assert.True(before.Look != ClockShown.Dial || before.Lines[0].Step.FontSize <= plan.Lines[0].Step.FontSize, $"{w}x{h}: figures smaller");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21474_the_day_in_a_city_has_a_line_of_its_own_beside_a_low_dial()
    {
        var says = Says(true, false, true) with { City = new ClockCity("Kiritimati", ["tomorrow, 13h ahead", "tomorrow"]) };
        for (var height = 100; height <= 160; height += 10)
        {
            Assert.Contains(Lay("analog", says, 300, height, false).Lines, l => l.Part == "relation");
        }
    }

    [Fact]
    public void S21481_a_large_figure_stands_on_its_own_baseline()
    {
        // The face's own metrics (Segoe UI Variable: ascent 2210 and descent 514 of 2048) put a line of 267's baseline at 216.6.
        var line = new FaceLine("time", [new("10:42", FamilyType.Fitted(200))], 0, 0, 600, 140, FacePlace.Middle, 500, Figure: true);
        Assert.Equal(-77, line.TextTop);
    }

    /// <summary>[S-21481] The room a face leaves in its box at the nearer pair of edges, by the widest text it is held to and by what is seen of figures.</summary>
    private static double Bare(ClockPlan plan, double width, double height)
    {
        var boxes = plan.Lines.Select(l => (X: FaceRules.Begin(l.X, l.Width, l.Held, l.Place), l.Y, W: l.Held, H: l.Height)).Concat(plan.Leaves.Select(l => (l.X, l.Y, W: l.Width, H: l.Height))).ToList();
        var across = Math.Max(boxes.Min(b => b.X), width - boxes.Max(b => b.X + b.W));
        return Math.Min(across, Math.Max(boxes.Min(b => b.Y), height - boxes.Max(b => b.Y + b.H)) - (plan.Leaves.Count > 0 ? 0 : (FaceRules.Round * plan.Size)));
    }

    [Theory]
    [InlineData("digital")]
    [InlineData("flip")]
    public void S21481_a_transparent_clock_stands_within_4_of_the_nearer_edges_of_its_box(string look)
    {
        List<string> wrong = [];
        for (var i = 0; i < 8; i++)
        {
            var says = Says((i & 1) > 0, (i & 2) > 0, (i & 4) > 0);
            for (var w = 40; w <= 800; w += 10)
            {
                for (var h = 20; h <= 800; h += 10)
                {
                    var room = Bare(Lay(look, says, w, h, true), w, h);
                    if (room > 4)
                    {
                        wrong.Add($"{i} {w}x{h}: {room}");
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("; ", wrong.Take(14)));
    }

    [Theory]
    [InlineData(300, 130)]
    [InlineData(600, 200)]
    [InlineData(800, 300)]
    public void S21481_a_leading_1_stands_at_the_boxs_edge_by_its_own_pixels(double width, double height)
    {
        // A 1 keeps 0.061 of its size beside itself, more than any other digit.
        var line = Lay("digital", Says(true, false, false), width, height, true).Lines[0];
        var ink = FaceRules.Begin(line.X, line.Width, line.Held, line.Place) - line.Reach.Start + (0.061 * line.Step.FontSize);
        Assert.InRange(ink, 0, 4);
    }

    [Fact]
    public void S21481_no_row_of_a_fitted_figures_pixels_is_cut_by_its_box()
    {
        List<string> wrong = [];
        foreach (var says in new[] { Says(true, false, false), Says(false, true, false) })
        {
            for (var w = 40; w <= 800; w += 10)
            {
                for (var h = 20; h <= 400; h += 10)
                {
                    foreach (var line in Lay("digital", says, w, h, true).Lines)
                    {
                        // Round figures reach 0.012 of their size over the capitals and under the baseline; a drawn edge takes up half a DIP more.
                        var (size, foot) = (line.Step.FontSize, line.TextTop + (2210 / 2724.0 * line.Step.LineHeight));
                        if (foot + (0.012 * size) + 0.5 > h || foot - (0.712 * size) < 0)
                        {
                            wrong.Add($"{w}x{h}: {line.Part} on {size}, {foot - (0.712 * size):0.0} to {foot + (0.012 * size):0.0}");
                        }
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("; ", wrong.Take(14)));
    }

    [Fact]
    public void S21473_flips_seconds_never_leave_as_it_grows()
    {
        foreach (var (twelve, city, bare) in new[] { (true, false, false), (true, true, false), (false, false, false), (false, true, false), (true, true, true) })
        {
            BoxWalk.Contain($"{twelve} {city} {bare}", (w, h) => Lay("flip", Says(twelve, true, city), w, h, bare).Seconds ? ["the seconds"] : []);
        }
    }

    [Theory]
    [InlineData(170, 170, 100)]
    [InlineData(200, 200, 120)]
    [InlineData(300, 300, 190)]
    public void S21474_a_city_stands_under_the_dial_in_a_card_about_as_high_as_wide(double width, double height, double least)
    {
        var says = Says(true, false, true) with { City = new ClockCity("Tokyo", ["8h ahead"]) };
        var plan = Lay("analog", says, width, height, false);
        Assert.True(plan.Dial!.Value.Side >= least, $"{plan.Dial.Value.Side}");
        Assert.Equal(["time", "city"], plan.Lines.Select(l => l.Part));
        Assert.Contains("8h ahead", string.Concat(plan.Lines[1].Runs.Select(r => r.Text)), StringComparison.Ordinal);
        Assert.All(plan.Lines, l => Assert.True(l.Y >= plan.Dial.Value.Y + plan.Dial.Value.Side));
        var wide = Lay("analog", says, 300, 120, false);
        Assert.True(wide.Lines[0].X >= wide.Dial!.Value.X + wide.Dial.Value.Side);
    }

    [Theory]
    [InlineData("digital")]
    [InlineData("flip")]
    public void S21473_seconds_that_are_not_drawn_do_not_hold_a_small_time_down(string look)
    {
        // Figures of 28 are the least that seconds stand by, so a smaller time is never held down by them.
        List<string> wrong = [];
        for (var w = 20; w <= 440; w += 10)
        {
            for (var h = 20; h <= 300; h += 10)
            {
                foreach (var city in new[] { false, true })
                {
                    var (on, off) = (Lay(look, Says(true, true, city), w, h, false), Lay(look, Says(true, false, city), w, h, false));
                    if (!on.Seconds && (on.Look != off.Look || on.Size < Math.Min(28, off.Size)))
                    {
                        wrong.Add($"{w}x{h} {city}: {on.Look} {on.Size} for {off.Look} {off.Size}");
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("; ", wrong.Take(14)));
    }

    [Fact]
    public void S21473_the_leaves_come_by_the_card_alone()
    {
        foreach (var (twelve, seconds, city, bare) in new[] { (false, true, false, false), (true, false, true, false), (false, true, true, true), (true, true, true, false) })
        {
            bool Leaves(ClockSays says, double w, double h) => Lay("flip", says, w, h, bare).Look == ClockShown.Leaves;
            BoxWalk.Contain($"{twelve} {seconds} {city} {bare}", (w, h) => Leaves(Says(twelve, seconds, city), w, h) ? ["the leaves"] : []);
            for (var w = 20; w <= 440; w += 10)
            {
                for (var h = 20; h <= 300; h += 10)
                {
                    Assert.True(!Leaves(Says(twelve, false, false), w, h) || Leaves(Says(twelve, seconds, city), w, h), $"{w}x{h} {twelve} {seconds} {city} {bare}");
                }
            }
        }
    }

    [Theory]
    [InlineData("digital")]
    [InlineData("analog")]
    [InlineData("words")]
    [InlineData("flip")]
    public void S21474_a_missing_zone_is_said_whole_in_a_shorter_wording_or_not_at_all(string look)
    {
        string[] wordings = ["Zone not found, local time", "Zone not found", "No zone"];
        var says = Says(true, false, false) with { City = new ClockCity(wordings[0], []) { Shorter = wordings[1..] } };
        foreach (var bare in new[] { false, true })
        {
            // Each wording says what the shorter ones do, and a larger card never has a shorter one.
            IEnumerable<string> Said(double w, double h)
            {
                var lines = Lay(look, says, w, h, bare).Lines.Where(l => l.Part is "city" or "relation").Where(l => l.Runs[0].Text is not ("AM" or "PM")).ToList();
                if (lines.Count == 0)
                {
                    return [];
                }

                var text = string.Join(' ', lines.Select(l => l.Runs[0].Text));
                Assert.Contains(text, wordings);
                Assert.All(lines, l => Assert.True(Wide(l.Runs[0].Text, l.Runs[0].Step) <= l.Width, $"{w}x{h}: {text} cut"));
                return wordings.Skip(Array.IndexOf(wordings, text));
            }

            BoxWalk.Contain($"{look} {bare}", Said);
            Assert.True(Said(60, 60).Any() && Said(110, 100).Any() && Said(260, 80).Any());
        }
    }

    [Fact]
    public void S21473_a_sentence_is_never_cut()
    {
        for (var w = 100; w <= 800; w += 10)
        {
            for (var h = 50; h <= 800; h += 10)
            {
                foreach (var sentence in Day)
                {
                    foreach (var city in new[] { false, true })
                    {
                        var plan = Lay("words", Says(true, false, city) with { Words = new ClockWords(sentence, Day, 1) }, w, h, false);
                        if (plan.Look == ClockShown.Words)
                        {
                            var lines = plan.Lines.Where(l => l.Part != "city" && l.Part != "relation").ToList();
                            Assert.Equal(sentence, string.Join(' ', lines.Select(l => string.Concat(l.Runs.Select(r => r.Text)))));
                            Assert.All(lines, l => Assert.True(Wide(string.Concat(l.Runs.Select(r => r.Text)), l.Step with { SemiBold = true }) <= l.Width + 2, $"{w}x{h}: {string.Concat(l.Runs.Select(r => r.Text))}"));
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S21473_the_am_and_the_seconds_keep_their_step_beside_the_time()
    {
        for (var width = 120; width <= 800; width += 10)
        {
            var line = Lay("digital", Says(true, true, false), width, 100, false).Lines[0];
            var time = line.Runs[0].Step;
            foreach (var run in line.Runs.Skip(1))
            {
                var expected = run.Text.StartsWith(':') ? FamilyType.Regular(time) : FamilyType.BaseOf(time) <= 20 ? FamilyType.Body : FamilyType.Unit(time);
                Assert.True(run.Step == expected || (FamilyType.BaseOf(time) <= 20 && run.Step == FamilyType.Caption), $"{width}: {run.Text} on {run.Step}");
                Assert.Equal(ColourRole.TextSecondary, run.Role);
            }
        }
    }

    [Fact]
    public void S21473_the_step_is_the_widest_times_so_it_stays_as_the_time_runs()
    {
        for (var width = 40; width <= 800; width += 20)
        {
            var one = ClockFace.Digital(Says(true, false, false) with { Hour = "1", Minute = "11" }, width, 120, false, Wide);
            Assert.Equal(Lay("digital", Says(true, false, false), width, 120, false).Size, one.Size);
        }
    }

    [Fact]
    public void S21473_the_sentences_lead_is_quiet_and_its_lines_are_even()
    {
        var plan = Lay("words", Says(true, false, false), 200, 200, false);
        Assert.Equal(ColourRole.TextSecondary, plan.Lines[0].Runs[0].Role);
        Assert.StartsWith("It's", plan.Lines[0].Runs[0].Text, StringComparison.Ordinal);
        Assert.Equal("It's twenty to eleven", string.Join(' ', plan.Lines.Select(l => string.Concat(l.Runs.Select(r => r.Text)))));
    }

    [Fact]
    public void S21474_a_long_name_is_cut_in_the_least_row_before_it_is_left_out()
    {
        foreach (var look in new[] { "digital", "analog", "words", "flip" })
        {
            var lines = Lay(look, Says(true, false, true) with { City = new ClockCity("Kiritimati", ["tomorrow, 13h ahead", "tomorrow"]) }, 80, 20, false).Lines;
            Assert.Equal(["Kiritimati", "10:42"], lines.Select(l => l.Runs[0].Text));
            Assert.InRange(lines[0].Width, 28, Wide("Kiritimati", lines[0].Step));
        }
    }

    [Fact]
    public void S21474_a_city_is_named_from_60_by_60_and_from_80_by_20_on()
    {
        foreach (var look in new[] { "digital", "analog", "flip", "words" })
        {
            for (var width = 60; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    if ((width >= 80 && (height < 30 || height >= 50)) || height >= 60)
                    {
                        Assert.True((Parts(Lay(look, Says(true, false, true), width, height, false), Says(true, false, true)) & 4) > 0, $"{look} {width}x{height}");
                    }
                }
            }
        }
    }
}
