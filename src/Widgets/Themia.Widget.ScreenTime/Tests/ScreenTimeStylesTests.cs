using System.Text.Json;
using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>
/// [S-17410] [S-17411] Screen time is one widget whose styles are its faces (the total, the apps, the bars, the calendar,
/// the ring), each sized and set as its kind was, and each placed widget of the kinds folded into it keeps its face and
/// every setting.
/// </summary>
public sealed class ScreenTimeStylesTests
{
    private static readonly WidgetId Kind = new("screenTime");

    private static WidgetDescriptor Descriptor => new ScreenTimeModule().Descriptor;

    [Fact]
    public void S17410_every_setting_is_stored_read_back_and_kept_by_clone()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Month, Rows = 8, Lines = 2, ShowAverage = false, ShowPercent = true };
        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        var back = Assert.IsType<ScreenTimeConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        var copy = (ScreenTimeConfig)back.Clone();
        Assert.Equal((ScreenTimeStyle.Apps, ScreenTimePeriod.Month, 8, 2, false, true, Kind),
            (copy.Style, copy.Period, copy.Rows, copy.Lines, copy.ShowAverage, copy.ShowPercent, back.Kind));
        Assert.Equal("apps", (string)System.Text.Json.Nodes.JsonNode.Parse(json)!["style"]!);
    }

    /// <summary>The stated least and natural boxes (the descriptor relaxes the most, [S-12411]).</summary>
    private static (SizeDip Min, SizeDip Natural) Box(WidgetSizing sizing) => (sizing.Min, sizing.Natural);

    [Fact]
    public void S17410_each_face_is_sized_as_its_kind_was()
    {
        // [S-18674] Not recording yet, it waits for its Set up: its least holds the message whole.
        var reading = new ScreenTimeConfig();
        Assert.Equal(Box(Themia.Sdk.Bases.Message.MessageLayout.Holding(ScreenTimeReading.Sizing(reading.Period).ScalesDownTo(ScreenTimeReading.Face(), over: ScreenTimeReading.DayLine(reading.Period)))), Box(Descriptor.Sizing(reading)));

        var apps = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Day, Rows = 7 };
        Assert.Equal(Box(KitSizing.Sizing(apps.RowsShown, addFooter: false, over: ScreenTimeModule.DayLine(ScreenTimePeriod.Day))), Box(Descriptor.Sizing(apps)));

        foreach (var (style, chart) in new[] { (ScreenTimeStyle.Bars, ScreenTimeChartStyle.Bars), (ScreenTimeStyle.Calendar, ScreenTimeChartStyle.Calendar) })
        {
            Assert.Equal(Box(ScreenTimeChartLayout.Sizing(chart, ScreenTimePeriod.Month)), Box(Descriptor.Sizing(new ScreenTimeConfig { Style = style, Period = ScreenTimePeriod.Month })));
        }

        Assert.Equal(Box(ScreenTimeDonutLayout.Sizing(ScreenTimePeriod.Day)), Box(Descriptor.Sizing(new ScreenTimeConfig { Style = ScreenTimeStyle.Donut, Period = ScreenTimePeriod.Day })));
    }

    [Fact]
    public void S17410_the_apps_rows_lines_and_figures_are_offered_on_the_apps_face_alone()
    {
        Line(ScreenTimeStyle.Apps, Str.Kit_Rows.Text(), present: true);
        Line(ScreenTimeStyle.Apps, ScreenTimeStr.Screentime_Metric_Percent.Text(), present: true);
        foreach (var style in new[] { ScreenTimeStyle.Reading, ScreenTimeStyle.Bars, ScreenTimeStyle.Calendar, ScreenTimeStyle.Donut })
        {
            Line(style, Str.Kit_Rows.Text(), present: false);
            Line(style, ScreenTimeStr.Screentime_Metric_Percent.Text(), present: false);
            Assert.False(new ScreenTimeConfig { Style = style }.Offers("listRows"));
            Assert.False(((IDrawsItems)new ScreenTimeConfig { Style = style }).DrawsItems);
        }

        Assert.True(new ScreenTimeConfig { Style = ScreenTimeStyle.Apps }.Offers("listRows"));
        Assert.True(new ScreenTimeConfig { Style = ScreenTimeStyle.Donut }.Offers("screenTimePeriod"));

        static void Line(ScreenTimeStyle style, string text, bool present)
        {
            var menu = new WidgetMenuLines(() => { });
            new ScreenTimeModule().MenuLines(menu, new ScreenTimeConfig { Style = style });
            Assert.Equal(present, menu.Lines.Concat(menu.StyleLines).Any(l => l.Text == text));
        }
    }

    [Fact]
    public void S17411_a_state_with_the_folded_kinds_loads_each_as_screen_time_in_its_face_with_every_setting()
    {
        var json = """
            { "schemaVersion": 1, "activeViewId": "v1", "monitorViews": {}, "views": [ { "id": "v1", "name": "Home", "widgets": [
              { "id": "a", "x": 0.1, "y": 0.1, "w": 0.2, "h": 0.2, "config": { "kind": "screenTimeApps", "period": "Month", "rows": 8, "lines": 2, "showAverage": false, "showPercent": true } },
              { "id": "c", "x": 0.3, "y": 0.1, "w": 0.2, "h": 0.2, "config": { "kind": "screenTimeChart", "period": "Month", "style": "calendar" } },
              { "id": "b", "x": 0.5, "y": 0.1, "w": 0.2, "h": 0.2, "config": { "kind": "screenTimeChart", "period": "Week", "style": "bars" } },
              { "id": "d", "x": 0.7, "y": 0.1, "w": 0.2, "h": 0.2, "config": { "kind": "screenTimeDonut", "period": "Day" } } ] } ] }
            """;
        var result = StateDocument.Parse(json);

        var widgets = result.State!.Views[0].Widgets;
        Assert.Equal(["a", "c", "b", "d"], widgets.Select(w => w.Id));
        Assert.All(widgets, w => Assert.Equal(Kind, w.Kind));
        var configs = widgets.Select(w => Assert.IsType<ScreenTimeConfig>(w.Config)).ToList();
        Assert.Equal((ScreenTimeStyle.Apps, ScreenTimePeriod.Month, 8, 2, false, true),
            (configs[0].Style, configs[0].Period, configs[0].Rows, configs[0].Lines, configs[0].ShowAverage, configs[0].ShowPercent));
        Assert.Equal((ScreenTimeStyle.Calendar, ScreenTimePeriod.Month), (configs[1].Style, configs[1].Period));
        Assert.Equal((ScreenTimeStyle.Bars, ScreenTimePeriod.Week), (configs[2].Style, configs[2].Period));
        Assert.Equal((ScreenTimeStyle.Donut, ScreenTimePeriod.Day), (configs[3].Style, configs[3].Period));
        Assert.Equal(new[] { 0.1, 0.3, 0.5, 0.7 }, widgets.Select(w => w.Rect.X));
        foreach (var (old, id) in new[] { ("screenTimeApps", "a"), ("screenTimeChart", "c"), ("screenTimeDonut", "d") })
        {
            Assert.Contains(result.Repairs, r => r.Contains($"{old} '{id}'", StringComparison.Ordinal));
        }
    }
}
