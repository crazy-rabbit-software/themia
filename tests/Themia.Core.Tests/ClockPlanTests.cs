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

    /// <summary>Segoe UI Variable's own widths, near enough: the table of <see cref="HeroFit"/> is the widest of them over every weight.</summary>
    private static double Wide(string text, TypeStep step) => Math.Ceiling(0.95 * Ems.GetOrAdd(text, HeroFit.Ems) * step.FontSize);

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

    [Theory]
    [MemberData(nameof(Every))]
    public void S21473_every_part_stands_whole_in_the_card_and_none_over_another(string look, bool twelve, bool seconds, bool city, bool bare)
    {
        var says = Says(twelve, seconds, city);
        List<string> wrong = [];
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                if (Fault(Lay(look, says, width, height, bare), width, height, bare) is { } fault)
                {
                    wrong.Add($"{width}x{height}: {fault}");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("; ", wrong.Take(12)));
    }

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
        if (plan.Look == ClockShown.Figures)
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
    public void S21473_a_larger_card_never_draws_the_time_smaller_and_never_says_less(string look, bool twelve, bool seconds, bool city, bool bare)
    {
        var says = Says(twelve, seconds, city);
        var plans = new ClockPlan[79, 79];
        for (var x = 0; x < 79; x++)
        {
            for (var y = 0; y < 79; y++)
            {
                plans[x, y] = Lay(look, says, 20 + (10 * x), 20 + (10 * y), bare);
            }
        }

        List<string> wrong = [];
        void Compare(int x, int y, ClockPlan was, ClockPlan now)
        {
            // A dial's side, a sentence's step and a figure's are no one measure: a size is held against its own kind's.
            var smaller = was.Look == now.Look && now.Size < was.Size;
            var less = Parts(was, says) & ~Parts(now, says);

            // A dial tells what the figures of a card too small for it told.
            less &= was.Look == now.Look ? ~0 : ~3;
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
    public void S21474_a_citys_row_is_one_block_in_the_middle_never_a_gap_between_its_ends()
    {
        for (var width = 100; width <= 800; width += 10)
        {
            var lines = Lay("digital", Says(true, false, true), width, 20, false).Lines;
            Assert.Equal(2, lines.Count);
            Assert.InRange(lines[1].X - (lines[0].X + lines[0].Width), 0, 16);
            Assert.InRange(lines[0].X - (width - (lines[1].X + lines[1].Width)), -1, 1);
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
