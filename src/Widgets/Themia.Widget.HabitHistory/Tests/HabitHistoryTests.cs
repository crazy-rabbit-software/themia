using System.Text.Json;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.HabitHistory.Tests;

/// <summary>
/// [S-19220]..[S-19227] The habit history: its grid's rules and sizes (moved with the tracker's old heatmap style, WR-85,
/// unchanged in what they assert), its config, its page.
/// </summary>
public sealed class HabitHistoryTests
{
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    private static WidgetDescriptor Kind => new HabitHistoryModule().Descriptor;

    [Fact]
    public void S19220_a_config_round_trips_through_its_json_and_a_copy_keeps_every_setting()
    {
        var config = new HabitHistoryConfig { ListId = "list-a", Period = HabitPeriod.Custom, CustomMinutes = 45, PerHabit = true };
        var json = JsonSerializer.Serialize(config, HabitHistoryJsonContext.Default.HabitHistoryConfig);
        var back = JsonSerializer.Deserialize(json, HabitHistoryJsonContext.Default.HabitHistoryConfig)!;
        Assert.Equal(("list-a", HabitPeriod.Custom, 45, true), (back.ListId, back.Period, back.CustomMinutes, back.PerHabit));
        Assert.DoesNotContain("style", json, StringComparison.OrdinalIgnoreCase);

        var copy = (HabitHistoryConfig)config.Clone();
        Assert.NotSame(config, copy);
        Assert.Equal(("list-a", HabitPeriod.Custom, 45, true), (copy.ListId, copy.Period, copy.CustomMinutes, copy.PerHabit));
    }

    [Fact]
    public void S19220_a_hand_edited_config_is_repaired_to_its_ranges()
    {
        var config = new HabitHistoryConfig { Period = (HabitPeriod)99, CustomMinutes = 0 };
        Assert.Equal(2, config.Repair().Count);
        Assert.Equal((HabitPeriod.Daily, HabitCadence.MinCustomMinutes), (config.Period, config.CustomMinutes));
    }

    [Fact]
    public void S19221_a_daily_grid_is_calendar_weeks_from_the_first_day_with_the_rest_of_this_week_blank()
    {
        var cadence = new HabitCadence(HabitPeriod.Daily);
        var wednesday = HabitPeriods.At(new DateTimeOffset(2026, 10, 14, 12, 0, 0, TimeSpan.Zero), cadence, Utc);

        var cells = HabitHeatmap.Cells(wednesday, cadence, Utc, 3, DayOfWeek.Monday);

        Assert.Equal(21, cells.Count);
        Assert.Equal("2026-10-12", cells[14]!.Value.Key);          // Monday, top of the last column
        Assert.Equal("2026-10-14", cells[16]!.Value.Key);          // today
        Assert.All(cells.Skip(17), c => Assert.Null(c));           // Thursday .. Sunday to come
        Assert.Equal("2026-09-28", cells[0]!.Value.Key);           // two Mondays back
        Assert.Equal("2026-10-11", cells[13]!.Value.Key);          // the Sunday before

        var sunday = HabitHeatmap.Cells(wednesday, cadence, Utc, 1, DayOfWeek.Sunday);
        Assert.Equal("2026-10-11", sunday[0]!.Value.Key);
        Assert.Equal("2026-10-14", sunday[3]!.Value.Key);
    }

    [Fact]
    public void S19222_S19223_one_grid_for_the_list_or_one_per_habit_and_a_wider_card_more_weeks()
    {
        var grid = ItemGrid.Default();
        var shared = HabitHeatmap.Plan(300, 140, false, grid)!;

        // A box is the mark and the gap in whole grid cells, the mark the box less the gap, half of it padding each side.
        Assert.Equal((false, 20.0, 18.0, 1.0), (shared.PerHabit, shared.Box, shared.Cell, shared.Pad));
        Assert.Equal(7 * 20.0, shared.GridHeight);

        // [S-19224] Every whole week the width holds.
        Assert.Equal((15, 15, 16), (shared.Weeks, HabitHeatmap.Plan(319, 140, false, grid)!.Weeks, HabitHeatmap.Plan(320, 140, false, grid)!.Weeks));

        var each = HabitHeatmap.Plan(300, 400, true, grid)!;
        Assert.Equal((true, 10.0, 8.0, 1), (each.PerHabit, each.Box, each.Cell, each.Bands));
        Assert.Equal(HabitHeatmap.NameOf(grid) + (7 * 10.0), each.Block);
    }

