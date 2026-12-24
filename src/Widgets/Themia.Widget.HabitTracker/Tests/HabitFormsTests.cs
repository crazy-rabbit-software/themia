using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.HabitTracker.Tests;

/// <summary>[S-21950]..[S-21954] What the habit tracker shows at every size, its columns, its order and its words.</summary>
public sealed class HabitFormsTests
{
    private static readonly HabitCadence Daily = new(HabitPeriod.Daily);

    private static readonly HabitBucket Today = HabitPeriods.At(new DateTimeOffset(2026, 10, 14, 12, 0, 0, TimeSpan.Zero), Daily, TimeZoneInfo.Utc);

    /// <summary>A habit done in each of <paramref name="ago"/> days ago.</summary>
    private static Habit Habit(string id, params int[] ago)
        => new(id, id, [.. ago.Select(d => HabitPeriods.At(Today.Start.AddDays(-d).AddHours(12), Daily, TimeZoneInfo.Utc).Key)]);

    private static HabitRecord Record(params Habit[] habits) => HabitRecord.Of(habits, Today, Daily, TimeZoneInfo.Utc);

    [Theory]
    [InlineData(30, 200, HabitForm.Lines)]
    [InlineData(300, 20, HabitForm.Lines)]
    [InlineData(300, 50, HabitForm.Lines)]
    [InlineData(100, 60, HabitForm.Tile)]
    [InlineData(170, 400, HabitForm.Tile)]
    [InlineData(180, 60, HabitForm.Strip)]
    [InlineData(800, 80, HabitForm.Strip)]
    [InlineData(180, 90, HabitForm.Strip)]
    [InlineData(800, 170, HabitForm.Strip)]
    [InlineData(180, 180, HabitForm.List)]
    public void S21950_the_form_is_the_boxs(double width, double height, HabitForm form) => Assert.Equal(form, HabitForms.Of(width, height, 5, 30));

    [Fact]
    public void S21950_the_answer_is_the_same_at_every_size()
    {
        var record = Record(Habit("a", 0), Habit("b", 0, 1), Habit("c", 1), Habit("d"), Habit("e", 0));
        Assert.Equal("3/5 today", HabitSpec.Figure(record, Daily, Locale.En).Text);
        Assert.Equal(["3/5", " today"], HabitSpec.Figure(record, Daily, Locale.En).Pieces.Select(p => p.Text));
        Assert.StartsWith($"{LocaleFormat.Integer(Locale.De, 3)}/{LocaleFormat.Integer(Locale.De, 5)}", HabitSpec.Figure(record, Daily, Locale.De).Text, StringComparison.Ordinal);
        Assert.Equal(["3/5", "Habits 3/5", "Habits 3/5 today"], Enum.GetValues<HabitSays>().Select(says => HabitSpec.Say(says, record, Daily, Locale.En).Text));
        Assert.Equal("Habits 5/5 today", HabitSpec.Say(HabitSays.Phrase, record, Daily, Locale.En, most: true).Text);
        Assert.Equal(["3/5 today", "3/5"], HabitSpec.Rolled(record, Daily, Locale.En).Select(w => string.Concat(w.Select(r => r.Text))));
        Assert.Equal(["5/5 today", "5/5"], HabitSpec.Rolled(record, Daily, Locale.En, most: true).Select(w => string.Concat(w.Select(r => r.Text))));
        Assert.Equal("Left: c, d", HabitSpec.Left(record, Locale.En));
        Assert.Equal(string.Empty, HabitSpec.Left(Record(Habit("a", 0)), Locale.En));
    }

    [Theory]
    [InlineData(230, 0, false, false, false)]
    [InlineData(290, 0, false, false, false)]
    [InlineData(300, 7, false, false, false)]
    [InlineData(380, 10, true, false, false)]
    [InlineData(440, 14, true, false, false)]
    [InlineData(560, 14, true, false, false)]
    [InlineData(580, 21, true, true, false)]
    [InlineData(760, 30, true, true, true)]
    public void S21951_the_columns_are_the_widths(double width, int dots, bool best, bool month, bool year)
    {
        var columns = HabitColumns.Of(width, streaks: true, history: true, run: 51, year: true, name: 100);
        Assert.Equal((dots, best, month, year), (columns.Dots, columns.Best > 0, columns.Month > 0, columns.Year > 0));
        Assert.Equal(width >= 240 ? 51 : 0, columns.Run);
    }

