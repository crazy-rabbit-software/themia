using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>[S-11500]..[S-11503] The screen-time total: one row item, its words, its steps, its menu.</summary>
public sealed class ScreenTimeTests
{
    [Fact]
    public void S11500_one_row_item_one_item_tall_220_to_520_wide()
    {
        var sizing = ScreenTimeReading.Sizing(ScreenTimePeriod.Week);
        Assert.Equal(ItemBases.Face(ItemBase.Row, ScreenTimeReading.Shape(ScreenTimePeriod.Week), 0, 0).Natural.Height, sizing.Natural.Height);
        Assert.True(sizing.KeepsHeight);
        Assert.Equal(300, sizing.Natural.Width);
        Assert.Empty(sizing.Problems());

        // A day's two steps stand in the row's slot: the card keeps room for them beside the widest total.
        Assert.Equal(0, ScreenTimeReading.Shape(ScreenTimePeriod.Week).Controls);
        Assert.Equal(2, ScreenTimeReading.Shape(ScreenTimePeriod.Day).Controls);
        Assert.True(ScreenTimeReading.Sizing(ScreenTimePeriod.Day).Min.Width >= sizing.Min.Width);
    }

    [Fact]
    public void S11501_a_window_reads_its_average_per_day_a_day_its_label()
    {
        var hour = 3600L;
        var week = ScreenTimeReading.Total(window: true, total: 28 * hour, days: 7, dayLabel: "Today", []);
        // WR-77: its name, its values under it.
        Assert.Equal(ScreenTimeReading.Name, week.Title);
        Assert.Equal(Str.Screentime_PerDay.Format(("value", ScreenTimeRules.FormatDuration(4 * hour))), week.Subtitle);
        Assert.Equal(ScreenTimeRules.FormatDuration(28 * hour), week.End!.Value);

        var day = ScreenTimeReading.Total(false, 7 * hour, 1, "Yesterday", []);
        Assert.Equal(ScreenTimeReading.Name, day.Title);
        Assert.Equal("Yesterday", day.Subtitle);
        Assert.Equal(Glyphs.Hours, day.Lead!.Glyph);
    }

    [Fact]
    public void S11501_nothing_recorded_keeps_the_face_and_says_why()
    {
        // WR-48: the reading keeps its face, "--" drawn unavailable, why under it.
        var off = ScreenTimeReading.Total(false, null, 1, "Today", []);
        Assert.Equal("--", off.End!.Value);
        Assert.Equal(ColourRole.TextDisabled, off.End.Role);
        Assert.Equal(Str.WidgetsC_ScreenTime_NotRecording.Text(), off.Subtitle);

        var none = ScreenTimeReading.Total(true, 0, 7, "Today", []);
        Assert.Equal(Str.WidgetsC_ScreenTime_NoActivityPeriod.Text(), none.Subtitle);
        Assert.Equal(ScreenTimeRules.FormatDuration(0), none.End!.Value);
    }

    [Fact]
    public void S11503_a_focused_app_stands_in_place_of_the_total()
    {
        var app = new ScreenTimeSegment("code", "Visual Studio Code", @"C:\code.exe", 3600, 0.25, 0, false);
        var item = ScreenTimeReading.Focused(app, 4 * 3600, []);
        Assert.Equal(("Visual Studio Code", ScreenTimeLook.Percent(3600, 4 * 3600), ScreenTimeRules.FormatDuration(3600)), (item.Title, item.Subtitle, item.End!.Value));
    }

    [Fact]
    public void S11502_its_menu_is_the_period_then_the_shared_lines_and_a_new_one_reads_the_week()
    {
        var config = new ScreenTimeConfig();
        Assert.Equal(ScreenTimePeriod.Week, config.Period);
        Assert.Equal(ScreenTimePeriod.Month, ((ScreenTimeConfig)new ScreenTimeConfig { Period = ScreenTimePeriod.Month }.Clone()).Period);

        var lines = new WidgetMenuLines(() => { });
        new ScreenTimeModule().MenuLines(lines, config);
        Assert.Equal(Str.Screentime_Cfg_Period.Text(), lines.Lines[0].Text);
        Assert.Equal(3, lines.Lines[0].Children!.Count);
        Assert.Contains(lines.Lines, l => l.Text == Str.WidgetsC_ScreenTime_NotRecording.Text() && l.Note);
    }
}
