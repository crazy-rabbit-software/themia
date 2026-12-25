using Themia.Core.Widgets;
using Themia.Sdk.Faces;
using Themia.Sdk.Kit;
using Xunit;
using ClockFace = Themia.Sdk.Faces.ClockFace;

namespace Themia.Core.Tests;

/// <summary>[S-21473] [S-21474] The clock's faces in the boxes that show one rule each; <see cref="ClockBoxTests"/> walks all of them.</summary>
public sealed class ClockPlanTests
{
    private static readonly string[] Day = ["It's twelve o'clock", "It's twenty-five past eleven", "It's quarter to one", "It's twenty to eleven", "It's half past two"];

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> Ems = new();

    /// <summary>Segoe UI Variable's own widths, near enough: the table of <see cref="HeroFit"/> is the widest of them over every weight. As on the screen, a space at a text's end counts nothing.</summary>
    internal static double Wide(string text, TypeStep step) => Math.Ceiling(0.95 * Ems.GetOrAdd(text.TrimEnd(), HeroFit.Ems) * step.FontSize);

    internal static ClockSays Says(bool twelve, bool seconds, bool city) => new(
        "10", "42", seconds ? "18" : null, twelve ? "AM" : null, twelve ? "PM" : null, "88",
        city ? new ClockCity("Tokyo", ["tomorrow, 8h ahead", "tomorrow"]) : null,
        new ClockWords("It's twenty to eleven", Day, 1));

    internal static ClockPlan Lay(string look, ClockSays says, double width, double height, bool bare) => look switch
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

    [Fact]
    public void S21473_a_sentence_is_never_cut()
    {
        // Every cell to 300, every fourth above, the heights of the next width in another phase (BoxSides).
        foreach (var w in BoxSides.Of(0).Where(w => w >= 100))
        {
            foreach (var h in BoxSides.Of(w / 10).Where(h => h >= 50))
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

}