    [Fact]
    public void S21951_a_part_left_out_takes_its_columns_and_a_long_run_the_dots_before_a_names_room()
    {
        Assert.Equal(0, HabitColumns.Of(900, streaks: false, history: false, run: 51, year: true, name: 100).Width);
        var plain = HabitColumns.Of(900, true, false, 40, true, 100);
        Assert.Equal((0, HabitColumns.RunWidth, 0.0), (plain.Dots, plain.Run, plain.Month));
        var dots = HabitColumns.Of(900, false, true, 51, true, 100);
        Assert.Equal((30, 0.0, 0.0), (dots.Dots, dots.Run, dots.Best));

        // A year of hours is nothing to read.
        Assert.Equal(0, HabitColumns.Of(900, true, true, 51, year: false, 100).Year);

        // Where even the run would cut the longest name, it stands alone.
        Assert.Equal(0, HabitColumns.Of(280, true, true, run: 51, year: true, 220).Width);

        // "888 Wochen" leaves a name too little: dots go before the name does, all of them once only a few are left.
        Assert.Equal((0, 80.0), (HabitColumns.Of(280, true, true, run: 80, year: true, 100).Dots, HabitColumns.Of(280, true, true, run: 80, year: true, 100).Run));
        foreach (var (run, name) in new[] { (51, 60), (80, 100), (110, 132), (51, 380) })
        {
            var before = new HabitColumns(0, 0, 0, 0, 0);
            for (var width = 180; width <= 1200; width += 10)
            {
                var columns = HabitColumns.Of(width, true, true, run, true, name);
                Assert.True(columns.Width == 0 || width - HabitColumns.NameAt - 12 - columns.Width - 12 >= Math.Max(name, HabitColumns.NameRoom), $"{width}");
                Assert.True(columns.Dots >= before.Dots && columns.Run >= before.Run && columns.Best >= before.Best && columns.Month >= before.Month && columns.Year >= before.Year, $"{width}, run {run}: {columns} after {before}");
                before = columns;
            }

            Assert.True(before is { Dots: 30, Best: > 0, Month: > 0, Year: > 0 });
        }
    }

    [Theory]
    [InlineData(290, true, true, "Best 2 days")]
    [InlineData(400, true, true, "3 of 6 days")] // the best run has its column
    [InlineData(600, true, true, null)] // and the month too
    [InlineData(290, false, true, "3 of 6 days")]
    [InlineData(290, false, false, null)]
    public void S21954_a_rows_second_line_says_only_what_no_column_does(double width, bool streaks, bool history, string? second)
    {
        var record = Record(Habit("a", 1, 4, 5), Habit("b", 5));
        var rows = new HabitRows(record, Daily, HabitColumns.Of(width, streaks, history, 51, true, 60), ItemDensity.Dense, streaks, history);
        Assert.Equal(second, rows.Second(0, Locale.En));
        Assert.Null((rows with { Density = ItemDensity.Compact }).Second(0, Locale.En));
    }

    [Fact]
    public void S21952_a_new_card_stands_its_titles_five_habits_and_the_add_row()
    {
        var card = new HabitTrackerModule().Descriptor.Sizing(new HabitTrackerConfig()).Natural;
        Assert.Equal((300.0, 230.0), (card.Width, card.Height));
        Assert.Equal(new HabitListPlan(20, Add: true, All: true), HabitListPlan.Of(200, 230, 5, 30, titled: true, writable: true));
    }

