using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Xunit;

namespace Themia.Widget.HabitHistory.Tests;

/// <summary>[S-21940]..[S-21942] The habit history's arrangement by its box: its forms, its weeks, its rows; walked over every size in <see cref="HabitHistoryWalkTests"/>.</summary>
public sealed class HabitHistoryLayoutTests
{
    /// <summary>The widths as the family's type draws them.</summary>
    private static readonly HistoryTexts Texts = new(new HabitTexts(84, 146, 37, 42), 108, 131);

    private static HabitHistoryPlan At(double width, double height, int habits = 5, bool perHabit = false)
        => HabitHistoryLayout.Plan(width, height, width >= 220 && height >= 170 ? 30 : 0, perHabit, habits, 53, 30, dated: true, Texts);

    [Theory]
    [InlineData(30, 300, HabitHistoryForm.Lines)]
    [InlineData(300, 20, HabitHistoryForm.Lines)]
    [InlineData(200, 30, HabitHistoryForm.Lines)]
    [InlineData(260, 30, HabitHistoryForm.Bars)]
    [InlineData(300, 60, HabitHistoryForm.Bars)]
    [InlineData(120, 200, HabitHistoryForm.Weeks)]
    [InlineData(300, 200, HabitHistoryForm.Weeks)]
    public void S21940_the_form_is_the_boxs(double width, double height, HabitHistoryForm form) => Assert.Equal(form, At(width, height).Form);

    [Fact]
    public void S21943_a_card_too_small_for_every_habits_line_is_the_lists_own()
    {
        Assert.Equal(HabitHistoryForm.Habits, At(180, 170, perHabit: true).Form);
        Assert.Equal(HabitHistoryForm.Weeks, At(180, 169, perHabit: true).Form);

        // Where the span has a line of its own, 170 leaves no room to say how many more there are.
        Assert.Equal((HabitHistoryForm.Weeks, HabitHistoryForm.Habits), (At(100, 170, perHabit: true).Form, At(100, 180, perHabit: true).Form));
        Assert.Equal(HabitHistoryForm.Lines, At(90, 330, perHabit: true).Form);
        Assert.Equal(0, At(100, 169, perHabit: true).Legend.Width);
    }

    [Fact]
    public void S21940_a_new_card_shows_the_weeks_their_legend_and_what_is_done_least()
    {
        var natural = new HabitHistoryModule().Descriptor.Sizing(new HabitHistoryConfig()).Natural;
        Assert.Equal((300.0, 200.0), (natural.Width, natural.Height));
        var plan = At(300, 200);
        Assert.True(plan.Weeks is { Cell: 8, Months: true, Letters: 12 });
        Assert.True(plan.Legend.Width > 0 && plan.Worded);
        Assert.Equal(1, plan.Shown);
        Assert.True(At(300, 160) is { Shown: 0, Least.Width: > 0 });
        Assert.Equal(330.0, new HabitHistoryModule().Descriptor.Sizing(new HabitHistoryConfig { Style = HabitHistoryStyle.PerHabit }).Natural.Height);
    }

    [Fact]
    public void S21942_the_least_habit_is_named_only_where_no_row_says_it()
    {
        for (var width = 100; width <= 900; width += 10)
        {
            for (var height = 100; height <= 800; height += 10)
            {
                var plan = At(width, height);
                Assert.True(plan.Shown == 0 || plan.Least.Width <= 0, $"{width}x{height}");
            }
        }
    }

