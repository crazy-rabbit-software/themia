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

    /// <summary>A habit's height in the list.</summary>
    private const double Row = 30;

    private static readonly HabitTexts Short = new(82, 122, 37, 32), Long = new(110, 214, 72, 74);

    public static TheoryData<string, int, bool, bool> Cards() => new()
    {
        { "sample", 2, false, false }, { "sample", 0, false, false }, { "sample", 5, false, false }, { "sample", 2, true, false }, { "sample", 2, false, true },
        { "long", 2, false, false }, { "ten", 0, false, false }, { "ten", 2, true, true },
    };

    private static double[] Names(string list) => list switch { "ten" => Ten, "long" => Longest, _ => Sample };

    private static HabitCardPlan At(double width, double height, string list, int open, bool bare, bool longer)
        => HabitForms.Plan(width, height, Names(list), open, 28 + Names(list).Take(open).Sum(n => (n * 0.86) + 6), longer ? Long : Short, writable: true, Row, bare);

    [Theory]
    [MemberData(nameof(Cards))]
    public void S21950_a_box_that_holds_another_never_says_less(string list, int open, bool bare, bool longer)
        => BoxWalk.Contain($"{list}, {open} open, bare {bare}, long {longer}", (width, height) =>
        {
            var count = Names(list).Length;
            var form = HabitForms.Of(width, height, count, Row);
            if (form == HabitForm.List)
            {
                var (plan, columns) = List(width, height, list, longer ? 110 : 51);
                (string Fact, bool Said)[] facts =
                [
                    ("the subject", true), ("the span", true), ("the run", columns.Run > 0), ("the best run", columns.Best > 0), ("the month", columns.Month > 0), ("the year", columns.Year > 0),
                    ("the titles", plan.Titles > 0), ("the add row", plan.Add),
                ];

                // Every habit is in the list, a scroll away: it names them all.
                return [.. facts.Where(f => f.Said).Select(f => f.Fact), .. Habits(open), .. Rows(Math.Min(count, Seen(height, plan))), .. Enumerable.Range(1, columns.Dots).Select(d => $"dot {d}")];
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

            return [.. said, .. Habits(small.Left.Width > 0 ? open : Math.Min(open, small.Rows.Count)), .. Rows(small.Left.Width > 0 ? open : small.Rows.Count)];
        });

    /// <summary>The list as the view plans it.</summary>
    private static (HabitListPlan Plan, HabitColumns Columns) List(double width, double height, string list, double run)
    {
        var columns = HabitColumns.Of(width, true, true, run, true, Names(list).Max());
        var plan = HabitListPlan.Of(height - 30, height, Names(list).Length, Row, columns.WantTitles, writable: true);
        return (plan, plan.Titles > 0 ? columns : columns.Untitled());
    }

    /// <summary>How many rows of the list are in sight, the last one from half of it on.</summary>
    private static int Seen(double height, HabitListPlan plan) => (int)Math.Floor(((height - 30 - plan.Titles - (plan.Add ? 30 : 0)) / Row) + 0.5);

    private static IEnumerable<string> Rows(int count) => Enumerable.Range(1, Math.Max(0, count)).Select(h => $"row {h}");

    /// <summary>[S-21951] In a wider card no name says less than it did, in English and in a language with a long word for the run.</summary>
    [Theory]
    [InlineData(100, 51)] // "Walk 8000 steps"
    [InlineData(132, 51)] // "No phone after 22:00"
    [InlineData(100, 80)]
    [InlineData(132, 80)]
    public void S21951_a_wider_card_never_cuts_a_name_a_narrower_one_had_whole(double name, double run)
    {
        foreach (var height in new[] { 130, 200, 300 })
        {
            var (before, was) = (0.0, 0);
            for (var width = 100; width <= 800; width += 10)
            {
                double shown;
                if (HabitForms.Of(width, height, 5, Row) == HabitForm.List)
                {
                    var columns = HabitColumns.Of(width, true, true, run, true, name);
                    shown = Math.Min(name, width - HabitColumns.NameAt - 12 - (columns.Width > 0 ? columns.Width + 12 : 0));
                }
                else
                {
                    var plan = HabitForms.Plan(width, height, [name, 44, 76, 88, 48], 2, 400, Short, writable: true, Row);
                    var lines = plan.Form == HabitForm.Tile ? 2 / 0.857 : 1;
                    shown = Math.Min(name, (plan.Rows[0].Width - HabitColumns.NameAt - 12) * lines);
                }

                Assert.True(shown >= before, $"{width}x{height}: {shown} of {name}, {before} at {was}");
                (before, was) = (shown, width);
            }

            Assert.Equal(name, before);
        }
    }

    /// <summary>[S-21952] A figure without its word has its column's title over it, in every card.</summary>
    [Fact]
    public void S21952_no_figure_stands_without_its_word_or_a_title()
    {
        foreach (var list in new[] { "sample", "ten", "long" })
        {
            for (var width = 180; width <= 1200; width += 10)
            {
                for (var height = 90; height <= 800; height += 10)
                {
                    var (plan, columns) = List(width, height, list, 51);
                    Assert.True(plan.Titles > 0 || columns is { Best: 0, Month: 0, Year: 0 }, $"{list} in {width}x{height}");
                }
            }
        }

        // The first height with the titles is the one where every row of the lower card stands under them.
        Assert.Equal((0.0, 5), (List(400, 220, "sample", 51).Plan.Titles, Seen(220, List(400, 220, "sample", 51).Plan)));
        Assert.Equal((20.0, 5), (List(400, 230, "sample", 51).Plan.Titles, Seen(230, List(400, 230, "sample", 51).Plan)));
    }

    /// <summary>[S-21950] A higher card never names fewer habits: the ones beside each other stand until the list has as many.</summary>
    [Theory]
    [InlineData(370, 3)]
    [InlineData(600, 5)]
    public void S21950_a_higher_card_names_as_many_habits_as_the_lower_one(double width, int named)
    {
        Assert.Equal(named, At(width, 80, "sample", 2, false, false).Rows.Count);
        for (var height = 90; height < 180; height += 10)
        {
            Assert.True(At(width, height, "sample", 2, false, false).Rows.Count >= named, $"{height}");
        }

        Assert.Equal(5, At(300, 130, "sample", 2, false, false).Rows.Count);
        Assert.Equal(HabitForm.List, HabitForms.Of(width, 180, 5, Row));
        Assert.Equal(HabitForm.List, HabitForms.Of(width, 90, 2, Row));
    }

    private static IEnumerable<string> Habits(int count) => Enumerable.Range(1, Math.Max(0, count)).Select(h => $"open habit {h}");

    [Theory]
    [MemberData(nameof(Cards))]
    public void S21950_nothing_leaves_the_card_or_lies_on_another_part(string list, int open, bool bare, bool longer)
    {
        for (var width = 20; width <= 1000; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                if (HabitForms.Of(width, height, Names(list).Length, Row) == HabitForm.List)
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
        Assert.Equal(HabitForms.Most, At(800, 60, "ten", 7, false, false).Rows.Count);
        Assert.Single(At(190, 60, "long", 2, false, false).Rows);
    }

    /// <summary>[S-21952] From 110 to 300 wide "Add a habit" stands wherever its 30 are free under the habits, or under as many of a longer list as a lower card showed.</summary>
    [Fact]
    public void S21952_add_a_habit_stands_wherever_its_height_is_free()
    {
        foreach (var (list, open) in new[] { ("sample", 2), ("ten", 0), ("long", 1) })
        {
            var count = Names(list).Length;
            for (var width = 110; width <= 300; width += 10)
            {
                for (var height = 100; height <= 500; height += 2)
                {
                    var listed = HabitForms.Of(width, height, count, Row) == HabitForm.List;
                    var small = At(width, height, list, open, bare: false, longer: false);
                    var add = listed ? HabitListPlan.Of(height - 30, height, Names(list).Length, 30, width == 300, writable: true).Add : small.Add.Height > 0;
                    var over = HabitLines.Over(width, Short);
                    var free = listed ? height - 30 - (Math.Min(5.5, count) * Row) : height - (over > 30 ? over + 2 : over - 2) - (Math.Min(6, count) * 32);
                    if (HabitForms.Of(width, height, count, Row) == HabitForm.Strip)
                    {
                        continue;
                    }

                    Assert.True(add == free >= 30, $"{list} in {width}x{height}: {free} free");
                }
            }
        }

        Assert.Equal(0, HabitForms.Plan(150, 400, Sample, 2, 100, Short, writable: false, Row).Add.Height);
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
