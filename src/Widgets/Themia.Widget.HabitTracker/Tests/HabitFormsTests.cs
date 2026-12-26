using System.Text.Json;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.HabitTracker.Tests;

/// <summary>[S-22680]..[S-22682] The habit tracker's styles, its rows' ends and its large checks; the order its habits stand in.</summary>
public sealed class HabitFormsTests
{
    private static readonly HabitCadence Daily = new(HabitPeriod.Daily);
    private static readonly HabitBucket Today = HabitPeriods.At(new DateTimeOffset(2026, 10, 14, 12, 0, 0, TimeSpan.Zero), Daily, TimeZoneInfo.Utc);

    private static Habit Habit(string id, params IEnumerable<int> ago)
        => new(id, id, [.. ago.Select(d => HabitPeriods.At(Today.Start.AddDays(-d).AddHours(12), Daily, TimeZoneInfo.Utc).Key)]);

    private static HabitRecord Record(params Habit[] habits) => HabitRecord.Of(habits, Today, Daily, TimeZoneInfo.Utc);

    [Fact]
    public void S22680_the_style_is_stored_by_name_and_copied()
    {
        var json = JsonSerializer.Serialize<WidgetConfig>(new HabitTrackerConfig { Style = HabitTrackerStyle.Checks }, StateJson.WidgetConfig);
        var back = Assert.IsType<HabitTrackerConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        Assert.Equal((HabitTrackerStyle.Checks, HabitTrackerStyle.List), (((HabitTrackerConfig)back.Clone()).Style, new HabitTrackerConfig().Style));
        Assert.Contains("\"checks\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void S22680_how_many_are_done_and_its_widest()
    {
        var record = Record([.. Enumerable.Range(0, 12).Select(i => Habit($"h{i}", i < 7 ? [0] : []))]);
        Assert.Equal(("7/12", "12/12"), (HabitSpec.Count(record, Locale.En), HabitSpec.Count(record, Locale.En, most: true)));
    }

    [Fact]
    public void S22681_a_narrow_row_is_its_name_alone()
    {
        Assert.Equal((HabitRowEnd.Week, HabitRowEnd.Run), (HabitListPlan.End(HabitRowEnd.Week, 240), HabitListPlan.End(HabitRowEnd.Run, 300)));
        Assert.Equal(HabitRowEnd.None, HabitListPlan.End(HabitRowEnd.Week, 239));
    }

    [Fact]
    public void S22681_the_add_row_never_takes_a_habits_place()
    {
        Assert.Equal(new HabitListPlan(Add: true, All: true), HabitListPlan.Of(180, 5, 30, writable: true));
        Assert.Equal(new HabitListPlan(Add: false, All: true), HabitListPlan.Of(150, 5, 30, writable: true));
        Assert.Equal(new HabitListPlan(Add: false, All: false), HabitListPlan.Of(120, 5, 30, writable: true));
        Assert.False(HabitListPlan.Of(400, 5, 30, writable: false).Add);

        // In a long list once five and a half stand over it.
        Assert.Equal((true, false), (HabitListPlan.Of(195, 12, 30, writable: true).Add, HabitListPlan.Of(190, 12, 30, writable: true).Add));
    }

    [Fact]
    public void S22682_the_checks_stand_side_by_side_in_a_wide_card_with_their_names()
    {
        var plan = HabitCheckPlan.Of(300, 96, 5);
        Assert.True(plan.Named);
        Assert.Equal(5, plan.Cells.Count);
        Assert.Single(plan.Cells.Select(c => c.Y).Distinct());
        Assert.False(HabitCheckPlan.Of(70, 70, 5).Named);
    }

    /// <summary>The owner's five habits in a card of three across: the second line began in the middle.</summary>
    [Fact]
    public void S22682_a_last_line_with_fewer_begins_under_the_first_check()
    {
        var cells = HabitCheckPlan.Of(300, 200, 5).Cells;
        Assert.Equal(3, cells.Count(c => c.Y == cells[0].Y));
        Assert.Equal((cells[0].X, cells[1].X), (cells[3].X, cells[4].X));
    }

    [Fact]
    public void S22682_every_check_stands_whole_and_never_smaller_than_a_rows()
    {
        foreach (var count in Enumerable.Range(1, 24))
        {
            foreach (var width in new[] { 40.0, 60, 99, 100, 150, 240, 300, 500, 900 })
            {
                foreach (var height in new[] { 30.0, 40, 60, 96, 150, 260, 500 })
                {
                    var plan = HabitCheckPlan.Of(width, height, count);
                    var at = $"{count} in {width}x{height}: {plan.Side}, {plan.Cells.Count}";
                    Assert.True(plan.Cells.Count > 0 && plan.Side >= 14, at);
                    Assert.All(plan.Cells, c => Assert.True(c.X >= -0.01 && c.Y >= -0.01 && c.X + c.Width <= width + 0.01 && c.Y + c.Height <= height + 0.01, at));
                    Assert.All(plan.Cells, c => Assert.True(plan.Side <= c.Width + 0.01 && plan.Side <= c.Height + 0.01, at));
                }
            }
        }
    }

    /// <summary>Owner, 2026-12-26: "the habits shown in the grid should have proper spacing like other widgets in grid": a name touched the check under it.</summary>
    [Fact]
    public void S22684_named_checks_keep_their_distance_across_and_down()
    {
        foreach (var (width, height, count) in new[] { (290.0, 170.0, 5), (300, 200, 5), (420, 330, 9), (190, 260, 6) })
        {
            var plan = HabitCheckPlan.Of(width, height, count);
            Assert.True(plan.Named, $"{width}x{height}");
            var name = Math.Ceiling(FamilyType.Caption.LineHeight) + FamilySpace.S1;
            Assert.All(plan.Cells, c => Assert.True(plan.Side + name <= c.Height + 0.01, $"{width}x{height}: a check and its name are taller than their cell"));
            var (rows, columns) = (plan.Cells.Select(c => c.Y).Distinct().Order().ToList(), plan.Cells.Select(c => c.X).Distinct().Order().ToList());
            Assert.True(rows.Count > 1 && columns.Count > 1, $"{width}x{height}: no grid");
            Assert.All(rows.Zip(rows.Skip(1)), r => Assert.Equal(HabitCheckPlan.Down, r.Second - r.First - plan.Cells[0].Height, 3));
            Assert.All(columns.Zip(columns.Skip(1)), c => Assert.Equal(HabitCheckPlan.Across, c.Second - c.First - plan.Cells[0].Width, 3));
        }
    }

    [Fact]
    public void S22682_a_name_stands_whole_or_as_its_first_word()
    {
        static double Wide(string text) => text.Length * 6;
        Assert.Equal("Drink water", HabitCheckPlan.Short("Drink water", 66, Wide));
        Assert.Equal("Drink", HabitCheckPlan.Short("Drink water", 65, Wide));
    }

    [Fact]
    public void S21952_the_open_habits_stand_first_where_not_all_do()
    {
        Habit[] habits = [Habit("a", 0), Habit("b"), Habit("c", 0), Habit("d")];
        Assert.Equal(["b", "d", "a", "c"], HabitOrder.Of(habits, Today, openFirst: true).Select(h => h.Id));
        Assert.Equal(["a", "b", "c", "d"], HabitOrder.Of(habits, Today, openFirst: false).Select(h => h.Id));
    }

    [Theory]
    [InlineData("b,d,a,c", "d,b,a,c", "a,c,d,b")] // b and d change places: b stands right after d
    [InlineData("b,d,a,c", "b,d,c,a", "b,c,a,d")] // a under c
    [InlineData("a,b,c,d", "b,c,a,d", "b,c,a,d")] // the list's own order shown: what is seen is what is kept
    [InlineData("a,b,c,d", "d,a,b,c", "d,a,b,c")]
    [InlineData("a,b,c,d", "a,b,c,d", "a,b,c,d")]
    public void S21952_a_drag_changes_the_moved_habits_place_alone(string before, string after, string kept)
        => Assert.Equal(kept.Split(','), HabitOrder.Moved(["a", "b", "c", "d"], before.Split(','), after.Split(',')));

    [Fact]
    public void S21954_the_tooltip_says_the_run_and_one_that_is_the_best_says_so()
    {
        var record = Record(Habit("best", 0, 1, 2), Habit("behind", 0, 4, 5));
        Assert.Equal("3 days, the best run so far", HabitSpec.Run(record, 0, Daily, Locale.En));
        Assert.Equal("1 day, Best 2 days", HabitSpec.Run(record, 1, Daily, Locale.En));
    }
}