    [Fact]
    public void S21952_a_title_and_the_add_row_never_take_a_habits_place()
    {
        // 200 high: all five stand, the add row does not, so the titles do not either; from 210 it does, from 230 both.
        Assert.Equal(new HabitListPlan(0, false, true), HabitListPlan.Of(170, 200, 5, 30, true, true));
        Assert.Equal(new HabitListPlan(0, true, true), HabitListPlan.Of(180, 210, 5, 30, true, true));
        Assert.Equal(new HabitListPlan(0, false, true), HabitListPlan.Of(150, 180, 5, 30, true, true));
        Assert.Equal(new HabitListPlan(0, false, false), HabitListPlan.Of(120, 150, 5, 30, true, true));

        // A list longer than its card has the add row where five and a half stand over it, and no titles: the card without them would show one more.
        Assert.Equal(new HabitListPlan(0, true, false), HabitListPlan.Of(200, 230, 12, 30, true, true));
        Assert.Equal(new HabitListPlan(0, false, false), HabitListPlan.Of(190, 220, 12, 30, true, true));
        Assert.Equal(new HabitListPlan(20, true, true), HabitListPlan.Of(410, 440, 12, 30, true, true));
        Assert.False(HabitListPlan.Of(400, 430, 2, 30, true, writable: false).Add);
        Assert.Equal(new HabitListPlan(0, true, true), HabitListPlan.Of(200, 230, 0, 30, true, true));
    }

    /// <summary>[S-21951] In the first period "1 of 1" repeats the check: no line and no column of it.</summary>
    [Fact]
    public void S21951_a_list_begun_today_says_no_share_of_one_day()
    {
        var columns = HabitColumns.Of(400, false, true, 51, true, 60);
        var first = new HabitRows(Record(Habit("a", 0), Habit("b")), Daily, columns, ItemDensity.Dense, Streaks: false, History: true);
        Assert.True(first.Begun);
        Assert.Null(first.Second(0, Locale.En));
        Assert.False((first with { Record = Record(Habit("a", 0, 1)) }).Begun);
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
    public void S21954_the_run_in_its_periods_words_and_one_that_is_the_best_says_so()
    {
        Assert.Equal("7 days", HabitLook.Units(Daily, 7, Locale.En).Text);
        Assert.Equal("1 day", HabitLook.Units(Daily, 1, Locale.En).Text);
        Assert.Equal(HabitPeriods.Units(Locale.De, HabitPeriod.Daily, 7), HabitLook.Units(Daily, 7, Locale.De).Text);
        Assert.Equal("3 weeks", HabitLook.Units(new HabitCadence(HabitPeriod.Weekly), 3, Locale.En).Text);

        var record = Record(Habit("best", 0, 1, 2), Habit("behind", 0, 4, 5), Habit("none"));
        Assert.Equal("3 days, the best run so far", HabitSpec.Run(record, 0, Daily, Locale.En));
        Assert.Equal("1 day, Best 2 days", HabitSpec.Run(record, 1, Daily, Locale.En));
        Assert.Equal(["The best so far", "Best 2 days", "No best run yet"], Enumerable.Range(0, 3).Select(i => HabitSpec.BestLine(record, i, Daily, Locale.En)));
        Assert.Equal("3 of 6 days", HabitSpec.Month(record, 0, Daily, Locale.En));
    }

    [Fact]
    public void S21953_the_density_is_kept_by_a_copy_and_an_unknown_one_repaired()
    {
        var config = new HabitTrackerConfig { Density = ItemDensity.Dense };
        Assert.Equal(ItemDensity.Dense, ((HabitTrackerConfig)config.Clone()).Density);

        // A habit has no third line: a stored Regular draws the nearest and stays stored.
        config.Density = ItemDensity.Regular;
        Assert.Empty(config.Repair());
        Assert.Equal((ItemDensity.Regular, ItemDensity.Dense), (config.Density, config.Drawn()));
        config.Density = (ItemDensity)9;
        Assert.Single(config.Repair());
        Assert.Equal(ItemDensity.Compact, config.Density);
    }

    [Fact]
    public void S20439_a_hand_edited_head_is_made_whole_and_a_copy_has_its_own()
    {
        var config = new HabitTrackerConfig();
        config.Head.Title = "Every day";
        var copy = (HabitTrackerConfig)config.Clone();
        copy.Head.Title = "Mine";
        Assert.Equal("Every day", config.Head.Title);

        config.Head.Place = (HeadPlace)9;
        Assert.NotEmpty(config.Repair());
        Assert.True(Enum.IsDefined(config.Head.Place));
    }
}