    [Fact]
    public void S19223_S20832_the_cells_keep_their_size_and_a_taller_card_shows_the_weeks_before()
    {
        var grid = ItemGrid.Default();
        Assert.Equal(HabitHeatmap.Plan(900, 900, false, grid)!.Box, HabitHeatmap.Plan(200, 140, false, grid)!.Box);

        // On another display's pitch the box is still whole cells of it.
        Assert.Equal(19.8, HabitHeatmap.Plan(300, 140, false, new ItemGrid(9.9))!.Box, 6);

        // Bands of seven rows, 10 apart, whole ones only.
        Assert.Equal((1, 1, 2), (HabitHeatmap.Plan(300, 140, false, grid)!.Bands, HabitHeatmap.Plan(300, 289, false, grid)!.Bands, HabitHeatmap.Plan(300, 290, false, grid)!.Bands));

        // A grid per habit: every whole block the room holds, never more than the habits, at least one.
        var each = HabitHeatmap.Plan(300, 400, true, grid)!;
        Assert.Equal(1, HabitHeatmap.Blocks(each.Block, 5, each));
        Assert.Equal(1, HabitHeatmap.Blocks(each.Block + 1, 5, each));
        Assert.Equal(2, HabitHeatmap.Blocks(2 * each.Block, 5, each));
        Assert.Equal(3, HabitHeatmap.Blocks(10 * each.Block, 3, each));
        Assert.Equal(1, HabitHeatmap.Blocks(0, 3, each));
    }

    [Fact]
    public void S20832_a_card_too_low_for_a_week_shows_the_last_days_in_rows_and_a_smaller_one_the_headline()
    {
        var grid = ItemGrid.Default();
        var strip = HabitHeatmap.Plan(200, 20, false, grid)!;
        Assert.Equal((10, 1, 1), (strip.Weeks, strip.Lines, strip.Bands));
        var square = HabitHeatmap.Plan(60, 60, true, grid)!;
        Assert.Equal((false, 3, 1, 3), (square.PerHabit, square.Weeks, square.Lines, square.Bands));
        Assert.Equal(6, HabitHeatmap.Plan(120, 20, false, grid)!.Weeks);
        Assert.Null(HabitHeatmap.Plan(80, 20, false, grid));
        Assert.Null(HabitHeatmap.Plan(40, 40, false, grid));
        Assert.Null(HabitHeatmap.Plan(0, 0, false, grid));

        // The current day is the last of them, each a period before the next.
        var cadence = new HabitCadence(HabitPeriod.Daily);
        var now = HabitPeriods.At(new DateTimeOffset(2026, 10, 14, 12, 0, 0, TimeSpan.Zero), cadence, Utc);
        Assert.Equal(["2026-10-12", "2026-10-13", "2026-10-14"], HabitHeatmap.Last(now, cadence, Utc, 3).Select(p => p!.Value.Key));
    }

    [Fact]
    public void S20838_a_narrow_card_shows_the_last_days_in_rows_and_a_habits_own_grid_stands_under_a_readable_name()
    {
        var grid = ItemGrid.Default();
        var column = HabitHeatmap.Plan(120, 400, false, grid)!;
        Assert.Equal((6, 1, 20), (column.Weeks, column.Lines, column.Bands));
        Assert.Equal(7, HabitHeatmap.Plan(140, 400, false, grid)!.Lines);
        Assert.True(HabitHeatmap.Plan(80, 160, true, grid)!.PerHabit);
        Assert.False(HabitHeatmap.Plan(79, 160, true, grid)!.PerHabit);
    }

    [Fact]
    public void S20832_a_larger_card_never_shows_fewer_periods()
    {
        var grid = ItemGrid.Default();
        int Periods(double w, double h) => HabitHeatmap.Plan(w, h, false, grid) is { } p ? p.Weeks * p.Lines * p.Bands : 0;
        for (var length = 20; length <= 900; length += 10)
        {
            foreach (var other in new[] { 20, 60, 120, 140, 300, 800 })
            {
                // [S-20838] From seven boxes across a card shows weeks in place of the last days: their columns are weekdays then.
                Assert.True(length == 130 || Periods(length + 10, other) >= Periods(length, other), $"{length} x {other}");
                Assert.True(Periods(other, length + 10) >= Periods(other, length), $"{other} x {length}");
            }
        }
    }

