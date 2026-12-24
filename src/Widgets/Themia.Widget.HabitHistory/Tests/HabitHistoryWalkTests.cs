using Themia.Core.Habits;
using Themia.Core.Tests;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.HabitHistory.Tests;

/// <summary>[S-21940] What the habit history draws, over every box: nothing a smaller box says leaves, nothing leaves the card.</summary>
public sealed class HabitHistoryWalkTests
{
    /// <summary>The widest wordings in English, and in a language of long words.</summary>
    private static readonly HistoryTexts Short = new(new HabitTexts(84, 146, 37, 42), 108, 131);

    private static readonly HistoryTexts Long = new(new HabitTexts(118, 236, 72, 78), 150, 190);

    public static TheoryData<bool, int, int, bool, bool, bool, bool> Cards()
    {
        var cards = new TheoryData<bool, int, int, bool, bool, bool, bool>();
        foreach (var perHabit in new[] { false, true })
        {
            foreach (var (habits, held) in new[] { (5, 53), (12, 53), (3, 1), (5, 6), (1, 53) })
            {
                cards.Add(perHabit, habits, held, true, false, true, false);
            }

            cards.Add(perHabit, 5, 53, false, false, true, false);
            cards.Add(perHabit, 5, 53, true, true, true, false);
            cards.Add(perHabit, 5, 53, true, false, false, false);
            cards.Add(perHabit, 5, 53, true, false, true, true);
            cards.Add(perHabit, 12, 53, true, true, false, true);
        }

        return cards;
    }

    private static HabitHistoryPlan At(double width, double height, bool perHabit, int habits, int held, bool dated, bool bare, bool barred, bool longer)
        => HabitHistoryLayout.Plan(width, height, barred && width >= 220 && height >= 170 ? 30 : 0, perHabit, habits, held, Math.Min(held * 7, 30), dated, longer ? Long : Short, bare);

    [Theory]
    [MemberData(nameof(Cards))]
    public void S21940_a_box_that_holds_another_never_says_less(bool perHabit, int habits, int held, bool dated, bool bare, bool barred, bool longer)
        => BoxWalk.Contain($"per habit {perHabit}, {habits} habits, {held} weeks, dated {dated}, bare {bare}, bar {barred}, long {longer}", (width, height) =>
        {
            var plan = At(width, height, perHabit, habits, held, dated, bare, barred, longer);
            var head = plan.Head;
            var weeks = plan.Blocks.Count > 0 ? plan.Blocks[0].Weeks : plan.Weeks;
            (string Fact, bool Said)[] facts =
            [
                ("the subject", head is null || head.Value.Says >= HabitSays.Named || head.Value.Subject.Width > 0),
                ("the span", head is null || head.Value.Says == HabitSays.Phrase || head.Value.Span.Width > 0),
                ("the months", weeks.Months),
                ("the weekdays", weeks.Letters > 0),
                ("the legend", plan.Legend.Width > 0),
                ("the legend's words", plan.Worded),
                ("the least", plan.Least.Width > 0 || plan.Shown > 0),
                ("the columns", plan.Columns),
            ];
            return
            [
                .. facts.Where(f => f.Said).Select(f => f.Fact),
                .. Enumerable.Range(1, Math.Max(plan.Bars.Count, weeks.Weeks * 7)).Where(d => d <= 5 || d % 7 == 0).Select(d => $"day {d}"),
                .. Enumerable.Range(1, plan.Shown).Select(h => $"row {h}"),
                .. Enumerable.Range(1, plan.Blocks.Count).Select(h => $"habit {h}"),
                .. Enumerable.Range(1, plan.Blocks.Count(b => b.Weeks.Weeks > 0)).Select(h => $"weeks of habit {h}"),
            ];
        });