    [Fact]
    public void S21941_a_day_stands_on_its_weekdays_row_from_the_regions_first()
    {
        var wednesday = new DateOnly(2026, 10, 14);
        Assert.Equal((2, 3, 4), (HabitHistoryLayout.CurrentRow(wednesday, DayOfWeek.Monday), HabitHistoryLayout.CurrentRow(wednesday, DayOfWeek.Sunday), HabitHistoryLayout.CurrentRow(wednesday, DayOfWeek.Saturday)));
        Assert.Equal(6, HabitHistoryLayout.CurrentRow(null, DayOfWeek.Monday));

        // The last week of three: today on row 2, tomorrow still to come, last week's Monday nine days ago.
        Assert.Equal((0, -1, 9), (HabitHistoryLayout.Ago(2, 3, 2, 2), HabitHistoryLayout.Ago(2, 3, 3, 2), HabitHistoryLayout.Ago(1, 3, 0, 2)));

        // Since the first tick: this week alone up to row 2, one more from the fourth day back.
        Assert.Equal((1, 1, 2, 2, 3), (HabitHistoryLayout.WeeksHeld(1, 2), HabitHistoryLayout.WeeksHeld(3, 2), HabitHistoryLayout.WeeksHeld(4, 2), HabitHistoryLayout.WeeksHeld(10, 2), HabitHistoryLayout.WeeksHeld(11, 2)));
    }

    [Fact]
    public void S21941_a_month_is_named_where_a_week_enters_it_and_two_names_never_touch()
    {
        var monday = new DateOnly(2026, 8, 24);
        var weeks = Enumerable.Range(0, 10).Select(w => monday.AddDays(7 * w)).ToList();

        // August is nearly over in the first week, so the grid's first name is September's.
        Assert.Equal([(2, 9), (6, 10)], HabitHistoryLayout.MonthNames(weeks, 15, 30));
        Assert.Equal([(2, 9)], HabitHistoryLayout.MonthNames(weeks.Take(7).ToList(), 15, 30));
    }

    [Fact]
    public void S21941_a_months_name_is_never_cut_by_the_grids_end()
    {
        Assert.Equal((50.0, 34.0), (HabitHistoryLayout.MonthAt(50, 24, 258, 0), HabitHistoryLayout.MonthAt(40, 24, 58, 28)));
        Assert.Null(HabitHistoryLayout.MonthAt(40, 24, 48, 28));
        Assert.Null(HabitHistoryLayout.MonthAt(0, 24, 18, 0));
    }

    [Fact]
    public void S21942_every_habit_has_its_row_and_the_room_under_a_short_list_stays_empty()
    {
        var tall = At(300, 700);
        Assert.Equal((5, 30.0, 150.0), (tall.Shown, tall.Pitch, tall.Rows.Height));
        Assert.Equal((5, 36.0), (At(200, 700).Shown, At(200, 700).Pitch));
        Assert.False(At(550, 500).Columns);
        Assert.True(At(560, 500).Columns);

        // Not every habit stands here: their columns come with the last one.
        Assert.True(At(560, 240) is { Shown: < 5, Columns: false });
    }

    [Fact]
    public void S21942_a_rows_bar_takes_the_room_between_the_names_and_the_figures()
    {
        HabitRowPlan Row(double width, double name = 100, bool columns = false) => HabitRowPlan.Of(width, 30, name, count: 54, brief: 38, columns, yearly: true);

        // The least at the narrowest: the long name is cut then, never the bar.
        Assert.True(Row(260) is { Two: false, Brief: true, Bar.Width: > 60 });
        Assert.Equal(HabitHistoryLayout.LeastBar, Row(260, name: 300).Bar.Width);
        var before = 0.0;
        for (var width = 270; width <= 1200; width += 10)
        {
            var row = Row(width);
            Assert.True(row.Bar.Width >= Math.Max(before, HabitHistoryLayout.LeastBar), $"{width}");
            Assert.Equal((width - 12, row.Count.X), (row.Count.X + row.Count.Width, row.Bar.X + row.Bar.Width + 12));
            Assert.True(row.Name.X + row.Name.Width + 12 == row.Bar.X && row.Name.Width == 100, $"{width}: {row}");
            before = row.Bar.Width;
        }

        var wide = Row(600, columns: true);
        Assert.Equal((588.0, 540.0, 472.0), (wide.Year.X + wide.Year.Width, wide.Year.X, wide.Best.X));
        Assert.True(wide.Count.X + wide.Count.Width + 12 == wide.Run.X && Row(200) is { Two: true, Brief: true });
    }
}
