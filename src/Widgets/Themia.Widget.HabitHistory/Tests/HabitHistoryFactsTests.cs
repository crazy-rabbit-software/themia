using Themia.Core.Habits;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Readings.Tests;
using Xunit;

namespace Themia.Widget.HabitHistory.Tests;

/// <summary>[S-21170]..[S-21174] The habit history's four styles: the share in the title bar, one graph under it.</summary>
public sealed class HabitHistoryFactsTests
{
    private static readonly HabitCadence Daily = new(HabitPeriod.Daily);

    /// <summary>A Wednesday.</summary>
    private static readonly HabitBucket Today = HabitPeriods.At(new DateTimeOffset(2026, 10, 14, 12, 0, 0, TimeSpan.Zero), Daily, TimeZoneInfo.Utc);

    private static Habit Habit(string id, params IEnumerable<int> ago)
        => new(id, id, [.. ago.Select(d => HabitPeriods.At(Today.Start.AddDays(-d).AddHours(12), Daily, TimeZoneInfo.Utc).Key)]);

    private static HabitHistoryFacts Of(Habit[] habits, bool writable = true)
        => new(HabitRecord.Of(habits, Today, Daily, TimeZoneInfo.Utc), Daily, DayOfWeek.Monday, writable);

    /// <summary>Two habits, one done each day of a year, the other every second.</summary>
    private static readonly Habit[] Two = [Habit("a", Enumerable.Range(0, 365)), Habit("b", Enumerable.Range(0, 365).Where(d => d % 2 == 0))];

    private static double Ruler(string text, MeterStep step) => text.Length * 7;

    private static List<MeterFill> Fills(IReadOnlyList<MeterMark> marks) => [.. marks.OfType<MeterFill>()];

    [Fact]
    public void S21170_the_title_bar_says_the_share_of_the_last_thirty_in_every_style()
        => Assert.All(Enum.GetValues<HabitHistoryStyle>(), style => Assert.Equal("75%", Of(Two).Card(style, Ruler).Figure.Value));

    [Fact]
    public void S21171_a_column_a_week_today_on_its_weekday_and_no_day_still_to_come()
    {
        var squares = Fills(Of(Two).Weeks(54, 54, dots: false));

        // Wednesday from Monday on: four days of this week are still to come.
        Assert.Equal((7 * 7) - 4, squares.Count);
        var today = Assert.Single(squares, s => s.Strength == 1);
        Assert.Equal(54, today.Box.X + today.Box.Width);
        Assert.Equal((2, 6), (HabitHistoryFacts.CurrentRow(new DateOnly(2026, 10, 14), DayOfWeek.Monday), HabitHistoryFacts.CurrentRow(null, DayOfWeek.Monday)));
    }

    [Fact]
    public void S21171_a_field_of_one_row_or_one_column_has_the_last_periods_today_at_its_end()
    {
        var row = Fills(Of(Two).Weeks(276, 20, dots: false));
        var column = Fills(Of(Two).Weeks(20, 276, dots: false));
        Assert.Equal((276, 276), (row[^1].Box.X + row[^1].Box.Width, column[^1].Box.Y + column[^1].Box.Height));
        Assert.True(row[^1].Strength == 1 && column[^1].Strength == 1 && row.Count == column.Count && row.Count > 7);
    }

    [Fact]
    public void S21171_more_done_is_a_stronger_square_and_a_larger_dot_and_none_is_the_track()
    {
        var facts = Of([Habit("a", 1, 2), Habit("b", 1), Habit("c", 9)]);
        MeterFill At(bool dots, int ago) => Fills(facts.Weeks(276, 30, dots))[^(ago + 1)];
        Assert.True(At(false, 1).Strength > At(false, 2).Strength);
        Assert.True(At(true, 1).Box.Width > At(true, 2).Box.Width);
        Assert.Equal((ColourRole.Track, ColourRole.Track), (At(false, 3).Role, At(true, 3).Role));
    }

    [Fact]
    public void S21173_a_row_a_habit_its_name_on_a_wide_card_and_the_current_cell_ticks()
    {
        var wide = Of(Two).Rows(276, 90, Ruler);
        Assert.Equal(["a", "b"], wide.OfType<MeterName>().Select(n => n.Text));
        Assert.Equal(2 * HabitHistoryFacts.RowPeriods, Fills(wide).Count);
        Assert.Equal(["a", "b"], wide.OfType<MeterTarget>().Select(t => HabitHistoryFacts.TickOf(t.Key)).OfType<string>());
        Assert.Empty(Of(Two, writable: false).Rows(276, 90, Ruler).OfType<MeterTarget>().Select(t => HabitHistoryFacts.TickOf(t.Key)).OfType<string>());
        Assert.Empty(Of(Two).Rows(126, 90, Ruler).OfType<MeterName>());
    }

    [Theory]
    [InlineData(276, HabitHistoryFacts.BlockPeriods)]
    [InlineData(126, HabitHistoryFacts.FewPeriods)]
    public void S21174_a_block_a_habit_done_from_the_foot(double width, int periods)
    {
        var blocks = Fills(Of(Two).Blocks(width, 80));
        Assert.Equal(periods, blocks.Select(b => b.Box.X).Distinct().Count());
        Assert.Equal(2, blocks.Count(b => b.Strength == 1));
        Assert.Contains(blocks, b => b.Box.Y + b.Box.Height == 80);
    }

    [Fact]
    public void S19225_every_mark_of_a_day_says_which_day_it_is()
    {
        var day = new DateOnly(2026, 10, 14);
        var target = Of(Two).Weeks(276, 80, dots: false).OfType<MeterTarget>().Last(t => HabitHistoryFacts.DayOf(t.Key) == day);
        Assert.NotEmpty(target.Tip);

        // The squares, a habit's row and the columns: what the links keep whole while the rest steps back ([S-24531]).
        IReadOnlyList<MeterMark>[] graphs = [Of(Two).Weeks(276, 80, dots: false), Of(Two).Rows(276, 90, Ruler), Of(Two).Blocks(276, 80)];
        Assert.All(graphs, marks =>
        {
            var days = Fills(marks).Select(m => HabitHistoryFacts.DayOf(m.Of)).ToList();
            Assert.DoesNotContain(null, days);
            Assert.Contains(day, days);
            Assert.True(days.Distinct().Count() > 7);
        });
    }

    [Fact]
    public void S21174_a_day_before_the_first_tick_says_nothing()
        => Assert.Equal(3, Of([Habit("a", 0, 2)]).Blocks(276, 80).OfType<MeterTarget>().Count());

    [Fact]
    public void S21170_every_style_stands_whole_at_every_size()
    {
        Habit[] many = [.. Enumerable.Range(0, 24).Select(i => Habit($"habit {i}", Enumerable.Range(0, 60).Where(d => (d + i) % 3 > 0)))];
        foreach (var style in Enum.GetValues<HabitHistoryStyle>())
        {
            PictureWalk.Every(Of(Two).Card(style, Ruler), $"{style}");
            PictureWalk.Every(Of(many).Card(style, Ruler), $"{style} of many");
        }
    }
}