    [Theory]
    [MemberData(nameof(Cards))]
    public void S21940_nothing_leaves_the_card_or_lies_on_another_part(bool perHabit, int habits, int held, bool dated, bool bare, bool barred, bool longer)
    {
        for (var width = 20; width <= 1200; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var plan = At(width, height, perHabit, habits, held, dated, bare, barred, longer);
                var band = plan.Head is null ? new GraphBox(0, 0, width, 30) : default;
                var end = bare ? HabitHistoryLayout.RingPast + 12 : 0;
                GraphBox Grid(HabitWeeks weeks) => new(weeks.X, weeks.Y, weeks.Width + end, weeks.Weeks > 0 ? weeks.Height : 0);
                List<GraphBox> parts =
                [
                    band, plan.Head?.Subject ?? default, plan.Head?.Figure ?? default, plan.Head?.Span ?? default, plan.Bars.Box, Grid(plan.Weeks), plan.Legend, plan.Least, plan.Columns ? new(plan.Rows.X, plan.Titles, 0, 16) : default, plan.Rows, plan.More,
                ];
                foreach (var block in plan.Blocks)
                {
                    parts.Add(new(12, block.Line, width - 24, 24));
                    parts.Add(Grid(block.Weeks));
                }

                var shown = parts.Where(b => b.Width > 0 && b.Height > 0).ToList();
                Assert.NotEmpty(shown);
                for (var i = 0; i < shown.Count; i++)
                {
                    var a = shown[i];
                    Assert.True(a.X >= 0 && a.Y >= 0 && a.X + a.Width <= width && a.Y + a.Height <= height, $"{plan.Form} {a} in {width}x{height}");
                    for (var j = i + 1; j < shown.Count; j++)
                    {
                        var b = shown[j];
                        Assert.True(a.X + a.Width <= b.X || b.X + b.Width <= a.X || a.Y + a.Height <= b.Y || b.Y + b.Height <= a.Y, $"{plan.Form} {a} on {b} in {width}x{height}");
                    }
                }
            }
        }
    }

    /// <summary>[S-21943] A card that has not every habit says so: a cut row, or how many more there are.</summary>
    [Fact]
    public void S21943_habits_left_out_are_counted()
    {
        for (var width = 100; width <= 800; width += 10)
        {
            for (var height = 100; height <= 800; height += 10)
            {
                var plan = At(width, height, true, 5, 53, true, false, true, false);
                Assert.True(plan.Form != HabitHistoryForm.Habits || plan.Blocks.Count == 5 || plan.More.Width > 0, $"{width}x{height}");
            }
        }
    }

    /// <summary>[S-21942] A list longer than its card runs to the card's foot, which cuts its last row: it never ends on a whole one in silence.</summary>
    [Fact]
    public void S21942_a_list_longer_than_its_card_is_cut_by_the_foot()
    {
        for (var width = 100; width <= 1200; width += 10)
        {
            for (var height = 100; height <= 800; height += 10)
            {
                var plan = At(width, height, false, 12, 53, true, false, true, false);
                Assert.True(plan.Shown == 0 || (plan.Shown >= 12 && plan.Rows.Height >= 12 * plan.Pitch) || plan.Rows.Y + plan.Rows.Height == height, $"{width}x{height}");
            }
        }
    }

    /// <summary>[S-21942] The room a year of weeks leaves at its right is the habits', or larger squares'.</summary>
    [Theory]
    [InlineData(800, 200)]
    [InlineData(900, 230)]
    [InlineData(1200, 200)]
    [InlineData(1200, 300)]
    public void S21942_a_wide_low_card_has_no_empty_half(double width, double height)
    {
        var plan = At(width, height, false, 5, 53, true, false, true, false);
        Assert.True(plan.Rows.X > plan.Weeks.X + plan.Weeks.Width && plan.Rows.X + plan.Rows.Width == width, $"{plan}");
        Assert.True(plan.Shown >= 4);
        Assert.Equal(width >= 1200 && height >= 210, plan.Columns);
    }

    /// <summary>[S-21941] The weekdays stand beside their squares, never across an empty card from them.</summary>
    [Fact]
    public void S21941_the_letters_stand_beside_the_squares()
    {
        foreach (var perHabit in new[] { false, true })
        {
            for (var width = 100; width <= 1200; width += 10)
            {
                var plan = At(width, 600, perHabit, 5, 53, dated: true, bare: false, barred: true, longer: false);
                var weeks = perHabit ? plan.Blocks[0].Weeks : plan.Weeks;
                Assert.True(weeks.X - weeks.Letters < 16 + weeks.Step, $"{width}: {weeks}");
            }
        }
    }

    [Fact]
    public void S21943_the_squares_per_habit_grow_where_every_habits_year_still_stands()
    {
        Assert.Equal(8, At(800, 400, true, 5, 53, true, false, true, false).Blocks[0].Weeks.Cell);
        var large = At(800, 800, true, 5, 53, true, false, true, false).Blocks;
        Assert.True(large.All(b => b.Weeks is { Cell: > 8, Weeks: 53 }));
    }

    [Fact]
    public void S21941_a_young_list_begins_at_the_letters_and_a_year_ends_on_the_inset()
    {
        var young = At(300, 200, false, 3, 1, true, false, true, false).Weeks;
        Assert.Equal((28.0, 1), (young.X, young.Weeks));
        var year = At(300, 200, false, 3, 53, true, false, true, false).Weeks;
        Assert.Equal(288, year.X + year.Width);
    }

    [Fact]
    public void S21943_every_habit_is_named_before_a_second_one_has_its_weeks()
    {
        var natural = At(300, 330, true, 5, 53, true, false, true, false);
        Assert.Equal((5, 2, 0.0), (natural.Blocks.Count, natural.Blocks.Count(b => b.Weeks.Weeks > 0), natural.More.Width));
        var low = At(300, 230, true, 5, 53, true, false, true, false);
        Assert.True(low.Blocks.Count < 5 && low.More.Width > 0);
    }

    [Fact]
    public void S21941_the_squares_grow_only_where_a_year_and_every_habit_still_stand()
    {
        Assert.Equal(8, At(300, 200, false, 5, 53, true, false, true, false).Weeks.Cell);
        Assert.Equal(8, At(700, 200, false, 5, 53, true, false, true, false).Weeks.Cell);
        Assert.Equal((10, 53), (At(700, 500, false, 5, 53, true, false, true, false).Weeks.Cell, At(700, 500, false, 5, 53, true, false, true, false).Weeks.Weeks));
    }
}