    [Fact]
    public void S19222_one_grid_is_one_height_and_a_grid_per_habit_steps_by_a_habit()
    {
        var shared = Kind.Sizing(new HabitHistoryConfig());
        Assert.Equal(7 * 20.0, shared.Natural.Height); // [S-19223] seven rows of boxes, from the card's top edge to its foot
        Assert.Equal(HabitHeatmap.NaturalWidth, shared.Natural.Width);
        Assert.Empty(shared.Problems());

        var each = Kind.Sizing(new HabitHistoryConfig { PerHabit = true });
        Assert.Equal(4 * HabitHeatmap.BlockOf(true, ItemGrid.Default()), each.Natural.Height); // [S-19223] blocks touching
    }

    [Theory]
    [InlineData(0, 5, 0)]
    [InlineData(1, 5, 0.2)]
    [InlineData(4, 5, 0.8)]
    [InlineData(5, 5, 1)]
    [InlineData(7, 5, 1)]
    [InlineData(3, 0, 0)]
    public void S19221_a_shared_cell_fills_from_its_foot_by_the_share_done(int done, int count, double fill)
        => Assert.Equal(fill, HabitHeatmap.Fill(done, count), 6);

    [Theory]
    [InlineData(6, 3)]
    [InlineData(8, 4)]
    [InlineData(20, 4)]
    public void S19221_a_cell_has_the_family_radius_or_is_round(double cell, double radius)
        => Assert.Equal(radius, HabitHeatmap.Radius(cell));

    [Fact]
    public void S19221_any_other_cadence_fills_to_the_last_cell_one_period_a_step()
    {
        var cadence = new HabitCadence(HabitPeriod.Weekly);
        var now = HabitPeriods.At(new DateTimeOffset(2026, 10, 14, 12, 0, 0, TimeSpan.Zero), cadence, Utc);

        var cells = HabitHeatmap.Cells(now, cadence, Utc, 2, DayOfWeek.Monday);

        Assert.Equal(now.Key, cells[^1]!.Value.Key);
        Assert.All(cells, c => Assert.NotNull(c));
        Assert.Equal(HabitPeriods.Previous(now, cadence, Utc).Key, cells[^2]!.Value.Key);
        Assert.Equal(14, cells.Select(c => c!.Value.Key).Distinct().Count());
    }

    [Fact]
    public void S19221_nothing_to_draw_is_an_empty_plan()
    {
        Assert.Empty(HabitHeatmap.Cells(default, new HabitCadence(HabitPeriod.Daily), Utc, 0, DayOfWeek.Monday));
    }

    [Fact]
    public void S19226_a_grid_per_habit_then_its_rows_then_the_list_and_the_resets()
    {
        var pool = new MemoryHabitLists([new HabitList("a", "Gym", [new Habit("h1", "Run", [])])]);
        string[] Texts(HabitHistoryConfig config)
        {
            var menu = new WidgetMenuLines(() => { });
            HabitHistoryMenu.Lines(menu, config, pool);
            return [.. menu.Lines.Select(l => l.IsSeparator ? "|" : l.Text)];
        }

        var list = Str.WidgetsB_Settings_Habits_List.Text();
        var resets = Str.WidgetsB_Settings_Habits_Resets_Label.Text();
        var perHabit = HabitHistoryStr.HabitHistory_PerHabit.Text();
        Assert.Equal([perHabit, list, "|", resets], Texts(new HabitHistoryConfig { ListId = "a" }));
        Assert.Equal([perHabit, list, "|", resets, Str.WidgetsB_Settings_Habits_IntervalLabel.Text()],
            Texts(new HabitHistoryConfig { ListId = "a", PerHabit = true, Period = HabitPeriod.Custom }));
    }

    [Fact]
    public void S19227_no_pool_no_list_or_no_habit_say_why_in_the_habit_widgets_one_sentence()
    {
        var pool = new MemoryHabitLists([new HabitList("a", "Gym", [])]);
        Assert.Equal((false, Str.WidgetsB_Habits_Unavailable.Text()), HabitStates.Empty(null, null, "a"));
        Assert.Equal((true, Str.WidgetsB_Habits_ListDeleted.Text().Replace('\n', ' ')), HabitStates.Empty(pool, null, "gone"));
        Assert.Equal((false, Str.WidgetsB_Habits_Empty.Text()), HabitStates.Empty(pool, pool.Find("a"), "a"));
    }
}
