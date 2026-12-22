using Themia.Core.Habits;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.HabitTracker.Tests;

/// <summary>[S-11530] [S-11531] The habit tracker's sizes, from the config alone: its lines and its shown parts.</summary>
public sealed class HabitSizingTests
{
    private static WidgetDescriptor Kind => new HabitTrackerModule().Descriptor;

    [Fact]
    public void S11530_S20015_a_new_card_stands_four_habits_over_the_add_footer()
    {
        var sizing = Kind.Sizing(new HabitTrackerConfig());
        Assert.Equal(new SizeDip(300, HeadLayout.NaturalBand + (4 * 30) + 30), sizing.Natural);
        Assert.Equal(Themia.Sdk.SizeStretch.Ceiling, sizing.Max.Width); // relaxed, [S-12411]: no practical Max
        Assert.Equal(HeadLayout.NaturalBand + 30 + 30, sizing.Min.Height);
        Assert.Equal(HeadLayout.NaturalBand + (4 * 40) + 30, Kind.Sizing(new HabitTrackerConfig { Lines = 2 }).Natural.Height);

        // [S-20015] The habits are seen by the card's size: no count is stored.
        var config = new HabitTrackerConfig();
        IKitRows rows = config;
        Assert.Equal((4, true), (rows.Rows, rows.OffersLines));
        Assert.DoesNotContain("\"rows\"", System.Text.Json.JsonSerializer.Serialize(config), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void S11531_the_least_width_holds_the_check_a_name_and_the_run()
    {
        var config = new HabitTrackerConfig { RunWords = true };
        var least = (2 * FamilySpace.Inset) + HabitLayout.BoxWidth + HabitLayout.NameRoom
            + HabitLayout.ColumnGap + HabitLayout.StreakWordsWidth;
        var sizing = Kind.Sizing(config);
        Assert.True(sizing.Min.Width >= least);
        Assert.Empty(sizing.Problems());

        // Both parts hidden (the current period only, WR-85): no room for dots or a run, the narrowest a row reads at; the
        // lines stay the config's.
        var bare = Kind.Sizing(new HabitTrackerConfig { HiddenParts = [HabitTrackerPart.Streak, HabitTrackerPart.History], Lines = 2 });
        Assert.Equal(HabitSizing.Narrowest, bare.Min.Width);
        Assert.Equal(HeadLayout.NaturalBand + (4 * 40) + 30, bare.Natural.Height);
        Assert.Equal(Kind.Sizing(new HabitTrackerConfig { Lines = 2 }).Natural.Height, bare.Natural.Height);
    }

    [Fact]
    public void S11531_S14410_the_history_is_as_many_dots_as_the_cards_width_holds()
    {
        // Owner, 2026-11-20: "Anything that's just 'how many of the same item' (days, hours, weeks, processes) follows
        // the card's size": no History line; the dots take the width past the check, the name's room and the run.
        var config = new HabitTrackerConfig();
        var chrome = HabitSizing.DotsChrome(config) + HabitLayout.ColumnGap - HabitLayout.DotGap;

        Assert.Equal(7, HabitSizing.HistoryFor(config, chrome + (7 * HabitLayout.DotPitch)));
        Assert.Equal(7, HabitSizing.HistoryFor(config, chrome + (8 * HabitLayout.DotPitch) - 1));
        Assert.Equal(HabitRules.MaxHistory, HabitSizing.HistoryFor(config, 4000));

        // Under three dots is no history; with the part History hidden none at any width.
        Assert.Equal(0, HabitSizing.HistoryFor(config, chrome + (2 * HabitLayout.DotPitch)));
        Assert.Equal(3, HabitSizing.HistoryFor(config, chrome + (3 * HabitLayout.DotPitch)));
        Assert.Equal(0, HabitSizing.HistoryFor(new HabitTrackerConfig { HiddenParts = [HabitTrackerPart.History] }, 4000));

        // A new card's natural width holds some history, ten dots' more width ten more.
        var natural = Kind.Sizing(config).Natural.Width;
        var shown = HabitSizing.HistoryFor(config, natural);
        Assert.InRange(shown, HabitLayout.MinDots, 20);
        Assert.Equal(shown + 10, HabitSizing.HistoryFor(config, natural + (10 * HabitLayout.DotPitch)));
        Assert.Null(typeof(HabitTrackerConfig).GetProperty("HistoryDots"));
    }

    [Fact]
    public void S11530_S14500_a_height_takes_every_cell()
    {
        var sizing = Kind.Sizing(new HabitTrackerConfig());
        foreach (var height in new[] { 90.0, 100, 110, 240, 247 })
        {
            Assert.Equal(height, sizing.FitHeight(height));
        }
    }

    [Fact]
    public void S20440_the_overview_counts_the_habits_not_done_in_the_period_the_boxes_show()
    {
        var zone = TimeZoneInfo.Utc;
        var now = new DateTimeOffset(2026, 11, 12, 10, 42, 0, TimeSpan.Zero);
        var daily = new HabitCadence(HabitPeriod.Daily, HabitCadence.DefaultCustomMinutes);
        var today = HabitPeriods.At(now, daily, zone);
        var yesterday = HabitPeriods.At(now.AddDays(-1), daily, zone);
        Habit[] habits = [new("a", "Read", [today.Key]), new("b", "Walk", [yesterday.Key]), new("c", "Stretch", [])];

        Assert.Equal(2, HabitSpec.Open(habits, today));

        // A new day clears the boxes: yesterday's tick is no tick of today's; none left is nothing to say.
        Assert.Equal(3, HabitSpec.Open(habits, HabitPeriods.At(now.AddDays(1), daily, zone)));
        Assert.Equal(0, HabitSpec.Open(habits[..1], today));
    }

    [Fact]
    public void S20439_a_hand_edited_head_is_made_whole_and_a_copy_has_its_own()
    {
        var config = new HabitTrackerConfig { Head = null! };
        config.Repair();
        Assert.NotNull(config.Head);

        config.Head.Place = HeadPlace.Bottom;
        var copy = (HabitTrackerConfig)config.Clone();
        Assert.Equal(HeadPlace.Bottom, copy.Head.Place);
        Assert.NotSame(config.Head, copy.Head);
    }

    [Fact]
    public void S11531_lines_out_of_range_are_repaired_and_a_copy_keeps_the_new_settings()
    {
        var config = new HabitTrackerConfig { Lines = 3, RunWords = true, HiddenParts = [HabitTrackerPart.History] };
        Assert.Single(config.Repair());
        Assert.Equal(2, config.Lines);

        var copy = (HabitTrackerConfig)config.Clone();
        Assert.Equal((2, true), (copy.Lines, copy.RunWords));
        Assert.Equal([HabitTrackerPart.History], copy.HiddenParts);
        Assert.NotSame(config.HiddenParts, copy.HiddenParts);
    }
}
