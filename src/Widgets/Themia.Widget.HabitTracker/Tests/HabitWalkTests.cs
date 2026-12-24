using Themia.Core.Habits;
using Themia.Core.Tests;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.HabitTracker.Tests;

/// <summary>[S-21950] What the habit tracker draws, over every box: nothing a smaller box says leaves, nothing leaves the card.</summary>
public sealed class HabitWalkTests
{
    /// <summary>The habits' names on Body: the sample's, the open ones first; ten of them; one longer than most cards.</summary>
    private static readonly double[] Sample = [44, 104, 76, 88, 48], Ten = [88, 104, 132, 48, 60, 32, 84, 76, 44, 104], Longest = [380, 44];

    private static readonly HabitTexts Short = new(82, 122, 37, 32), Long = new(110, 214, 72, 74);

    public static TheoryData<string, int, bool, bool> Cards() => new()
    {
        { "sample", 2, false, false }, { "sample", 0, false, false }, { "sample", 5, false, false }, { "sample", 2, true, false }, { "sample", 2, false, true },
        { "long", 2, false, false }, { "ten", 0, false, false }, { "ten", 2, true, true },
    };

    private static double[] Names(string list) => list switch { "ten" => Ten, "long" => Longest, _ => Sample };

    private static HabitCardPlan At(double width, double height, string list, int open, bool bare, bool longer)
        => HabitForms.Plan(width, height, Names(list), open, 28 + Names(list).Take(open).Sum(n => (n * 0.86) + 6), longer ? Long : Short, writable: true, bare);

    [Theory]
    [MemberData(nameof(Cards))]
    public void S21950_a_box_that_holds_another_never_says_less(string list, int open, bool bare, bool longer)
        => BoxWalk.Contain($"{list}, {open} open, bare {bare}, long {longer}", (width, height) =>
        {
            var count = Names(list).Length;
            var form = HabitForms.Of(width, height);
            if (form == HabitForm.List)
            {
                var columns = HabitColumns.Of(width, true, true, longer ? 110 : 51, true);
                var plan = HabitListPlan.Of(height - 30, height, count, 30, columns.Dots > 0, writable: true);
                (string Fact, bool Said)[] facts =
                [
                    ("the subject", true), ("the span", true), ("the run", columns.Run > 0), ("the best run", columns.Best > 0), ("the month", columns.Month > 0), ("the year", columns.Year > 0),
                    ("the titles", plan.Titles > 0), ("the add row", plan.Add),
                ];

                // Every habit is in the list, a scroll away: it names them all.
                return [.. facts.Where(f => f.Said).Select(f => f.Fact), .. Habits(open), .. Enumerable.Range(1, columns.Dots).Select(d => $"dot {d}")];
            }

            var small = At(width, height, list, open, bare, longer);
            List<string> said = [];
            if (small.Head.Says >= HabitSays.Named || small.Head.Subject.Width > 0)
            {
                said.Add("the subject");
            }

            if (small.Head.Says == HabitSays.Phrase || small.Head.Span.Width > 0)
            {
                said.Add("the span");
            }

            if (small.Add.Width > 0)
            {
                said.Add("the add row");
            }

            return [.. said, .. Habits(small.Left.Width > 0 ? open : Math.Min(open, small.Rows.Count))];
        });

    private static IEnumerable<string> Habits(int count) => Enumerable.Range(1, Math.Max(0, count)).Select(h => $"open habit {h}");

    [Theory]
    [MemberData(nameof(Cards))]
    public void S21950_nothing_leaves_the_card_or_lies_on_another_part(string list, int open, bool bare, bool longer)
    {
        for (var width = 20; width <= 1000; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                if (HabitForms.Of(width, height) == HabitForm.List)
                {
                    continue;
                }

                var plan = At(width, height, list, open, bare, longer);
                var shown = new[] { plan.Head.Subject, plan.Head.Figure, plan.Head.Span, plan.Left, plan.Add }.Concat(plan.Rows).Where(b => b.Width > 0 && b.Height > 0).ToList();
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

    [Fact]
    public void S21950_a_wide_low_card_names_as_many_open_habits_as_stand_whole()
    {
        Assert.Equal(2, At(300, 60, "sample", 2, false, false).Rows.Count);
        Assert.Equal(6, At(800, 60, "ten", 7, false, false).Rows.Count);
        Assert.Single(At(190, 60, "long", 2, false, false).Rows);
    }

    /// <summary>[S-21952] From 110 to 300 wide "Add a habit" stands wherever its 30 are free under the habits, or under five of a longer list.</summary>
    [Fact]
    public void S21952_add_a_habit_stands_wherever_its_height_is_free()
    {
        foreach (var (list, open) in new[] { ("sample", 2), ("ten", 0), ("long", 1) })
        {
            var least = Math.Min(5, Names(list).Length);
            for (var width = 110; width <= 300; width += 10)
            {
                for (var height = 100; height <= 500; height += 2)
                {
                    var listed = HabitForms.Of(width, height) == HabitForm.List;
                    var small = At(width, height, list, open, bare: false, longer: false);
                    var add = listed ? HabitListPlan.Of(height - 30, height, Names(list).Length, 30, width == 300, writable: true).Add : small.Add.Height > 0;
                    var free = listed ? height - 30 - (least * 30) : height - (HabitLines.Over(width, Short) - 2) - (least * 32);
                    Assert.True(add == free >= 30, $"{list} in {width}x{height}: {free} free");
                }
            }
        }

        Assert.Equal(0, HabitForms.Plan(150, 400, Sample, 2, 100, Short, writable: false).Add.Height);
    }

    [Fact]
    public void S21952_add_a_habit_stands_in_a_wider_card_too()
    {
        foreach (var count in new[] { 1, 5, 10 })
        {
            for (var height = 90; height <= 800; height += 10)
            {
                var narrow = HabitListPlan.Of(height - 30, height, count, 30, titled: false, writable: true);
                var wide = HabitListPlan.Of(height - 30, height, count, 30, titled: true, writable: true);
                Assert.Equal(narrow.Add, wide.Add);
            }
        }

        Assert.Equal((20.0, true, true), (HabitListPlan.Of(200, 230, 5, 30, true, true).Titles, HabitListPlan.Of(200, 230, 5, 30, true, true).Add, HabitListPlan.Of(200, 230, 5, 30, true, true).All));
    }
}
