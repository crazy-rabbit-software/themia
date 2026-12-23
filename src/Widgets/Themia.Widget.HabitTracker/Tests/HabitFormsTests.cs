using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Widget.HabitTracker.Tests;

/// <summary>[S-20830] [S-20831] What the habit tracker shows at every size.</summary>
public sealed class HabitFormsTests
{
    [Theory]
    [InlineData(300, 180, HabitForm.Adding)]
    [InlineData(240, 120, HabitForm.Bare)]
    [InlineData(240, 150, HabitForm.Headed)]
    [InlineData(300, 110, HabitForm.Headed)]
    [InlineData(110, 100, HabitForm.Bare)]
    [InlineData(160, 60, HabitForm.Bare)]
    [InlineData(600, 20, HabitForm.Strip)]
    [InlineData(200, 20, HabitForm.Strip)]
    [InlineData(20, 80, HabitForm.Column)]
    [InlineData(60, 160, HabitForm.Column)]
    [InlineData(30, 400, HabitForm.Column)]
    [InlineData(60, 60, HabitForm.Headline)]
    [InlineData(20, 20, HabitForm.Headline)]
    public void S20831_the_form_in_a_box(double width, double height, HabitForm form)
        => Assert.Equal(form, HabitForms.Of(new HabitTrackerConfig(), width, height, 5));

    [Fact]
    public void S20831_growing_a_card_never_takes_a_form_back()
    {
        var config = new HabitTrackerConfig();
        for (var length = 20; length <= 900; length++)
        {
            foreach (var other in new[] { 20, 60, 100, 160, 800 })
            {
                Assert.True(HabitForms.Of(config, length + 1, other, 5) <= HabitForms.Of(config, length, other, 5), $"{length} x {other}");
                Assert.True(HabitForms.Of(config, other, length + 1, 5) <= HabitForms.Of(config, other, length, 5), $"{other} x {length}");
            }
        }
    }

    [Fact]
    public void S20831_adding_a_habit_gives_way_before_a_habit_does()
    {
        var config = new HabitTrackerConfig();
        Assert.Equal(HabitForm.Adding, HabitForms.Of(config, 300, 120, 0));
        Assert.Equal(HabitForm.Adding, HabitForms.Of(config, 300, 120, 2));
        Assert.Equal(HabitForm.Headed, HabitForms.Of(config, 300, 120, 3));
        Assert.Equal(HabitForm.Bare, HabitForms.Of(config, 200, 170, 9));
    }

    [Theory]
    [InlineData(350, 70, 5, 2, 2, 4, true)] // two beside each other, two lines, and the count
    [InlineData(300, 70, 5, 1, 2, 2, true)]
    [InlineData(300, 70, 2, 1, 2, 2, true)]
    [InlineData(110, 70, 5, 1, 2, 2, true)]
    [InlineData(60, 138, 5, 1, 5, 5, false)] // checks alone
    [InlineData(80, 138, 5, 1, 5, 5, true)]
    public void S20837_the_cells_a_room_holds(double width, double height, int count, int across, int down, int shown, bool named)
    {
        var cells = HabitForms.Cells(width, height, count);
        Assert.Equal((across, down, shown, named), (cells.Across, cells.Down, cells.Shown, cells.Named));
    }

    [Fact]
    public void S20837_cells_are_whole_and_a_larger_room_never_shows_fewer()
    {
        for (var width = 20; width <= 600; width += 5)
        {
            for (var height = 20; height <= 300; height += 5)
            {
                var cells = HabitForms.Cells(width, height, 7);
                Assert.True((cells.Down * cells.Height) <= height + 0.01 && (cells.Across * cells.Width) + (cells.Counted ? HabitForms.CountWidth : 0) <= width + 0.01);
                Assert.True(HabitForms.Cells(width, height + 5, 7).Shown >= cells.Shown);
                Assert.True(width == 95 || width == 75 || HabitForms.Cells(width + 5, height, 7).Shown >= cells.Shown, $"{width} x {height}");
            }
        }
    }

    [Fact]
    public void S20936_a_habit_and_its_run_a_card_shows_are_still_there_as_it_grows()
    {
        // In the list all of them are a scroll away.
        static (int Shown, bool Run) At(double width, double height, int count)
        {
            var form = HabitForms.Of(new HabitTrackerConfig(), width, height, count);
            var room = height - (form == HabitForm.Headed ? HeadLayout.NaturalBand : form == HabitForm.Column ? HabitForms.CountHeight : 0);
            var cells = HabitForms.Cells(width, room, count, form == HabitForm.Strip);
            return form == HabitForm.Adding ? (count, width >= HabitForms.StreakFrom) : form == HabitForm.Headline ? (0, false) : (cells.Shown, form != HabitForm.Strip && cells.Width >= HabitForms.StreakFrom);
        }

        foreach (var count in new[] { 2, 5, 10 })
        {
            for (var width = 100; width <= 900; width += 10)
            {
                for (var height = 20; height <= 300; height += 10)
                {
                    var small = At(width, height, count);
                    foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10), (width + 10, height + 10) })
                    {
                        var large = At(w, h, count);
                        Assert.True(large.Shown >= small.Shown && (large.Run || !small.Run), $"{count}: {width} x {height} {small}, {w} x {h} {large}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S20837_the_open_habits_stand_first_where_not_all_do()
    {
        var now = HabitPeriods.At(DateTimeOffset.UtcNow, new HabitCadence(HabitPeriod.Daily), TimeZoneInfo.Utc);
        Habit[] habits = [new Habit("done", "Done", [now.Key]), new Habit("open", "Open", [])];
        Assert.Equal(["open"], HabitForms.Order(habits, now, 1).Select(h => h.Id));

        // Each in its place in the list, whichever stand.
        Habit[] three = [new Habit("a", "A", []), new Habit("b", "B", [now.Key]), new Habit("c", "C", [])];
        Assert.Equal(["a", "c"], HabitForms.Order(three, now, 2).Select(h => h.Id));
        Assert.Equal(["done", "open"], HabitForms.Order(habits, now, 2).Select(h => h.Id));
    }

    [Fact]
    public void S20830_the_headline_is_how_many_are_done_of_the_list()
    {
        var item = HabitHeadline.Item(Locale.En, "x", "Habits", "today", 3, 5);
        Assert.Equal(("Habits", "today", "Habits · today: 3/5"), (item.Title, item.Subtitle, item.Tooltip));
    }
}
