using Themia.Core.Habits;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Xunit;

namespace Themia.Widget.HabitTracker.Tests;

/// <summary>
/// [S-11530] [S-11531] The Habits widget's rows as its config says, and [S-1428] its keys.
/// </summary>
public class HabitLayoutTests
{
    private static HabitLayoutPlan Plan(int count = 3, bool writable = true, bool streak = true, int dots = 7, int rows = 4, int lines = 1, bool words = false)
        => HabitLayout.Plan(new HabitLayoutInput(count, writable, streak, dots, Rows: rows, Lines: lines, RunWords: words));

    [Fact]
    public void S11530_the_rows_are_the_configs_and_the_add_footer_is_always_there()
    {
        var plan = Plan(count: 9);
        Assert.Equal((4, 1, FamilyShape.Row1, true), (plan.Rows, plan.Lines, plan.RowHeight, plan.AddRow));
        Assert.Equal(12, Plan(rows: 40).Rows);
        Assert.Equal(1, Plan(rows: 0).Rows);
        Assert.True(Plan(count: 0).AddRow);
        Assert.False(Plan(writable: false).AddRow);
    }

    [Fact]
    public void S11531_the_run_the_dots_and_the_lines_are_the_configs_at_every_width()
    {
        var plan = Plan(dots: 31, lines: 2, words: true);
        Assert.Equal((true, true, 31, 2, FamilyShape.Row2), (plan.Streak, plan.StreakWords, plan.Dots, plan.Lines, plan.RowHeight));

        var bare = Plan(streak: false, dots: 0, words: true);
        Assert.Equal((false, false, 0), (bare.Streak, bare.StreakWords, bare.Dots));
        Assert.Equal(2, Plan(lines: 7).Lines);
    }

    [Fact]
    public void S11531_with_both_parts_hidden_a_row_is_its_box_and_its_name()
    {
        // WR-85: what was the checklist is the rows with the run and the dots left out; the lines stay the config's.
        var config = new HabitTrackerConfig { HiddenParts = [HabitTrackerPart.Streak, HabitTrackerPart.History], RunWords = true };
        var plan = HabitLayout.Plan(new HabitLayoutInput(5, true, PartRules.Shows(config, HabitTrackerPart.Streak), HabitSizing.HistoryFor(config, 520), RunWords: config.RunWords));
        Assert.Equal((false, false, 0, 1, true, 0.0), (plan.Streak, plan.StreakWords, plan.Dots, plan.Lines, plan.AddRow, plan.ValueWidth));

        // One part alone hides only itself.
        var runOnly = new HabitTrackerConfig { HiddenParts = [HabitTrackerPart.History] };
        Assert.Equal((true, 0), (PartRules.Shows(runOnly, HabitTrackerPart.Streak), HabitSizing.HistoryFor(runOnly, 520)));
        var dotsOnly = new HabitTrackerConfig { HiddenParts = [HabitTrackerPart.Streak] };
        Assert.True(HabitSizing.HistoryFor(dotsOnly, 520) > 0);
        Assert.False(PartRules.Shows(dotsOnly, HabitTrackerPart.Streak));
    }

    [Fact]
    public void S15771_every_row_keeps_the_runs_column_so_the_dots_stand_in_one_column()
    {
        // A row without a run keeps the run's room: its dots stand where a row with one has them (WR-11).
        Assert.Equal(HabitLayout.StreakNumberWidth, Plan().ValueWidth);
        Assert.Equal(HabitLayout.StreakWordsWidth, Plan(words: true).ValueWidth);
        Assert.Equal(0, Plan(streak: false).ValueWidth);
    }
}
